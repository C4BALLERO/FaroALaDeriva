using System;
using System.Collections.Generic;
using FaroALaDeriva.Interaction;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Items;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Geometría de un piso construible: se enciende cuando el faro lo tiene.
    [Serializable]
    public class LighthouseFloorLevel
    {
        [Tooltip("Número del piso (2 = Taller).")]
        [Min(2)] public int floor = 2;

        [Tooltip("Raíz del piso (hijo del faro). Apagada en la escena: se enciende al construirlo.")]
        public GameObject root;

        [Tooltip("Dónde va la linterna del haz cuando este es el último piso (en lo alto de su tejado).")]
        public Transform lanternAnchor;

        [Tooltip("Punto de construcción de este piso (FloorBuildSite). Solo se ve mientras falta y existe el de debajo.")]
        public GameObject buildSite;

        [Tooltip("Piezas de los pisos de debajo que este piso sustituye (p. ej. el tejado del piso 2 bajo la cubierta del " +
                 "piso 3): se apagan cuando este piso existe.")]
        public List<GameObject> replaces = new List<GameObject>();
    }

    // Pisos del faro en red (F3-12, piso 3 Timón en F4-02; GDD §4 "Pisos": el faro crece hacia arriba, cada piso cuesta recursos y
    // desbloquea una función; §Multijugador: "Faro: combustible, integridad, pisos" con autoridad del host).
    // Vive en Faro_Placeholder, dentro de su NetworkObject de escena (como LighthouseState): quien entra tarde recibe
    // Floors con el resto del faro y Spawned le enciende los pisos que ya existen.
    //
    // Estado [Networked]: Floors (1 = solo la Base). Solo lo escribe el host: HostTryBuild (E en un FloorBuildSite,
    // valida y cobra del inventario de quien construye en el mismo tick, todo o nada) o HostSetFloors (depuración,
    // cargar partida F4-13). Los pisos nunca bajan solos: repetir la noche (NightRetry) no los quita.
    //
    // Geometría: cada piso es una raíz apagada en la escena (LighthouseFloorLevel.root) que se enciende en todas las
    // instancias en cuanto Floors llega a su número (FixedUpdateNetwork y Render). La linterna del haz (LightBeam) se
    // mueve al anclaje del último piso construido: su posición local es función de Floors, igual en todas las
    // instancias (el haz sigue siendo determinista por tick; su rumbo y su daño son 2D desde el eje de la linterna).
    // La lámpara de aceite se queda en la Base.
    //
    // Eventos:
    // - Locales (todas las instancias, en Render con ChangeDetector): OnFloorsChanged(antes, ahora). Quien entra tarde
    //   no lo recibe por los pisos que ya estaban.
    // - OnLocalBuildResult(aviso): solo en la instancia del jugador que intentó construir (RPC dirigida del host).
    // - Host, en el tick del cambio: OnHostFloorBuilt(piso, quién).
    [DisallowMultipleComponent]
    public class LighthouseFloors : NetworkBehaviour
    {
        public const int BaseFloor = 1;

        [SerializeField] private LighthouseFloorsConfig config;
        [SerializeField] private List<LighthouseFloorLevel> levels = new List<LighthouseFloorLevel>();

        [Tooltip("Linterna del haz (Linterna_Haz, con LightBeam). Sin asignar: la primera LightBeam de los hijos.")]
        [SerializeField] private Transform lantern;

        [Networked] public int Floors { get; private set; }
        // 0 = sin preparar; el host lo pone a 1 al empezar la partida.
        [Networked] private int Initialized { get; set; }

        public static LighthouseFloors Instance { get; private set; }

        public static event Action<LighthouseFloors> OnReady;
        public static event Action<int, int> OnFloorsChanged;
        public static event Action<FloorBuildNotice> OnLocalBuildResult;
        public static event Action<int, PlayerRef> OnHostFloorBuilt;

        // Último aviso recibido por el jugador local (depuración).
        public static bool HasLocalNotice { get; private set; }
        public static FloorBuildNotice LastLocalNotice { get; private set; }

        public LighthouseFloorsConfig Config => config;
        public IReadOnlyList<LighthouseFloorLevel> Levels => levels;
        public Transform Lantern => lantern;
        public bool IsReady => Object != null && Object.IsValid && Initialized != 0 && config != null;
        public int MaxFloor => config != null ? Mathf.Max(BaseFloor, config.MaxFloor) : BaseFloor;

        // Pisos construidos ahora (1 sin faro listo). Para el crafteo (PlayerCrafting.UnlockedFloor) y la UI.
        public static int CurrentFloors => Instance != null && Instance.IsReady ? Instance.Floors : BaseFloor;

        private ChangeDetector _changes;
        private PropertyReader<int> _floorsReader;
        private int _applied = -1;
        private Vector3 _lanternBaseLocalPosition;
        private Quaternion _lanternBaseLocalRotation = Quaternion.identity;
        private bool _lanternBaseCaptured;
        private readonly ItemStack[] _snapshot = new ItemStack[PlayerInventory.SlotCount];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            OnReady = null;
            OnFloorsChanged = null;
            OnLocalBuildResult = null;
            OnHostFloorBuilt = null;
            HasLocalNotice = false;
            LastLocalNotice = default;
        }

        private void Awake()
        {
            if (lantern == null)
            {
                var beam = GetComponentInChildren<LightBeam>(true);
                lantern = beam != null ? beam.transform : null;
            }
            if (lantern != null)
            {
                // Sitio de la linterna en la Base (lo puso BeamBuilder sobre el tejado del piso 1)
                _lanternBaseLocalPosition = lantern.localPosition;
                _lanternBaseLocalRotation = lantern.localRotation;
                _lanternBaseCaptured = true;
            }
        }

        public override void Spawned()
        {
            Instance = this;
            if (config == null)
            {
                Debug.LogError("[Pisos] Falta LighthouseFloorsConfig en LighthouseFloors (ejecuta ArtSource/Gameplay/Lighthouse/FloorsBuilder.cs).", this);
            }
            if (HasStateAuthority && Initialized == 0)
            {
                Floors = BaseFloor;
                Initialized = 1;
                Log("partida nueva");
            }
            _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
            _floorsReader = GetPropertyReader<int>(nameof(Floors));
            // Quien entra tarde enciende ya los pisos que existen (sin evento de "piso construido")
            ApplyFloors(Floors);
            OnReady?.Invoke(this);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // Todas las instancias que simulan el faro: la geometría sigue a Floors antes de que se mueva nadie.
        public override void FixedUpdateNetwork()
        {
            if (Initialized != 0)
            {
                ApplyFloors(Floors);
            }
        }

        // ---------- Host ----------

        // Construye el piso del punto (E). Valida y cobra en este tick, todo o nada. Devuelve el resultado
        // (también se manda al jugador por RPC). También lo usa FloorsDebug.
        public FloorBuildResult HostTryBuild(PlayerInteractor player, FloorBuildSite site)
        {
            if (!IsReady || !HasStateAuthority || player == null || !player.IsReady || site == null)
            {
                return FloorBuildResult.NotReady;
            }
            var target = site.TargetFloor;
            var definition = config.Get(target);
            var inventory = player.GetComponent<PlayerInventory>();
            if (definition == null || inventory == null || !inventory.IsReady)
            {
                return Finish(player, FloorBuildResult.NotReady, target);
            }
            if (!player.CanAct)
            {
                return Finish(player, FloorBuildResult.Soul, target);
            }
            if (Floors >= target)
            {
                return Finish(player, FloorBuildResult.AlreadyBuilt, target);
            }
            if (Floors != target - 1)
            {
                return Finish(player, FloorBuildResult.NotNext, target);
            }
            var distance = player.DistanceTo(site);
            if (distance > site.HostRange)
            {
                return Finish(player, FloorBuildResult.TooFar, target, distance);
            }
            foreach (var cost in definition.cost)
            {
                if (cost.item != null && inventory.Count(cost.item) < cost.amount)
                {
                    return Finish(player, FloorBuildResult.NoMaterials, target, distance);
                }
            }

            // Todo o nada en este tick
            inventory.CaptureSlots(_snapshot);
            foreach (var cost in definition.cost)
            {
                if (cost.item != null && !inventory.TryRemove(cost.item, cost.amount))
                {
                    inventory.RestoreSlots(_snapshot);
                    return Finish(player, FloorBuildResult.NoMaterials, target, distance); // no debería pasar
                }
            }
            Floors = target;
            ApplyFloors(Floors);
            OnHostFloorBuilt?.Invoke(target, player.Object.InputAuthority);
            return Finish(player, FloorBuildResult.Built, target, distance);
        }

        // Fija los pisos sin coste (depuración, cargar partida F4-13). Devuelve false si no es el host.
        public bool HostSetFloors(int floors)
        {
            if (!IsReady || !HasStateAuthority)
            {
                Debug.LogWarning("[Pisos] HostSetFloors solo se puede llamar en el host (StateAuthority).", this);
                return false;
            }
            Floors = Mathf.Clamp(floors, BaseFloor, MaxFloor);
            ApplyFloors(Floors);
            Log($"pisos fijados a {Floors}");
            return true;
        }

        private FloorBuildResult Finish(PlayerInteractor player, FloorBuildResult result, int floor, float distance = -1f)
        {
            var who = player.Object.InputAuthority;
            var where = distance >= 0f ? $", a {distance:F2} m" : string.Empty;
            Log(result == FloorBuildResult.Built
                ? $"{who} construye el piso {floor}{where}. {InventoryText(player)}"
                : $"{who} construir piso {floor}: {result}{where}");
            RPC_BuildResult(who, (byte)result, (byte)Mathf.Clamp(floor, 0, byte.MaxValue));
            return result;
        }

        private static string InventoryText(PlayerInteractor player)
        {
            var inventory = player.GetComponent<PlayerInventory>();
            return inventory != null ? inventory.Describe() : string.Empty;
        }

        // Aviso solo al jugador que intentó construir (en el host, si es él, se ejecuta en local).
        [Rpc(RpcSources.StateAuthority, RpcTargets.All, Channel = RpcChannel.Reliable)]
        private void RPC_BuildResult([RpcTarget] PlayerRef player, byte result, byte floor)
        {
            var notice = new FloorBuildNotice((FloorBuildResult)result, floor);
            HasLocalNotice = true;
            LastLocalNotice = notice;
            Debug.Log($"[Pisos][Local] resultado: {notice}");
            OnLocalBuildResult?.Invoke(notice);
        }

        // ---------- Todas las instancias ----------

        public override void Render()
        {
            if (_changes != null && Initialized != 0)
            {
                foreach (var change in _changes.DetectChanges(this, out var previous, out var current))
                {
                    if (change != nameof(Floors))
                    {
                        continue;
                    }
                    var (oldFloors, newFloors) = _floorsReader.Read(previous, current);
                    if (oldFloors == newFloors)
                    {
                        continue;
                    }
                    ApplyFloors(newFloors);
                    Debug.Log($"[Pisos][{Peer}] el faro tiene {newFloors} pisos (antes {oldFloors})");
                    OnFloorsChanged?.Invoke(oldFloors, newFloors);
                }
            }
            if (Initialized != 0)
            {
                ApplyFloors(Floors);
            }
        }

        // Enciende los pisos hasta 'floors', apaga los demás, deja visible solo el punto de construcción del siguiente
        // y pone la linterna en lo alto del último piso. Solo trabaja si cambia el número.
        private void ApplyFloors(int floors)
        {
            if (floors == _applied)
            {
                return;
            }
            _applied = floors;
            LighthouseFloorLevel top = null;
            foreach (var level in levels)
            {
                if (level == null)
                {
                    continue;
                }
                var built = level.floor <= floors;
                if (level.root != null && level.root.activeSelf != built)
                {
                    level.root.SetActive(built);
                }
                if (level.replaces != null)
                {
                    foreach (var replaced in level.replaces)
                    {
                        if (replaced != null && replaced.activeSelf == built)
                        {
                            replaced.SetActive(!built);
                        }
                    }
                }
                var siteVisible = level.floor == floors + 1;
                if (level.buildSite != null && level.buildSite.activeSelf != siteVisible)
                {
                    level.buildSite.SetActive(siteVisible);
                }
                if (built && level.lanternAnchor != null && (top == null || level.floor > top.floor))
                {
                    top = level;
                }
            }
            PlaceLantern(top != null ? top.lanternAnchor : null);
        }

        private void PlaceLantern(Transform anchor)
        {
            if (lantern == null || !_lanternBaseCaptured)
            {
                return;
            }
            var parent = lantern.parent;
            if (anchor == null || parent == null)
            {
                lantern.localPosition = _lanternBaseLocalPosition;
                lantern.localRotation = _lanternBaseLocalRotation;
                return;
            }
            // Mismo faro: la pose relativa no depende del balanceo del instante en que se calcule
            lantern.localPosition = parent.InverseTransformPoint(anchor.position);
            lantern.localRotation = Quaternion.Inverse(parent.rotation) * anchor.rotation;
        }

        // ---------- Utilidades ----------

        private void Log(string what)
        {
            if (config == null || config.logChanges)
            {
                var tick = Runner != null ? Runner.Tick.Raw : -1;
                Debug.Log($"[Pisos][Host] {what} (tick {tick}). {Describe()}", this);
            }
        }

        public string Describe()
        {
            if (!IsReady)
            {
                return "(sin preparar)";
            }
            var lanternY = lantern != null ? lantern.localPosition.y : float.NaN;
            return $"Pisos {Floors}/{MaxFloor} · linterna a {lanternY:0.##} m (local)";
        }

        private string Peer => Runner != null && Runner.IsServer ? "Host" : "Client";

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Lighthouse/FloorsBuilder.cs).
        public void EditorSetup(LighthouseFloorsConfig newConfig, IEnumerable<LighthouseFloorLevel> newLevels,
                                Transform newLantern)
        {
            config = newConfig;
            levels = new List<LighthouseFloorLevel>(newLevels);
            lantern = newLantern;
        }

        private void Update()
        {
            FloorsDebug.PumpMppmCommands();
        }
#endif
    }
}
