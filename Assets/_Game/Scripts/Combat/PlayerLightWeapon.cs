using System;
using System.Collections.Generic;
using FaroALaDeriva.Enemies;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Items;
using FaroALaDeriva.Lighthouse;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Combat
{
    // Arma de luz que se mantiene encendida (F3-08: linterna; GDD §5). No lee el clic: PlayerCombat (único lector,
    // IPrimaryActionRouter) le pasa en cada tick del host si el jugador la quiere encendida (arma de luz seleccionada,
    // clic mantenido, no es Alma) y si acaba de pulsar.
    //
    // Autoridad: todo lo decide el host en su tick (HostTick):
    //   - Encender: hace falta carga (Charge > 0) o una unidad de fuelItem en el inventario (se gasta al momento y
    //     da fuelSeconds de carga). Sin nada no enciende y avisa al jugador (RPC -> OnLightNotice NoOil).
    //   - Encendida: Charge baja con el tiempo; al llegar a 0 gasta otra unidad o se apaga (aviso RanOut).
    //     La carga que sobra al apagar se guarda (no se pierde aceite por pulsar y soltar).
    //   - Cada pulseInterval aturde a los ecos dentro del cono: EnemyBrain.Stun(lingerSeconds + pulseInterval).
    //     Así siguen aturdidos mientras estén en la luz y lingerSeconds después. No hace daño.
    //   - Encendida se registra en LightBeamQuery (si countsAsLight): las armas cuerpo a cuerpo hacen ×2 a los ecos
    //     dentro del cono, igual que en el haz del faro.
    // Estado en red: IsLit, LitItemId y Charge ([Networked]); el visual (PlayerLightWeaponVisual) y el audio leen
    // IsLit en todas las instancias.
    [RequireComponent(typeof(PlayerInventory))]
    public class PlayerLightWeapon : NetworkBehaviour, ILightBeam
    {
        [SerializeField] private CombatConfig config;

        // Encendida ahora (lo decide el host).
        [Networked] public NetworkBool IsLit { get; private set; }
        // Item del arma de luz encendida (o de la última).
        [Networked] public ushort LitItemId { get; private set; }
        // Segundos de luz que quedan de la última unidad de aceite gastada.
        [Networked] public float Charge { get; private set; }
        // Próximo pulso de aturdido.
        [Networked] private TickTimer PulseTimer { get; set; }

        // Todas las instancias (Render): se enciende o se apaga. Para el chasquido (@audio) y efectos.
        public event Action<bool> OnLitChanged;
        // Solo en el jugador dueño (RPC del host): no enciende o se apagó por falta de aceite. Para la HUD.
        public event Action<LightWeaponNotice> OnLightNotice;

        public CombatConfig Config => config;
        public bool IsReady => Object != null && Object.IsValid;
        // Arma de luz encendida (null si está apagada).
        public LightWeaponData LitWeapon => IsReady && IsLit && config != null ? config.GetLightWeapon(LitItemId) : null;
        // Carga restante de 0 a 1 (fracción de una unidad de aceite). Para la HUD.
        public float ChargeFraction
        {
            get
            {
                var weapon = IsReady && config != null ? config.GetLightWeapon(LitItemId) : null;
                return weapon != null && IsReady ? Mathf.Clamp01(Charge / weapon.fuelSeconds) : 0f;
            }
        }

        // Host, sin red: medidas para CombatDebug.
        public int HostFuelUsed { get; private set; }
        public int HostPulses { get; private set; }
        public int HostStuns { get; private set; }
        public LightWeaponNotice LastNotice { get; private set; } = LightWeaponNotice.None;

        private PlayerInventory _inventory;
        private ChangeDetector _changes;
        private bool _registered;
        private bool _lastLit;

        private static readonly List<EnemyBrain> s_buffer = new List<EnemyBrain>(48);

        private void Awake()
        {
            _inventory = GetComponent<PlayerInventory>();
        }

        public override void Spawned()
        {
            _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
            _lastLit = IsLit;
            if (config == null)
            {
                Debug.LogError("[Linterna] PlayerLightWeapon sin CombatConfig.", this);
            }
            SyncRegistration();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (_registered)
            {
                LightBeamQuery.Unregister(this);
                _registered = false;
            }
        }

        // ---------- Host ----------

        // Lo llama PlayerCombat en cada tick del host. weapon = arma de luz seleccionada (null si no hay);
        // held = clic mantenido; canAct = no es Alma; pressed = flanco de subida del clic en este tick.
        public void HostTick(LightWeaponData weapon, bool held, bool canAct, bool pressed)
        {
            if (!HasStateAuthority || config == null)
            {
                return;
            }
            if (weapon == null || !held || !canAct)
            {
                if (IsLit)
                {
                    TurnOff(weapon == null ? "cambia de ranura" : !canAct ? "es Alma" : "suelta el clic");
                }
                return;
            }
            if (IsLit && LitItemId != weapon.ItemId)
            {
                TurnOff("cambia de arma de luz");
            }
            if (!IsLit)
            {
                if (Charge <= 0f && !TryConsumeFuel(weapon))
                {
                    if (pressed)
                    {
                        Notify(LightWeaponNotice.NoOil, weapon);
                    }
                    return;
                }
                IsLit = true;
                LitItemId = weapon.ItemId;
                PulseTimer = default; // el primer pulso sale ya
                if (config.logLightWeapons)
                {
                    Debug.Log($"[Linterna][Host] {Object.InputAuthority} enciende {weapon.DisplayName} " +
                              $"(carga {Charge:F1} s, {FuelCount(weapon)} de aceite).");
                }
            }

            // Gasto: la carga baja con el tiempo; a 0 se paga otra unidad o se apaga
            Charge -= Runner.DeltaTime;
            if (Charge <= 0f && !TryConsumeFuel(weapon))
            {
                Charge = 0f;
                TurnOff("sin aceite");
                Notify(LightWeaponNotice.RanOut, weapon);
                return;
            }

            if (PulseTimer.ExpiredOrNotRunning(Runner))
            {
                StunPulse(weapon);
                PulseTimer = TickTimer.CreateFromSeconds(Runner, weapon.pulseInterval);
            }
            SyncRegistration();
        }

        public override void FixedUpdateNetwork()
        {
            SyncRegistration();
        }

        private bool TryConsumeFuel(LightWeaponData weapon)
        {
            if (weapon.fuelItem == null)
            {
                Debug.LogError($"[Linterna] {weapon.name} no tiene fuelItem.", weapon);
                return false;
            }
            if (!_inventory.TryRemove(weapon.fuelItem, 1))
            {
                return false;
            }
            Charge += weapon.fuelSeconds;
            HostFuelUsed++;
            if (config.logLightWeapons)
            {
                Debug.Log($"[Linterna][Host] {Object.InputAuthority} gasta 1 {weapon.fuelItem.DisplayName} " +
                          $"(+{weapon.fuelSeconds:F0} s; quedan {FuelCount(weapon)}).");
            }
            return true;
        }

        private int FuelCount(LightWeaponData weapon) => weapon.fuelItem != null ? _inventory.Count(weapon.fuelItem) : 0;

        private void TurnOff(string reason)
        {
            IsLit = false;
            PulseTimer = default;
            SyncRegistration();
            if (config.logLightWeapons)
            {
                Debug.Log($"[Linterna][Host] {Object.InputAuthority} apaga la linterna ({reason}; carga guardada {Charge:F1} s).");
            }
        }

        // Aturde a los ecos vivos dentro del cono (el ancho del eco cuenta, como en el combate cuerpo a cuerpo).
        private void StunPulse(LightWeaponData weapon)
        {
            HostPulses++;
            s_buffer.Clear();
            s_buffer.AddRange(EnemyRegistry.All);
            var stunned = 0;
            var seconds = weapon.lingerSeconds + weapon.pulseInterval;
            foreach (var brain in s_buffer)
            {
                if (brain == null || !brain.CanReceiveDamage)
                {
                    continue;
                }
                var radius = brain.Data != null ? brain.Data.hurtboxRadius : 0.35f;
                var center = brain.transform.position + Vector3.up * (brain.Data != null ? brain.Data.bodyCenterHeight : 0.3f);
                if (!InCone(weapon, center, radius))
                {
                    continue;
                }
                var wasStunned = brain.IsStunned;
                if (brain.Stun(seconds))
                {
                    stunned++;
                    if (!wasStunned)
                    {
                        HostStuns++;
                        if (config.logLightWeapons)
                        {
                            Debug.Log($"[Linterna][Host] {Object.InputAuthority} aturde a {brain.name} " +
                                      $"a {HorizontalDistance(brain.transform.position):F1} m.");
                        }
                    }
                }
            }
            s_buffer.Clear();
        }

        // ---------- Geometría (host: estado del tick) ----------

        // Punto (con un radio) dentro del cono horizontal de la linterna, medido desde los pies del guardafaros.
        public bool InCone(LightWeaponData weapon, Vector3 point, float radius = 0f)
        {
            var feet = transform.position;
            if (Mathf.Abs(point.y - (feet.y + weapon.originHeight)) > weapon.maxHeightDifference)
            {
                return false;
            }
            var to = point - feet;
            to.y = 0f;
            var distance = to.magnitude;
            if (distance - radius > weapon.range)
            {
                return false;
            }
            if (distance < 1e-3f)
            {
                return true;
            }
            var forward = transform.forward;
            forward.y = 0f;
            forward = forward.sqrMagnitude > 1e-6f ? forward.normalized : Vector3.forward;
            var angle = Vector3.Angle(forward, to / distance);
            var allowance = radius > 0f ? Mathf.Asin(Mathf.Clamp01(radius / distance)) * Mathf.Rad2Deg : 0f;
            return angle - allowance <= weapon.coneAngle * 0.5f;
        }

        // ILightBeam: ×2 de las armas cuerpo a cuerpo (LightBeamQuery.IsInBeam, en la simulación del host).
        public bool Contains(Vector3 point)
        {
            var weapon = LitWeapon;
            return weapon != null && weapon.countsAsLight && InCone(weapon, point);
        }

        private float HorizontalDistance(Vector3 point)
        {
            var d = point - transform.position;
            d.y = 0f;
            return d.magnitude;
        }

        private void SyncRegistration()
        {
            var weapon = LitWeapon;
            var want = weapon != null && weapon.countsAsLight;
            if (want == _registered)
            {
                return;
            }
            _registered = want;
            if (want)
            {
                LightBeamQuery.Register(this);
            }
            else
            {
                LightBeamQuery.Unregister(this);
            }
        }

        // ---------- Avisos ----------

        private void Notify(LightWeaponNotice notice, LightWeaponData weapon)
        {
            if (config.logLightWeapons)
            {
                Debug.Log($"[Linterna][Host] {Object.InputAuthority}: {notice} ({weapon.DisplayName}, carga {Charge:F1} s).");
            }
            RPC_LightNotice(notice);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority, Channel = RpcChannel.Reliable)]
        private void RPC_LightNotice(LightWeaponNotice notice)
        {
            LastNotice = notice;
            OnLightNotice?.Invoke(notice);
        }

        // ---------- Visual ----------

        public override void Render()
        {
            SyncRegistration();
            foreach (var change in _changes.DetectChanges(this))
            {
                if (change == nameof(IsLit) && IsLit != _lastLit)
                {
                    _lastLit = IsLit;
                    OnLitChanged?.Invoke(IsLit);
                }
            }
        }

#if UNITY_EDITOR
        // Cono de la linterna seleccionada al seleccionar el jugador en la escena.
        private void OnDrawGizmosSelected()
        {
            if (!IsReady || config == null || _inventory == null || !_inventory.IsReady)
            {
                return;
            }
            var weapon = config.GetLightWeapon(_inventory.SelectedStack.ItemId);
            if (weapon == null)
            {
                return;
            }
            var origin = transform.position + Vector3.up * 0.1f;
            var forward = transform.forward;
            forward.y = 0f;
            forward = forward.sqrMagnitude > 1e-6f ? forward.normalized : Vector3.forward;
            var half = weapon.coneAngle * 0.5f;
            Gizmos.color = IsLit ? new Color(1f, 0.83f, 0.3f, 0.9f) : new Color(0.6f, 0.6f, 0.6f, 0.6f);
            var left = origin + Quaternion.Euler(0f, -half, 0f) * forward * weapon.range;
            var right = origin + Quaternion.Euler(0f, half, 0f) * forward * weapon.range;
            Gizmos.DrawLine(origin, left);
            Gizmos.DrawLine(origin, right);
            Gizmos.DrawLine(left, right);
        }
#endif
    }

    // Aviso del arma de luz para el jugador dueño (llega por RPC del host).
    public enum LightWeaponNotice : byte
    {
        None = 0,
        NoOil = 1,   // pulsó sin carga ni Aceite de Luz: no enciende
        RanOut = 2,  // se apagó encendida al acabarse el aceite
    }
}
