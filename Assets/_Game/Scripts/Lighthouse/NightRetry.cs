using System;
using FaroALaDeriva.Combat;
using FaroALaDeriva.DayNight;
using FaroALaDeriva.Enemies.Waves;
using FaroALaDeriva.Player;
using FaroALaDeriva.Save;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Etapa de "perder la noche" (F3-09).
    public enum NightRetryStage : byte
    {
        None = 0,
        Collapsing = 1, // el faro se derrumbó: pausa breve antes de volver atrás
        Rewinding = 2   // pedido el Amanecer al ciclo: se espera a que empiece para restaurar
    }

    // Integridad a 0 (F3-09; GDD §4: "se pierde la noche y se retrocede al último guardado del amanecer";
    // "Ciclo de juego": "si el faro cae → se repite la noche desde el amanecer"). En el NetworkObject de escena del faro.
    //
    // Host:
    // 1. Al empezar cada Amanecer (y la primera vez que todo está listo) toma una DawnSnapshot en memoria:
    //    día, combustible e integridad. Durante el derrumbe no se toma.
    // 2. OnHostIntegrityZero: Stage = Collapsing, aviso a todos (RPC) y los ecos de la oleada se disuelven sin botín
    //    (NightWaveDirector.HostClearWave). Pausa de DefeatConfig.collapsePauseSeconds.
    // 3. Fin de la pausa: DayNightCycle.HostSetDay(día de la instantánea) + HostSetPhase(Dawn). El director de oleadas
    //    cierra la noche al ver el Amanecer y lanza la oleada de esa misma noche (misma semilla) al volver a anochecer.
    // 4. Cuando empieza ese Amanecer: restaura la instantánea en LighthouseState, revive a los Almas en el faro (y
    //    rellena vida y estamina de los vivos) y avisa a todos (RPC).
    // Inventarios, cofre, islas y posiciones de los vivos se conservan (la vuelta atrás completa es de F4-13).
    //
    // Eventos locales (todas las instancias, por RPC del host): OnCollapseStarted(noche, pausa), OnNightRetried(día).
    // Host: OnHostDawnSnapshot(instantánea) cada vez que toma una (para F4-13).
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LighthouseState))]
    public class NightRetry : NetworkBehaviour
    {
        [SerializeField] private DefeatConfig config;

        [Networked] public NightRetryStage Stage { get; private set; }
        [Networked] private TickTimer CollapseTimer { get; set; }
        // Día al que se vuelve (su noche es la que se repite).
        [Networked] public int RetryDay { get; private set; }
        // Noches perdidas en la partida.
        [Networked] public int RetryCount { get; private set; }

        public static NightRetry Instance { get; private set; }

        public static event Action<int, float> OnCollapseStarted;
        public static event Action<int> OnNightRetried;
        public static event Action<DawnSnapshot> OnHostDawnSnapshot;

        public DefeatConfig Config => config;
        public bool IsReady => Object != null && Object.IsValid && config != null;
        public bool IsBusy => IsReady && Stage != NightRetryStage.None;
        public float CollapseSecondsLeft => IsReady && Stage == NightRetryStage.Collapsing
            ? CollapseTimer.RemainingTime(Runner) ?? 0f
            : 0f;

        // Host: última instantánea del amanecer.
        public DawnSnapshot LastDawnSnapshot => _snapshot;

        private LighthouseState _state;
        private DawnSnapshot _snapshot;
        // PhaseSerial del amanecer de la instantánea (o del amanecer ya restaurado).
        private int _snapshotSerial;
        // PhaseSerial cuando se pidió el Amanecer (se espera uno nuevo).
        private int _rewindFromSerial;
        private bool _clearWavePending;
        private int _collapseNight;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            OnCollapseStarted = null;
            OnNightRetried = null;
            OnHostDawnSnapshot = null;
        }

        private void Awake()
        {
            _state = GetComponent<LighthouseState>();
        }

        public override void Spawned()
        {
            Instance = this;
            if (config == null)
            {
                Debug.LogError("[Derrota] Falta DefeatConfig en NightRetry (ejecuta ArtSource/Gameplay/Lighthouse/DefeatBuilder.cs).", this);
            }
            if (HasStateAuthority)
            {
                LighthouseState.OnHostIntegrityZero += HandleHostIntegrityZero;
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            LighthouseState.OnHostIntegrityZero -= HandleHostIntegrityZero;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // ---------- Host ----------

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || !IsReady || _state == null || !_state.IsReady)
            {
                return;
            }
            var cycle = DayNightCycle.Instance;
            if (cycle == null || !cycle.IsReady)
            {
                return;
            }
            switch (Stage)
            {
                case NightRetryStage.None:
                    if (_state.IsCollapsed)
                    {
                        // Derrumbe que no pasó por el evento (p. ej. integridad fijada a 0 antes de suscribirse).
                        BeginCollapse(new DamageSource(DamageKind.Unknown));
                    }
                    else if (cycle.Phase == DayNightPhase.Dawn && cycle.PhaseSerial != _snapshotSerial)
                    {
                        TakeSnapshot(cycle, "empieza el amanecer");
                    }
                    else if (!_snapshot.Valid)
                    {
                        TakeSnapshot(cycle, $"primera vez listo ({cycle.Phase})");
                    }
                    break;
                case NightRetryStage.Collapsing:
                    if (_clearWavePending)
                    {
                        _clearWavePending = false;
                        var director = NightWaveDirector.Instance;
                        var dissolved = director != null && director.Object != null && director.Object.IsValid
                            ? director.HostClearWave()
                            : 0;
                        Log($"oleada cortada: {dissolved} ecos se disuelven sin botín");
                    }
                    if (CollapseTimer.ExpiredOrNotRunning(Runner))
                    {
                        RequestRewind(cycle);
                    }
                    break;
                case NightRetryStage.Rewinding:
                    if (cycle.Phase == DayNightPhase.Dawn && cycle.PhaseSerial != _rewindFromSerial)
                    {
                        CompleteRewind(cycle);
                    }
                    break;
            }
        }

        private void HandleHostIntegrityZero(DamageSource source)
        {
            if (IsReady && Stage == NightRetryStage.None)
            {
                BeginCollapse(source);
            }
        }

        private void BeginCollapse(DamageSource source)
        {
            var cycle = DayNightCycle.Instance;
            var currentDay = cycle != null && cycle.IsReady ? cycle.DayNumber : 1;
            _collapseNight = cycle != null && cycle.IsReady ? cycle.NightNumber : currentDay;
            RetryDay = _snapshot.Valid ? _snapshot.Day : currentDay;
            Stage = NightRetryStage.Collapsing;
            CollapseTimer = TickTimer.CreateFromSeconds(Runner, config.collapsePauseSeconds);
            // Se hace en el FixedUpdateNetwork propio: el evento llega desde la simulación de otro objeto (ecos).
            _clearWavePending = true;
            Log($"el faro se derrumba por {source}: se pierde la noche {_collapseNight}; vuelta al amanecer del día " +
                $"{RetryDay} en {config.collapsePauseSeconds:0.#} s");
            RPC_CollapseStarted((short)_collapseNight, config.collapsePauseSeconds);
        }

        private void RequestRewind(DayNightCycle cycle)
        {
            _rewindFromSerial = cycle.PhaseSerial;
            var okDay = cycle.HostSetDay(Mathf.Max(1, RetryDay));
            var okPhase = cycle.HostSetPhase(DayNightPhase.Dawn);
            Stage = NightRetryStage.Rewinding;
            Log($"vuelta atrás pedida: día {RetryDay}, Amanecer (día {okDay}, fase {okPhase})");
        }

        private void CompleteRewind(DayNightCycle cycle)
        {
            var restored = _snapshot.Valid && _snapshot.ApplyTo(_state);
            if (!restored)
            {
                // Sin instantánea: al menos el faro en pie.
                _state.HostSetIntegrity(_state.IntegrityMax);
            }
            var revived = 0;
            var refilled = 0;
            foreach (var player in Runner.ActivePlayers)
            {
                if (!Runner.TryGetPlayerObject(player, out var obj) || obj == null)
                {
                    continue;
                }
                var life = obj.GetComponent<PlayerLife>();
                if (life != null && life.IsSoul)
                {
                    if (life.HostRevive("repite la noche desde el amanecer")) revived++;
                }
                else if (config.restoreAliveOnRetry)
                {
                    var health = obj.GetComponent<PlayerHealth>();
                    var stamina = obj.GetComponent<PlayerStamina>();
                    if (health != null) health.RestoreFull();
                    if (stamina != null) stamina.Refill();
                    refilled++;
                }
            }
            // Este amanecer ya está "tomado": la instantánea sigue siendo la misma.
            _snapshotSerial = cycle.PhaseSerial;
            Stage = NightRetryStage.None;
            CollapseTimer = default;
            RetryCount++;
            Log($"se repite la noche desde el amanecer del día {cycle.DayNumber}: faro " +
                $"{(restored ? "restaurado (" + _snapshot + ")" : "sin instantánea, integridad al máximo")}, " +
                $"{revived} Almas reviven, {refilled} vivos con vida y estamina llenas. {_state.Describe()}");
            RPC_NightRetried((short)cycle.DayNumber);
        }

        private void TakeSnapshot(DayNightCycle cycle, string reason)
        {
            _snapshot = DawnSnapshot.Capture(cycle.DayNumber, _state, Runner.Tick.Raw);
            _snapshotSerial = cycle.PhaseSerial;
            Log($"instantánea ({reason}): {_snapshot}");
            OnHostDawnSnapshot?.Invoke(_snapshot);
        }

        // ---------- Todas las instancias: avisos ----------

        [Rpc(RpcSources.StateAuthority, RpcTargets.All, Channel = RpcChannel.Reliable)]
        private void RPC_CollapseStarted(short night, float pauseSeconds)
        {
            Debug.Log($"[Derrota][{Peer}] se pierde la noche {night} (vuelta al amanecer en {pauseSeconds:0.#} s, tick {Runner.Tick.Raw})");
            OnCollapseStarted?.Invoke(night, pauseSeconds);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All, Channel = RpcChannel.Reliable)]
        private void RPC_NightRetried(short day)
        {
            Debug.Log($"[Derrota][{Peer}] se repite la noche {day} desde el amanecer (tick {Runner.Tick.Raw})");
            OnNightRetried?.Invoke(day);
        }

        // ---------- Utilidades ----------

        private void Log(string what)
        {
            if (config == null || config.logChanges)
            {
                Debug.Log($"[Derrota][Host] {what} (tick {Runner.Tick.Raw}).", this);
            }
        }

        private string Peer => Runner != null && Runner.IsServer ? "Host" : "Client";

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Lighthouse/DefeatBuilder.cs).
        public void EditorSetup(DefeatConfig newConfig)
        {
            config = newConfig;
        }
#endif
    }
}
