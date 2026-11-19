using System;
using System.Collections.Generic;
using FaroALaDeriva.Enemies;
using FaroALaDeriva.Gathering;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Items;
using FaroALaDeriva.Lighthouse;
using FaroALaDeriva.Player;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Combat
{
    // Combate cuerpo a cuerpo del guardafaros (F3-07): remo-garrote y arpón.
    //
    // Clic izquierdo (PlayerButton.Gather, WasPressed por tick): este componente es el único que lo lee
    // (IPrimaryActionRouter) y decide, en el host, qué hace cada clic:
    //   - Sin arma seleccionada en la barra rápida (mano, recurso o herramienta): recolecta (PlayerGatherer).
    //     Una herramienta (hacha, pico, red; F2-07) no es un arma: su clic nunca ataca ni daña a los ecos.
    //   - Con arma: ataca. Si el arma recolecta a mano (WeaponData.gathersByHand), no hay ningún eco cerca delante
    //     y hay un nodo al alcance, recolecta a mano en su lugar. Nunca las dos cosas: un clic, un golpe, una animación.
    //
    // Autoridad: solo el host simula el golpe (sin predicción en el cliente):
    //   inicio -> AttackCount++ (animación en todas las instancias por Render) y TickTimer de impacto;
    //   impacto (AttackImpactSeconds / attackSpeed) -> busca ecos en el sector delante del cuerpo (alcance + arco +
    //   altura), como mucho un impacto por eco y maxTargets ecos, ApplyDamage(DamageKind.Melee, este jugador),
    //   ×beamDamageMultiplier dentro de una luz (LightBeamQuery, hoy sin haz), empuje/aturdido opcional.
    // Sin fuego amigo: solo se buscan ecos (EnemyRegistry), nunca jugadores. El Alma no ataca. Se puede atacar nadando.
    // F3-08: con un arma de luz (CombatConfig.lightWeapons) seleccionada, el clic ni ataca ni recolecta: el clic
    // mantenido se pasa cada tick a PlayerLightWeapon.HostTick (encender, gastar aceite, aturdir).
    // Arma inicial provisional (hasta F2-08): la da el host una sola vez por jugador (StarterGiven).
    [RequireComponent(typeof(PlayerInventory))]
    public class PlayerCombat : NetworkBehaviour, IPrimaryActionRouter
    {
        [SerializeField] private CombatConfig config;

        [Networked] private NetworkButtons PreviousButtons { get; set; }
        // Cadencia del arma: mientras corre, los clics se ignoran (también la recolección).
        [Networked] private TickTimer Cooldown { get; set; }
        // Impacto pendiente del golpe en curso.
        [Networked] private TickTimer ImpactTimer { get; set; }
        // Golpes empezados: animación y audio en todas las instancias.
        [Networked] public int AttackCount { get; private set; }
        // Item del arma del último golpe (el impacto usa el arma del inicio aunque se cambie de ranura).
        [Networked] public ushort AttackItemId { get; private set; }
        // Arma inicial ya entregada (no se repite al reaparecer).
        [Networked] private NetworkBool StarterGiven { get; set; }

        // Visual/audio en todas las instancias (Render): empieza un golpe con esta arma.
        public event Action<WeaponData> OnAttack;
        // Solo en el jugador que golpeó: resultado del impacto (para la HUD y el aviso de depuración).
        public event Action<AttackNotice> OnAttackResult;

        public static PlayerCombat Local { get; private set; }

        public CombatConfig Config => config;
        public AttackNotice LastNotice { get; private set; }
        // Arma de la ranura seleccionada (todas las instancias: el inventario y la selección están en red).
        public WeaponData SelectedWeapon => config != null && _inventory != null && _inventory.IsReady
            ? config.GetWeapon(_inventory.SelectedStack.ItemId)
            : null;
        // Arma de luz de la ranura seleccionada (F3-08: linterna), null si no hay.
        public LightWeaponData SelectedLightWeapon => config != null && _inventory != null && _inventory.IsReady
            ? config.GetLightWeapon(_inventory.SelectedStack.ItemId)
            : null;

        private PlayerInventory _inventory;
        private PlayerGatherer _gatherer;
        private PlayerLife _life;
        private PlayerLightWeapon _lightWeapon;
        private ChangeDetector _changes;
        private PropertyReader<int> _attackReader;

        private struct Candidate
        {
            public EnemyBrain Brain;
            public float Distance;
            public Vector3 Center;
            public Vector3 Direction;
        }

        private static readonly List<Candidate> s_candidates = new List<Candidate>(16);
        private static readonly Comparison<Candidate> ByDistance = (a, b) => a.Distance.CompareTo(b.Distance);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Local = null;
        }

        private void Awake()
        {
            _inventory = GetComponent<PlayerInventory>();
            _gatherer = GetComponent<PlayerGatherer>();
            _life = GetComponent<PlayerLife>();
            _lightWeapon = GetComponent<PlayerLightWeapon>();
        }

        public override void Spawned()
        {
            _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
            _attackReader = GetPropertyReader<int>(nameof(AttackCount));
            if (config == null)
            {
                Debug.LogError("[Combate] PlayerCombat sin CombatConfig.", this);
            }
            if (HasInputAuthority)
            {
                Local = this;
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (Local == this)
            {
                Local = null;
            }
        }

        // ---------- Host ----------

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || config == null)
            {
                return;
            }
            if (!StarterGiven)
            {
                GiveStarterWeapons();
            }
            if (ImpactTimer.Expired(Runner))
            {
                ImpactTimer = default;
                ResolveImpact();
            }
            var hasInput = GetInput(out PlayerInputData input);
            // Sin input en este tick (paquete perdido): el clic sigue como estaba (la linterna no parpadea)
            var held = hasInput ? input.Buttons.IsSet(PlayerButton.Gather) : PreviousButtons.IsSet(PlayerButton.Gather);
            var pressed = default(NetworkButtons);
            if (hasInput)
            {
                pressed = input.Buttons.GetPressed(PreviousButtons);
                PreviousButtons = input.Buttons;
            }

            // F3-08: con un arma de luz seleccionada, mantener el clic la enciende; no ataca ni recolecta
            var lightWeapon = SelectedLightWeapon;
            if (_lightWeapon != null)
            {
                var canAct = _life == null || _life.CanAct;
                _lightWeapon.HostTick(lightWeapon, held, canAct, pressed.IsSet(PlayerButton.Gather));
            }
            if (lightWeapon != null)
            {
                return;
            }

            if (hasInput && pressed.IsSet(PlayerButton.Gather))
            {
                HandlePrimary(input.ViewYaw);
            }
        }

        // Un clic: decide entre atacar y recolectar (ver cabecera).
        private void HandlePrimary(float viewYaw)
        {
            if (!Cooldown.ExpiredOrNotRunning(Runner))
            {
                return; // golpe de arma en curso
            }
            var weapon = SelectedWeapon;
            if (weapon == null)
            {
                if (_gatherer != null)
                {
                    _gatherer.TryPrimaryPress(viewYaw);
                }
                return;
            }
            if (_life != null && !_life.CanAct)
            {
                if (config.logAttacks)
                {
                    Debug.Log($"[Combate][Host] {Object.InputAuthority} es Alma: no ataca.");
                }
                return;
            }
            if (_gatherer != null && _gatherer.IsOnCooldown)
            {
                return; // golpe de recolección reciente
            }
            if (weapon.gathersByHand && _gatherer != null && !HasThreat(weapon) && _gatherer.HasTargetInFront(viewYaw))
            {
                _gatherer.TryPrimaryPress(viewYaw);
                return;
            }
            StartAttack(weapon);
        }

        private void StartAttack(WeaponData weapon)
        {
            AttackItemId = weapon.ItemId;
            AttackCount++;
            ImpactTimer = TickTimer.CreateFromSeconds(Runner, weapon.ImpactDelay);
            Cooldown = TickTimer.CreateFromSeconds(Runner, weapon.EffectiveCooldown);
        }

        // Impacto: daño a los ecos dentro del sector del arma con la que se empezó el golpe.
        private void ResolveImpact()
        {
            var weapon = config.GetWeapon(AttackItemId);
            if (weapon == null)
            {
                return;
            }
            if (_life != null && !_life.CanAct)
            {
                if (config.logAttacks)
                {
                    Debug.Log($"[Combate][Host] {Object.InputAuthority} murió antes del impacto: golpe anulado.");
                }
                return;
            }

            FindTargets(weapon.range, weapon.arcDegrees, s_candidates);
            s_candidates.Sort(ByDistance);

            int hits = 0, kills = 0, beamHits = 0;
            var total = 0f;
            var count = Mathf.Min(s_candidates.Count, weapon.maxTargets);
            for (var i = 0; i < count; i++)
            {
                var c = s_candidates[i];
                var radius = HurtRadius(c.Brain);
                var inBeam = LightBeamQuery.IsInBeam(c.Center);
                var damage = weapon.damage * (inBeam ? weapon.beamDamageMultiplier : 1f);
                var point = c.Center - c.Direction * radius;
                if (!c.Brain.ApplyDamage(damage, new DamageSource(DamageKind.Melee, Object, point)))
                {
                    continue;
                }
                hits++;
                total += damage;
                if (inBeam) beamHits++;
                if (c.Brain.IsDead)
                {
                    kills++;
                    continue;
                }
                if (weapon.knockbackSpeed > 0f)
                {
                    c.Brain.Knockback(c.Direction * weapon.knockbackSpeed);
                }
                if (weapon.stunSeconds > 0f)
                {
                    c.Brain.Stun(weapon.stunSeconds);
                }
            }
            s_candidates.Clear();

            if (config.logAttacks)
            {
                Debug.Log($"[Combate][Host] {Object.InputAuthority} golpea con {weapon.DisplayName} (golpe {AttackCount}): " +
                          (hits > 0
                              ? $"{hits} eco(s), {total:F0} de daño{(beamHits > 0 ? $" ({beamHits} en la luz, ×{weapon.beamDamageMultiplier:F0})" : string.Empty)}" +
                                $"{(kills > 0 ? $", {kills} abatido(s)" : string.Empty)}."
                              : "al aire."));
            }
            RPC_AttackResult(AttackItemId, (byte)hits, (byte)kills, (byte)beamHits, total);
        }

        // Ecos vivos dentro del sector (alcance hasta el borde del eco, arco con su radio, altura).
        private void FindTargets(float range, float arcDegrees, List<Candidate> results)
        {
            results.Clear();
            var feet = transform.position;
            var chestY = feet.y + config.chestHeight;
            var forward = Flat(transform.forward);
            var halfArc = arcDegrees * 0.5f;
            var all = EnemyRegistry.All;
            for (var i = 0; i < all.Count; i++)
            {
                var brain = all[i];
                if (brain == null || !brain.CanReceiveDamage)
                {
                    continue;
                }
                var center = brain.transform.position + Vector3.up * (brain.Data != null ? brain.Data.bodyCenterHeight : 0.3f);
                if (Mathf.Abs(center.y - chestY) > config.verticalReach)
                {
                    continue;
                }
                var to = center - feet;
                to.y = 0f;
                var distance = to.magnitude;
                var radius = HurtRadius(brain);
                if (distance - radius > range)
                {
                    continue;
                }
                var direction = distance > 1e-3f ? to / distance : forward;
                if (distance > 1e-3f && halfArc < 180f)
                {
                    // El arco cuenta el ancho del eco: basta con que su borde entre en el sector
                    var angle = Vector3.Angle(forward, direction);
                    var allowance = Mathf.Asin(Mathf.Clamp01(radius / distance)) * Mathf.Rad2Deg;
                    if (angle - allowance > halfArc)
                    {
                        continue;
                    }
                }
                results.Add(new Candidate { Brain = brain, Distance = distance, Center = center, Direction = direction });
            }
        }

        // Hay un eco vivo cerca delante (para no recolectar con el arma en mano en mitad de una pelea).
        private bool HasThreat(WeaponData weapon)
        {
            FindTargets(weapon.range + config.threatRangeMargin,
                Mathf.Min(360f, weapon.arcDegrees + config.threatArcMargin), s_candidates);
            var threat = s_candidates.Count > 0;
            s_candidates.Clear();
            return threat;
        }

        private static float HurtRadius(EnemyBrain brain) => brain.Data != null ? brain.Data.hurtboxRadius : 0.35f;

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }

        // Arma inicial provisional: una sola vez por jugador (el inventario se conserva al morir y reaparecer).
        private void GiveStarterWeapons()
        {
            if (!_inventory.IsReady)
            {
                return;
            }
            StarterGiven = true;
            if (config.giveStarterWeapon)
            {
                GiveWeapon(config.starterWeapon, config.starterSlot);
            }
            if (config.giveTestHarpoon)
            {
                GiveWeapon(config.testHarpoon, config.testHarpoonSlot);
            }
            if (config.giveTestFlashlight && config.testFlashlight != null)
            {
                GiveWeapon(config.testFlashlight, config.testFlashlightSlot);
                var oil = config.testFlashlight.fuelItem;
                if (oil != null && config.testFlashlightOil > 0)
                {
                    _inventory.TryAdd(oil, config.testFlashlightOil, out _);
                }
            }
        }

        // Host: da el arma (cuerpo a cuerpo o de luz) si el jugador no la tiene ya; en la ranura pedida o, si está
        // ocupada, donde quepa.
        public bool GiveWeapon(EquippableData weapon, int slot)
        {
            if (!HasStateAuthority || weapon == null || weapon.ItemId == ItemStack.EmptyId)
            {
                return false;
            }
            if (_inventory.Count(weapon.ItemId) > 0)
            {
                return false;
            }
            var given = _inventory.TryAddToSlot(slot, weapon.ItemId, 1) || _inventory.TryAdd(weapon.ItemId, 1, out _);
            if (config.logAttacks)
            {
                Debug.Log($"[Combate][Host] {Object.InputAuthority} recibe {weapon.DisplayName}: " +
                          $"{(given ? "sí" : "no cabe en el inventario")}.");
            }
            return given;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority, Channel = RpcChannel.Reliable)]
        private void RPC_AttackResult(ushort itemId, byte hits, byte kills, byte beamHits, float damage)
        {
            var notice = new AttackNotice(itemId, hits, kills, beamHits, damage);
            LastNotice = notice;
            OnAttackResult?.Invoke(notice);
        }

        // ---------- Visual ----------

        public override void Render()
        {
            foreach (var change in _changes.DetectChanges(this, out var previous, out var current))
            {
                if (change != nameof(AttackCount))
                {
                    continue;
                }
                // Solo cuando sube: una corrección que lo baja no es un golpe.
                var (before, after) = _attackReader.Read(previous, current);
                if (after > before && config != null)
                {
                    OnAttack?.Invoke(config.GetWeapon(AttackItemId));
                }
            }
        }

