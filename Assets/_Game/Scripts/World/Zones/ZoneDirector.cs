using System;
using FaroALaDeriva.Boat;
using FaroALaDeriva.Enemies.Bosses;
using FaroALaDeriva.Enemies.Waves;
using FaroALaDeriva.Lighthouse;
using FaroALaDeriva.Player;
using FaroALaDeriva.World.Islands;
using FaroALaDeriva.World.Lighting;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.World.Zones
{
    // Mezcla visual de zonas para DayNightLighting (local, cada frame).
    public struct ZoneVisual
    {
        public DayNightLightingConfig From;
        public DayNightLightingConfig To;
        public float Mix;          // 0 = From, 1 = To
        public float Bank;         // 0-1: banco de Bruma del borde
        public Color BankColor;
        public float BankColorMix;
        public Vector2 BankRange;
        public float BankSky;
    }

    // Paso entre zonas (F4-04). NetworkBehaviour en el objeto de escena IslandField (Mar.unity), junto al campo de islas.
    //
    // Estado [Networked] (solo lo escribe el host): zona desbloqueada, zona anterior y tick de la última entrada. La zona
    // actual y su centro están en IslandField (Zone, ZoneOrigin) porque son la entrada del generador de islas.
    //
    // Flujo:
    // 1. El jefe de la zona (ZoneProfile.gateBoss, Medusa Madre en la Zona 1) cae a manos de los jugadores
    //    (BossPhases.OnHostDefeated): se desbloquea la zona siguiente. Aviso y Vela en todas las pantallas (RPC).
    // 2. Con la zona desbloqueada, el timón ofrece un destino más (NavDestinationKind.ZoneEdge) hacia el borde de la
    //    zona: centro de la zona + exitBearing × exitDistance. De día, como una isla. El faro navega hacia allí todo lo
    //    que deja el agua libre (las islas de la zona suelen rodearlo: ver LighthouseNavigation.PlanZoneEdge).
    // 3. Al salir hacia el borde empieza el cruce (CrossingStartTick): durante fogInSeconds la Bruma se cierra (banco de
    //    niebla) y la luz empieza a tirar hacia la zona nueva. Visual: cada instancia lo calcula desde ese tick.
    //    Durante el cruce no se cambia de rumbo (sí se puede echar el ancla).
    // 4. Con la Bruma cerrada y el faro parado (llegó o echó el ancla), el host entra en la zona donde esté el faro:
    //    IslandField.HostSetZone (semilla, zona y centro nuevos en el mismo tick) → todas las instancias borran las islas
    //    de la zona anterior y generan las nuevas alrededor del faro, con el bioma de la zona. Jugadores lejos del faro
    //    vuelven a su punto. Aviso "Entráis en …" y Vela (RPC).
    // 5. Durante revealSeconds la niebla se abre y la luz termina de cambiar (desde EnteredTick: igual para quien entra
    //    tarde). Las oleadas de las noches siguientes salen del WaveSchedule de la zona.
    [DisallowMultipleComponent]
    public class ZoneDirector : NetworkBehaviour
    {
        public const int ZoneEdgeIndex = 900; // índice del destino "borde de la zona" en el timón

        [SerializeField] private ZoneCatalog catalog;

        // Mayor zona a la que se puede navegar (1 al empezar; 2 tras la Medusa Madre).
        [Networked] public int UnlockedZone { get; private set; }
        // Zona de la que se vino en la última entrada (0 = ninguna) y tick de esa entrada.
        [Networked] public int PreviousZone { get; private set; }
        [Networked] public int EnteredTick { get; private set; }
        [Networked] public int ZoneSerial { get; private set; }
        // Tick en que el faro salió hacia el borde (0 = no hay cruce en curso).
        [Networked] public int CrossingStartTick { get; private set; }
        [Networked] private int Initialized { get; set; }

        public static ZoneDirector Instance { get; private set; }

        // Todas las instancias, en local (RPC fiable del host): se entra en una zona / se desbloquea una zona.
        public static event Action<ZoneProfile> OnZoneEntered;
        public static event Action<ZoneProfile> OnZoneUnlocked;

        public ZoneCatalog Catalog => catalog;
        public bool IsReady => Object != null && Object.IsValid && Initialized != 0;
        public IslandField Field => _field;
        public int CurrentZone => _field != null && _field.Object != null && _field.Object.IsValid && _field.Zone > 0 ? _field.Zone : 1;
        public ZoneProfile Current => catalog != null ? catalog.Get(CurrentZone) : null;
        public ZoneProfile Next => catalog != null ? catalog.Get(CurrentZone + 1) : null;
        public bool IsNextUnlocked => IsReady && Next != null && UnlockedZone >= CurrentZone + 1;
        public Vector2 ZoneOrigin => _field != null && _field.Object != null && _field.Object.IsValid ? _field.ZoneOrigin : Vector2.zero;

        // Zona del mar en la que está el faro (o 'fallback' sin director: escena sin zonas, menú).
        public static int CurrentZoneOr(int fallback)
        {
            var director = Instance;
            return director != null && director.IsReady ? director.CurrentZone : fallback;
        }

        private IslandField _field;
        private bool _subscribed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            OnZoneEntered = null;
            OnZoneUnlocked = null;
        }

        private void Awake()
        {
            _field = GetComponent<IslandField>();
        }

        public override void Spawned()
        {
            Instance = this;
            if (catalog == null)
            {
                Debug.LogError("[Zonas] Falta ZoneCatalog en ZoneDirector (ejecuta ArtSource/Environment/Zones/ZonesBuilder.cs).", this);
            }
            if (HasStateAuthority)
            {
                if (Initialized == 0)
                {
                    UnlockedZone = 1;
                    PreviousZone = 0;
                    EnteredTick = 0;
                    Initialized = 1;
                }
                BossPhases.OnHostDefeated += HandleBossDefeated;
                _subscribed = true;
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (_subscribed)
            {
                BossPhases.OnHostDefeated -= HandleBossDefeated;
                _subscribed = false;
            }
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // ---------- Borde de la zona (timón) ----------

        // Punto del borde hacia la zona siguiente en el rumbo 'bearing' (grados, 0 = norte/+Z).
        public Vector2 ExitPoint(float bearing)
        {
            var current = Current;
            var distance = current != null ? current.exitDistance : 100f;
            var rad = bearing * Mathf.Deg2Rad;
            return ZoneOrigin + new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)) * distance;
        }

        // Destino del borde (si la zona actual tiene siguiente). unlocked = se puede navegar ya.
        public bool TryGetExit(out Vector2 point, out float bearing, out ZoneProfile next, out bool unlocked)
        {
            var current = Current;
            next = Next;
            bearing = current != null ? current.exitBearing : 0f;
            point = ExitPoint(bearing);
            unlocked = IsNextUnlocked;
            return IsReady && current != null && next != null;
        }

        // ---------- Oleadas ----------

        // Calendario de la zona actual (null = el de NightWaveDirector).
        public WaveSchedule CurrentWaves
        {
            get
            {
                var current = Current;
                return current != null ? current.waves : null;
            }
        }

        // Noche cuyos datos tocan en la zona actual: mientras el jefe de la zona siga vivo, las noches de más repiten la
        // del jefe; si se llega antes de tiempo (depuración), la primera de la zona.
        public int ResolveWaveNight(int night)
        {
            var p = Current;
            if (p == null)
            {
                return night;
            }
            if (p.repeatBossNightUntilDefeated && p.gateBoss != null && UnlockedZone <= p.zone && night > p.nights.y)
            {
                return p.nights.y;
            }
            return night < p.nights.x ? p.nights.x : night;
        }

        // ---------- Host ----------

        private void HandleBossDefeated(BossPhases boss)
        {
            var current = Current;
            if (!HasStateAuthority || boss == null || current == null || current.gateBoss == null || boss.Data != current.gateBoss)
            {
                return;
            }
            HostUnlock(current.zone + 1, $"{boss.DisplayName} derrotada");
        }

        public bool IsCrossing => IsReady && CrossingStartTick > 0;

        // Cruce del borde: empieza al salir hacia él y termina (entrada en la zona) con la Bruma cerrada y el faro parado.
        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || !IsReady || catalog == null)
            {
                return;
            }
            var navigation = LighthouseNavigation.Instance;
            if (navigation == null || !navigation.IsReady)
            {
                return;
            }
            var towardsEdge = navigation.Status == NavCourseStatus.Sailing && navigation.DestinationKind == NavDestinationKind.ZoneEdge;
            if (CrossingStartTick == 0)
            {
                if (towardsEdge && IsNextUnlocked)
                {
                    CrossingStartTick = Runner.Tick;
                    var p = navigation.VoyageTo;
                    Log($"el faro entra en la Bruma del borde hacia la zona {CurrentZone + 1}: se parará en ({p.x:F1}, {p.y:F1}), " +
                        $"{navigation.VoyageDistance:F1} m");
                }
                return;
            }
            var fogTicks = Mathf.CeilToInt(catalog.fogInSeconds / Runner.DeltaTime);
            if (!towardsEdge && Runner.Tick >= CrossingStartTick + fogTicks)
            {
                HostEnterZone(CurrentZone + 1, navigation.CurrentPlanar, "el faro cruza la Bruma del borde");
            }
        }

        // Desbloquea hasta 'zone' (no baja nunca). false si ya lo estaba o no existe.
        public bool HostUnlock(int zone, string reason)
        {
            if (!HasStateAuthority || !IsReady || zone <= UnlockedZone || catalog == null || catalog.Get(zone) == null)
            {
                return false;
            }
            UnlockedZone = zone;
            Log($"zona {zone} desbloqueada ({reason})");
            RPC_Unlocked((byte)zone);
            return true;
        }

        // Entra en 'zone' con su centro en 'origin' (donde está el faro): islas nuevas en todas las instancias.
        public bool HostEnterZone(int zone, Vector2 origin, string reason)
        {
            if (!HasStateAuthority || !IsReady || _field == null || catalog == null || catalog.Get(zone) == null
                || zone == CurrentZone)
            {
                return false;
            }
            var from = CurrentZone;
            if (UnlockedZone < zone)
            {
                UnlockedZone = zone;
            }
            PreviousZone = from;
            EnteredTick = Runner.Tick;
            CrossingStartTick = 0;
            ZoneSerial++;
            _field.HostSetZone(zone, origin);
            // El faro queda anclado sin destino (el borde ya no existe en la zona nueva)
            var navigation = LighthouseNavigation.Instance;
            if (navigation != null && navigation.IsReady && !navigation.IsSailing)
            {
                navigation.HostPlaceAt(navigation.CurrentPlanar);
            }
            var rescued = RescueFarPlayers(navigation);
            Log($"entra en la zona {zone} desde la {from} ({reason}): centro ({origin.x:F1}, {origin.y:F1}), " +
                $"semilla {_field.Seed}, {rescued} jugadores devueltos al faro");
            RPC_Entered((byte)zone);
            return true;
        }

        // Jugadores lejos del faro (en una isla de la zona anterior, nadando o en el bote): a su punto del faro.
        private int RescueFarPlayers(LighthouseNavigation navigation)
        {
            if (navigation == null || !navigation.IsReady || catalog == null)
            {
                return 0;
            }
            var center = navigation.CurrentPlanar;
            var count = 0;
            foreach (var player in Runner.ActivePlayers)
            {
                if (!Runner.TryGetPlayerObject(player, out var obj) || obj == null)
                {
                    continue;
                }
                var p = obj.transform.position;
                if ((new Vector2(p.x, p.z) - center).magnitude <= catalog.rescueDistance)
                {
                    continue;
                }
                var passenger = obj.GetComponent<PlayerBoatPassenger>();
                if (passenger != null && passenger.IsSeated && passenger.Boat != null)
                {
                    passenger.Boat.HostLeave(passenger, "cambio de zona");
                }
                var movement = obj.GetComponent<PlayerMovement>();
                if (movement != null)
                {
                    movement.ReturnToSpawn("cambio de zona");
                    count++;
                }
            }
            return count;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All, Channel = RpcChannel.Reliable)]
        private void RPC_Entered(byte zone)
        {
            var profile = catalog != null ? catalog.Get(zone) : null;
            Debug.Log($"[Zonas][{Peer}] entráis en la zona {zone} ({(profile != null ? profile.displayName : "?")}, tick {Runner.Tick.Raw})");
            OnZoneEntered?.Invoke(profile);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All, Channel = RpcChannel.Reliable)]
        private void RPC_Unlocked(byte zone)
        {
            var profile = catalog != null ? catalog.Get(zone) : null;
            Debug.Log($"[Zonas][{Peer}] zona {zone} desbloqueada ({(profile != null ? profile.displayName : "?")}, tick {Runner.Tick.Raw})");
            OnZoneUnlocked?.Invoke(profile);
        }

        // ---------- Visual (local, todas las instancias) ----------

        // Mezcla de luz entre zonas y banco de Bruma del borde. false sin catálogo o sin datos de luz por zona.
        public bool EvaluateVisual(DayNightLightingConfig fallback, out ZoneVisual visual)
        {
            visual = default;
            if (!IsReady || catalog == null)
            {
                return false;
            }
            var current = Current;
            var next = Next;
            visual.BankColor = catalog.borderFogColor;
            visual.BankColorMix = catalog.borderFogColorMix;
            visual.BankRange = catalog.borderFogRange;
            visual.BankSky = catalog.borderSkyFog;

            var now = Runner.IsServer ? Runner.Tick * (double)Runner.DeltaTime : Runner.LocalRenderTime;

            // Cruce en curso: la Bruma se cierra con el tiempo desde la salida hacia el borde
            var crossing = 0f;
            if (CrossingStartTick > 0 && next != null)
            {
                var elapsed = now - CrossingStartTick * (double)Runner.DeltaTime;
                crossing = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((float)(elapsed / Mathf.Max(0.1f, catalog.fogInSeconds))));
            }

            // Recién entrados: la niebla se abre y la luz termina de pasar a la zona nueva
            var reveal = 1f;
            if (PreviousZone > 0 && EnteredTick > 0)
            {
                var elapsed = now - EnteredTick * (double)Runner.DeltaTime;
                reveal = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((float)(elapsed / Mathf.Max(0.1f, catalog.revealSeconds))));
            }

            var currentLight = LightingOf(current, fallback);
            if (reveal < 1f)
            {
                visual.From = LightingOf(catalog.Get(PreviousZone), fallback);
                visual.To = currentLight;
                visual.Mix = 0.5f + 0.5f * reveal;
                visual.Bank = 1f - reveal;
            }
            else
            {
                visual.From = currentLight;
                visual.To = next != null ? LightingOf(next, fallback) : currentLight;
                visual.Mix = 0.5f * crossing;
                visual.Bank = crossing;
            }
            return true;
        }

        private static DayNightLightingConfig LightingOf(ZoneProfile profile, DayNightLightingConfig fallback) =>
            profile != null && profile.lighting != null && profile.lighting.IsComplete ? profile.lighting : fallback;

        // ---------- Depuración ----------

        public string Describe()
        {
            if (!IsReady)
            {
                return "(sin preparar)";
            }
            var current = Current;
            var next = Next;
            var o = ZoneOrigin;
            return $"zona {CurrentZone} ({(current != null ? current.displayName : "?")}) centro ({o.x:F1}, {o.y:F1}) " +
                   $"desbloqueada hasta {UnlockedZone} · anterior {PreviousZone} entrada tick {EnteredTick} · " +
                   $"cruce {(CrossingStartTick > 0 ? "desde el tick " + CrossingStartTick : "no")} · " +
                   $"siguiente {(next != null ? next.displayName : "-")} {(IsNextUnlocked ? "abierta" : "cerrada")} · " +
                   $"semilla base {(_field != null ? _field.BaseSeed : 0)} semilla {(_field != null ? _field.Seed : 0)}";
        }

        private string Peer => Runner != null && Runner.IsServer ? "Host" : "Client";

        private void Log(string what)
        {
            if (catalog == null || catalog.logZones)
            {
                Debug.Log($"[Zonas][Host] {what} (tick {(Runner != null ? Runner.Tick.Raw : -1)}).", this);
            }
        }

#if UNITY_EDITOR
        // Solo para ArtSource/Environment/Zones/ZonesBuilder.cs.
        public void EditorSetup(ZoneCatalog newCatalog)
        {
            catalog = newCatalog;
        }

        public override void Render()
        {
            ZoneDebug.PumpMppmCommands();
        }
#endif
    }
}
