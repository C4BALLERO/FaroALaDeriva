using System;
using System.Collections.Generic;
using FaroALaDeriva.Combat;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies.Bosses
{
    // Qué anuncia la HUD de un jefe (por RPC del host a todas las instancias).
    public enum BossNoticeKind : byte
    {
        Emerge = 0,   // aparece
        Phase = 1,    // empieza una fase nueva (arg = índice de fase, 1 = fase 2)
        Defeated = 2, // los jugadores lo derrotan
        Retreat = 3   // se disuelve sin ser derrotado (amanecer, noche repetida)
    }

    // Parte común de los jefes (F3-14), junto a EnemyBrain y su comportamiento propio. Solo el host escribe:
    //   - Fases por porcentaje de vida (BossData.phaseThresholds): Phase [Networked]; al cruzar un umbral empieza el
    //     cambio de fase (PhaseChangeTimer: el comportamiento no ataca y no recibe daño mientras dura).
    //   - Ataque en curso para dibujarlo en todas las instancias: tipo, ticks (inicio, suelta, impacto, fin del aviso) y
    //     marcas de aviso en el suelo (Markers: x, z en el espacio local del faro e y = radio).
    //   - Avisos de la HUD (aparece, fase nueva, derrotado, se retira) por RPC -> OnBossNotice (local).
    // Los clientes solo leen. La barra de vida lee EnemyBrain.Health / MaxHealth ([Networked]).
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyBrain))]
    public class BossPhases : NetworkBehaviour
    {
        public const int MaxMarkers = 8;

        [SerializeField] private BossData data;

        // Fase actual (0 = fase 1).
        [Networked] public byte Phase { get; private set; }
        [Networked] private TickTimer PhaseChangeTimer { get; set; }
        [Networked] private NetworkBool Announced { get; set; }
        // Ataque en curso (el tipo lo define cada jefe; 0 = ninguno) y su número (cambia con cada ataque).
        [Networked] public byte AttackKind { get; private set; }
        [Networked] public int AttackSerial { get; private set; }
        [Networked] public int AttackStartTick { get; private set; }
        [Networked] public int AttackReleaseTick { get; private set; }
        [Networked] public int AttackImpactTick { get; private set; }
        [Networked] public int AttackEndTick { get; private set; }
        [Networked, Capacity(MaxMarkers)] public NetworkArray<Vector3> Markers => default;
        [Networked] public byte MarkerCount { get; private set; }
        // Algo ilumina el punto débil ahora (para el brillo y el audio).
        [Networked] public NetworkBool WeakPointLit { get; private set; }
        // Muerto a manos de los jugadores (no al amanecer).
        [Networked] public NetworkBool Defeated { get; private set; }

        // Jefes vivos o muriendo (todas las instancias): HUD, depuración.
        public static readonly List<BossPhases> Active = new List<BossPhases>();
        // Todas las instancias, en local: aviso del jefe (arg = fase en Phase).
        public static event Action<BossPhases, BossNoticeKind, int> OnBossNotice;
        // Solo host: el jefe cae a manos de los jugadores (F4-04: la Medusa Madre desbloquea la Zona 2).
        public static event Action<BossPhases> OnHostDefeated;

        public BossData Data => data;
        public EnemyBrain Brain => _brain;
        public bool IsChangingPhase => Object != null && Object.IsValid && !PhaseChangeTimer.ExpiredOrNotRunning(Runner);
        public int PhaseCount => data != null ? data.PhaseCount : 1;
        public string DisplayName => _brain != null && _brain.Data != null ? _brain.Data.displayName : name;

        private EnemyBrain _brain;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Active.Clear();
            OnBossNotice = null;
            OnHostDefeated = null;
        }

        private void Awake()
        {
            _brain = GetComponent<EnemyBrain>();
        }

        public override void Spawned()
        {
            if (!Active.Contains(this)) Active.Add(this);
            if (data == null)
            {
                Debug.LogError($"[Boss] {name} sin BossData.", this);
            }
            if (HasStateAuthority)
            {
                Phase = 0;
                PhaseChangeTimer = default;
                Announced = false;
                Defeated = false;
                WeakPointLit = false;
                HostClearAttack();
                AttackSerial = 0;
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            Active.Remove(this);
        }

        // Host: multiplicador de la vida base según los jugadores conectados.
        public float HealthScale(NetworkRunner runner)
        {
            if (data == null || runner == null) return 1f;
            var players = 0;
            foreach (var _ in runner.ActivePlayers) players++;
            return data.HealthScale(Mathf.Max(1, players));
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || data == null || _brain == null)
            {
                return;
            }
            if (!Announced)
            {
                Announced = true;
                RPC_Notice(BossNoticeKind.Emerge, 0);
            }
            if (_brain.IsDead || IsChangingPhase)
            {
                return;
            }
            // Siguiente umbral cruzado: empieza el cambio de fase (una fase por vez)
            var next = Phase;
            if (next < data.phaseThresholds.Count && _brain.NormalizedHealth <= data.phaseThresholds[next])
            {
                Phase = (byte)(next + 1);
                PhaseChangeTimer = TickTimer.CreateFromSeconds(Runner, data.phaseChangeDuration);
                HostClearAttack();
                Debug.Log($"[Boss][Host] {name}: fase {Phase + 1} con {_brain.Health:F0}/{_brain.MaxHealth:F0} de vida " +
                          $"(tick {Runner.Tick.Raw}).");
                RPC_Notice(BossNoticeKind.Phase, Phase);
            }
        }

        // ---------- API de host ----------

        // Publica un ataque nuevo (con sus marcas de aviso en el espacio local del faro: x, z y radio en y).
        public void HostSetAttack(byte kind, int startTick, int releaseTick, int impactTick, int endTick,
            IReadOnlyList<Vector3> markers)
        {
            if (!HasStateAuthority) return;
            AttackKind = kind;
            AttackSerial++;
            AttackStartTick = startTick;
            AttackReleaseTick = releaseTick;
            AttackImpactTick = impactTick;
            AttackEndTick = endTick;
            var count = markers != null ? Mathf.Min(markers.Count, MaxMarkers) : 0;
            for (var i = 0; i < count; i++) Markers.Set(i, markers[i]);
            MarkerCount = (byte)count;
        }

        // Quita el ataque en curso y sus marcas (cancelado, muerte, cambio de fase).
        public void HostClearAttack()
        {
            if (!HasStateAuthority) return;
            AttackKind = 0;
            MarkerCount = 0;
            AttackEndTick = 0;
        }

        public void HostSetWeakPointLit(bool lit)
        {
            if (HasStateAuthority && WeakPointLit != lit) WeakPointLit = lit;
        }

        // Muere: derrotado por los jugadores (aviso de victoria) o se retira (amanecer, noche repetida).
        public void HostAnnounceDeath(bool defeated)
        {
            if (!HasStateAuthority) return;
            Defeated = defeated;
            HostClearAttack();
            WeakPointLit = false;
            RPC_Notice(defeated ? BossNoticeKind.Defeated : BossNoticeKind.Retreat, Phase);
            if (defeated)
            {
                OnHostDefeated?.Invoke(this);
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All, Channel = RpcChannel.Reliable)]
        private void RPC_Notice(BossNoticeKind kind, byte phase)
        {
            Debug.Log($"[Boss][{(Runner.IsServer ? "Host" : "Client")}] aviso {kind} fase {phase + 1} ({name}, tick {Runner.Tick.Raw})");
            OnBossNotice?.Invoke(this, kind, phase);
        }

        // Texto del aviso (todas las instancias tienen el mismo BossData).
        public string NoticeText(BossNoticeKind kind, int phase)
        {
            if (data == null) return null;
            switch (kind)
            {
                case BossNoticeKind.Emerge: return data.emergeNotice;
                case BossNoticeKind.Phase: return data.PhaseNotice(phase);
                case BossNoticeKind.Defeated: return data.defeatedNotice;
                case BossNoticeKind.Retreat: return data.retreatNotice;
            }
            return null;
        }

        public string Describe()
        {
            var brain = _brain;
            var health = brain != null ? $"{brain.Health:F0}/{brain.MaxHealth:F0}" : "-";
            return $"{name} estado={(brain != null ? brain.State.ToString() : "-")} vida={health} fase={Phase + 1}/{PhaseCount}" +
                   $"{(IsChangingPhase ? " (cambiando)" : string.Empty)} ataque={AttackKind}#{AttackSerial} marcas={MarkerCount} " +
                   $"núcleo iluminado={(bool)WeakPointLit} derrotada={(bool)Defeated}";
        }
    }
}
