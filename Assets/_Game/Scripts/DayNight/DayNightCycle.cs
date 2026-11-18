using System;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.DayNight
{
    // Reloj del ciclo día/noche en red (F2-11). Un solo NetworkObject de escena en Mar.unity ("CicloDiaNoche",
    // lo coloca ArtSource/Gameplay/Cycle/CycleBuilder.cs).
    // Autoridad: solo el host avanza las fases en FixedUpdateNetwork, por ticks (sin Time.deltaTime).
    // Estado [Networked] mínimo: fase, día, tick de inicio y de fin de la fase, contador de cambios y velocidad.
    // Cualquier instancia (también un cliente que entra tarde) calcula lo mismo a partir de ese estado.
    // Los tiempos públicos van en "segundos de ciclo" (a x1, segundos reales): no dependen de la velocidad de prueba.
    //
    // Eventos:
    // - Locales (todas las instancias, en Render con ChangeDetector; para visuales, UI y audio):
    //   OnPhaseChanged(old, new), OnNewDay(día), OnNewNight(noche), OnNightApproaching(noche, segundos), OnReady.
    // - Host, en el tick exacto del cambio (para lógica de juego): OnHostPhaseChanged(old, new).
    //   La fase inicial no lo lanza: la lógica del host lee Phase al hacer Spawned (o con OnReady).
    [DisallowMultipleComponent]
    public class DayNightCycle : NetworkBehaviour
    {
        [SerializeField] private DayNightConfig config;

        [Networked] public DayNightPhase Phase { get; private set; }
        // Día actual (1, 2...). La noche N es la del día N; sube al pasar de la noche al amanecer.
        [Networked] public int DayNumber { get; private set; }
        [Networked] public int PhaseStartTick { get; private set; }
        [Networked] public int PhaseEndTick { get; private set; }
        // Sube con cada inicio de fase (también si se repite la misma): dispara los eventos locales. 0 = sin preparar.
        [Networked] public int PhaseSerial { get; private set; }
        // Multiplicador de velocidad (pruebas). Solo afecta a la duración en ticks de las fases.
        [Networked] public float Speed { get; private set; }

        public static DayNightCycle Instance { get; private set; }

        public static event Action<DayNightCycle> OnReady;
        public static event Action<DayNightPhase, DayNightPhase> OnPhaseChanged;
        public static event Action<int> OnNewDay;
        public static event Action<int> OnNewNight;
        // (noche que llega, segundos de ciclo que faltan). Una vez por noche, NightWarningSeconds antes.
        public static event Action<int, float> OnNightApproaching;
        // Solo en el host, dentro de FixedUpdateNetwork del tick en que empieza la fase nueva.
        public static event Action<DayNightPhase, DayNightPhase> OnHostPhaseChanged;

        public DayNightConfig Config => config;
        public bool IsReady => Object != null && Object.IsValid && PhaseSerial != 0 && config != null;

        public bool IsNight => Phase == DayNightPhase.Night;
        // Noche actual o la próxima (la del día actual).
        public int NightNumber => DayNumber;
        public int NightsSurvived => Mathf.Max(0, DayNumber - 1);
        // Zona de la campaña (1..zoneCount) según la noche: 1-5 -> 1, 6-10 -> 2, 11-15 -> 3. Solo dato.
        public int Zone => config != null
            ? Mathf.Clamp((Mathf.Max(1, NightNumber) - 1) / config.nightsPerZone + 1, 1, config.zoneCount)
            : 1;
        // Noche dentro de la zona (1..nightsPerZone). La última es la del jefe.
        public int NightInZone => config != null ? (Mathf.Max(1, NightNumber) - 1) % config.nightsPerZone + 1 : 1;
        public bool IsBossNight => config != null && NightInZone == config.nightsPerZone;

        public float PhaseDuration => config != null ? config.PhaseSeconds(Phase) : 0f;
        public int PhaseLengthTicks => Mathf.Max(1, PhaseEndTick - PhaseStartTick);
        public int PhaseTicksLeft => Runner != null ? Mathf.Max(0, PhaseEndTick - (int)Runner.Tick) : 0;
        public float PhaseProgress01 => IsReady ? Mathf.Clamp01((float)((NowTick - PhaseStartTick) / PhaseLengthTicks)) : 0f;
        public float PhaseSecondsLeft => (1f - PhaseProgress01) * PhaseDuration;
        public float PhaseSecondsElapsed => PhaseProgress01 * PhaseDuration;
        // 0..1 en el ciclo completo (0 = empieza el amanecer). Para el sol y la luz (F2-12).
        public float CycleProgress01 => IsReady && config.CycleSeconds > 0f
            ? Mathf.Clamp01((config.SecondsBefore(Phase) + PhaseSecondsElapsed) / config.CycleSeconds)
            : 0f;
        // Segundos de ciclo hasta que empiece la noche (0 de noche).
        public float SecondsUntilNight
        {
            get
            {
                if (!IsReady || IsNight)
                {
                    return 0f;
                }
                var seconds = PhaseSecondsLeft;
                for (var p = DayNightConfig.Next(Phase); p != DayNightPhase.Night; p = DayNightConfig.Next(p))
                {
                    seconds += config.PhaseSeconds(p);
                }
                return seconds;
            }
        }

        // Tick de red "ahora": entero dentro de la simulación; fuera (Update/Render) se suaviza entre ticks.
        private double NowTick
        {
            get
            {
                if (Runner == null)
                {
                    return 0d;
                }
                double tick = (int)Runner.Tick;
                if (Runner.Stage == default)
                {
                    tick += Runner.LocalAlpha;
                }
                return tick;
            }
        }

        private ChangeDetector _changes;
        private PropertyReader<DayNightPhase> _phaseReader;
        private bool _nightWarned;

        // Órdenes del host pendientes: se aplican en el siguiente FixedUpdateNetwork del ciclo.
        private bool _pendingSkip;
        private int _pendingPhase = -1;
        private int _pendingDay = -1;
        private float _pendingSpeed = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            OnReady = null;
            OnPhaseChanged = null;
            OnNewDay = null;
            OnNewNight = null;
            OnNightApproaching = null;
            OnHostPhaseChanged = null;
        }

        public override void Spawned()
        {
            Instance = this;
            if (config == null)
            {
                Debug.LogError("[Cycle] Falta DayNightConfig en DayNightCycle (ejecuta ArtSource/Gameplay/Cycle/CycleBuilder.cs).", this);
            }
            if (HasStateAuthority && PhaseSerial == 0 && config != null)
            {
                // Partida nueva: día 1 en la fase inicial de la config.
                Speed = config.speedMultiplier;
                DayNumber = 1;
                StartPhase(config.startPhase, Runner.Tick);
            }
            _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
            _phaseReader = GetPropertyReader<DayNightPhase>(nameof(Phase));
            // Quien entra tarde dentro del aviso no lo recibe de golpe.
            _nightWarned = IsReady && !IsNight && SecondsUntilNight <= config.nightWarningSeconds;
            OnReady?.Invoke(this);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // ---------- Host: avance del reloj ----------

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || config == null)
            {
                return;
            }
            ApplyPending();
            if ((int)Runner.Tick >= PhaseEndTick)
            {
                var next = DayNightConfig.Next(Phase);
                if (next == DayNightPhase.Dawn)
                {
                    DayNumber++;
                }
                StartPhase(next, Runner.Tick);
            }
        }

        // Peticiones del host (devuelven false en un cliente). Se aplican en el siguiente tick del ciclo.
        public bool HostSkipPhase()
        {
            if (!CanCommand()) return false;
            _pendingSkip = true;
            return true;
        }

        // Empieza la fase indicada desde cero sin cambiar el día (p. ej. F3-09: repetir desde el amanecer).
        public bool HostSetPhase(DayNightPhase phase)
        {
            if (!CanCommand()) return false;
            _pendingPhase = (int)phase;
            return true;
        }

        public bool HostSetDay(int day)
        {
            if (!CanCommand() || day < 1) return false;
            _pendingDay = day;
            return true;
        }

        // Cambia la velocidad conservando el progreso de la fase actual.
        public bool HostSetSpeed(float speed)
        {
            if (!CanCommand() || speed <= 0f) return false;
            _pendingSpeed = speed;
            return true;
        }

        private bool CanCommand() => Object != null && Object.IsValid && HasStateAuthority && config != null;

        private void ApplyPending()
        {
            int tick = Runner.Tick;
            if (_pendingDay > 0)
            {
                DayNumber = _pendingDay;
                _pendingDay = -1;
            }
            if (_pendingSpeed > 0f)
            {
                var progress = Mathf.Clamp01((float)(tick - PhaseStartTick) / PhaseLengthTicks);
                Speed = _pendingSpeed;
                _pendingSpeed = -1f;
                var length = LengthTicks(Phase);
                PhaseEndTick = tick + Mathf.Max(1, Mathf.RoundToInt((1f - progress) * length));
                PhaseStartTick = PhaseEndTick - length;
                Debug.Log($"[Cycle][Host] tick {tick}: velocidad x{Speed:0.##} ({PhaseEndTick - tick} ticks restantes)");
            }
            if (_pendingPhase >= 0)
            {
                var phase = (DayNightPhase)_pendingPhase;
                _pendingPhase = -1;
                _pendingSkip = false;
                StartPhase(phase, tick);
            }
            else if (_pendingSkip)
            {
                _pendingSkip = false;
                // Saltar = terminar la fase ya: el avance normal de este mismo tick hace el resto (y sube el día).
                PhaseEndTick = tick;
            }
        }

        private void StartPhase(DayNightPhase phase, int tick)
        {
            var old = Phase;
            Phase = phase;
            PhaseStartTick = tick;
            PhaseEndTick = tick + LengthTicks(phase);
            PhaseSerial++;
            Debug.Log($"[Cycle][Host] tick {tick}: {old} -> {phase} (día {DayNumber}, {PhaseEndTick - tick} ticks, x{Speed:0.##})");
            if (PhaseSerial > 1)
            {
                OnHostPhaseChanged?.Invoke(old, phase);
            }
        }

        private int LengthTicks(DayNightPhase phase)
        {
            var speed = Speed > 0f ? Speed : 1f;
            return Mathf.Max(1, Mathf.RoundToInt(config.PhaseSeconds(phase) / speed / Runner.DeltaTime));
        }

        // ---------- Todas las instancias: eventos locales ----------

        public override void Render()
        {
            if (config == null)
            {
                return;
            }
            foreach (var change in _changes.DetectChanges(this, out var previous, out var current))
            {
                if (change != nameof(PhaseSerial))
                {
                    continue;
                }
                var (oldPhase, newPhase) = _phaseReader.Read(previous, current);
                Debug.Log($"[Cycle][{Peer}] {oldPhase} -> {newPhase} (día {DayNumber}, tick {(int)Runner.Tick})");
                OnPhaseChanged?.Invoke(oldPhase, newPhase);
                if (newPhase == DayNightPhase.Dawn)
                {
                    OnNewDay?.Invoke(DayNumber);
                }
                else if (newPhase == DayNightPhase.Night)
                {
                    OnNewNight?.Invoke(NightNumber);
                }
            }

            if (!IsReady)
            {
                return;
            }
            var untilNight = SecondsUntilNight;
            if (IsNight || untilNight > config.nightWarningSeconds)
            {
                _nightWarned = false;
            }
            else if (!_nightWarned)
            {
                _nightWarned = true;
                Debug.Log($"[Cycle][{Peer}] la noche {NightNumber} llega en {untilNight:0.0} s");
                OnNightApproaching?.Invoke(NightNumber, untilNight);
            }
        }

        private string Peer => Runner != null && Runner.IsServer ? "Host" : "Client";
    }
}
