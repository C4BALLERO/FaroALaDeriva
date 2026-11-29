using System;
using System.Collections.Generic;
using FaroALaDeriva.DayNight;
using FaroALaDeriva.World.Islands;
using FaroALaDeriva.World.Zones;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Navegación del faro (F4-02; GDD §6: "El faro se mueve lento siguiendo una corriente. Desde el piso 3, los
    // jugadores eligen hacia qué isla dirigirse"). Va en Faro_Placeholder, dentro de su NetworkObject de escena.
    //
    // Arquitectura: el faro se mueve por el mundo y las islas se quedan donde las generó la semilla (no hay origen
    // flotante). LighthouseFloat toma de aquí el punto de reposo (ancla) en cada instante: todo lo que ya calculaba la
    // pose del faro por tick (jugadores, ecos, haz, amarre, puntos de aparición) lo sigue sin cambios.
    //
    // Movimiento determinista: un viaje es una recta de VoyageFrom a VoyageTo que empieza en VoyageStartTick con el
    // perfil de VoyageProfile (acelera, crucero, frena). Ancla(t) = f(t, inicio, origen, destino, config): host y
    // clientes calculan lo mismo en cualquier tick (también al re-simular y al entrar tarde), sin enviar la pose.
    // El viaje empieza config.startDelaySeconds después de fijarlo (levar el ancla) y el frenado del ancla
    // config.haltDelaySeconds después de pedirlo: los clientes reciben el cambio antes de que afecte a la pose.
    //
    // Estado [Networked] (solo lo escribe el host): viaje, destino, estado del rumbo, destino en cola, timonel e isla
    // elegida en el timón. Las islas no viajan: la lista de destinos se calcula en local desde IslandField.
    //
    // Reglas (decisiones de F4-02, ver docs/design/Navegación del faro.md):
    // - Sin destino el faro se queda quieto (anclado). No hay deriva.
    // - Solo se navega en el Amanecer y de Día; al empezar el Atardecer echa el ancla donde esté.
    // - Ancla junto a una isla a su distancia de seguridad (orilla más lejana + playa sumergida del generador +
    //   config.hullClearRadius) + anchorMargin, por el lado más directo con el punto y el camino libres de otras islas.
    // - Cambiar de destino navegando: frena y después sale hacia el nuevo (PendingDestination).
    //
    // Eventos locales (Render, todas las instancias): OnCourseChanged, OnSelectionChanged, OnHelmsmanChanged,
    // OnDestinationsChanged. OnLocalNotice: solo al jugador que dio la orden (RPC dirigida). Host: OnHostArrived.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LighthouseFloat))]
    public class LighthouseNavigation : NetworkBehaviour
    {
        public const int NoDestination = -1;

        [SerializeField] private LighthouseNavigationConfig config;

        // Viaje en curso o el último (en el plano XZ de mundo).
        [Networked] public Vector2 VoyageFrom { get; private set; }
        [Networked] public Vector2 VoyageTo { get; private set; }
        [Networked] public int VoyageStartTick { get; private set; }
        // Isla del viaje (índice de IslandField) o -1.
        [Networked] public int Destination { get; private set; }
        [Networked] public NavDestinationKind DestinationKind { get; private set; }
        [Networked] public NavCourseStatus Status { get; private set; }
        // Se pidió el ancla durante este viaje (al pararse queda Halted y no Arrived).
        [Networked] public NetworkBool Halting { get; private set; }
        // Destino al que salir en cuanto el faro se pare (-1 = ninguno).
        [Networked] public int PendingDestination { get; private set; }
        // Jugador que lleva el timón (PlayerRef.None = libre) e isla que tiene elegida.
        [Networked] public PlayerRef Helmsman { get; private set; }
        [Networked] public int SelectedDestination { get; private set; }
        // Sube con cada cambio de rumbo (eventos y UI).
        [Networked] public int CourseSerial { get; private set; }
        [Networked] private int Initialized { get; set; }

        public static LighthouseNavigation Instance { get; private set; }

        public static event Action<LighthouseNavigation> OnReady;
        public static event Action<LighthouseNavigation> OnDestinationsChanged;
        public static event Action<NavCourseStatus, int> OnCourseChanged;
        public static event Action<int> OnSelectionChanged;
        public static event Action<PlayerRef> OnHelmsmanChanged;
        public static event Action<NavNotice> OnLocalNotice;
        public static event Action<int, NavDestinationKind> OnHostArrived;

        // Último aviso del jugador local (depuración).
        public static bool HasLocalNotice { get; private set; }
        public static NavNotice LastLocalNotice { get; private set; }

        public LighthouseNavigationConfig Config => config;
        public bool IsReady => Object != null && Object.IsValid && Initialized != 0 && config != null;
        public IReadOnlyList<NavDestination> Destinations => _destinations;
        public LighthouseFloat Floater => _floater;
        public bool HasHelmsman => IsReady && Helmsman != PlayerRef.None;

        private readonly List<NavDestination> _destinations = new List<NavDestination>();
        private ulong _destinationsHash;
        private int _destinationsSeed;
        private int _destinationsExit;
        private LighthouseFloat _floater;
        private ChangeDetector _changes;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            OnReady = null;
            OnDestinationsChanged = null;
            OnCourseChanged = null;
            OnSelectionChanged = null;
            OnHelmsmanChanged = null;
            OnLocalNotice = null;
            OnHostArrived = null;
            HasLocalNotice = false;
            LastLocalNotice = default;
        }

        private void Awake()
        {
            _floater = GetComponent<LighthouseFloat>();
        }

        public override void Spawned()
        {
            Instance = this;
            if (config == null)
            {
                Debug.LogError("[Navegación] Falta LighthouseNavigationConfig (ejecuta ArtSource/Gameplay/Lighthouse/FloorsBuilder.cs).", this);
            }
            if (HasStateAuthority && Initialized == 0)
            {
                // Sitio del faro en la escena (LighthouseFloat solo le suma oleaje en Y)
                var planar = new Vector2(transform.position.x, transform.position.z);
                VoyageFrom = planar;
                VoyageTo = planar;
                VoyageStartTick = Runner.Tick;
                Destination = NoDestination;
                PendingDestination = NoDestination;
                SelectedDestination = NoDestination;
                Helmsman = PlayerRef.None;
                Status = NavCourseStatus.Idle;
                Initialized = 1;
                Log("partida nueva: anclado sin destino");
            }
            _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
            RefreshDestinations();
            OnReady?.Invoke(this);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // ---------- Pose (todas las instancias, determinista) ----------

        // Punto de reposo del faro en el plano en un instante de red (s desde el tick 0).
        public Vector2 PlanarAt(double time)
        {
            var from = VoyageFrom;
            var to = VoyageTo;
            var delta = to - from;
            var distance = delta.magnitude;
            if (distance < 1e-4f)
            {
                return to;
            }
            var elapsed = time - VoyageStartTick * (double)Runner.DeltaTime;
            if (elapsed <= 0d)
            {
                return from;
            }
            var travelled = VoyageProfile.Distance(elapsed, distance, config.cruiseSpeed, config.acceleration);
            return travelled >= distance ? to : from + delta * (travelled / distance);
        }

        public Vector2 PlanarAtTick(int tick) => PlanarAt(TickTime(tick));

        // Punto de reposo ahora (simulación: tick actual).
        public Vector2 CurrentPlanar => IsReady ? PlanarAtTick(Runner.Tick) : Vector2.zero;

        public float VoyageDistance => IsReady ? (VoyageTo - VoyageFrom).magnitude : 0f;

        public double VoyageEndTime => IsReady
            ? VoyageStartTick * (double)Runner.DeltaTime + VoyageProfile.Duration(VoyageDistance, config.cruiseSpeed, config.acceleration)
            : 0d;

        // ¿Se mueve (o va a empezar a moverse) en ese instante?
        public bool IsUnderwayAt(double time) => IsReady && VoyageDistance > 1e-4f && time < VoyageEndTime;

        public bool IsSailing => IsReady && Status == NavCourseStatus.Sailing;

        // Segundos hasta parar (0 si no navega). Visual/UI: con el tiempo de render local.
        public float EtaSeconds
        {
            get
            {
                if (!IsSailing)
                {
                    return 0f;
                }
                var now = Runner.IsServer ? TickTime(Runner.Tick) : Runner.LocalRenderTime;
                return Mathf.Max(0f, (float)(VoyageEndTime - now));
            }
        }

        // 0..1 del viaje recorrido.
        public float Progress01
        {
            get
            {
                var distance = VoyageDistance;
                if (!IsReady || distance < 1e-4f)
                {
                    return 1f;
                }
                var now = Runner.IsServer ? TickTime(Runner.Tick) : Runner.LocalRenderTime;
                return Mathf.Clamp01((PlanarAt(now) - VoyageFrom).magnitude / distance);
            }
        }

        // Velocidad actual (m/s) en el plano.
        public float SpeedNow
        {
            get
            {
                var distance = VoyageDistance;
                if (!IsReady || distance < 1e-4f)
                {
                    return 0f;
                }
                var elapsed = TickTime(Runner.Tick) - VoyageStartTick * (double)Runner.DeltaTime;
                return VoyageProfile.Speed(elapsed, distance, config.cruiseSpeed, config.acceleration);
            }
        }

        // ---------- Destinos (local, igual en todas las instancias) ----------

        public bool TryGetDestination(int index, out NavDestination destination)
        {
            foreach (var d in _destinations)
            {
                if (d.Index == index)
                {
                    destination = d;
                    return true;
                }
            }
            destination = default;
            return false;
        }

        public string DestinationName(int index) =>
            TryGetDestination(index, out var d) ? d.Name : (index == NoDestination ? "-" : $"#{index}");

        // Estimación de un viaje directo desde donde está el faro (UI del timón y del mapa F4-03). El host puede elegir
        // otro lado de la isla si el camino directo está bloqueado.
        public bool EstimateTrip(int index, out float distance, out float seconds)
        {
            distance = 0f;
            seconds = 0f;
            if (!IsReady || !TryGetDestination(index, out var d))
            {
                return false;
            }
            var from = CurrentPlanar;
            var away = from - d.Center;
            var direction = away.sqrMagnitude > 1e-6f ? away.normalized : Vector2.up;
            var anchor = d.Center + direction * (d.ClearRadius + config.anchorMargin);
            distance = (anchor - from).magnitude;
            seconds = config.startDelaySeconds + VoyageProfile.Duration(distance, config.cruiseSpeed, config.acceleration);
            return true;
        }

        // Rehace la lista si cambió el campo de islas (semilla nueva o generado más tarde que el faro).
        private void RefreshDestinations()
        {
            var field = IslandField.Instance;
            if (field == null || !field.IsGenerated || config == null)
            {
                return;
            }
            // F4-04: el borde de la zona entra en la lista cuando se desbloquea la zona siguiente
            var zones = ZoneDirector.Instance;
            var hasExit = false;
            var exitPoint = Vector2.zero;
            ZoneProfile nextZone = null;
            if (zones != null && zones.TryGetExit(out exitPoint, out _, out nextZone, out var unlocked))
            {
                hasExit = unlocked;
            }
            var exitKey = hasExit ? 1 + Mathf.RoundToInt(exitPoint.x * 10f) * 7919 + Mathf.RoundToInt(exitPoint.y * 10f) : 0;
            if (_destinations.Count > 0 && field.LayoutHash == _destinationsHash && field.Seed == _destinationsSeed
                && exitKey == _destinationsExit)
            {
                return;
            }
            _destinations.Clear();
            var zoneProfile = field.GeneratedProfile;
            var gen = field.Config;
            var beachRun = gen != null ? gen.underwaterBeachDepth / Mathf.Tan(gen.underwaterSlope * Mathf.Deg2Rad) : 0f;
            var clear = config.hullClearRadius;
            var irregularity = gen != null ? gen.shoreIrregularity : 0f;
            var fixedCount = 0;
            foreach (var island in field.Islands)
            {
                if (island != null && island.GetComponent<FixedIsland>() != null)
                {
                    fixedCount++;
                }
            }
            foreach (var island in field.Islands)
            {
                if (island == null)
                {
                    continue;
                }
                var fixedIsland = island.GetComponent<FixedIsland>();
                var p = island.transform.position;
                var maxShore = fixedIsland != null ? fixedIsland.MaxShoreRadius : island.Radius * (1f + irregularity);
                _destinations.Add(new NavDestination
                {
                    Index = island.Index,
                    Kind = NavDestinationKind.Island,
                    Name = fixedIsland != null ? fixedIsland.DisplayName : ProceduralName(zoneProfile, island.Index - fixedCount, island.Index),
                    IslandId = fixedIsland != null ? fixedIsland.IslandId : string.Empty,
                    IsFixed = fixedIsland != null,
                    Zone = fixedIsland != null ? fixedIsland.Zone : Mathf.Max(1, field.GeneratedZone),
                    Center = new Vector2(p.x, p.z),
                    MaxShore = maxShore,
                    ClearRadius = maxShore + beachRun + clear
                });
            }
            _destinations.Sort((a, b) => a.Index.CompareTo(b.Index));
            if (hasExit)
            {
                // Borde de la zona: un punto del mar (sin orilla). El host elige el punto libre más cercano a este.
                _destinations.Add(new NavDestination
                {
                    Index = ZoneDirector.ZoneEdgeIndex,
                    Kind = NavDestinationKind.ZoneEdge,
                    Name = !string.IsNullOrEmpty(nextZone.edgeDestinationName) ? nextZone.edgeDestinationName : nextZone.displayName,
                    IslandId = string.Empty,
                    IsFixed = false,
                    Zone = nextZone.zone,
                    Center = exitPoint,
                    MaxShore = 0f,
                    ClearRadius = 0f
                });
            }
            _destinationsHash = field.LayoutHash;
            _destinationsSeed = field.Seed;
            _destinationsExit = exitKey;
            if (config.logCourse)
            {
                Debug.Log($"[Navegación][{Peer}] {_destinations.Count} destinos: {string.Join(" · ", _destinations)}", this);
            }
            OnDestinationsChanged?.Invoke(this);
        }

        // Nombre de una procedural: los de la zona (ZoneProfile.islandNames) o los de la config.
        private string ProceduralName(ZoneProfile zone, int proceduralOrder, int islandIndex)
        {
            if (zone != null && zone.islandNames != null && proceduralOrder >= 0 && proceduralOrder < zone.islandNames.Length
                && !string.IsNullOrEmpty(zone.islandNames[proceduralOrder]))
            {
                return zone.islandNames[proceduralOrder];
            }
            return config.ProceduralName(proceduralOrder, islandIndex);
        }

        // ---------- Host ----------

        public override void FixedUpdateNetwork()
        {
            RefreshDestinations();
            if (!HasStateAuthority || !IsReady)
            {
                return;
            }
            ValidateHelmsman();
            var now = TickTime(Runner.Tick);
            if (Status == NavCourseStatus.Sailing)
            {
                if (!CanSailNow() && config.haltWhenNotAllowed && !Halting)
                {
                    PendingDestination = NoDestination;
                    Halt("no se navega en esta fase");
                }
                if (!IsUnderwayAt(now))
                {
                    var arrived = !Halting;
                    Status = arrived ? NavCourseStatus.Arrived : NavCourseStatus.Halted;
                    Halting = false;
                    CourseSerial++;
                    var p = VoyageTo;
                    Log(arrived
                        ? $"llega y ancla junto a {DestinationName(Destination)} en ({p.x:F2}, {p.y:F2})"
                        : $"parado en ({p.x:F2}, {p.y:F2})");
                    if (arrived)
                    {
                        OnHostArrived?.Invoke(Destination, DestinationKind);
                    }
                }
            }
            if (Status != NavCourseStatus.Sailing && PendingDestination != NoDestination)
            {
                var next = PendingDestination;
                PendingDestination = NoDestination;
                var result = StartCourse(next);
                if (Helmsman != PlayerRef.None)
                {
                    RPC_Notice(Helmsman, (byte)result, (short)next);
                }
            }
        }

        // El timón (E): toma el timón si está libre. Devuelve el resultado (también va al jugador por RPC).
        public NavCommandResult HostTakeHelm(PlayerHelmsman helmsman)
        {
            if (!HasStateAuthority || !IsReady || helmsman == null || !helmsman.IsReady)
            {
                return NavCommandResult.NotReady;
            }
            var who = helmsman.Object.InputAuthority;
            if (Helmsman != PlayerRef.None && Helmsman != who)
            {
                return Notify(who, NavCommandResult.HelmBusy, SelectedDestination);
            }
            Helmsman = who;
            helmsman.HostSetAtHelm(true);
            if (SelectedDestination == NoDestination || !TryGetDestination(SelectedDestination, out _))
            {
                SelectedDestination = Destination != NoDestination ? Destination : NearestDestination();
            }
            Log($"{who} toma el timón (elegida {DestinationName(SelectedDestination)})");
            return NavCommandResult.None;
        }

        public void HostReleaseHelm(PlayerHelmsman helmsman, string reason)
        {
            if (!HasStateAuthority || helmsman == null)
            {
                return;
            }
            if (Helmsman == helmsman.Object.InputAuthority)
            {
                Helmsman = PlayerRef.None;
            }
            helmsman.HostSetAtHelm(false);
            Log($"{helmsman.Object.InputAuthority} suelta el timón ({reason})");
        }

        // Cambia la isla elegida en el timón: step > 0 la siguiente en sentido horario vista desde el faro, < 0 la
        // anterior.
        public void HostSelect(int step)
        {
            if (!HasStateAuthority || !IsReady || _destinations.Count == 0 || step == 0)
            {
                return;
            }
            var from = CurrentPlanar;
            var current = TryGetDestination(SelectedDestination, out var selected) ? Bearing(from, selected.Center) : -1f;
            var best = NoDestination;
            var bestDelta = float.MaxValue;
            foreach (var d in _destinations)
            {
                if (d.Index == SelectedDestination)
                {
                    continue;
                }
                var bearing = Bearing(from, d.Center);
                // Distancia angular en el sentido pedido (0..360)
                var delta = current < 0f ? bearing : Mathf.Repeat(step > 0 ? bearing - current : current - bearing, 360f);
                if (delta < bestDelta)
                {
                    best = d.Index;
                    bestDelta = delta;
                }
            }
            if (best != NoDestination)
            {
                SelectedDestination = best;
            }
        }

        // F4-03 (mapa del timón): elige una isla concreta por su índice. false si no existe.
        public bool HostSelectIndex(int index)
        {
            if (!HasStateAuthority || !IsReady || !TryGetDestination(index, out _))
            {
                return false;
            }
            SelectedDestination = index;
            return true;
        }

        // Fija rumbo a una isla. Navegando: frena y sale después (cola).
        public NavCommandResult HostSetCourse(int index, PlayerRef who)
        {
            if (!HasStateAuthority || !IsReady)
            {
                return NavCommandResult.NotReady;
            }
            NavCommandResult result;
            if (!CanSailNow())
            {
                result = NavCommandResult.NotDaytime;
            }
            else if (!TryGetDestination(index, out _))
            {
                result = NavCommandResult.NotReady;
            }
            else if (Status == NavCourseStatus.Sailing)
            {
                if (index == Destination && !Halting)
                {
                    result = NavCommandResult.CourseSet; // ya va hacia allí
                }
                else if (DestinationKind == NavDestinationKind.ZoneEdge)
                {
                    // F4-04: en la Bruma del borde no se cambia de rumbo (se puede echar el ancla: el paso sigue)
                    result = NavCommandResult.Blocked;
                }
                else
                {
                    PendingDestination = index;
                    Halt($"cambio de rumbo a {DestinationName(index)}");
                    result = NavCommandResult.Queued;
                }
            }
            else
            {
                result = StartCourse(index);
            }
            return Notify(who, result, index);
        }

        // Echa el ancla donde esté (frena con la aceleración normal).
        public NavCommandResult HostHalt(PlayerRef who)
        {
            if (!HasStateAuthority || !IsReady)
            {
                return NavCommandResult.NotReady;
            }
            PendingDestination = NoDestination;
            var result = Status == NavCourseStatus.Sailing && !Halting ? NavCommandResult.Halted : NavCommandResult.NotMoving;
            if (result == NavCommandResult.Halted)
            {
                Halt($"{who} echa el ancla");
            }
            return Notify(who, result, Destination);
        }

        // Gancho para el paso de zona (F4-04): navegar a un punto del mar (p. ej. el borde de la zona) con las mismas
        // reglas (de día, camino libre de islas, frena al llegar). Al llegar: OnHostArrived(-1, kind).
        public NavCommandResult HostSetCourseToPoint(Vector2 point, NavDestinationKind kind)
        {
            if (!HasStateAuthority || !IsReady)
            {
                return NavCommandResult.NotReady;
            }
            if (!CanSailNow())
            {
                return NavCommandResult.NotDaytime;
            }
            if (Status == NavCourseStatus.Sailing)
            {
                return NavCommandResult.NotMoving; // primero hay que parar (HostHalt)
            }
            var from = CurrentPlanar;
            if (!IsAnchorClear(point, NoDestination) || !IsPathClear(from, point, NoDestination, 0f))
            {
                return NavCommandResult.Blocked;
            }
            BeginVoyage(from, point, NoDestination, kind);
            return NavCommandResult.CourseSet;
        }

        // Cargar partida (F4-13) o depuración: deja el faro anclado en ese punto sin viaje. OJO: no mueve a los
        // jugadores ni a los ecos que estén encima; usar solo antes de que haya nadie en el faro.
        public bool HostPlaceAt(Vector2 point)
        {
            if (!HasStateAuthority || !IsReady)
            {
                return false;
            }
            VoyageFrom = point;
            VoyageTo = point;
            VoyageStartTick = Runner.Tick;
            Destination = NoDestination;
            PendingDestination = NoDestination;
            Halting = false;
            Status = NavCourseStatus.Idle;
            CourseSerial++;
            Log($"colocado en ({point.x:F2}, {point.y:F2})");
            return true;
        }

        private NavCommandResult StartCourse(int index)
        {
            if (!TryGetDestination(index, out var destination))
            {
                return NavCommandResult.NotReady;
            }
            if (!CanSailNow())
            {
                return NavCommandResult.NotDaytime;
            }
            var from = CurrentPlanar;
            var result = destination.Kind == NavDestinationKind.ZoneEdge
                ? PlanZoneEdge(destination, from, out var anchor)
                : PlanApproach(destination, from, out anchor);
            if (result == NavCommandResult.CourseSet)
            {
                BeginVoyage(from, anchor, index, destination.Kind);
            }
            else
            {
                Log($"rumbo a {destination.Name}: {result}");
            }
            return result;
        }

        private void BeginVoyage(Vector2 from, Vector2 to, int index, NavDestinationKind kind)
        {
            var delayTicks = Mathf.CeilToInt(config.startDelaySeconds / Runner.DeltaTime);
            VoyageFrom = from;
            VoyageTo = to;
            VoyageStartTick = Runner.Tick + Mathf.Max(1, delayTicks);
            Destination = index;
            DestinationKind = kind;
            Halting = false;
            Status = NavCourseStatus.Sailing;
            CourseSerial++;
            var distance = (to - from).magnitude;
            var seconds = VoyageProfile.Duration(distance, config.cruiseSpeed, config.acceleration);
            Log($"rumbo a {(index != NoDestination ? DestinationName(index) : kind.ToString())}: de ({from.x:F2}, {from.y:F2}) " +
                $"a ({to.x:F2}, {to.y:F2}), {distance:F1} m en {seconds:F1} s, sale en el tick {VoyageStartTick}");
        }

        // Frena hasta parar empezando haltDelaySeconds después (ver VoyageProfile.StopDistance).
        private void Halt(string reason)
        {
            if (Status != NavCourseStatus.Sailing || Halting)
            {
                return;
            }
            var haltTick = Runner.Tick + Mathf.Max(1, Mathf.CeilToInt(config.haltDelaySeconds / Runner.DeltaTime));
            var from = VoyageFrom;
            var distance = VoyageDistance;
            if (haltTick <= VoyageStartTick)
            {
                // Aún no ha salido: se queda donde está
                VoyageTo = from;
                VoyageStartTick = Runner.Tick;
            }
            else
            {
                var elapsed = (haltTick - VoyageStartTick) * (double)Runner.DeltaTime;
                var stop = VoyageProfile.StopDistance(elapsed, distance, config.cruiseSpeed, config.acceleration);
                if (distance > 1e-4f && stop < distance)
                {
                    VoyageTo = from + (VoyageTo - from) * (stop / distance);
                }
            }
            Halting = true;
            CourseSerial++;
            var to = VoyageTo;
            Log($"echa el ancla ({reason}): para en ({to.x:F2}, {to.y:F2})");
        }

        // Lado de la isla donde anclar: el más directo desde el faro con el punto y el camino libres.
        private NavCommandResult PlanApproach(NavDestination destination, Vector2 from, out Vector2 anchor)
        {
            var away = from - destination.Center;
            var baseBearing = away.sqrMagnitude > 1e-6f ? Mathf.Atan2(away.x, away.y) * Mathf.Rad2Deg : 0f;
            var radius = destination.ClearRadius + config.anchorMargin;
            anchor = destination.Center + Direction(baseBearing) * radius;
            if ((anchor - from).magnitude <= config.alreadyThereDistance)
            {
                anchor = from;
                return NavCommandResult.AlreadyThere;
            }
            var step = Mathf.Max(1f, config.approachAngleStep);
            for (var k = 0; ; k++)
            {
                var offset = (k + 1) / 2 * step * (k % 2 == 1 ? 1f : -1f);
                if (Mathf.Abs(offset) > config.approachMaxAngle)
                {
                    break;
                }
                var candidate = destination.Center + Direction(baseBearing + offset) * radius;
                if (IsAnchorClear(candidate, destination.Index)
                    && IsPathClear(from, candidate, destination.Index, radius))
                {
                    anchor = candidate;
                    return NavCommandResult.CourseSet;
                }
            }
            return NavCommandResult.Blocked;
        }

        // F4-04: rumbo al borde de la zona. Las islas de la zona (con su radio libre) suelen rodear al faro y no dejan
        // una recta hasta el borde: el faro navega hacia el borde todo lo que deja el agua libre (el rumbo de la zona o,
        // si una isla lo tapa, otro cada approachAngleStep hasta approachMaxAngle, el que más avance hacia el borde) y
        // ahí se para. El paso de zona no depende de llegar al borde: lo hace ZoneDirector cuando la Bruma se ha cerrado
        // y el faro se ha parado. Nunca responde Blocked (como mucho, el faro se queda donde está mientras llega la Bruma).
        private NavCommandResult PlanZoneEdge(NavDestination destination, Vector2 from, out Vector2 anchor)
        {
            anchor = from;
            var zones = ZoneDirector.Instance;
            if (zones == null || !zones.TryGetExit(out _, out _, out _, out var unlocked) || !unlocked)
            {
                return NavCommandResult.NotReady;
            }
            var exit = destination.Center;
            var total = (exit - from).magnitude;
            if (total < 0.5f)
            {
                return NavCommandResult.CourseSet;
            }
            var baseBearing = Bearing(from, exit);
            var step = Mathf.Max(1f, config.approachAngleStep);
            var bestScore = 0f;
            for (var k = 0; ; k++)
            {
                var offset = (k + 1) / 2 * step * (k % 2 == 1 ? 1f : -1f);
                if (Mathf.Abs(offset) > config.approachMaxAngle)
                {
                    break;
                }
                var direction = Direction(baseBearing + offset);
                var run = ClearRun(from, direction, total, destination.Index);
                var score = run * Mathf.Cos(offset * Mathf.Deg2Rad);
                if (score > bestScore + 0.01f)
                {
                    bestScore = score;
                    anchor = from + direction * run;
                }
                if (k == 0 && run >= total - 0.01f)
                {
                    break; // recta libre hasta el borde
                }
            }
            return NavCommandResult.CourseSet;
        }

        // Metros que se puede avanzar en línea recta (a pasos de 1 m) sin entrar en el radio libre de ninguna isla.
        private float ClearRun(Vector2 from, Vector2 direction, float maxDistance, int target)
        {
            var run = 0f;
            for (var s = 1f; s <= maxDistance + 0.5f; s += 1f)
            {
                var d = Mathf.Min(s, maxDistance);
                var end = from + direction * d;
                if (!IsAnchorClear(end, target) || !IsPathClear(from, end, target, 0f))
                {
                    break;
                }
                run = d;
            }
            return run;
        }

        private bool IsAnchorClear(Vector2 point, int target)
        {
            foreach (var d in _destinations)
            {
                if (d.Index != target && (point - d.Center).magnitude < d.ClearRadius)
                {
                    return false;
                }
            }
            return true;
        }

        // El segmento a-b no se acerca a ninguna isla más que su radio libre (la de destino: targetRadius). Si el faro
        // ya está dentro de ese radio, basta con que no se acerque más.
        private bool IsPathClear(Vector2 a, Vector2 b, int target, float targetRadius)
        {
            var ab = b - a;
            var length2 = Mathf.Max(1e-6f, ab.sqrMagnitude);
            foreach (var d in _destinations)
            {
                var limit = (d.Index == target ? targetRadius : d.ClearRadius) - config.pathTolerance;
                var start = (a - d.Center).magnitude;
                if (start < limit)
                {
                    limit = start - config.pathTolerance;
                }
                var t = Mathf.Clamp01(Vector2.Dot(d.Center - a, ab) / length2);
                if ((a + ab * t - d.Center).magnitude < limit)
                {
                    return false;
                }
            }
            return true;
        }

        private int NearestDestination()
        {
            var from = CurrentPlanar;
            var best = NoDestination;
            var bestDistance = float.MaxValue;
            foreach (var d in _destinations)
            {
                var distance = (d.Center - from).sqrMagnitude;
                if (distance < bestDistance)
                {
                    best = d.Index;
                    bestDistance = distance;
                }
            }
            return best;
        }

        // El timonel sigue en la partida, con su jugador al timón y el timón existe (piso 3).
        private void ValidateHelmsman()
        {
            if (Helmsman == PlayerRef.None)
            {
                return;
            }
            PlayerHelmsman helmsman = null;
            if (Runner.TryGetPlayerObject(Helmsman, out var obj) && obj != null)
            {
                helmsman = obj.GetComponent<PlayerHelmsman>();
            }
            if (helmsman == null || !helmsman.IsReady || !helmsman.AtHelm)
            {
                Log($"{Helmsman} ya no lleva el timón");
                Helmsman = PlayerRef.None;
            }
        }

        public bool CanSailNow()
        {
            var cycle = DayNightCycle.Instance;
            return cycle == null || !cycle.IsReady || config.CanSailIn(cycle.Phase);
        }

        private NavCommandResult Notify(PlayerRef who, NavCommandResult result, int destination)
        {
            if (result != NavCommandResult.None && who != PlayerRef.None)
            {
                Log($"{who}: {result} ({DestinationName(destination)})");
                RPC_Notice(who, (byte)result, (short)Mathf.Clamp(destination, short.MinValue, short.MaxValue));
            }
            return result;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All, Channel = RpcChannel.Reliable)]
        private void RPC_Notice([RpcTarget] PlayerRef player, byte result, short destination)
        {
            var notice = new NavNotice((NavCommandResult)result, destination);
            HasLocalNotice = true;
            LastLocalNotice = notice;
            Debug.Log($"[Navegación][Local] {notice}");
            OnLocalNotice?.Invoke(notice);
        }

        // ---------- Visual / eventos ----------

        public override void Render()
        {
            RefreshDestinations();
            if (_changes == null || Initialized == 0)
            {
                return;
            }
            var course = false;
            foreach (var change in _changes.DetectChanges(this))
            {
                switch (change)
                {
                    case nameof(CourseSerial):
                    case nameof(Status):
                        course = true;
                        break;
                    case nameof(SelectedDestination):
                        OnSelectionChanged?.Invoke(SelectedDestination);
                        break;
                    case nameof(Helmsman):
                        OnHelmsmanChanged?.Invoke(Helmsman);
                        break;
                }
            }
            if (course)
            {
                OnCourseChanged?.Invoke(Status, Destination);
            }
        }

        // Texto corto del estado del rumbo (avisos del timón; la UI de F4-03 puede hacer el suyo con los datos).
        public string DescribeStatus()
        {
            if (!IsReady)
            {
                return string.Empty;
            }
            switch (Status)
            {
                case NavCourseStatus.Sailing:
                    return SafeFormat(config.statusSailing, Destination != NoDestination ? DestinationName(Destination) : DestinationKind.ToString(), EtaSeconds);
                case NavCourseStatus.Arrived:
                    return SafeFormat(config.statusArrived, DestinationName(Destination));
                case NavCourseStatus.Halted:
                    return CanSailNow() ? config.statusHalted : config.statusNight;
                default:
                    return CanSailNow() ? config.statusIdle : config.statusNight;
            }
        }

        public string Describe()
        {
            if (!IsReady)
            {
                return "(sin preparar)";
            }
            var p = CurrentPlanar;
            return $"{Status} destino={DestinationName(Destination)} pendiente={DestinationName(PendingDestination)} " +
                   $"ancla=({p.x:F2}, {p.y:F2}) viaje ({VoyageFrom.x:F1},{VoyageFrom.y:F1})->({VoyageTo.x:F1},{VoyageTo.y:F1}) " +
                   $"{VoyageDistance:F1} m sale tick {VoyageStartTick} vel {SpeedNow:F2} m/s ETA {EtaSeconds:F1} s " +
                   $"timonel={Helmsman} elegida={DestinationName(SelectedDestination)} frenando={(bool)Halting}";
        }

        // ---------- Utilidades ----------

        private double TickTime(int tick) => tick * (double)Runner.DeltaTime;

        private static Vector2 Direction(float bearing)
        {
            var rad = bearing * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));
        }

        private static float Bearing(Vector2 from, Vector2 to)
        {
            var d = to - from;
            return Mathf.Repeat(Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 360f);
        }

        internal static string SafeFormat(string format, params object[] args)
        {
            if (string.IsNullOrEmpty(format))
            {
                return string.Empty;
            }
            try
            {
                return string.Format(format, args);
            }
            catch (FormatException)
            {
                return format;
            }
        }

        private string Peer => Runner != null && Runner.IsServer ? "Host" : "Client";

        private void Log(string what)
        {
            if (config == null || config.logCourse)
            {
                Debug.Log($"[Navegación][Host] {what} (tick {(Runner != null ? Runner.Tick.Raw : -1)}).", this);
            }
        }

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Lighthouse/FloorsBuilder.cs).
        public void EditorSetup(LighthouseNavigationConfig newConfig)
        {
            config = newConfig;
        }

        private void Update()
        {
            NavigationDebug.PumpMppmCommands();
        }
#endif
    }
}
