using System.Collections.Generic;
using FaroALaDeriva.Combat;
using FaroALaDeriva.Enemies.Waves;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Lighthouse;
using FaroALaDeriva.World;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies.Bosses
{
    // Ataque de la Medusa Madre (BossPhases.AttackKind).
    public enum MedusaAttack : byte
    {
        None = 0,
        Slam = 1,   // golpe de los dos tentáculos sobre la cubierta (clip Attack)
        Summon = 2, // suelta Chispas Grises al agua (clip Summon)
        Rain = 3    // fase 2: lluvia de proyectiles de niebla sobre la cubierta (clip Summon)
    }

    // Jefe 1, la Medusa Madre (F3-14). Comportamiento propio sobre EnemyBrain (vida, muerte, Despawn) y BossPhases
    // (fases, ataque en curso y avisos en red). Solo host (OwnsMovement: EnemyBrain lo llama en cada tick).
    //   - Emerge del agua a MedusaMadreData.standDistance del faro (sube desde emergeDepth; invulnerable mientras sube).
    //   - Vive en el espacio del faro: su rumbo alrededor de él es local (gira con el faro) y su altura sigue al mar.
    //     Entre ataques deriva alrededor del faro hacia los guardafaros de la cubierta; siempre lo mira.
    //   - Ataques: golpe de tentáculos (zonas fijas junto a SlamTarget_{L,R}, aviso en el suelo 1 s antes; daña a los
    //     jugadores de la zona y a la integridad; los tentáculos quedan sobre la cubierta tentacleWindow s y entonces las
    //     armas los pueden golpear), invocar Chispas (ChispaGris_Noche desde SummonOrigin; asaltan la cubierta como las de
    //     la oleada) y, en la fase 2, lluvia de niebla (proyectiles a puntos marcados de la cubierta).
    //   - Punto débil: el núcleo (WeakPoint). Ningún arma llega (está a 7 m del borde): se acierta con luz. Mientras una
    //     linterna o el haz lo toca, arde coreLitDps (además del daño normal del haz a la raíz).
    //   - Inmune al aturdido (EnemyData.stunDurationScale = 0): la linterna no la frena.
    //   - Muere: botín a todos los jugadores (BossData.loot) si la derrotan; nada si se disuelve al amanecer.
    // Los clientes solo ven NetworkTransform, EnemyBrain y BossPhases ([Networked]); MedusaMadreVisual dibuja el resto.
    [RequireComponent(typeof(BossPhases))]
    public class MedusaMadreBehaviour : EnemyBehaviour
    {
        [SerializeField] private MedusaMadreData medusa;
        [Tooltip("Geometría de la cubierta del faro (LighthouseDeckLayout.asset).")]
        [SerializeField] private LighthouseDeckLayout deck;

        // Separación lateral de un jugador para que un tentáculo le caiga encima (asin(2,05 / 5,2) ≈ 23°).
        private const float AimSideDegrees = 23f;
        // Golpe doble (fase 2): la deriva rápida entre los dos golpes va a esta escala de driftSpeed.
        private const float ChainDriftScale = 2.5f;

        // Host: medidas para depuración (BossDebug)
        public static int HostSlams { get; private set; }
        public static int HostSlamPlayerHits { get; private set; }
        public static int HostRains { get; private set; }
        public static int HostRainPlayerHits { get; private set; }
        public static int HostSummoned { get; private set; }
        public static float HostCoreDamage { get; private set; }
        public static float HostTentacleDamage { get; private set; }
        public static float HostIntegrityDamage { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ResetHostStats();

        public static void ResetHostStats()
        {
            HostSlams = 0;
            HostSlamPlayerHits = 0;
            HostRains = 0;
            HostRainPlayerHits = 0;
            HostSummoned = 0;
            HostCoreDamage = 0f;
            HostTentacleDamage = 0f;
            HostIntegrityDamage = 0f;
        }

        public override bool OwnsMovement => true;
        public MedusaMadreData Medusa => medusa;
        public LighthouseDeckLayout Deck => deck;
        public MedusaAttack CurrentAttack => _attack;
        public bool Emerged => _emerged;
        public float Bearing => _bearing;

        private EnemyBrain _brain;
        private BossPhases _phases;
        private LighthouseFloat _lighthouse;
        private int _poseTick = int.MinValue;
        private Pose _pose;
        // Rumbo local alrededor del faro (grados, 0 = +Z del faro) y a dónde deriva
        private bool _placed;
        private float _bearing;
        private float _targetBearing;
        private bool _chainDrift;
        // Emerger y fases
        private float _emergeStart;
        private bool _emerged;
        private int _knownPhase;
        // Ataque en curso
        private MedusaAttack _attack;
        private float _releaseAt;
        private float _impactAt;
        private float _attackEnd;
        private float _windowEnd;
        private bool _released;
        private bool _impacted;
        private bool _forceSlam;
        private float _nextAttackTime;
        private float _nextSummonTime;
        private float _nextRainTime;
        private float _nextCorePulse;
        // Zonas del golpe (XZ local del faro): inicio en el SlamTarget y dirección hacia el centro
        private readonly Vector2[] _slamStart = new Vector2[2];
        private readonly Vector2[] _slamDir = new Vector2[2];
        private readonly List<Vector2> _rainTargets = new List<Vector2>(8);
        private readonly List<Vector3> _markers = new List<Vector3>(BossPhases.MaxMarkers);
        private readonly List<NetworkId> _summoned = new List<NetworkId>(8);
        private readonly List<Vector2> _deckPlayers = new List<Vector2>(4);

        private void Awake()
        {
            _phases = GetComponent<BossPhases>();
        }

        public override float MaxHealthScale(EnemyBrain brain)
        {
            return _phases != null ? _phases.HealthScale(brain.Runner) : 1f;
        }

        public override void OnBrainSpawned(EnemyBrain brain)
        {
            _brain = brain;
            _lighthouse = null;
            _poseTick = int.MinValue;
            _placed = false;
            _chainDrift = false;
            _emerged = false;
            _knownPhase = 0;
            _attack = MedusaAttack.None;
            _forceSlam = false;
            _summoned.Clear();
            if (brain.HasStateAuthority)
            {
                _emergeStart = brain.SimTime;
                _nextCorePulse = 0f;
                // Empieza bajo el agua: el primer estado que ven los clientes ya está hundido
                if (medusa != null)
                {
                    transform.position += Vector3.down * medusa.emergeDepth;
                }
            }
        }

        public override void OnBrainReset(EnemyBrain brain)
        {
            _attack = MedusaAttack.None;
        }

        // ---------- Daño, zonas y muerte (host) ----------

        public override float ModifyDamage(EnemyBrain brain, float amount, DamageSource source)
        {
            if (source.Kind == DamageKind.Debug)
            {
                return amount;
            }
            // Invulnerable mientras emerge y mientras cambia de fase
            if (!_emerged || (_phases != null && _phases.IsChangingPhase))
            {
                return 0f;
            }
            if (source.Kind == DamageKind.Melee)
            {
                HostTentacleDamage += amount;
            }
            return amount;
        }

        // Campana (BeamTarget), núcleo (WeakPoint) y, con los tentáculos sobre la cubierta, cada tentáculo: la más cercana.
        public override bool TryGetHurtSphere(EnemyBrain brain, Vector3 from, out Vector3 center, out float radius)
        {
            center = default;
            radius = 0f;
            if (medusa == null)
            {
                return false;
            }
            center = transform.TransformPoint(medusa.bellOffset);
            radius = medusa.bellRadius;
            var best = Vector3.Distance(from, center) - radius;
            var core = transform.TransformPoint(medusa.weakPointOffset);
            var coreGap = Vector3.Distance(from, core) - medusa.weakPointRadius;
            if (coreGap < best)
            {
                best = coreGap;
                center = core;
                radius = medusa.weakPointRadius;
            }
            if (TentaclesDown && EnsureLighthouse())
            {
                var pose = PoseAtTick(brain.Runner.Tick);
                for (var side = 0; side < 2; side++)
                {
                    var mid = _slamStart[side] + _slamDir[side] * (medusa.slamLength * 0.5f);
                    var world = pose.position + pose.rotation * new Vector3(mid.x, deck.deckHeight + 1f, mid.y);
                    var gap = Vector3.Distance(from, world) - medusa.tentacleHurtRadius;
                    if (gap < best)
                    {
                        best = gap;
                        center = world;
                        radius = medusa.tentacleHurtRadius;
                    }
                }
            }
            return true;
        }

        public override bool OnDied(EnemyBrain brain, DamageSource source)
        {
            var defeated = source.Kind != DamageKind.Environment;
            if (_phases != null)
            {
                _phases.HostAnnounceDeath(defeated);
            }
            _attack = MedusaAttack.None;
            // Sus Chispas se deshacen con ella (sin botín)
            foreach (var id in _summoned)
            {
                if (brain.Runner.TryFindObject(id, out var obj) && obj != null)
                {
                    var summoned = obj.GetComponent<EnemyBrain>();
                    if (summoned != null && !summoned.IsDead) summoned.Kill(new DamageSource(DamageKind.Environment));
                }
            }
            _summoned.Clear();
            if (defeated)
            {
                GiveLootToAll(brain);
            }
            Debug.Log($"[Boss][Host] {brain.name} {(defeated ? "derrotada" : "se retira")} por {source} (tick {brain.Runner.Tick.Raw}).");
            return true;
        }

        // Botín de BossData a cada jugador de la partida (vivo o Alma); lo que no cabe se pierde.
        private void GiveLootToAll(EnemyBrain brain)
        {
            var data = _phases != null ? _phases.Data : null;
            if (data == null || data.loot == null)
            {
                return;
            }
            var total = 0;
            foreach (var target in EnemyTargeting.Get(brain.Runner))
            {
                var inventory = target.Object != null ? target.Object.GetComponent<PlayerInventory>() : null;
                if (inventory == null) continue;
                foreach (var entry in data.loot)
                {
                    if (entry == null || entry.item == null) continue;
                    brain.HostGiveItem(inventory, entry.item, entry.amount);
                    total += entry.amount;
                }
            }
            brain.HostSetLootDropped(total);
        }

        // ---------- Simulación (host) ----------

        public override void Simulate(EnemyBrain brain, float dt)
        {
            _brain = brain;
            brain.TakeKnockback(); // un jefe de 15 m no se empuja
            if (medusa == null || deck == null || !EnsureLighthouse())
            {
                return;
            }
            var runner = brain.Runner;
            int tick = runner.Tick;
            var seaTime = tick * (double)runner.DeltaTime;
            var now = brain.SimTime;
            var pose = PoseAtTick(tick);
            if (!_placed)
            {
                PlaceInitial(pose, now);
            }
            if (brain.IsDead)
            {
                Place(pose, seaTime, 0f);
                return;
            }

            // Emerge
            if (!_emerged)
            {
                var t = (now - _emergeStart) / medusa.emergeDuration;
                if (t < 1f)
                {
                    brain.SetActivity(EnemyState.Idle);
                    Place(pose, seaTime, -medusa.emergeDepth * (1f - Mathf.SmoothStep(0f, 1f, t)));
                    return;
                }
                _emerged = true;
                _nextAttackTime = now + medusa.firstAttackDelay;
                _nextSummonTime = now + medusa.firstAttackDelay + 6f;
                _nextRainTime = now;
                ChooseDriftTarget(medusa.phase1, false);
            }

            // Fase nueva: corta el ataque y espera al cambio de fase
            if (_phases.Phase != _knownPhase)
            {
                _knownPhase = _phases.Phase;
                CancelAttack();
                var pause = _phases.Data != null ? _phases.Data.phaseChangeDuration : 2.6f;
                _nextAttackTime = now + pause + 0.6f;
                _nextRainTime = now + pause + 1.5f;
                _forceSlam = false;
            }
            if (_phases.IsChangingPhase || brain.IsStunned)
            {
                if (brain.IsStunned)
                {
                    CancelAttack();
                    if (brain.IsStunOver) brain.SetActivity(EnemyState.Idle);
                }
                else
                {
                    brain.SetActivity(EnemyState.Idle);
                }
                _phases.HostSetWeakPointLit(false);
                Place(pose, seaTime, 0f);
                return;
            }

            var tuning = medusa.Tuning(_knownPhase);
            if (_attack != MedusaAttack.None)
            {
                TickAttack(pose, now, tuning);
            }
            else
            {
                var arrived = Drift(tuning, dt);
                if (now >= _nextAttackTime && (arrived || now >= _nextAttackTime + 2f))
                {
                    StartAttack(pose, now, tuning);
                }
            }
            Place(pose, seaTime, 0f);
            TickCore(now);
        }

        private void PlaceInitial(Pose pose, float now)
        {
            var local = Quaternion.Inverse(pose.rotation) * (transform.position - pose.position);
            var flat = new Vector2(local.x, local.z);
            _bearing = flat.sqrMagnitude > 0.01f ? LighthouseDeckLayout.BearingOf(flat) : _brain.NextRandom() * 360f;
            _targetBearing = _bearing;
            _placed = true;
            _emergeStart = now;
        }

        // Raíz sobre el mar a standDistance del centro del faro (rumbo local), mirando al faro. yOffset < 0 = hundida.
        private void Place(Pose pose, double seaTime, float yOffset)
        {
            var local = LighthouseDeckLayout.BearingDirection(_bearing) * medusa.standDistance;
            var world = pose.position + pose.rotation * new Vector3(local.x, 0f, local.y);
            world.y = SeaWaves.Height(world.x, world.z, seaTime) + yOffset;
            var face = pose.position - world;
            face.y = 0f;
            var rotation = face.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(face, Vector3.up) : transform.rotation;
            transform.SetPositionAndRotation(world, rotation);
        }

        // Deriva alrededor del faro hacia _targetBearing. true = ya llegó.
        private bool Drift(MedusaPhaseTuning tuning, float dt)
        {
            var delta = Mathf.DeltaAngle(_bearing, _targetBearing);
            if (Mathf.Abs(delta) < 0.05f)
            {
                _chainDrift = false;
                _brain.SetActivity(EnemyState.Idle);
                return true;
            }
            var speed = tuning.driftSpeed * (_chainDrift ? ChainDriftScale : 1f);
            var step = speed / medusa.standDistance * Mathf.Rad2Deg * dt;
            _bearing = Mathf.Repeat(_bearing + Mathf.Clamp(delta, -step, step), 360f);
            _brain.SetActivity(EnemyState.Chase);
            return false;
        }

        // Siguiente rumbo: hacia un guardafaros de la cubierta (un tentáculo le cae encima) o, sin nadie, uno al azar.
        private void ChooseDriftTarget(MedusaPhaseTuning tuning, bool chain)
        {
            _chainDrift = chain;
            var maxChange = chain ? AimSideDegrees * 2f : tuning.driftDegrees.y;
            var side = _brain.NextRandom() < 0.5f ? -1f : 1f;
            if (EnsureLighthouse() && CollectDeckPlayers(PoseAtTick(_brain.Runner.Tick)) > 0 && !chain)
            {
                var pick = _deckPlayers[Mathf.Min(_deckPlayers.Count - 1, Mathf.FloorToInt(_brain.NextRandom() * _deckPlayers.Count))];
                var goal = LighthouseDeckLayout.BearingOf(pick) + side * AimSideDegrees;
                var delta = Mathf.Clamp(Mathf.DeltaAngle(_bearing, goal), -maxChange, maxChange);
                _targetBearing = Mathf.Repeat(_bearing + delta, 360f);
                return;
            }
            var amount = chain ? AimSideDegrees * 2f : Mathf.Lerp(tuning.driftDegrees.x, tuning.driftDegrees.y, _brain.NextRandom());
            _targetBearing = Mathf.Repeat(_bearing + side * amount, 360f);
        }

        // ---------- Ataques ----------

        private void StartAttack(Pose pose, float now, MedusaPhaseTuning tuning)
        {
            var kind = ChooseAttack(pose, now, tuning);
            _released = false;
            _impacted = false;
            _markers.Clear();
            var runner = _brain.Runner;
            int tick = runner.Tick;
            switch (kind)
            {
                case MedusaAttack.Rain:
                    StartRain(pose, now, tick, tuning);
                    break;
                case MedusaAttack.Summon:
                    _attack = MedusaAttack.Summon;
                    _releaseAt = now + medusa.summonReleaseTime;
                    _attackEnd = now + medusa.summonDuration;
                    _nextSummonTime = now + tuning.summonCooldown;
                    _phases.HostSetAttack((byte)MedusaAttack.Summon, tick, tick + Ticks(medusa.summonReleaseTime), 0,
                        tick + Ticks(medusa.summonDuration), null);
                    break;
                default:
                    StartSlam(now, tick);
                    break;
            }
            _brain.SetActivity(EnemyState.Attack);
        }

        private MedusaAttack ChooseAttack(Pose pose, float now, MedusaPhaseTuning tuning)
        {
            if (_forceSlam)
            {
                _forceSlam = false;
                return MedusaAttack.Slam;
            }
            if (tuning.rainCount > 0 && now >= _nextRainTime && CollectDeckPlayers(pose) > 0)
            {
                return MedusaAttack.Rain;
            }
            var director = EnemyDirector.Instance;
            if (tuning.summonCount > 0 && now >= _nextSummonTime && medusa.summonPrefab != null
                && SummonedAlive() < medusa.maxSummonedAlive && director != null && !director.IsFull)
            {
                return MedusaAttack.Summon;
            }
            return MedusaAttack.Slam;
        }

        private void StartSlam(float now, int tick)
        {
            _attack = MedusaAttack.Slam;
            _impactAt = now + medusa.slamImpactTime;
            _windowEnd = _impactAt + medusa.tentacleWindow;
            // No se mueve mientras los tentáculos siguen sobre la cubierta
            _attackEnd = Mathf.Max(now + medusa.slamDuration, _windowEnd);
            ComputeSlamZones();
            for (var side = 0; side < 2; side++)
            {
                for (var k = 0; k < 3; k++)
                {
                    var p = _slamStart[side] + _slamDir[side] * (medusa.slamLength * k * 0.5f);
                    _markers.Add(new Vector3(p.x, medusa.slamRadius, p.y));
                }
            }
            var impactTick = tick + Ticks(medusa.slamImpactTime);
            _phases.HostSetAttack((byte)MedusaAttack.Slam, tick, impactTick, impactTick,
                impactTick + Ticks(medusa.tentacleWindow), _markers);
            _brain.CountAttack(); // trigger Attack del Animator en todas las instancias (EnemyVisual)
            HostSlams++;
        }

        private void StartRain(Pose pose, float now, int tick, MedusaPhaseTuning tuning)
        {
            _attack = MedusaAttack.Rain;
            _releaseAt = now + medusa.summonReleaseTime;
            _impactAt = _releaseAt + medusa.rainFlightTime;
            _attackEnd = Mathf.Max(now + medusa.summonDuration, _impactAt);
            _nextRainTime = now + tuning.rainCooldown;
            _rainTargets.Clear();
            // Un proyectil a donde está cada guardafaros de la cubierta (tiene 2,4 s para moverse); el resto al azar
            CollectDeckPlayers(pose);
            var count = Mathf.Min(tuning.rainCount, BossPhases.MaxMarkers);
            for (var i = 0; i < _deckPlayers.Count && _rainTargets.Count < count; i++)
            {
                _rainTargets.Add(_deckPlayers[i]);
            }
            var attempts = 0;
            while (_rainTargets.Count < count && attempts++ < 40)
            {
                var bearing = _bearing + (_brain.NextRandom() * 2f - 1f) * medusa.rainHalfArc;
                var radius = Mathf.Lerp(medusa.rainDeckRadius.x, medusa.rainDeckRadius.y, _brain.NextRandom());
                var point = LighthouseDeckLayout.BearingDirection(bearing) * radius;
                var clear = true;
                foreach (var other in _rainTargets)
                {
                    if ((other - point).magnitude < medusa.rainRadius * 1.2f) { clear = false; break; }
                }
                if (clear) _rainTargets.Add(point);
            }
            foreach (var p in _rainTargets)
            {
                _markers.Add(new Vector3(p.x, medusa.rainRadius, p.y));
            }
            var releaseTick = tick + Ticks(medusa.summonReleaseTime);
            var impactTick = releaseTick + Ticks(medusa.rainFlightTime);
            _phases.HostSetAttack((byte)MedusaAttack.Rain, tick, releaseTick, impactTick, impactTick, _markers);
            HostRains++;
        }

        private void TickAttack(Pose pose, float now, MedusaPhaseTuning tuning)
        {
            switch (_attack)
            {
                case MedusaAttack.Slam:
                    if (!_impacted && now >= _impactAt)
                    {
                        _impacted = true;
                        ResolveSlam(pose, tuning);
                    }
                    break;
                case MedusaAttack.Summon:
                    if (!_released && now >= _releaseAt)
                    {
                        _released = true;
                        SpawnSummons(pose, tuning);
                    }
                    break;
                case MedusaAttack.Rain:
                    if (!_impacted && now >= _impactAt)
                    {
                        _impacted = true;
                        ResolveRain(pose);
                    }
                    break;
            }
            if (now >= _attackEnd)
            {
                EndAttack(now, tuning);
            }
        }

        private void EndAttack(float now, MedusaPhaseTuning tuning)
        {
            var wasSlam = _attack == MedusaAttack.Slam;
            _attack = MedusaAttack.None;
            _phases.HostClearAttack();
            _brain.SetActivity(EnemyState.Idle);
            // Fase 2: a veces encadena un segundo golpe tras una deriva rápida (golpe doble)
            if (wasSlam && _brain.NextRandom() < tuning.doubleSlamChance)
            {
                _forceSlam = true;
                _nextAttackTime = now + 0.4f;
                ChooseDriftTarget(tuning, true);
                return;
            }
            _nextAttackTime = now + Mathf.Lerp(tuning.attackGap.x, tuning.attackGap.y, _brain.NextRandom());
            ChooseDriftTarget(tuning, false);
        }

        private void CancelAttack()
        {
            if (_attack == MedusaAttack.None)
            {
                return;
            }
            _attack = MedusaAttack.None;
            if (_phases != null) _phases.HostClearAttack();
        }

        private bool TentaclesDown => _attack == MedusaAttack.Slam && _impacted && _brain != null && _brain.SimTime < _windowEnd;

        // Zonas del golpe en el XZ local del faro, a partir de los SlamTarget y del rumbo actual.
        private void ComputeSlamZones()
        {
            var forward = -LighthouseDeckLayout.BearingDirection(_bearing);
            var right = new Vector2(forward.y, -forward.x);
            var root = -forward * medusa.standDistance;
            var offsets = new[] { medusa.slamOffsetLeft, medusa.slamOffsetRight };
            for (var side = 0; side < 2; side++)
            {
                var start = root + right * offsets[side].x + forward * offsets[side].z;
                _slamStart[side] = start;
                _slamDir[side] = start.sqrMagnitude > 1e-4f ? -start.normalized : forward;
            }
        }

        private void ResolveSlam(Pose pose, MedusaPhaseTuning tuning)
        {
            var inverse = Quaternion.Inverse(pose.rotation);
            var hits = 0;
            foreach (var target in EnemyTargeting.Get(_brain.Runner))
            {
                if (!target.IsAlive || target.IsSwimming) continue;
                var local = inverse * (target.Position - pose.position);
                if (Mathf.Abs(local.y - deck.deckHeight) > 1.2f) continue;
                var p = new Vector2(local.x, local.z);
                for (var side = 0; side < 2; side++)
                {
                    var end = _slamStart[side] + _slamDir[side] * medusa.slamLength;
                    if (DistanceToSegment(p, _slamStart[side], end) > medusa.slamRadius + 0.3f) continue;
                    if (target.Damageable.ApplyDamage(tuning.slamPlayerDamage,
                            new DamageSource(DamageKind.Enemy, _brain.Object, target.Position + Vector3.up * 0.6f)))
                    {
                        hits++;
                        HostSlamPlayerHits++;
                    }
                    break; // un golpe por jugador
                }
            }
            var state = LighthouseState.Instance;
            if (state != null && tuning.slamIntegrityPerTentacle > 0f)
            {
                for (var side = 0; side < 2; side++)
                {
                    var world = pose.position + pose.rotation * new Vector3(_slamStart[side].x, deck.deckHeight, _slamStart[side].y);
                    HostIntegrityDamage += state.HostDamageIntegrity(tuning.slamIntegrityPerTentacle,
                        new DamageSource(DamageKind.Enemy, _brain.Object, world));
                }
            }
            if (BossDebug.LogAttacks)
            {
                Debug.Log($"[Boss][Host] {_brain.name} golpe de tentáculos (fase {_knownPhase + 1}): {hits} guardafaros, " +
                          $"integridad {(state != null ? state.Integrity : 0f):F0} (tick {_brain.Runner.Tick.Raw}).");
            }
        }

        private void ResolveRain(Pose pose)
        {
            var inverse = Quaternion.Inverse(pose.rotation);
            var hits = 0;
            foreach (var target in EnemyTargeting.Get(_brain.Runner))
            {
                if (!target.IsAlive || target.IsSwimming) continue;
                var local = inverse * (target.Position - pose.position);
                if (Mathf.Abs(local.y - deck.deckHeight) > 1.2f) continue;
                var p = new Vector2(local.x, local.z);
                foreach (var drop in _rainTargets)
                {
                    if ((drop - p).magnitude > medusa.rainRadius + 0.3f) continue;
                    if (target.Damageable.ApplyDamage(medusa.rainPlayerDamage,
                            new DamageSource(DamageKind.Enemy, _brain.Object, target.Position + Vector3.up * 0.6f)))
                    {
                        hits++;
                        HostRainPlayerHits++;
                    }
                    break; // un proyectil por jugador
                }
            }
            if (BossDebug.LogAttacks)
            {
                Debug.Log($"[Boss][Host] {_brain.name} lluvia de niebla: {_rainTargets.Count} proyectiles, {hits} guardafaros " +
                          $"(tick {_brain.Runner.Tick.Raw}).");
            }
        }

        // Chispas Grises al agua delante del núcleo (bajo la campana); nadan y asaltan la cubierta (DeckRaiderBehaviour).
        private void SpawnSummons(Pose pose, MedusaPhaseTuning tuning)
        {
            var director = EnemyDirector.Instance;
            var runner = _brain.Runner;
            if (medusa.summonPrefab == null || director == null)
            {
                return;
            }
            var count = Mathf.Min(tuning.summonCount, medusa.maxSummonedAlive - SummonedAlive());
            var forward = -LighthouseDeckLayout.BearingDirection(_bearing);
            var right = new Vector2(forward.y, -forward.x);
            var origin = -forward * medusa.standDistance + forward * (medusa.summonOffset.z + 1.5f);
            var seaTime = runner.Tick * (double)runner.DeltaTime;
            var spawned = 0;
            for (var i = 0; i < count; i++)
            {
                if (director.IsFull) break;
                var local = origin + right * (medusa.summonSpread * (i - (count - 1) * 0.5f));
                var position = pose.position + pose.rotation * new Vector3(local.x, 0f, local.y);
                position.y = SeaWaves.Height(position.x, position.z, seaTime);
                var face = pose.position - position;
                face.y = 0f;
                var rotation = face.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(face, Vector3.up) : Quaternion.identity;
                var home = position;
                var obj = runner.Spawn(medusa.summonPrefab, position, rotation, PlayerRef.None,
                    (r, o) => o.GetComponent<EnemyBrain>().InitSpawn(-1, home));
                var brain = obj != null ? obj.GetComponent<EnemyBrain>() : null;
                if (brain == null) continue;
                _summoned.Add(obj.Id);
                if (NightWaveDirector.Instance != null) NightWaveDirector.Instance.HostRegisterWaveEnemy(brain);
                spawned++;
                HostSummoned++;
            }
            if (BossDebug.LogAttacks)
            {
                Debug.Log($"[Boss][Host] {_brain.name} invoca {spawned} Chispas (vivas {SummonedAlive()}, activos " +
                          $"{EnemyRegistry.Count}/{director.MaxActiveEnemies}).");
            }
        }

        private int SummonedAlive()
        {
            var runner = _brain.Runner;
            for (var i = _summoned.Count - 1; i >= 0; i--)
            {
                if (!runner.TryFindObject(_summoned[i], out var obj) || obj == null)
                {
                    _summoned.RemoveAt(i);
                    continue;
                }
                var brain = obj.GetComponent<EnemyBrain>();
                if (brain == null || brain.IsDead) _summoned.RemoveAt(i);
            }
            return _summoned.Count;
        }

        // Punto débil: si alguna luz (linterna o haz) toca el núcleo, arde coreLitDps. Se mira el centro y el borde
        // del núcleo que da al faro (el arco de la linterna cuenta su ancho).
        private void TickCore(float now)
        {
            if (now < _nextCorePulse)
            {
                return;
            }
            _nextCorePulse = now + medusa.corePulseInterval;
            var core = transform.TransformPoint(medusa.weakPointOffset);
            var toFaro = (_lighthouse != null ? _lighthouse.transform.position : core) - core;
            toFaro.y = 0f;
            toFaro = toFaro.sqrMagnitude > 1e-4f ? toFaro.normalized : transform.forward;
            var r = medusa.weakPointRadius;
            var lit = Lit(core) || Lit(core + toFaro * r) || Lit(core + toFaro * (r * 0.7f) + Vector3.down * (r * 0.7f));
            _phases.HostSetWeakPointLit(lit);
            if (!lit || medusa.coreLitDps <= 0f)
            {
                return;
            }
            var amount = medusa.coreLitDps * medusa.corePulseInterval;
            var before = _brain.Health;
            _brain.ApplyDamage(amount, new DamageSource(DamageKind.LightBeam, null, core));
            HostCoreDamage += before - _brain.Health;
        }

        private static bool Lit(Vector3 point) => LightBeamQuery.IsInBeam(point);

        // ---------- Utilidades ----------

        // Guardafaros vivos de pie sobre la cubierta (XZ local del faro). Devuelve cuántos.
        private int CollectDeckPlayers(Pose pose)
        {
            _deckPlayers.Clear();
            var inverse = Quaternion.Inverse(pose.rotation);
            foreach (var target in EnemyTargeting.Get(_brain.Runner))
            {
                if (!target.IsAlive || target.IsSwimming) continue;
                var local = inverse * (target.Position - pose.position);
                if (Mathf.Abs(local.y - deck.deckHeight) > 1f) continue;
                var p = new Vector2(local.x, local.z);
                if (!LighthouseDeckLayout.InsideOctagon(p, deck.walkApothem + 0.3f)) continue;
                _deckPlayers.Add(p);
            }
            return _deckPlayers.Count;
        }

        private int Ticks(float seconds) => Mathf.Max(0, Mathf.RoundToInt(seconds / _brain.Runner.DeltaTime));

        private Pose PoseAtTick(int tick)
        {
            if (tick != _poseTick)
            {
                _poseTick = tick;
                _pose = _lighthouse.EvaluatePoseAtTick(tick);
            }
            return _pose;
        }

        private bool EnsureLighthouse()
        {
            if (_lighthouse != null && _lighthouse.Object != null && _lighthouse.Object.IsValid)
            {
                return true;
            }
            _lighthouse = null;
            _poseTick = int.MinValue;
            var state = LighthouseState.Instance;
            if (state != null)
            {
                _lighthouse = state.GetComponent<LighthouseFloat>();
            }
            return _lighthouse != null && _lighthouse.Object != null && _lighthouse.Object.IsValid;
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            var t = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return (a + ab * t - p).magnitude;
        }

        public string Describe()
        {
            return $"rumbo={_bearing:F0}° (va a {_targetBearing:F0}°) emergida={_emerged} ataque={_attack} " +
                   $"siguiente en {Mathf.Max(0f, _nextAttackTime - (_brain != null ? _brain.SimTime : 0f)):F1} s " +
                   $"invocadas vivas={_summoned.Count}";
        }
    }
}
