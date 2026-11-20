using System.Text;
using FaroALaDeriva.Interaction;
using FaroALaDeriva.Inventory;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Punto de construcción de un piso del faro (F3-12): el montón de obra al pie de donde irá la escalera.
    // Con E (PlayerInteractor) pide al host construir el piso 'targetFloor'. No es un objeto de red: va como hijo del
    // faro (como CraftingStation) y LighthouseFloors lo apaga en todas las instancias cuando el piso ya existe.
    // El host valida y cobra en LighthouseFloors.HostTryBuild; el aviso vuelve solo al que construyó.
    public class FloorBuildSite : MonoBehaviour, IInteractable
    {
        [SerializeField] private LighthouseFloorsConfig config;

        [Tooltip("Piso que construye este punto (2 = Taller).")]
        [Min(2)] [SerializeField] private int targetFloor = 2;

        [Tooltip("Punto desde el que se mide el alcance (delante del montón, a la altura del pecho). Sin asignar: el propio objeto.")]
        [SerializeField] private Transform interactPoint;

        private readonly StringBuilder _sb = new StringBuilder();
        private string _prompt;
        private int _promptHash = int.MinValue;

        public int TargetFloor => targetFloor;
        public LighthouseFloorsConfig Config => config;

        public Vector3 InteractPoint => interactPoint != null ? interactPoint.position : transform.position;
        public float InteractRange => config != null ? config.interactRange : 2.5f;
        public float HostRange => InteractRange + (config != null ? config.hostRangeTolerance : 0.75f);

        // "Construir piso 2: Taller (Piedra 12/20 · Madera 15/15 · Fibra 0/10)" con lo que lleva el jugador local.
        public string InteractPrompt
        {
            get
            {
                var definition = config != null ? config.Get(targetFloor) : null;
                if (definition == null)
                {
                    return string.Empty;
                }
                var inventory = PlayerInventory.Local;
                var hash = 17;
                foreach (var cost in definition.cost)
                {
                    hash = hash * 31 + (inventory != null && inventory.IsReady ? inventory.Count(cost.item) : -1);
                }
                if (_prompt != null && hash == _promptHash)
                {
                    return _prompt;
                }
                _promptHash = hash;
                _sb.Clear();
                foreach (var cost in definition.cost)
                {
                    if (cost.item == null)
                    {
                        continue;
                    }
                    if (_sb.Length > 0)
                    {
                        _sb.Append(config.promptCostSeparator);
                    }
                    var have = inventory != null && inventory.IsReady ? inventory.Count(cost.item) : 0;
                    _sb.Append(SafeFormat(config.promptCostFormat, cost.item.DisplayName, have, cost.amount));
                }
                _prompt = SafeFormat(config.promptFormat, definition.displayName, targetFloor, _sb.ToString());
                return _prompt;
            }
        }

        // Solo mientras falta este piso y existe el de debajo.
        public bool CanInteract(PlayerInteractor interactor)
        {
            var floors = LighthouseFloors.Instance;
            return interactor != null && interactor.CanAct && floors != null && floors.IsReady
                   && floors.Floors == targetFloor - 1;
        }

        public void InteractHost(PlayerInteractor interactor)
        {
            var floors = LighthouseFloors.Instance;
            if (floors != null)
            {
                floors.HostTryBuild(interactor, this);
            }
        }

        // Nada local: el resultado llega del host (LighthouseFloors.OnLocalBuildResult).
        public void InteractLocal(PlayerInteractor interactor)
        {
        }

        private void OnEnable() => InteractableRegistry.Register(this);

        private void OnDisable() => InteractableRegistry.Unregister(this);

        private static string SafeFormat(string format, params object[] args)
        {
            if (string.IsNullOrEmpty(format))
            {
                return string.Empty;
            }
            try
            {
                return string.Format(format, args);
            }
            catch (System.FormatException)
            {
                return format;
            }
        }

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Lighthouse/FloorsBuilder.cs).
        public void EditorSetup(LighthouseFloorsConfig newConfig, int newTargetFloor, Transform newInteractPoint)
        {
            config = newConfig;
            targetFloor = Mathf.Max(2, newTargetFloor);
            interactPoint = newInteractPoint;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.9f, 0.45f, 0.23f, 0.5f);
            Gizmos.DrawWireSphere(InteractPoint, InteractRange);
        }
#endif
    }
}
