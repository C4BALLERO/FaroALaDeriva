using System;
using System.Text;
using FaroALaDeriva.Interaction;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Lighthouse;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Boat
{
    // Amarre del bote en el faro (F3-10). Va en Faro_Placeholder (NetworkObject de escena, junto a LighthouseFloat).
    // - Al empezar la partida el host bota un bote atado al faro (Runner.Spawn), en el punto del amarre.
    // - Reponer: con E en el punto del amarre de la cubierta se bota un bote nuevo pagando BoatConfig.buildCost
    //   (Madera), solo si no hay ya un bote junto al amarre. Con el máximo de botes en el mar, el más lejano sin
    //   nadie dentro se pierde (se lo lleva la corriente). No es una receta de la mesa: el bote no es un item.
    // La pose del amarre es hija del faro: se calcula con la pose del faro en el tick (LighthouseFloat).
    // F4-02: un bote vacío junto al amarre va atado y sigue al faro cuando navega (RowBoat.FollowMooring).
    [RequireComponent(typeof(LighthouseFloat))]
    public class BoatDock : NetworkBehaviour, IInteractable
    {
        [SerializeField] private BoatConfig config;
        [SerializeField] private NetworkObject boatPrefab;
        [Tooltip("Hijo del faro, en el agua junto al casco: dónde queda el bote atado (eje Z = proa).")]
        [SerializeField] private Transform mooringPoint;
        [Tooltip("Hijo del faro, en la cubierta junto al borde, a la altura del pecho: dónde se pulsa E para botar.")]
        [SerializeField] private Transform interactPoint;

        // El host ya botó el bote inicial (no se repite al repetir la noche).
        [Networked] public NetworkBool InitialBoatSpawned { get; private set; }
        // Botes botados con E (sube en cada uno: audio, avisos).
        [Networked] public int BuildCount { get; private set; }

        public static BoatDock Instance { get; private set; }

        // Solo en la instancia del jugador que intentó botar (RPC dirigida del host): HUD, audio local.
        public static event Action<BoatBuildNotice> OnLocalBuildResult;

        public bool IsReady => Object != null && Object.IsValid;
        public BoatConfig Config => config;
        public LighthouseFloat Floater => _floater;

        private LighthouseFloat _floater;
        private Pose _mooringLocal;
        private string _costText;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            OnLocalBuildResult = null;
        }

        private void Awake()
        {
            _floater = GetComponent<LighthouseFloat>();
            if (mooringPoint != null)
            {
                _mooringLocal = new Pose(transform.InverseTransformPoint(mooringPoint.position),
                    Quaternion.Inverse(transform.rotation) * mooringPoint.rotation);
            }
        }

        public override void Spawned()
        {
            Instance = this;
            if (config == null || boatPrefab == null || mooringPoint == null)
            {
                Debug.LogError("[Amarre] Faltan BoatConfig, prefab del bote o punto de amarre (ejecuta BoatBuilder).", this);
            }
            InteractableRegistry.Register(this);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            InteractableRegistry.Unregister(this);
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || InitialBoatSpawned || config == null || boatPrefab == null)
            {
                return;
            }
            InitialBoatSpawned = true;
            SpawnBoatAtMooring("bote inicial");
        }

        // Pose del bote atado en un tick (rumbo solo en yaw; la altura la pone el propio bote).
        public Pose MooringPoseAtTick(int tick)
        {
            var faro = _floater.EvaluatePoseAtTick(tick);
            var position = faro.position + faro.rotation * _mooringLocal.position;
            var yaw = (faro.rotation * _mooringLocal.rotation).eulerAngles.y;
            return new Pose(position, Quaternion.Euler(0f, yaw, 0f));
        }

        private RowBoat SpawnBoatAtMooring(string reason)
        {
            var pose = MooringPoseAtTick(Runner.Tick);
            var spawned = Runner.Spawn(boatPrefab, pose.position, pose.rotation);
            var boat = spawned != null ? spawned.GetComponent<RowBoat>() : null;
            Log(boat != null ? $"{reason}: bote en {pose.position:F2}" : $"{reason}: no se pudo crear el bote");
            return boat;
        }

        // ¿Hay algún bote a menos de dockFreeRadius del amarre (en el plano)?
        public bool IsBoatAtMooring()
        {
            if (mooringPoint == null || config == null)
            {
                return true;
            }
            var m = mooringPoint.position;
            var radius2 = config.dockFreeRadius * config.dockFreeRadius;
            foreach (var boat in RowBoat.All)
            {
                if (boat == null || !boat.IsReady)
                {
                    continue;
                }
                var p = boat.transform.position;
                var dx = p.x - m.x;
                var dz = p.z - m.z;
                if (dx * dx + dz * dz <= radius2)
                {
                    return true;
                }
            }
            return false;
        }

        // ---------- Interacción (E) ----------

        public string InteractPrompt => config != null ? string.Format(config.promptBuildFormat, CostText()) : string.Empty;

        public Vector3 InteractPoint => interactPoint != null ? interactPoint.position : transform.position;

        public float InteractRange => config != null ? config.dockInteractRange : 2.5f;

        // Solo aparece cuando no hay bote junto al amarre.
        public bool CanInteract(PlayerInteractor interactor) =>
            IsReady && config != null && interactor != null && interactor.CanAct && !IsBoatAtMooring();

        public void InteractHost(PlayerInteractor interactor) => HostBuild(interactor);

        // Nada local: el resultado llega del host (OnLocalBuildResult).
        public void InteractLocal(PlayerInteractor interactor)
        {
        }

        // Host: paga el coste y bota un bote nuevo atado al faro. También la usa BoatDebug.
        internal BoatBuildResult HostBuild(PlayerInteractor player)
        {
            if (!IsReady || !HasStateAuthority || player == null || !player.IsReady)
            {
                return BoatBuildResult.NotReady;
            }
            var inventory = player.GetComponent<PlayerInventory>();
            if (config == null || boatPrefab == null || inventory == null || !inventory.IsReady)
            {
                return Finish(player, BoatBuildResult.NotReady, 0);
            }
            if (!player.CanAct)
            {
                return Finish(player, BoatBuildResult.Soul, 0);
            }
            var distance = player.DistanceTo(this);
            if (distance > InteractRange + config.boardRangeTolerance)
            {
                return Finish(player, BoatBuildResult.TooFar, 0);
            }
            if (IsBoatAtMooring())
            {
                return Finish(player, BoatBuildResult.Blocked, 0);
            }
            foreach (var cost in config.buildCost)
            {
                if (cost.item != null && inventory.Count(cost.item) < cost.amount)
                {
                    return Finish(player, BoatBuildResult.NoMaterials, 0);
                }
            }

            // Con el máximo de botes, se pierde el más lejano sin nadie dentro.
            var replaced = 0;
            if (RowBoat.All.Count >= config.maxBoats)
            {
                var victim = FarthestEmptyBoat();
                if (victim == null)
                {
                    return Finish(player, BoatBuildResult.AllInUse, 0);
                }
                Log($"se pierde {victim.name} a {Vector3.Distance(victim.transform.position, transform.position):0} m");
                Runner.Despawn(victim.Object);
                replaced = 1;
            }

            foreach (var cost in config.buildCost)
            {
                if (cost.item != null && !inventory.TryRemove(cost.item, cost.amount))
                {
                    return Finish(player, BoatBuildResult.NoMaterials, replaced); // no debería pasar: se contó antes
                }
            }
            if (SpawnBoatAtMooring($"{player.Object.InputAuthority} bota un bote") == null)
            {
                return Finish(player, BoatBuildResult.NotReady, replaced);
            }
            BuildCount++;
            return Finish(player, BoatBuildResult.Built, replaced);
        }

        private RowBoat FarthestEmptyBoat()
        {
            RowBoat best = null;
            var bestDistance = -1f;
            foreach (var boat in RowBoat.All)
            {
                if (boat == null || !boat.IsReady || boat.IsOccupied)
                {
                    continue;
                }
                var d = (boat.transform.position - transform.position).sqrMagnitude;
                if (d > bestDistance)
                {
                    best = boat;
                    bestDistance = d;
                }
            }
            return best;
        }

        private BoatBuildResult Finish(PlayerInteractor player, BoatBuildResult result, int replaced)
        {
            var who = player.Object.InputAuthority;
            Log($"{who} bota un bote: {result}" + (replaced > 0 ? $" (se perdió {replaced})" : string.Empty));
            RPC_BuildResult(who, (byte)result, (byte)replaced);
            return result;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All, Channel = RpcChannel.Reliable)]
        private void RPC_BuildResult([RpcTarget] PlayerRef player, byte result, byte replaced)
        {
            var notice = new BoatBuildNotice((BoatBuildResult)result, replaced);
            Debug.Log($"[Amarre][Local] resultado: {notice}");
            OnLocalBuildResult?.Invoke(notice);
        }

        // "10 Madera" (o "10 Madera + 2 Fibra").
        public string CostText()
        {
            if (_costText != null || config == null)
            {
                return _costText ?? string.Empty;
            }
            var sb = new StringBuilder();
            foreach (var cost in config.buildCost)
            {
                if (cost.item == null)
                {
                    continue;
                }
                if (sb.Length > 0)
                {
                    sb.Append(" + ");
                }
                sb.Append(cost.amount).Append(' ').Append(cost.item.DisplayName);
            }
            _costText = sb.ToString();
            return _costText;
        }

        private void Log(string what)
        {
            if (config == null || config.logBoat)
            {
                Debug.Log($"[Amarre] {what} (tick {(Runner != null ? Runner.Tick.Raw : -1)}).", this);
            }
        }

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Boat/BoatBuilder.cs).
        public void EditorSetup(BoatConfig newConfig, NetworkObject newBoatPrefab, Transform newMooringPoint,
                                Transform newInteractPoint)
        {
            config = newConfig;
            boatPrefab = newBoatPrefab;
            mooringPoint = newMooringPoint;
            interactPoint = newInteractPoint;
        }
#endif
    }
}
