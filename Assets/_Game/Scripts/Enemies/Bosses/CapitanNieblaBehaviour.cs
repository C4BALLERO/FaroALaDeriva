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
    // Ataque del Capitán de Niebla (BossPhases.AttackKind).
    public enum CapitanAttack : byte
    {
        None = 0,
        Slash = 1,   // tajo con espada de niebla sobre la cubierta (clip Attack, impacto a 0,88 s)
        Summon = 2   // invoca ecos de la Zona 2 desde el agua (clip Summon)
    }

    // Jefe 2, el Capitán de Niebla (F4-11). Comportamiento propio sobre EnemyBrain (vida, muerte, Despawn) y
    // BossPhases (fases, ataque en curso y avisos en red). Solo host (OwnsMovement: EnemyBrain lo llama en cada tick).
    //   - Aparece en el espacio del faro a standDistance (sin clip de entrada: se materializa en su sitio, inmune
    //     mientras emerge).
    //   - Vive en el espacio del faro: su rumbo alrededor de él es local (gira con el faro) y su altura sigue al mar.
    //     Entre ataques deriva alrededor del faro hacia los guardafaros de la cubierta; siempre lo mira.
    //   - Ataques: tajo de espada de niebla (zonas fijas junto a slashStart, aviso en el suelo 0,88 s antes; daña a los
    //     jugadores de la zona y a la integridad) e invocar ecos (Bebedor de Luz/Trepador desde summonOrigin;
    //     asaltan la cubierta como las de la oleada).
    //   - Fase 2 al 50 % de vida: ataques más rápidos, más invocaciones y doble tajo posible.
    //   - Inmune al aturdido (EnemyData.stunDurationScale = 0).
    //   - Muere: botín a todos los jugadores (BossData.loot) si lo derrotan; nada si se disuelve al amanecer.
    // Los clientes solo ven NetworkTransform, EnemyBrain y BossPhases ([Networked]); CapitanNieblaVisual dibuja el resto.
    [RequireComponent(typeof(BossPhases))]
    public class CapitanNieblaBehaviour : EnemyBehaviour
    {
        [SerializeField] private CapitanNieblaData capitan;
        [Tooltip("Geometría de la cubierta del faro (LighthouseDeckLayout.asset).")]
        [SerializeField] private LighthouseDeckLayout deck;

        // Separación lateral de un jugador para que un tajo le caiga encima.
        private const float AimSideDegrees = 23f;
        // Golpe doble (fase 2): la deriva rápida entre los dos golpes va a esta escala de driftSpeed.
        private const float ChainDriftScale = 2.5f;

        // Host: medidas para depuración (BossDebug)
        public static int HostSlashes { get; private set; }
        public static int HostSlashPlayerHits { get; private set; }
        public static int HostSummons { get; private set; }
        public static int HostSummoned { get; private set; }
        public static float HostIntegrityDamage { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ResetHostStats();

        public static void ResetHostStats()
        {
            HostSlashes = 0;
            HostSlashPlayerHits = 0;
            HostSummons = 0;
            HostSummoned = 0;
            HostIntegrityDamage = 0f;
        }

        public override bool OwnsMovement => true;
        public CapitanNieblaData Capitan => capitan;
        public LighthouseDeckLayout Deck => deck;
        public CapitanAttack CurrentAttack => _attack;
        public bool Emerged => _emerged;
        public float Bearing => _bearing;

        private EnemyBrain _brain;
        private BossPhases _phases;
        private LighthouseFloat _lighthouse;
        private int _poseTick = int.MinValue;
        private Pose _pose;
        private bool _placed;
        private float _bearing;
        private float _targetBearing;
        private bool _chainDrift;
        private float _emergeStart;
        private bool _emerged;
        private int _knownPhase;
        private CapitanAttack _attack;
        private float _releaseAt;
        private float _impactAt;
        private float _attackEnd;
        private float _windowEnd;
        private bool _released;
        private bool _impacted;
        private bool _forceSlash;
        private float _nextAttackTime;
        private float _nextSummonTime;
        private readonly Vector2[] _slashStart = new Vector2[1];
        private readonly Vector2[] _slashDir = new Vector2[1];
        private readonly List<Vector2> _deckPlayers = new List<Vector2>(4);
        private readonly List<NetworkId> _summoned = new List<NetworkId>(8);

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
            _attack = CapitanAttack.None;
            _forceSlash = false;
            _summoned.Clear();
            if (brain.HasStateAuthority)
            {
                _emergeStart = brain.SimTime;
            }
        }

        public override void OnBrainReset(EnemyBrain brain)
        {
            _attack = CapitanAttack.None;
        }

        // ---------- Daño, zonas y muerte (host) ----------

        public override float ModifyDamage(EnemyBrain brain, float amount, DamageSource source)
        {
            if (source.Kind == DamageKind.Debug)
            {
                return amount;
            }
            // Invulnerable mientras aparece y mientras cambia de fase
            if (!_emerged || (_phases != null && _phases.IsChangingPhase))
            {
                return 0f;
            }
            return amount;
        }

        // Campana y, con la espada sobre la cubierta, el tajo: la más cercana.
        public override bool TryGetHurtSphere(EnemyBrain brain, Vector3 from, out Vector3 center, out float radius)
        {
            center = default;
            radius = 0f;
            if (capitan == null)
            {
                return false;
            }
            center = transform.TransformPoint(capitan.bellOffset);
            radius = capitan.bellRadius;
            return true;
        }

        public override bool OnDied(EnemyBrain brain, DamageSource source)
        {
            var defeated = source.Kind != DamageKind.Environment;
            if (_phases != null)
            {
                _phases.HostAnnounceDeath(defeated);
            }
            _attack = CapitanAttack.None;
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
            Debug.Log($"[Boss][Host] {brain.name} {(defeated ? "derrotado" : "se retira")} por {source} (tick {brain.Runner.Tick.Raw}).");
            return true;
        }

        private void GiveLootToAll(EnemyBrain brain)
        {
            var data = _phases != null ? _phases.Data : null;
            if (data == null || data.loot == null)
            {
                return;
            }
            foreach (var target in EnemyTargeting.Get(brain.Runner))
            {
                var inventory = target.Object != null ? target.Object.GetComponent<PlayerInventory>() : null;
                if (inventory == null) continue;
                foreach (var entry in data.loot)
                {
                    if (entry == null || entry.item == null) continue;
                    brain.HostGiveItem(inventory, entry.item, entry.amount);
                }
            }
        }

        // ---------- Simulación (host) ----------

        public override void Simulate(EnemyBrain brain, float dt)
        {
            _brain = brain;
            brain.TakeKnockback();
            if (capitan == null || deck == null || !EnsureLighthouse())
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

            // Aparecer
            if (!_emerged)
            {
                var t = (now - _emergeStart) / capitan.emergeDuration;
                if (t < 1f)
                {
                    brain.SetActivity(EnemyState.Idle);
                    Place(pose, seaTime, -capitan.emergeDepth * (1f - Mathf.SmoothStep(0f, 1f, t)));
                    return;
                }
                _emerged = true;
                _nextAttackTime = now + capitan.firstAttackDelay;
                _nextSummonTime = now + capitan.firstAttackDelay + 6f;
                ChooseDriftTarget(capitan.Tuning(_knownPhase), false);
            }

            // Fase nueva: corta el ataque y espera al cambio de fase
            if (_phases.Phase != _knownPhase)
            {
                _knownPhase = _phases.Phase;
                CancelAttack();
                var pause = _phases.Data != null ? _phases.Data.phaseChangeDuration : 2.6f;
                _nextAttackTime = now + pause + 0.6f;
                _forceSlash = false;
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
                Place(pose, seaTime, 0f);
                return;
            }

            var tuning = capitan.Tuning(_knownPhase);
            if (_attack != CapitanAttack.None)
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

        // Raíz sobre el mar a standDistance del centro del faro (rumbo local), mirando al faro.
        private void Place(Pose pose, double seaTime, float yOffset)
        {
            var local = LighthouseDeckLayout.BearingDirection(_bearing) * capitan.standDistance;
            var world = pose.position + pose.rotation * new Vector3(local.x, 0f, local.y);
            world.y = SeaWaves.Height(world.x, world.z, seaTime) + yOffset;
            var face = pose.position - world;
            face.y = 0f;
            var rotation = face.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(face, Vector3.up) : transform.rotation;
            transform.SetPositionAndRotation(world, rotation);
        }

        // Deriva alrededor del faro hacia _targetBearing. true = ya llegó.
        private bool Drift(CapitanPhaseTuning tuning, float dt)
        {
            var delta = Mathf.DeltaAngle(_bearing, _targetBearing);
            if (Mathf.Abs(delta) < 0.05f)
            {
                _chainDrift = false;
                _brain.SetActivity(EnemyState.Idle);
                return true;
            }
            var speed = tuning.driftSpeed * (_chainDrift ? ChainDriftScale : 1f);
            var step = speed / capitan.standDistance * Mathf.Rad2Deg * dt;
            _bearing = Mathf.Repeat(_bearing + Mathf.Clamp(delta, -step, step), 360f);
            _brain.SetActivity(EnemyState.Chase);
            return false;
        }

        // Siguiente rumbo: hacia un guardafaros de la cubierta o, sin nadie, uno al azar.
        private void ChooseDriftTarget(CapitanPhaseTuning tuning, bool chain)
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

        private void StartAttack(Pose pose, float now, CapitanPhaseTuning tuning)
        {
            var kind = ChooseAttack(pose, now, tuning);
            _released = false;
            _impacted = false;
            var runner = _brain.Runner;
            int tick = runner.Tick;
            switch (kind)
            {
                case CapitanAttack.Summon:
                    _attack = CapitanAttack.Summon;
                    _releaseAt = now + capitan.summonReleaseTime;
                    _attackEnd = now + capitan.summonDuration;
                    _nextSummonTime = now + tuning.summonCooldown;
                    _phases.HostSetAttack((byte)CapitanAttack.Summon, tick, tick + Ticks(capitan.summonReleaseTime), 0,
                        tick + Ticks(capitan.summonDuration), null);
                    break;
                default:
                    StartSlash(now, tick, tuning);
                    break;
            }
            _brain.SetActivity(EnemyState.Attack);
        }

        private CapitanAttack ChooseAttack(Pose pose, float now, CapitanPhaseTuning tuning)
        {
            if (_forceSlash)
            {
                _forceSlash = false;
                return CapitanAttack.Slash;
            }
            var director = EnemyDirector.Instance;
            if (tuning.summonCount > 0 && now >= _nextSummonTime && capitan.summonPrefab != null
                && SummonedAlive() < capitan.maxSummonedAlive && director != null && !director.IsFull)
            {
                return CapitanAttack.Summon;
            }
            return CapitanAttack.Slash;
        }

        private void StartSlash(float now, int tick, CapitanPhaseTuning tuning)
        {
            _attack = CapitanAttack.Slash;
            _impactAt = now + tuning.slashImpactTime;
            _windowEnd = _impactAt + tuning.slashDuration;
            _attackEnd = Mathf.Max(now + tuning.slashDuration, _windowEnd);
            ComputeSlashZones();
            var impactTick = tick + Ticks(tuning.slashImpactTime);
            _phases.HostSetAttack((byte)CapitanAttack.Slash, tick, impactTick, impactTick,
                impactTick + Ticks(tuning.slashDuration), null);
            _brain.CountAttack();
            HostSlashes++;
        }

        private void TickAttack(Pose pose, float now, CapitanPhaseTuning tuning)
        {
            switch (_attack)
            {
                case CapitanAttack.Slash:
                    if (!_impacted && now >= _impactAt)
                    {
                        _impacted = true;
                        ResolveSlash(pose, tuning);
                    }
                    break;
                case CapitanAttack.Summon:
                    if (!_released && now >= _releaseAt)
                    {
                        _released = true;
                        SpawnSummons(pose, tuning);
                    }
                    break;
            }
            if (now >= _attackEnd)
            {
                EndAttack(now, tuning);
            }
        }

        private void EndAttack(float now, CapitanPhaseTuning tuning)
        {
            var wasSlash = _attack == CapitanAttack.Slash;
            _attack = CapitanAttack.None;
            _phases.HostClearAttack();
            _brain.SetActivity(EnemyState.Idle);
            // Fase 2: a veces encadena un segundo tajo tras una deriva rápida
            if (wasSlash && _brain.NextRandom() < tuning.doubleSlashChance)
            {
                _forceSlash = true;
                _nextAttackTime = now + 0.4f;
                ChooseDriftTarget(tuning, true);
                return;
            }
            _nextAttackTime = now + Mathf.Lerp(tuning.attackGap.x, tuning.attackGap.y, _brain.NextRandom());
            ChooseDriftTarget(tuning, false);
        }

        private void CancelAttack()
        {
            if (_attack == CapitanAttack.None)
            {
                return;
            }
            _attack = CapitanAttack.None;
            if (_phases != null) _phases.HostClearAttack();
        }

        private void ComputeSlashZones()
        {
            var forward = -LighthouseDeckLayout.BearingDirection(_bearing);
            var right = new Vector2(forward.y, -forward.x);
            var root = -forward * capitan.standDistance;
            _slashStart[0] = root + right * capitan.slashStart.x + forward * capitan.slashStart.z;
            _slashDir[0] = _slashStart[0].sqrMagnitude > 1e-4f ? -_slashStart[0].normalized : forward;
        }

        private void ResolveSlash(Pose pose, CapitanPhaseTuning tuning)
        {
            var inverse = Quaternion.Inverse(pose.rotation);
            var hits = 0;
            foreach (var target in EnemyTargeting.Get(_brain.Runner))
            {
                if (!target.IsAlive || target.IsSwimming) continue;
                var local = inverse * (target.Position - pose.position);
                if (Mathf.Abs(local.y - deck.deckHeight) > 1.2f) continue;
                var p = new Vector2(local.x, local.z);
                var end = _slashStart[0] + _slashDir[0] * tuning.slashLength;
                if (DistanceToSegment(p, _slashStart[0], end) > tuning.slashRadius + 0.3f) continue;
                if (target.Damageable.ApplyDamage(tuning.slashDamage,
                        new DamageSource(DamageKind.Enemy, _brain.Object, target.Position + Vector3.up * 0.6f)))
                {
                    hits++;
                    HostSlashPlayerHits++;
                }
            }
            var state = LighthouseState.Instance;
            if (state != null && tuning.slashIntegrity > 0f)
            {
                var world = pose.position + pose.rotation * new Vector3(_slashStart[0].x, deck.deckHeight, _slashStart[0].y);
                HostIntegrityDamage += state.HostDamageIntegrity(tuning.slashIntegrity,
                    new DamageSource(DamageKind.Enemy, _brain.Object, world));
            }
            if (BossDebug.LogAttacks)
            {
                Debug.Log($"[Boss][Host] {_brain.name} tajo de niebla (fase {_knownPhase + 1}): {hits} guardafaros, " +
                          $"integridad {(state != null ? state.Integrity : 0f):F0} (tick {_brain.Runner.Tick.Raw}).");
            }
        }

        // Ecos de la Zona 2 al agua junto al Capitán; nadan y asaltan la cubierta.
        private void SpawnSummons(Pose pose, CapitanPhaseTuning tuning)
        {
            var director = EnemyDirector.Instance;
            var runner = _brain.Runner;
            if (capitan.summonPrefab == null || director == null)
            {
                return;
            }
            var count = Mathf.Min(tuning.summonCount, capitan.maxSummonedAlive - SummonedAlive());
            var forward = -LighthouseDeckLayout.BearingDirection(_bearing);
            var right = new Vector2(forward.y, -forward.x);
            var origin = -forward * capitan.standDistance + forward * (capitan.summonOrigin.z + 1.5f);
            var seaTime = runner.Tick * (double)runner.DeltaTime;
            var spawned = 0;
            for (var i = 0; i < count; i++)
            {
                if (director.IsFull) break;
                var local = origin + right * (1.6f * (i - (count - 1) * 0.5f));
                var position = pose.position + pose.rotation * new Vector3(local.x, 0f, local.y);
                position.y = SeaWaves.Height(position.x, position.z, seaTime);
                var face = pose.position - position;
                face.y = 0f;
                var rotation = face.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(face, Vector3.up) : Quaternion.identity;
                var obj = runner.Spawn(capitan.summonPrefab, position, rotation, PlayerRef.None,
                    (r, o) => o.GetComponent<EnemyBrain>().InitSpawn(-1, position));
                var brain = obj != null ? obj.GetComponent<EnemyBrain>() : null;
                if (brain == null) continue;
                _summoned.Add(obj.Id);
                if (NightWaveDirector.Instance != null) NightWaveDirector.Instance.HostRegisterWaveEnemy(brain);
                spawned++;
                HostSummoned++;
            }
            if (BossDebug.LogAttacks)
            {
                Debug.Log($"[Boss][Host] {_brain.name} invoca {spawned} ecos (vivos {SummonedAlive()}, activos " +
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
            return $"rumbo={_bearing:F0}° (va a {_targetBearing:F0}°) emergido={_emerged} ataque={_attack} " +
                   $"siguiente en {Mathf.Max(0f, _nextAttackTime - (_brain != null ? _brain.SimTime : 0f)):F1} s " +
                   $"invocados vivos={_summoned.Count}";
        }
    }
}
