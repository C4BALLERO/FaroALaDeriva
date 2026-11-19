using System;
using FaroALaDeriva.Combat;
using FaroALaDeriva.DayNight;
using FaroALaDeriva.Player;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Combustible a 0 (F3-09; GDD §4: "la luz se apaga y la Bruma inunda el faro: los jugadores reciben daño continuo
    // hasta reencenderlo"). En el NetworkObject de escena del faro (Faro_Placeholder), junto a LighthouseState.
    //
    // Host: mientras el faro está apagado (!Lit) y es de noche (DefeatConfig.brumaOnlyAtNight), Flooding = true y cada
    // brumaPulseSeconds daña a cada jugador vivo cuyo centro está a menos de brumaRadius (horizontal) del faro:
    // cubierta, torre y agua pegada al casco. Los Almas no reciben daño (PlayerHealth lo rechaza).
    // Para en el mismo tick en que se recarga (OnHostRelit) y, si solo es de noche, al amanecer.
    //
    // Eventos locales (todas las instancias, en Render con ChangeDetector): OnFloodChanged(inunda).
    // El tinte de pantalla y el evento del jugador local dentro de la Bruma están en BrumaFloodVisual.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LighthouseState))]
    public class BrumaFlood : NetworkBehaviour
    {
        [SerializeField] private DefeatConfig config;

        // La Bruma inunda el faro ahora (decidido por el host).
        [Networked] public NetworkBool Flooding { get; private set; }
        // Golpes de Bruma dados desde el inicio de la partida (depuración).
        [Networked] public int PulseCount { get; private set; }

        public static BrumaFlood Instance { get; private set; }

        // Todas las instancias, en local: empieza (true) o termina (false) la inundación. Para HUD, audio y efectos.
        public static event Action<bool> OnFloodChanged;

        public DefeatConfig Config => config;
        public bool IsReady => Object != null && Object.IsValid && config != null;
        public bool IsFlooding => IsReady && Flooding;
        public float Radius => config != null ? config.brumaRadius : 0f;
        public float DamagePerPulse => config != null ? config.brumaDamagePerSecond * config.brumaPulseSeconds : 0f;

        // Host: medidas para depuración.
        public int HostLastPulseHits { get; private set; }
        public float HostDamageDealt { get; private set; }

        private LighthouseState _state;
        private ChangeDetector _changes;
        private int _nextPulseTick;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            OnFloodChanged = null;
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
                Debug.LogError("[Bruma] Falta DefeatConfig en BrumaFlood (ejecuta ArtSource/Gameplay/Lighthouse/DefeatBuilder.cs).", this);
            }
            if (HasStateAuthority)
            {
                LighthouseState.OnHostRelit += HandleHostRelit;
                LighthouseState.OnHostFuelEmpty += HandleHostFuelEmpty;
            }
            _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            LighthouseState.OnHostRelit -= HandleHostRelit;
            LighthouseState.OnHostFuelEmpty -= HandleHostFuelEmpty;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // Dentro del radio de la Bruma (horizontal, a cualquier altura).
        public bool IsInside(Vector3 position)
        {
            var center = transform.position;
            var dx = position.x - center.x;
            var dz = position.z - center.z;
            var r = Radius;
            return dx * dx + dz * dz <= r * r;
        }

        // ---------- Host ----------

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || !IsReady)
            {
                return;
            }
            var want = ShouldFlood();
            if (want != Flooding)
            {
                SetFlooding(want, want ? "faro apagado" : "condición terminada");
            }
            if (Flooding && Runner.Tick.Raw >= _nextPulseTick)
            {
                Pulse();
                _nextPulseTick = Runner.Tick.Raw + PulseTicks;
            }
        }

        private bool ShouldFlood()
        {
            if (_state == null || !_state.IsReady || _state.Lit)
            {
                return false;
            }
            if (!config.brumaOnlyAtNight)
            {
                return true;
            }
            var cycle = DayNightCycle.Instance;
            return cycle != null && cycle.IsReady && cycle.IsNight;
        }

        // Recarga desde 0: para ya, en la misma llamada (aunque este componente ya haya simulado este tick).
        private void HandleHostRelit()
        {
            if (IsReady && Flooding)
            {
                SetFlooding(false, "recarga (OnHostRelit)");
            }
        }

        private void HandleHostFuelEmpty()
        {
            if (IsReady && !Flooding && ShouldFlood())
            {
                SetFlooding(true, "sin combustible (OnHostFuelEmpty)");
            }
        }

        private void SetFlooding(bool on, string reason)
        {
            Flooding = on;
            // El primer golpe llega un intervalo después: da tiempo a recargar o a alejarse.
            _nextPulseTick = Runner.Tick.Raw + PulseTicks;
            Log(on
                ? $"la Bruma inunda el faro ({reason}): {config.brumaDamagePerSecond:0.##}/s en {config.brumaRadius:0.#} m"
                : $"la Bruma se retira ({reason})");
        }

        private int PulseTicks => Mathf.Max(1, Mathf.RoundToInt(config.brumaPulseSeconds / Runner.DeltaTime));

        private void Pulse()
        {
            var damage = DamagePerPulse;
            var hits = 0;
            if (damage > 0f)
            {
                foreach (var player in Runner.ActivePlayers)
                {
                    if (!Runner.TryGetPlayerObject(player, out var obj) || obj == null)
                    {
                        continue;
                    }
                    var health = obj.GetComponent<PlayerHealth>();
                    if (health == null || !health.IsAlive)
                    {
                        continue;
                    }
                    var position = obj.transform.position;
                    if (!IsInside(position))
                    {
                        continue;
                    }
                    if (health.ApplyDamage(damage, new DamageSource(DamageKind.Bruma, Object, position)))
                    {
                        hits++;
                        HostDamageDealt += damage;
                    }
                }
            }
            HostLastPulseHits = hits;
            PulseCount++;
        }

        // ---------- Todas las instancias: eventos locales ----------

        public override void Render()
        {
            if (_changes == null)
            {
                return;
            }
            foreach (var change in _changes.DetectChanges(this))
            {
                if (change != nameof(Flooding))
                {
                    continue;
                }
                Debug.Log($"[Bruma][{Peer}] {(Flooding ? "inunda el faro" : "se retira")} (tick {Runner.Tick.Raw})");
                OnFloodChanged?.Invoke(Flooding);
            }
        }

        // ---------- Utilidades ----------

        private void Log(string what)
        {
            if (config == null || config.logChanges)
            {
                Debug.Log($"[Bruma][Host] {what} (tick {Runner.Tick.Raw}).", this);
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
