using System;
using System.Collections.Generic;
using FaroALaDeriva.Combat;
using FaroALaDeriva.DayNight;
using FaroALaDeriva.Enemies;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Haz giratorio del faro (F3-01; GDD §4 "El Faro": gira solo y daña a los ecos que toca; §5: dentro del haz los
    // ecos reciben el doble de daño). Va en la linterna de lo alto de la torre, dentro del NetworkObject de escena de
    // Faro_Placeholder (lo coloca ArtSource/Gameplay/Lighthouse/BeamBuilder.cs). El visual es LightBeamVisual.
    //
    // Ángulo determinista: no se envía cada tick. El host fija [Networked] StartTick, StartAngle y Speed (°/s) y todas
    // las instancias calculan rumbo = StartAngle + Speed × (tick − StartTick) × DeltaTime. Al cambiar la velocidad o
    // apuntar (F5-01, depuración) el host "rebasa": StartAngle = rumbo actual, StartTick = tick actual.
    // Rumbo en grados en el mundo (0 = +Z, 90 = +X): no depende del balanceo del faro.
    //
    // Activo ([Networked] Active, lo decide el host cada tick): faro encendido (LighthouseState.IsLit) y fase activa
    // de LightBeamConfig (por defecto solo Noche, cuando el faro gasta combustible). ForceMode lo fuerza (depuración).
    // Solo activo se registra en LightBeamQuery (×2 del combate cuerpo a cuerpo).
    //
    // Daño (solo host, FixedUpdateNetwork): cada damageInterval (en ticks) recorre EnemyRegistry y aplica
    // damagePerSecond × intervalo a cada eco dentro del cono con DamageKind.LightBeam (atacante = el faro: no da botín,
    // EnemyLoot solo premia a jugadores). Nunca daña jugadores ni el faro.
    // Geometría (Contains): 2D en el plano XZ desde el eje de la linterna; minRange ≤ distancia ≤ range × RangeScale
    // y |rumbo al punto − rumbo del haz| ≤ coneAngle / 2. Sin oclusión (islas y faro no tapan el haz).
    //
    // Eventos locales (todas las instancias, en Render): OnBeamActiveChanged(activo) y
    // OnBeamHitEnemy(eco, posición, muerto) por cada eco golpeado en un pulso (como mucho MaxHitEvents por pulso).
    [DisallowMultipleComponent]
    public class LightBeam : NetworkBehaviour, ILightBeam
    {
        public const int MaxHitEvents = 8;

        public enum Force
        {
            Auto = 0,
            On = 1,
            Off = 2
        }

        [SerializeField] private LightBeamConfig config;

        // 0 = sin preparar; el host lo pone a 1 en Spawned.
        [Networked] private int Initialized { get; set; }
        [Networked] public int StartTick { get; private set; }
        [Networked] public float StartAngle { get; private set; }
        // °/s (F5-01: mejoras de velocidad; 0 = quieto, PointAt de depuración).
        [Networked] public float Speed { get; private set; }
        // Multiplicador del alcance (F5-06 Niebla espesa: config.thickFogRangeMultiplier). 1 = normal.
        [Networked] public float RangeScale { get; private set; }
        [Networked] public NetworkBool Active { get; private set; }
        [Networked] public int ForceMode { get; private set; }
        // Pulsos con algún golpe: sube en cada uno; HitIds/HitIdCount son los ecos golpeados en el último.
        [Networked] public int HitSerial { get; private set; }
        [Networked] private int HitIdCount { get; set; }
        [Networked, Capacity(MaxHitEvents)] private NetworkArray<NetworkId> HitIds => default;

        public static LightBeam Instance { get; private set; }

        public static event Action<bool> OnBeamActiveChanged;
        // Eco golpeado por el haz, su posición y si ese golpe lo mató. Para el chasquido (@audio) y el impacto (F6-06).
        public static event Action<EnemyBrain, Vector3, bool> OnBeamHitEnemy;

        public LightBeamConfig Config => config;
        public bool IsReady => Object != null && Object.IsValid && Initialized != 0 && config != null;
        public bool IsActive => IsReady && Active;
        public float Range => config != null ? config.range * (RangeScale > 0f ? RangeScale : 1f) : 0f;
        public float HalfAngle => config != null ? config.coneAngle * 0.5f : 0f;

        // Ticks entre pulsos de daño y daño de cada pulso.
        public int IntervalTicks => Runner != null && config != null
            ? Mathf.Max(1, Mathf.RoundToInt(config.damageInterval / Runner.DeltaTime))
            : 1;
        public float DamagePerPulse => config != null && Runner != null ? config.damagePerSecond * IntervalTicks * Runner.DeltaTime : 0f;

        // Rumbo del haz en el tick actual de simulación (host: el que usan el daño y el ×2).
        public float CurrentAngle => Runner != null ? AngleAtTick(Runner.Tick.Raw) : 0f;

        // Rumbo para dibujar: tiempo de render remoto en clientes (como los ecos que ven), local en el host.
        public float RenderAngle => Runner != null
            ? AngleAtTime(Runner.IsServer ? Runner.LocalRenderTime : Runner.RemoteRenderTime)
            : 0f;

        // Origen en el mundo (eje de la linterna; sigue al faro: LighthouseFloat lo coloca antes de cada tick).
        public Vector3 Origin => transform.position;

        // Host, sin red: medidas para BeamDebug.
        public int HostPulses { get; private set; }
        public int HostHits { get; private set; }
        public int HostKills { get; private set; }
        public float HostDamageDealt { get; private set; }
        public string HostLastKillReport { get; private set; } = "(ninguno)";

        private readonly Dictionary<NetworkId, (int firstTick, int pulses, float damage)> _exposure =
            new Dictionary<NetworkId, (int, int, float)>();
        private static readonly List<EnemyBrain> s_buffer = new List<EnemyBrain>(48);

        private ChangeDetector _changes;
        private bool _registered;
        private bool _lastActive;
        private int _seenHitSerial;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            OnBeamActiveChanged = null;
            OnBeamHitEnemy = null;
        }

        public override void Spawned()
        {
            Instance = this;
            if (config == null)
            {
                Debug.LogError("[Haz] Falta LightBeamConfig en LightBeam (ejecuta ArtSource/Gameplay/Lighthouse/BeamBuilder.cs).", this);
                return;
            }
            if (HasStateAuthority && Initialized == 0)
            {
                StartTick = Runner.Tick.Raw;
                StartAngle = Mathf.Repeat(config.startAngle, 360f);
                Speed = config.rotationSpeed;
                RangeScale = 1f;
                ForceMode = (int)Force.Auto;
                Initialized = 1;
                Active = ComputeActive();
                Log($"preparado: {Speed:0.#}°/s, cono {config.coneAngle:0.#}°, alcance {Range:0.#} m, " +
                    $"{config.damagePerSecond:0.##} daño/s en pulsos de {IntervalTicks} ticks ({DamagePerPulse:0.##})");
            }
            _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
            // Quien entra tarde parte del estado actual sin eventos de golpe atrasados.
            _lastActive = IsActive;
            _seenHitSerial = HitSerial;
            SyncRegistration();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (_registered)
            {
                LightBeamQuery.Unregister(this);
                _registered = false;
            }
            _exposure.Clear();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // ---------- Geometría (determinista con el estado de red) ----------

        public float AngleAtTick(int tick) => AngleAtTime(tick * (double)Runner.DeltaTime);

        public float AngleAtTime(double time)
        {
            var elapsed = time - StartTick * (double)Runner.DeltaTime;
            return (float)Repeat360(StartAngle + Speed * elapsed);
        }

        public bool Contains(Vector3 point)
        {
            if (!IsActive || Runner == null)
            {
                return false;
            }
            return ContainsAtAngle(point, CurrentAngle);
        }

        // Dentro del cono con el haz en un rumbo dado (sin mirar si está activo).
        public bool ContainsAtAngle(Vector3 point, float beamAngle)
        {
            var origin = Origin;
            var dx = point.x - origin.x;
            var dz = point.z - origin.z;
            var sqr = dx * dx + dz * dz;
            var range = Range;
            if (sqr > range * range)
            {
                return false;
            }
            var minRange = config.minRange;
            if (sqr < minRange * minRange)
            {
                return false;
            }
            if (sqr < 0.0001f)
            {
                return true; // en el eje
            }
            return Mathf.Abs(Mathf.DeltaAngle(beamAngle, BearingTo(point))) <= HalfAngle;
        }

        // Rumbo (°) desde el eje de la linterna a un punto, en el plano XZ.
        public float BearingTo(Vector3 point)
        {
            var origin = Origin;
            return (float)Repeat360(Mathf.Atan2(point.x - origin.x, point.z - origin.z) * Mathf.Rad2Deg);
        }

        public float HorizontalDistanceTo(Vector3 point)
        {
            var origin = Origin;
            var dx = point.x - origin.x;
            var dz = point.z - origin.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // ---------- Host: activo y daño ----------

        public override void FixedUpdateNetwork()
        {
            // El cliente también simula el faro (LighthouseFloat): solo el host escribe.
            if (!HasStateAuthority || !IsReady)
            {
                return;
            }
            var active = ComputeActive();
            if (active != Active)
            {
                Active = active;
                Log(active ? "activo" : "apagado");
            }
            SyncRegistration();
            if (!active || Runner.Tick.Raw % IntervalTicks != 0)
            {
                return;
            }
            DamagePulse();
        }

        private bool ComputeActive()
        {
            switch ((Force)ForceMode)
            {
                case Force.On: return true;
                case Force.Off: return false;
            }
            var state = LighthouseState.Instance;
            if (state == null || !state.IsLit)
            {
                return false;
            }
            var cycle = DayNightCycle.Instance;
            return cycle != null && cycle.IsReady && config.IsActiveIn(cycle.Phase);
        }

        private void DamagePulse()
        {
            var amount = DamagePerPulse;
            if (amount <= 0f)
            {
                return;
            }
            var angle = CurrentAngle;
            var tick = Runner.Tick.Raw;
            s_buffer.Clear();
            s_buffer.AddRange(EnemyRegistry.All);

            var hits = 0;
            foreach (var brain in s_buffer)
            {
                if (brain == null || brain.Object == null || !brain.Object.IsValid || !brain.CanReceiveDamage)
                {
                    continue;
                }
                var position = brain.transform.position;
                if (!ContainsAtAngle(position, angle))
                {
                    continue;
                }
                var before = brain.Health;
                if (!brain.ApplyDamage(amount, new DamageSource(DamageKind.LightBeam, Object, position)))
                {
                    continue;
                }
                var dealt = before - brain.Health;
                if (config.stunOnHit && !brain.IsDead)
                {
                    brain.Stun(config.stunSeconds);
                }
                if (hits < MaxHitEvents)
                {
                    HitIds.Set(hits, brain.Object.Id);
                }
                hits++;
                HostHits++;
                HostDamageDealt += dealt;
                TrackExposure(brain, tick, dealt);
                if (config.logHits)
                {
                    Log($"pulso: {brain.name} -{dealt:0.##} -> {brain.Health:0.##}/{brain.MaxHealth:0} " +
                        $"(rumbo haz {angle:0.#}°, al eco {BearingTo(position):0.#}°, {HorizontalDistanceTo(position):0.#} m)");
                }
            }
            if (hits == 0)
            {
                return;
            }
            HostPulses++;
            HitIdCount = Mathf.Min(hits, MaxHitEvents);
            HitSerial++;
        }

        private void TrackExposure(EnemyBrain brain, int tick, float dealt)
        {
            var id = brain.Object.Id;
            if (!_exposure.TryGetValue(id, out var entry))
            {
                entry = (tick, 0, 0f);
            }
            entry.pulses++;
            entry.damage += dealt;
            if (!brain.IsDead)
            {
                _exposure[id] = entry;
                return;
            }
            _exposure.Remove(id);
            HostKills++;
            var seconds = (tick - entry.firstTick) * Runner.DeltaTime;
            HostLastKillReport = $"{brain.name}: {entry.pulses} pulsos, {entry.damage:0.##} de daño, " +
                                 $"{seconds:0.##} s desde el primer pulso (tick {entry.firstTick} -> {tick})";
            if (config.logChanges)
            {
                Log("mata a " + HostLastKillReport);
            }
        }

        // ---------- API de host (F5-01 mejoras/control, F5-06 humores, depuración) ----------

        // Cambia la velocidad (°/s) sin saltos: el rumbo sigue desde donde está.
        public bool HostSetSpeed(float degreesPerSecond)
        {
            if (!CheckHost(nameof(HostSetSpeed))) return false;
            Rebase(CurrentAngle, degreesPerSecond);
            Log($"velocidad {Speed:0.##}°/s");
            return true;
        }

        // Apunta a un rumbo y lo deja quieto (Speed = 0). HostSetSpeed lo vuelve a hacer girar.
        public bool HostPointAt(float angle)
        {
            if (!CheckHost(nameof(HostPointAt))) return false;
            Rebase(angle, 0f);
            Log($"apunta a {StartAngle:0.#}° (quieto)");
            return true;
        }

        public bool HostSetRangeScale(float scale)
        {
            if (!CheckHost(nameof(HostSetRangeScale))) return false;
            RangeScale = Mathf.Clamp(scale, 0.05f, 4f);
            Log($"alcance x{RangeScale:0.##} = {Range:0.#} m");
            return true;
        }

        public bool HostSetForce(Force mode)
        {
            if (!CheckHost(nameof(HostSetForce))) return false;
            ForceMode = (int)mode;
            Log($"modo {mode}");
            return true;
        }

        // Vuelve a los valores de la config (velocidad, alcance, modo automático); el rumbo sigue donde está.
        public bool HostResetToConfig()
        {
            if (!CheckHost(nameof(HostResetToConfig))) return false;
            Rebase(CurrentAngle, config.rotationSpeed);
            RangeScale = 1f;
            ForceMode = (int)Force.Auto;
            Log("valores de la config");
            return true;
        }

        private void Rebase(float angle, float speed)
        {
            StartAngle = (float)Repeat360(angle);
            StartTick = Runner.Tick.Raw;
            Speed = speed;
        }

        private bool CheckHost(string operation)
        {
            if (IsReady && HasStateAuthority)
            {
                return true;
            }
            Debug.LogWarning($"[Haz] {operation} solo se puede llamar en el host (StateAuthority).", this);
            return false;
        }

        // ---------- Todas las instancias: registro y eventos locales ----------

        public override void Render()
        {
            if (!IsReady)
            {
                return;
            }
            SyncRegistration();
            var active = (bool)Active;
            if (active != _lastActive)
            {
                _lastActive = active;
                Debug.Log($"[Haz][{Peer}] {(active ? "activo" : "apagado")}");
                OnBeamActiveChanged?.Invoke(active);
            }
            if (_changes != null)
            {
                foreach (var change in _changes.DetectChanges(this))
                {
                    if (change == nameof(HitSerial))
                    {
                        RaiseHits();
                    }
                }
            }
        }

        private void RaiseHits()
        {
            if (HitSerial == _seenHitSerial)
            {
                return;
            }
            _seenHitSerial = HitSerial;
            var count = Mathf.Min(HitIdCount, MaxHitEvents);
            for (var i = 0; i < count; i++)
            {
                if (!Runner.TryFindObject(HitIds[i], out var obj) || obj == null)
                {
                    continue;
                }
                var brain = obj.GetComponent<EnemyBrain>();
                if (brain != null)
                {
                    OnBeamHitEnemy?.Invoke(brain, brain.transform.position, brain.IsDead);
                }
            }
        }

        private void SyncRegistration()
        {
            var want = IsActive;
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

        // ---------- Utilidades ----------

        private static double Repeat360(double angle)
        {
            angle %= 360.0;
            return angle < 0.0 ? angle + 360.0 : angle;
        }

        private void Log(string what)
        {
            if (config == null || config.logChanges)
            {
                var tick = Runner != null ? Runner.Tick.Raw : -1;
                Debug.Log($"[Haz][Host] {what} (tick {tick})", this);
            }
        }

        public string Describe() => IsReady
            ? $"{(Active ? "activo" : "apagado")} ({(Force)ForceMode}) · rumbo {CurrentAngle:0.#}° · {Speed:0.##}°/s · " +
              $"cono {config.coneAngle:0.#}° · alcance {Range:0.#} m (x{RangeScale:0.##})"
            : "(sin preparar)";

        public string Peer => Runner != null && Runner.IsServer ? "Host" : "Client";

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Lighthouse/BeamBuilder.cs).
        public void EditorSetup(LightBeamConfig newConfig)
        {
            config = newConfig;
        }
#endif
    }
}
