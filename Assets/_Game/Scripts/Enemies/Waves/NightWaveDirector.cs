using System;
using System.Collections.Generic;
using FaroALaDeriva.Combat;
using FaroALaDeriva.DayNight;
using FaroALaDeriva.World.Islands;
using FaroALaDeriva.World.Zones;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies.Waves
{
    // Qué anuncia la HUD de la oleada (por RPC del host a todas las instancias).
    public enum WaveNoticeKind : byte
    {
        Start = 0, // empieza la oleada de la noche (texto: WaveData.intro o UiTexts)
        Batch = 1, // sale una tanda por un lado
        AllAround = 2, // sale una tanda por todos los lados
        End = 3    // amanece: los ecos que quedaban se disuelven
    }

    public readonly struct WaveNotice
    {
        public readonly WaveNoticeKind Kind;
        public readonly CompassSide Side;
        public readonly int Night;

        public WaveNotice(WaveNoticeKind kind, CompassSide side, int night)
        {
            Kind = kind;
            Side = side;
            Night = night;
        }

        public override string ToString() => $"{Kind} lado={Side} noche={Night}";
    }

    // Spawner de las oleadas nocturnas (F3-06). NetworkBehaviour en el objeto de escena EnemyDirector (Mar.unity).
    // Solo el host programa y crea: al empezar cada Noche (DayNightCycle.PhaseSerial nuevo con Phase = Night) toma la
    // WaveData de su número (WaveSchedule.GetForNight), reparte las tandas en una cola por hora de la noche (segundos
    // de ciclo, siguen la velocidad de prueba) y, tick a tick, crea los ecos con EnemyDirector.HostSpawnAtSea
    // (Runner.Spawn con pool). Límite de 40 activos: con el límite lleno los ecos esperan su turno (o se descartan).
    // Al amanecer: lo pendiente se descarta y los ecos de la oleada que siguen vivos se disuelven (muerte sin botín).
    // Los clientes reciben los ecos como objetos de red normales; este componente solo les manda los avisos de la HUD
    // (RPC) y unos contadores [Networked] para depuración.
    [DisallowMultipleComponent]
    public class NightWaveDirector : NetworkBehaviour
    {
        [SerializeField] private WaveSchedule schedule;

        public static NightWaveDirector Instance { get; private set; }

        // Todas las instancias, en local: aviso de la oleada para la HUD (y audio).
        public static event Action<WaveNotice> OnWaveNotice;

        // Noche de la oleada en curso (0 = ninguna).
        [Networked] public int WaveNight { get; private set; }
        // Ecos de la oleada creados, pendientes de salir y vivos ahora.
        [Networked] public int WaveSpawned { get; private set; }
        [Networked] public int WavePending { get; private set; }
        [Networked] public int WaveAlive { get; private set; }

        public WaveSchedule Schedule => schedule;

        private struct PendingSpawn
        {
            public float Time;
            public NetworkObject Prefab;
            public float Bearing;
            public float Distance;
            public int Batch;
            public bool Announce;
            public WaveSide Side;
            public CompassSide Compass;
        }

        // Registro de lo creado (depuración y medidas)
        public struct SpawnRecord
        {
            public float Elapsed;
            public string Prefab;
            public float Bearing;
            public float Distance;
            public int Batch;
            public int Tick;
        }

        // Solo host
        private readonly List<PendingSpawn> _pending = new List<PendingSpawn>();
        private readonly List<NetworkId> _waveEnemies = new List<NetworkId>();
        private readonly List<EnemyBrain> _dissolveQueue = new List<EnemyBrain>();
        private readonly List<SpawnRecord> _log = new List<SpawnRecord>();
        private readonly HashSet<int> _announcedBatches = new HashSet<int>();
        private WaveData _wave;
        private float _growth = 1f;
        private int _activeSerial;
        private float _skipOffset;
        private bool _capWaiting;
        private int _capWaitTicks;
        private int _discarded;
        private int _peakActive;

        // Host: modificador extra de la noche (gancho para los humores, F5-06: p. ej. "Marea alta" con perPrefab
        // Ahogado ×2). Se aplica al empezar la siguiente oleada, encima del de WaveData. null = ninguno. Hoy nadie lo pone.
        public WaveModifier ExtraModifier { get; set; }

        public WaveData CurrentWave => _wave;
        public float GrowthMultiplier => _growth;
        public IReadOnlyList<SpawnRecord> SpawnLog => _log;
        public int CapWaitTicks => _capWaitTicks;
        public int Discarded => _discarded;
        public int PeakActive => _peakActive;
        public int DissolvePending => _dissolveQueue.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            OnWaveNotice = null;
        }

        public override void Spawned()
        {
            Instance = this;
            if (HasStateAuthority && schedule == null)
            {
                Debug.LogError("[Waves] Falta WaveSchedule en NightWaveDirector (ejecuta ArtSource/Gameplay/Enemies/WaveBuilder.cs).", this);
            }
            ResetHost();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            ResetHost();
            if (Instance == this) Instance = null;
        }

        private void ResetHost()
        {
            _pending.Clear();
            _waveEnemies.Clear();
            _dissolveQueue.Clear();
            _announcedBatches.Clear();
            _wave = null;
            _activeSerial = 0;
            _skipOffset = 0f;
        }

#if UNITY_EDITOR
        public override void Render()
        {
            // Órdenes de depuración llegadas por MPPM (WaveDebug.SendToClones)
            WaveDebug.PumpMppmCommands();
            Bosses.BossDebug.PumpMppmCommands();
        }
#endif

        // ---------- Host ----------

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || schedule == null)
            {
                return;
            }
            var cycle = DayNightCycle.Instance;
            if (cycle == null || !cycle.IsReady)
            {
                return;
            }
            // Noche nueva (también si se repite con HostSetPhase): empieza su oleada
            if (cycle.IsNight && cycle.PhaseSerial != _activeSerial)
            {
                if (_wave != null || _pending.Count > 0) EndWave(false);
                StartWave(cycle.NightNumber, cycle.PhaseSerial);
            }
            else if (!cycle.IsNight && _activeSerial != 0)
            {
                EndWave(true);
            }

            if (_activeSerial != 0)
            {
                TickPending(cycle.PhaseSecondsElapsed + _skipOffset);
            }
            TickDissolve();
            RefreshCounters();
        }

        private void StartWave(int night, int serial)
        {
            _activeSerial = serial;
            _skipOffset = 0f;
            _pending.Clear();
            _log.Clear();
            _announcedBatches.Clear();
            _capWaiting = false;
            _capWaitTicks = 0;
            _discarded = 0;
            _peakActive = EnemyRegistry.Count;
            _wave = WaveFor(night, out _growth);
            WaveNight = night;
            if (_wave == null)
            {
                if (schedule.logWaves) Debug.LogWarning($"[Waves][Host] Noche {night}: sin WaveData (no sale nada).");
                return;
            }
            // Aleatorio del host por partida y noche (misma semilla de islas = mismas tandas al repetir)
            var field = IslandField.Instance;
            var seed = (field != null ? field.Seed : 0) * 7919 + night * 104729;
            var rng = new System.Random(seed);
            var modifier = _wave.modifier ?? new WaveModifier();
            var extra = ExtraModifier;
            var multiplier = Mathf.Max(0f, modifier.countMultiplier) * _growth
                             * (extra != null ? Mathf.Max(0f, extra.countMultiplier) : 1f);
            var timeScale = Mathf.Max(0.1f, modifier.timeScale) * (extra != null ? Mathf.Max(0.1f, extra.timeScale) : 1f);
            // Cantidad de un grupo: general × por tipo de eco (datos de la oleada y modificador extra del humor)
            int GroupCount(WaveGroup g) => ScaledCount(g.count, multiplier * modifier.MultiplierFor(g.prefab)
                                                               * (extra != null ? extra.MultiplierFor(g.prefab) : 1f));
            var previousBearing = (float)rng.NextDouble() * 360f;

            for (var b = 0; b < _wave.batches.Count; b++)
            {
                var batch = _wave.batches[b];
                if (batch == null) continue;
                var baseBearing = ResolveBearing(batch.side, previousBearing, rng);
                previousBearing = baseBearing;
                var count = 0;
                foreach (var group in batch.groups)
                {
                    if (group != null && group.prefab != null) count += GroupCount(group);
                }
                var distance = batch.distance > 0f ? batch.distance : schedule.defaultSpawnDistance;
                var index = 0;
                foreach (var group in batch.groups)
                {
                    if (group == null || group.prefab == null) continue;
                    var n = GroupCount(group);
                    for (var i = 0; i < n; i++, index++)
                    {
                        float bearing;
                        if (batch.side == WaveSide.AllAround)
                        {
                            bearing = baseBearing + index * 360f / Mathf.Max(1, count);
                        }
                        else
                        {
                            // Reparto en el abanico, con algo de ruido
                            var f = count > 1 ? index / (float)(count - 1) - 0.5f : 0f;
                            bearing = baseBearing + f * batch.spreadDegrees + ((float)rng.NextDouble() - 0.5f) * 6f;
                        }
                        _pending.Add(new PendingSpawn
                        {
                            Time = batch.time * timeScale + index * batch.memberInterval,
                            Prefab = group.prefab,
                            Bearing = Mathf.Repeat(bearing, 360f),
                            Distance = distance,
                            Batch = b,
                            Announce = batch.announce,
                            Side = batch.side,
                            Compass = SideOfBearing(baseBearing)
                        });
                    }
                }
            }
            // Hueco del jefe (F3-14): sale como un eco más (su lógica va en su prefab: MedusaMadreBehaviour + BossPhases)
            var boss = _wave.boss;
            if (boss != null && boss.enabled)
            {
                if (boss.prefab != null)
                {
                    var bearing = ResolveBearing(boss.side, previousBearing, rng);
                    _pending.Add(new PendingSpawn
                    {
                        Time = boss.time * timeScale,
                        Prefab = boss.prefab,
                        Bearing = bearing,
                        Distance = boss.distance > 0f ? boss.distance : schedule.defaultSpawnDistance,
                        Batch = -1,
                        Announce = false,
                        Side = boss.side,
                        Compass = SideOfBearing(bearing)
                    });
                }
                else if (schedule.logWaves)
                {
                    Debug.Log($"[Waves][Host] Noche {night}: hueco de jefe a los {boss.time:0} s sin prefab (F3-14).");
                }
            }
            _pending.Sort((x, y) => x.Time.CompareTo(y.Time));
            if (schedule.logWaves)
            {
                Debug.Log($"[Waves][Host] tick {Runner.Tick.Raw}: noche {night} (zona {ZoneDirector.CurrentZoneOr(1)}) → {_wave.name} ({_pending.Count} ecos en " +
                          $"{_wave.batches.Count} tandas, ×{multiplier:0.##}, activos {EnemyRegistry.Count}).");
            }
            RPC_Notice(WaveNoticeKind.Start, 0, (short)night);
        }

        private void TickPending(float elapsed)
        {
            var director = EnemyDirector.Instance;
            if (director == null || !director.Object.IsValid || _pending.Count == 0)
            {
                return;
            }
            var spawnedThisTick = 0;
            while (_pending.Count > 0 && _pending[0].Time <= elapsed && spawnedThisTick < schedule.maxSpawnsPerTick)
            {
                var entry = _pending[0];
                if (director.IsFull)
                {
                    if (!schedule.waitWhenFull)
                    {
                        _pending.RemoveAt(0);
                        _discarded++;
                        continue;
                    }
                    _capWaitTicks++;
                    if (!_capWaiting && schedule.logWaves)
                    {
                        // Comportamiento previsto (no es un fallo): solo informa
                        Debug.Log($"[Waves][Host] Límite de {director.MaxActiveEnemies} ecos activos: {_pending.Count} esperan turno.");
                    }
                    _capWaiting = true;
                    return;
                }
                _capWaiting = false;
                _pending.RemoveAt(0);
                var bearing = FindClearBearing(entry.Bearing, entry.Distance, out var distance);
                var brain = director.HostSpawnAtSea(entry.Prefab, bearing, distance);
                if (brain == null)
                {
                    continue;
                }
                spawnedThisTick++;
                _waveEnemies.Add(brain.Object.Id);
                _peakActive = Mathf.Max(_peakActive, EnemyRegistry.Count);
                _log.Add(new SpawnRecord
                {
                    Elapsed = elapsed, Prefab = entry.Prefab.name, Bearing = bearing, Distance = distance,
                    Batch = entry.Batch, Tick = Runner.Tick.Raw
                });
                if (entry.Announce && entry.Batch >= 0 && _announcedBatches.Add(entry.Batch))
                {
                    if (entry.Side == WaveSide.AllAround) RPC_Notice(WaveNoticeKind.AllAround, 0, (short)WaveNight);
                    else RPC_Notice(WaveNoticeKind.Batch, (byte)entry.Compass, (short)WaveNight);
                }
                if (schedule.logWaves)
                {
                    Debug.Log($"[Waves][Host] t={elapsed:0.0} s: {brain.name} tanda {entry.Batch} rumbo {bearing:0}° a {distance:0} m " +
                              $"(activos {EnemyRegistry.Count}/{director.MaxActiveEnemies}).");
                }
            }
        }

        // Amanecer (o fin forzado): descarta lo pendiente y disuelve lo que queda vivo de la oleada.
        private void EndWave(bool dawn)
        {
            var pending = _pending.Count;
            _discarded += pending;
            _pending.Clear();
            var dissolving = 0;
            if (schedule.dissolveAtDawn || !dawn)
            {
                foreach (var id in _waveEnemies)
                {
                    if (Runner.TryFindObject(id, out var obj) && obj != null)
                    {
                        var brain = obj.GetComponent<EnemyBrain>();
                        if (brain != null && !brain.IsDead && !_dissolveQueue.Contains(brain))
                        {
                            _dissolveQueue.Add(brain);
                            dissolving++;
                        }
                    }
                }
                _waveEnemies.Clear();
            }
            if (schedule.logWaves)
            {
                Debug.Log($"[Waves][Host] tick {Runner.Tick.Raw}: fin de la oleada de la noche {WaveNight} " +
                          $"({(dawn ? "amanecer" : "forzado")}): {pending} pendientes descartados, {dissolving} se disuelven.");
            }
            if (dawn && dissolving > 0)
            {
                RPC_Notice(WaveNoticeKind.End, 0, (short)WaveNight);
            }
            if (dawn && schedule.repopulateIslandsAtDawn && EnemyDirector.Instance != null)
            {
                EnemyDirector.Instance.HostRepopulateIslands();
            }
            _wave = null;
            _activeSerial = 0;
            WaveNight = 0;
        }

        private void TickDissolve()
        {
            var count = 0;
            while (_dissolveQueue.Count > 0 && count < schedule.dissolvePerTick)
            {
                var brain = _dissolveQueue[0];
                _dissolveQueue.RemoveAt(0);
                if (brain == null || brain.Object == null || !brain.Object.IsValid || brain.IsDead)
                {
                    continue;
                }
                // Entorno: sin atacante, sin botín (EnemyLoot.Receiver)
                brain.Kill(new DamageSource(DamageKind.Environment));
                count++;
            }
        }

        private void RefreshCounters()
        {
            var alive = 0;
            for (var i = _waveEnemies.Count - 1; i >= 0; i--)
            {
                if (!Runner.TryFindObject(_waveEnemies[i], out var obj) || obj == null)
                {
                    _waveEnemies.RemoveAt(i);
                    continue;
                }
                var brain = obj.GetComponent<EnemyBrain>();
                if (brain != null && !brain.IsDead) alive++;
            }
            WaveAlive = alive;
            WavePending = _pending.Count;
            WaveSpawned = _log.Count;
        }

        // ---------- API de depuración (host) ----------

        // Adelanta el reloj de la oleada hasta la siguiente tanda pendiente. Devuelve los segundos saltados.
        public float HostSkipToNextBatch()
        {
            if (!HasStateAuthority || _pending.Count == 0) return 0f;
            var cycle = DayNightCycle.Instance;
            var elapsed = (cycle != null ? cycle.PhaseSecondsElapsed : 0f) + _skipOffset;
            var skip = Mathf.Max(0f, _pending[0].Time - elapsed);
            _skipOffset += skip;
            return skip;
        }

        // Descarta lo pendiente y disuelve los ecos de la oleada (sin botín). La noche sigue sin oleada.
        public int HostClearWave()
        {
            if (!HasStateAuthority) return 0;
            var before = _dissolveQueue.Count;
            var serial = _activeSerial;
            EndWave(false);
            // No vuelve a lanzarse en esta misma noche
            _activeSerial = serial;
            return _dissolveQueue.Count - before;
        }

        public bool IsWaveEnemy(NetworkId id) => _waveEnemies.Contains(id);

        // Host: un eco creado fuera de la cola (p. ej. Chispas que invoca un jefe) cuenta como de la oleada: se disuelve
        // al amanecer o al vaciarla. false si no hay oleada en curso.
        public bool HostRegisterWaveEnemy(EnemyBrain brain)
        {
            if (!HasStateAuthority || brain == null || brain.Object == null || _activeSerial == 0)
            {
                return false;
            }
            if (!_waveEnemies.Contains(brain.Object.Id)) _waveEnemies.Add(brain.Object.Id);
            _peakActive = Mathf.Max(_peakActive, EnemyRegistry.Count);
            return true;
        }

        // Depuración (host): pone el reloj de la oleada en 'seconds' (solo hacia delante). Devuelve los segundos saltados.
        public float HostSkipTo(float seconds)
        {
            if (!HasStateAuthority || _activeSerial == 0) return 0f;
            var skip = Mathf.Max(0f, seconds - ElapsedWithSkip);
            _skipOffset += skip;
            return skip;
        }

        // Prefab del jefe de la noche en curso (o de 'night' si se indica). Depuración.
        public NetworkObject BossPrefabFor(int night)
        {
            var data = WaveFor(night, out _);
            return data != null && data.boss != null && data.boss.enabled ? data.boss.prefab : null;
        }

        public float NextPendingTime => _pending.Count > 0 ? _pending[0].Time : -1f;
        public float ElapsedWithSkip
        {
            get
            {
                var cycle = DayNightCycle.Instance;
                return (cycle != null && cycle.IsReady ? cycle.PhaseSecondsElapsed : 0f) + _skipOffset;
            }
        }

        // ---------- Utilidades ----------

        private static int ScaledCount(int count, float multiplier)
        {
            if (count <= 0) return 0;
            return Mathf.Max(1, Mathf.RoundToInt(count * multiplier));
        }

        private static float ResolveBearing(WaveSide side, float previous, System.Random rng)
        {
            switch (side)
            {
                case WaveSide.North: return 0f;
                case WaveSide.East: return 90f;
                case WaveSide.South: return 180f;
                case WaveSide.West: return 270f;
                case WaveSide.OppositeOfPrevious: return Mathf.Repeat(previous + 180f + ((float)rng.NextDouble() - 0.5f) * 40f, 360f);
                default: return (float)rng.NextDouble() * 360f;
            }
        }

        public static CompassSide SideOfBearing(float bearing)
        {
            return (CompassSide)(Mathf.RoundToInt(Mathf.Repeat(bearing, 360f) / 90f) % 4);
        }

        // Rumbo cercano con agua libre hasta el faro (sin una isla en medio). Si no hay, más cerca del faro.
        private float FindClearBearing(float bearing, float distance, out float usedDistance)
        {
            usedDistance = distance;
            var field = IslandField.Instance;
            if (field == null || !field.IsGenerated || field.Islands.Count == 0)
            {
                return bearing;
            }
            for (var i = 0; i <= 12; i++)
            {
                var offset = (i + 1) / 2 * 8f * (i % 2 == 0 ? 1f : -1f);
                if (IsPathClear(field, bearing + offset, distance))
                {
                    return Mathf.Repeat(bearing + offset, 360f);
                }
            }
            usedDistance = Mathf.Min(distance, schedule.fallbackSpawnDistance);
            return bearing;
        }

        private bool IsPathClear(IslandField field, float bearing, float distance)
        {
            var center = EnemyDirector.LighthouseCenter;
            var direction = Quaternion.Euler(0f, bearing, 0f) * Vector3.forward;
            var a = new Vector2(center.x, center.z);
            var b = a + new Vector2(direction.x, direction.z) * distance;
            foreach (var island in field.Islands)
            {
                if (island == null) continue;
                var p = island.transform.position;
                var c = new Vector2(p.x, p.z);
                var clearance = island.Radius * schedule.islandClearance.x + schedule.islandClearance.y;
                var ab = b - a;
                var t = Mathf.Clamp01(Vector2.Dot(c - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                if ((a + ab * t - c).magnitude < clearance) return false;
            }
            return true;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All, Channel = RpcChannel.Reliable)]
        private void RPC_Notice(WaveNoticeKind kind, byte side, short night)
        {
            var notice = new WaveNotice(kind, (CompassSide)(side & 3), night);
            if (WaveDebug.LogNotices)
            {
                Debug.Log($"[Waves][{(Runner.IsServer ? "Host" : "Client")}] aviso {notice} (tick {Runner.Tick.Raw})");
            }
            OnWaveNotice?.Invoke(notice);
        }

        // Texto de la historia de la noche (todas las instancias tienen el mismo WaveSchedule).
        public string IntroFor(int night)
        {
            var data = WaveFor(night, out _);
            return data != null ? data.intro : null;
        }

        // F4-04: la oleada sale del WaveSchedule de la zona del faro (ZoneProfile.waves; si no tiene, el de la escena) y
        // de la noche que toque en esa zona (ZoneDirector.ResolveWaveNight: la del jefe se repite mientras siga vivo).
        // Las reglas de aparición (distancias, límite, amanecer) son siempre las del WaveSchedule de la escena.
        public WaveData WaveFor(int night, out float growthMultiplier)
        {
            growthMultiplier = 1f;
            var zones = ZoneDirector.Instance;
            var source = schedule;
            var dataNight = night;
            if (zones != null && zones.IsReady)
            {
                if (zones.CurrentWaves != null) source = zones.CurrentWaves;
                dataNight = zones.ResolveWaveNight(night);
            }
            return source != null ? source.GetForNight(dataNight, out growthMultiplier) : null;
        }
    }
}
