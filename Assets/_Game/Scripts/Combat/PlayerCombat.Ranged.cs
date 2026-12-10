using System;
using FaroALaDeriva.Enemies;
using FaroALaDeriva.Items;
using FaroALaDeriva.Lighthouse;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Combat
{
    // F4-10: armas a distancia del guardafaros: bengalas (lanzar) y ballesta de cristal (disparar).
    // Va en PlayerCombat (parcial) porque PlayerCombat es el único que lee el clic (IPrimaryActionRouter) y así no hace
    // falta tocar Player.prefab (un NetworkBehaviour nuevo obligaría a añadirlo al prefab del jugador).
    //
    // Autoridad: todo lo decide el host al recibir el clic (flanco de PlayerButton.Gather), sin predicción:
    //   Bengala: gasta una unidad de la ranura seleccionada y hace Runner.Spawn de ThrownFlare con un arco fijo
    //            (FlareData.throwSpeed/throwPitch) hacia ViewYaw (la cámara). Límite de la partida: maxActiveFlares.
    //   Ballesta: paga Aceite (una unidad = shotsPerFuel virotes; CrossbowShots guarda lo que sobra), elige el eco más
    //            alineado con la mira (cono horizontal + elevación automática + línea de visión) y aplica el daño al
    //            momento (DamageKind.Crossbow, ×beamDamageMultiplier dentro de una luz). El virote se ve por RPC.
    // Animación: RangedCount sube en cada lanzamiento o disparo -> Render -> PlayerAnimator.PlayAttack en todas las
    // instancias y OnRangedUse (audio).
    public partial class PlayerCombat
    {
        // Lanzamientos y disparos hechos (animación y audio en todas las instancias).
        [Networked] public int RangedCount { get; private set; }
        // Item del último lanzamiento o disparo.
        [Networked] public ushort RangedItemId { get; private set; }
        // Virotes ya pagados con Aceite que quedan en la ballesta.
        [Networked] public int CrossbowShots { get; private set; }

        // Todas las instancias (Render): este jugador lanza una bengala o dispara la ballesta. Para @audio y efectos.
        public event Action<EquippableData> OnRangedUse;
        // Solo en el jugador dueño (RPC del host): no se pudo lanzar o disparar. Para la HUD.
        public event Action<RangedNotice, ushort> OnRangedNotice;
        // Todas las instancias (RPC del host): un virote sale de 'from' y llega a 'to'; hit = dio a un eco. Para @audio.
        public static event Action<PlayerCombat, Vector3, Vector3, bool> OnCrossbowShot;

        // Bengala de la ranura seleccionada (null si no hay).
        public FlareData SelectedFlare => config != null && _inventory != null && _inventory.IsReady
            ? config.GetFlare(_inventory.SelectedStack.ItemId)
            : null;

        // Ballesta de la ranura seleccionada (null si no hay).
        public CrossbowData SelectedCrossbow => config != null && _inventory != null && _inventory.IsReady
            ? config.GetCrossbow(_inventory.SelectedStack.ItemId)
            : null;

        public RangedNotice LastRangedNotice { get; private set; } = RangedNotice.None;

        // Host: medidas desde el último ResetHostStats (RangedWeaponDebug).
        public static int HostShots { get; private set; }
        public static int HostShotHits { get; private set; }
        public static int HostShotKills { get; private set; }
        public static float HostShotDamage { get; private set; }
        public static int HostShotOilUsed { get; private set; }

        public static void ResetRangedHostStats()
        {
            HostShots = HostShotHits = HostShotKills = HostShotOilUsed = 0;
            HostShotDamage = 0f;
            ThrownFlare.ResetHostStats();
        }

        private PropertyReader<int> _rangedReader;
        private static readonly RaycastHit[] s_losHits = new RaycastHit[8];
        // Todo menos Ignore Raycast (2) y Water (4), como la línea de visión de los ecos
        private const int LosMask = ~((1 << 2) | (1 << 4));
        // Distancia mínima (m) para comprobar la línea de visión (pegado al eco no hace falta)
        private const float LosMinDistance = 0.3f;

        // Host: con un arma a distancia en la mano, el clic la usa. Devuelve true si el clic ya está decidido.
        private bool TryHandleRanged(float viewYaw)
        {
            var flare = SelectedFlare;
            var crossbow = flare == null ? SelectedCrossbow : null;
            if (flare == null && crossbow == null)
            {
                return false;
            }
            if (_life != null && !_life.CanAct)
            {
                return true; // el Alma no lanza ni dispara
            }
            if (flare != null)
            {
                HostThrowFlare(flare, viewYaw);
            }
            else
            {
                HostFireCrossbow(crossbow, viewYaw);
            }
            return true;
        }

        // ---------- Bengala ----------

        // Host: lanza la bengala de la ranura seleccionada hacia 'yaw'. También desde RangedWeaponDebug.
        public bool HostThrowFlare(FlareData flare, float yaw)
        {
            if (!HasStateAuthority || flare == null || !Cooldown.ExpiredOrNotRunning(Runner))
            {
                return false;
            }
            var slot = _inventory.SelectedSlot;
            if (_inventory.SelectedStack.ItemId != flare.ItemId)
            {
                return false;
            }
            if (ThrownFlare.ActiveCount >= config.maxActiveFlares)
            {
                RangedNotify(RangedNotice.TooManyFlares, flare.ItemId);
                return false;
            }
            if (!_inventory.TryRemoveFromSlot(slot, flare.ItemId, 1))
            {
                return false;
            }
            var aim = Quaternion.Euler(0f, yaw, 0f);
            var origin = transform.position + Vector3.up * flare.releaseHeight + aim * Vector3.forward * flare.releaseForward;
            var velocity = aim * Quaternion.Euler(-flare.throwPitch, 0f, 0f) * Vector3.forward * flare.throwSpeed;
            var thrown = ThrownFlare.HostSpawn(Runner, flare, Object, origin, velocity);
            if (thrown == null)
            {
                // Devuelve la unidad (a su ranura o donde quepa)
                if (!_inventory.TryAddToSlot(slot, flare.ItemId, 1)) _inventory.TryAdd(flare.ItemId, 1, out _);
                Debug.LogError($"[Bengala] No se pudo crear {flare.DisplayName} (¿projectilePrefab en la tabla de Fusion?).", flare);
                return false;
            }
            RangedItemId = flare.ItemId;
            RangedCount++;
            Cooldown = TickTimer.CreateFromSeconds(Runner, flare.throwCooldown);
            if (config.logRangedWeapons)
            {
                Debug.Log($"[Bengala][Host] {Object.InputAuthority} lanza {flare.DisplayName} (yaw {yaw:F0}, quedan " +
                          $"{_inventory.Count(flare.ItemId)}, activas {ThrownFlare.ActiveCount}/{config.maxActiveFlares}).");
            }
            return true;
        }

        // ---------- Ballesta ----------

        // Host: dispara la ballesta seleccionada hacia 'yaw'. También desde RangedWeaponDebug.
        public bool HostFireCrossbow(CrossbowData crossbow, float yaw)
        {
            if (!HasStateAuthority || crossbow == null || !Cooldown.ExpiredOrNotRunning(Runner))
            {
                return false;
            }
            if (_inventory.SelectedStack.ItemId != crossbow.ItemId)
            {
                return false;
            }
            if (CrossbowShots <= 0)
            {
                if (crossbow.fuelItem == null || !_inventory.TryRemove(crossbow.fuelItem, 1))
                {
                    RangedNotify(RangedNotice.NoOil, crossbow.ItemId);
                    Cooldown = TickTimer.CreateFromSeconds(Runner, crossbow.cooldown * 0.5f); // sin repetir el aviso cada tick
                    return false;
                }
                CrossbowShots += Mathf.Max(1, crossbow.shotsPerFuel);
                HostShotOilUsed++;
                if (config.logRangedWeapons)
                {
                    Debug.Log($"[Ballesta][Host] {Object.InputAuthority} carga {crossbow.shotsPerFuel} virotes con 1 " +
                              $"{crossbow.fuelItem.DisplayName} (quedan {_inventory.Count(crossbow.fuelItem)}).");
                }
            }
            CrossbowShots--;
            RangedItemId = crossbow.ItemId;
            RangedCount++;
            Cooldown = TickTimer.CreateFromSeconds(Runner, crossbow.cooldown);
            HostShots++;

            var aim = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            var muzzle = transform.position + Vector3.up * crossbow.muzzleHeight;
            var target = FindCrossbowTarget(crossbow, muzzle, aim, out var center, out var radius);
            int hits = 0, kills = 0, beamHits = 0;
            var damageDone = 0f;
            Vector3 end;
            if (target != null)
            {
                var toTarget = center - muzzle;
                var distance = toTarget.magnitude;
                var direction = distance > 1e-3f ? toTarget / distance : aim;
                end = center - direction * Mathf.Min(radius, distance);
                var inLight = LightBeamQuery.IsInBeam(center);
                var damage = crossbow.damage * (inLight ? crossbow.beamDamageMultiplier : 1f);
                if (target.ApplyDamage(damage, new DamageSource(DamageKind.Crossbow, Object, end)))
                {
                    hits = 1;
                    damageDone = damage;
                    if (inLight) beamHits = 1;
                    HostShotHits++;
                    HostShotDamage += damage;
                    if (target.IsDead)
                    {
                        kills = 1;
                        HostShotKills++;
                    }
                    else if (crossbow.knockbackSpeed > 0f)
                    {
                        var push = direction;
                        push.y = 0f;
                        if (push.sqrMagnitude > 1e-4f) target.Knockback(push.normalized * crossbow.knockbackSpeed);
                    }
                }
            }
            else
            {
                // Sin eco: el virote vuela recto en horizontal hasta el alcance o lo primero que toque
                end = muzzle + aim * crossbow.range;
                if (RaycastObstacle(muzzle, end, out var obstacle))
                {
                    end = obstacle;
                }
            }
            if (config.logRangedWeapons)
            {
                Debug.Log($"[Ballesta][Host] {Object.InputAuthority} dispara (yaw {yaw:F0}, virotes {CrossbowShots}): " +
                          (target != null
                              ? $"{target.name} a {Vector3.Distance(muzzle, end):F1} m, {damageDone:F0} de daño" +
                                $"{(beamHits > 0 ? " (en la luz)" : string.Empty)}{(kills > 0 ? ", abatido" : string.Empty)}."
                              : "al aire."));
            }
            RPC_CrossbowShot(crossbow.ItemId, muzzle, end, hits > 0);
            RPC_AttackResult(crossbow.ItemId, (byte)hits, (byte)kills, (byte)beamHits, damageDone);
            return true;
        }

        // Eco más alineado con la mira: dentro del cono horizontal (el ancho del eco cuenta), a cualquier altura hasta
        // maxElevationDegrees, en alcance y con línea de visión. Gana el menor desvío; a igualdad, el más cercano.
        private EnemyBrain FindCrossbowTarget(CrossbowData crossbow, Vector3 muzzle, Vector3 aim, out Vector3 bestCenter, out float bestRadius)
        {
            bestCenter = default;
            bestRadius = 0f;
            EnemyBrain best = null;
            var bestScore = float.MaxValue;
            var halfCone = crossbow.aimConeDegrees * 0.5f;
            var all = EnemyRegistry.All;
            for (var i = 0; i < all.Count; i++)
            {
                var brain = all[i];
                if (brain == null || !brain.CanReceiveDamage)
                {
                    continue;
                }
                brain.GetHurtSphere(muzzle, out var center, out var radius);
                var to = center - muzzle;
                var distance = to.magnitude;
                if (distance - radius > crossbow.range)
                {
                    continue;
                }
                var flat = new Vector3(to.x, 0f, to.z);
                var flatDistance = flat.magnitude;
                var deviation = 0f;
                if (flatDistance > radius)
                {
                    var angle = Vector3.Angle(aim, flat / flatDistance);
                    var allowance = Mathf.Asin(Mathf.Clamp01(radius / flatDistance)) * Mathf.Rad2Deg;
                    deviation = Mathf.Max(0f, angle - allowance);
                    if (deviation > halfCone)
                    {
                        continue;
                    }
                    var elevation = Mathf.Atan2(Mathf.Abs(to.y), flatDistance) * Mathf.Rad2Deg;
                    if (elevation > crossbow.maxElevationDegrees)
                    {
                        continue;
                    }
                }
                if (distance > LosMinDistance && RaycastObstacle(muzzle, center - to / Mathf.Max(distance, 1e-3f) * radius, out _))
                {
                    continue;
                }
                // Desvío en grados + 1° por cada 10 m (desempata a favor del más cercano)
                var score = deviation + distance * 0.1f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = brain;
                    bestCenter = center;
                    bestRadius = radius;
                }
            }
            return best;
        }

        // Primer obstáculo sólido entre dos puntos (ignora personajes: guardafaros y ecos).
        private bool RaycastObstacle(Vector3 from, Vector3 to, out Vector3 point)
        {
            point = to;
            var delta = to - from;
            var length = delta.magnitude;
            if (length < 1e-3f)
            {
                return false;
            }
            var count = Physics.RaycastNonAlloc(from, delta / length, s_losHits, length, LosMask, QueryTriggerInteraction.Ignore);
            var found = false;
            var nearest = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                var c = s_losHits[i].collider;
                if (c is CharacterController || c.transform.IsChildOf(transform) || c.GetComponentInParent<EnemyBrain>() != null)
                {
                    continue;
                }
                if (s_losHits[i].distance < nearest)
                {
                    nearest = s_losHits[i].distance;
                    point = s_losHits[i].point;
                    found = true;
                }
            }
            return found;
        }

        // ---------- Avisos y visual ----------

        private void RangedNotify(RangedNotice notice, ushort itemId)
        {
            if (config.logRangedWeapons)
            {
                Debug.Log($"[Armas a distancia][Host] {Object.InputAuthority}: {notice} (item {itemId}).");
            }
            RPC_RangedNotice(notice, itemId);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority, Channel = RpcChannel.Reliable)]
        private void RPC_RangedNotice(RangedNotice notice, ushort itemId)
        {
            LastRangedNotice = notice;
            OnRangedNotice?.Invoke(notice, itemId);
        }

        // Todas las instancias: dibuja el virote (desde la punta de la ballesta que se ve en la mano, si la hay).
        [Rpc(RpcSources.StateAuthority, RpcTargets.All, Channel = RpcChannel.Reliable)]
        private void RPC_CrossbowShot(ushort itemId, Vector3 from, Vector3 to, NetworkBool hit)
        {
            var crossbow = config != null ? config.GetCrossbow(itemId) : null;
            var start = from;
            var visual = GetComponent<PlayerWeaponVisual>();
            var tip = visual != null && visual.ShownInstance != null ? visual.ShownInstance.transform.Find("Tip") : null;
            if (tip != null)
            {
                start = tip.position;
            }
            if (crossbow != null)
            {
                CrossbowBoltVisual.Play(crossbow.boltVisualPrefab, start, to, crossbow.boltVisualSpeed, hit);
            }
            OnCrossbowShot?.Invoke(this, start, to, hit);
        }

        // Solo depuración (RangedWeaponDebug): el dueño pide al host usar el arma a distancia de la mano hacia 'yaw'
        // (sin depender de la cámara del clon). Solo en el editor o en builds de desarrollo.
        public void DebugRequestRanged(float yaw)
        {
            if (HasInputAuthority)
            {
                RPC_DebugUseRanged(yaw);
            }
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority, Channel = RpcChannel.Reliable)]
        private void RPC_DebugUseRanged(float yaw)
        {
            if (!Application.isEditor && !Debug.isDebugBuild)
            {
                return;
            }
            var used = TryHandleRanged(yaw);
            Debug.Log($"[Armas a distancia][Host] depuración: {Object.InputAuthority} usa el arma de la mano hacia {yaw:F0}: " +
                      $"{(used ? "sí" : "no lleva arma a distancia")}.");
        }

        // Render: un lanzamiento o disparo nuevo (sube RangedCount) -> animación del golpe y evento.
        private void DetectRangedUse(NetworkBehaviourBuffer previous, NetworkBehaviourBuffer current)
        {
            var (before, after) = _rangedReader.Read(previous, current);
            if (after <= before || config == null)
            {
                return;
            }
            EquippableData used = config.GetFlare(RangedItemId);
            if (used == null) used = config.GetCrossbow(RangedItemId);
            var animator = GetComponent<FaroALaDeriva.Player.PlayerAnimator>();
            if (animator != null)
            {
                animator.PlayAttack(used != null ? used.attackSpeed : 1f);
            }
            OnRangedUse?.Invoke(used);
        }
    }

    // Aviso de las armas a distancia para el jugador dueño (llega por RPC del host).
    public enum RangedNotice : byte
    {
        None = 0,
        NoOil = 1,          // ballesta sin virotes cargados ni Aceite de Luz
        TooManyFlares = 2,  // ya hay CombatConfig.maxActiveFlares bengalas en la partida
    }
}