#if UNITY_EDITOR
        // Sector del arma seleccionada (alcance y arco) al seleccionar el jugador en la escena.
        private void OnDrawGizmosSelected()
        {
            var weapon = Object != null && Object.IsValid ? SelectedWeapon : null;
            if (weapon == null)
            {
                return;
            }
            var origin = transform.position + Vector3.up * 0.1f;
            var forward = Flat(transform.forward);
            var half = weapon.arcDegrees * 0.5f;
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.9f);
            var steps = Mathf.Max(2, Mathf.CeilToInt(weapon.arcDegrees / 10f));
            var prev = origin + Quaternion.Euler(0f, -half, 0f) * forward * weapon.range;
            Gizmos.DrawLine(origin, prev);
            for (var i = 1; i <= steps; i++)
            {
                var next = origin + Quaternion.Euler(0f, -half + weapon.arcDegrees * i / steps, 0f) * forward * weapon.range;
                Gizmos.DrawLine(prev, next);
                prev = next;
            }
            Gizmos.DrawLine(origin, prev);
        }
#endif
    }

    // Resultado de un golpe para el jugador que lo dio (llega por RPC del host).
    public readonly struct AttackNotice
    {
        public readonly ushort ItemId;
        public readonly int Hits;
        public readonly int Kills;
        public readonly int BeamHits;
        public readonly float Damage;

        public AttackNotice(ushort itemId, int hits, int kills, int beamHits, float damage)
        {
            ItemId = itemId;
            Hits = hits;
            Kills = kills;
            BeamHits = beamHits;
            Damage = damage;
        }

        public override string ToString() =>
            Hits > 0 ? $"{Hits} eco(s), {Damage:F0} de daño, {Kills} abatido(s), {BeamHits} en la luz" : "al aire";
    }
}
