using FaroALaDeriva.Interaction;
using UnityEngine;

namespace FaroALaDeriva.World.Chests
{
    // Cofre de botín de una isla especial fija (F3-11). No es el SharedChest del faro: no guarda nada del jugador;
    // trae un botín de la zona que el host tira la primera vez que alguien lo abre con E y que da una sola vez por
    // partida (lo que no quepa en el inventario se queda dentro para la siguiente E, de quien sea).
    // Objeto local del prefab de la isla (sin NetworkObject): su estado de red vive en IslandChestNetState
    // (NetworkObject de escena de IslandField), indexado por ChestId. Todas las instancias ven la tapa igual.
    [DisallowMultipleComponent]
    public class IslandChest : MonoBehaviour, IInteractable
    {
        [SerializeField] private IslandChestLoot loot;

        [Tooltip("Aviso \"[E] ...\" con el cofre cerrado.")]
        [SerializeField] private string displayName = "Cofre de la isla";
        [Tooltip("Aviso \"[E] ...\" si quedó botín dentro (no cupo en un inventario).")]
        [SerializeField] private string leftoversPrompt = "Cofre de la isla (queda botín)";

        [Tooltip("Punto desde el que se mide el alcance (delante del cofre). Sin asignar: el propio objeto.")]
        [SerializeField] private Transform interactPoint;
        [Min(0.5f)] [SerializeField] private float interactRange = 2.2f;

        [Tooltip("Tapa (bisagra en el canto trasero, gira en X local).")]
        [SerializeField] private Transform lid;
        [SerializeField] private float lidOpenAngle = -105f;
        [Tooltip("Grados por segundo al abrirse (solo visual).")]
        [SerializeField] private float lidSpeed = 240f;

        // Asignado por IslandChestNetState al generarse las islas (-1 = sin enlazar). Igual en todas las instancias.
        public int ChestId { get; private set; } = -1;
        public IslandChestLoot Loot => loot;
        public string DisplayName => displayName;
        public IslandChestState State => _state != null ? _state.GetState(ChestId) : IslandChestState.Closed;

        private IslandChestNetState _state;
        private Quaternion _lidClosed;
        private float _lidAngle;
        private bool _lidCached;

        // ---------- IInteractable ----------

        public string InteractPrompt => State == IslandChestState.Open ? leftoversPrompt : displayName;
        public Vector3 InteractPoint => interactPoint != null ? interactPoint.position : transform.position;
        public float InteractRange => interactRange;

        public bool CanInteract(PlayerInteractor interactor)
        {
            return interactor != null && interactor.CanAct && _state != null && _state.IsReadyFor(ChestId)
                   && State != IslandChestState.Empty;
        }

        public void InteractHost(PlayerInteractor interactor)
        {
            if (_state != null)
            {
                _state.HostTake(this, interactor);
            }
        }

        // Nada local: el resultado llega del host (IslandChestNetState.OnLocalChestResult).
        public void InteractLocal(PlayerInteractor interactor)
        {
        }

        // ---------- Enlace con el estado de red ----------

        internal void Bind(IslandChestNetState state, int chestId)
        {
            _state = state;
            ChestId = chestId;
        }

        internal void Unbind(IslandChestNetState state)
        {
            if (_state == state)
            {
                _state = null;
                ChestId = -1;
            }
        }

        private void OnEnable()
        {
            InteractableRegistry.Register(this);
        }

        private void OnDisable()
        {
            InteractableRegistry.Unregister(this);
        }

        // ---------- Visual (local) ----------

        private void Update()
        {
            if (lid == null)
            {
                return;
            }
            if (!_lidCached)
            {
                _lidClosed = lid.localRotation;
                _lidCached = true;
            }
            var target = State == IslandChestState.Closed ? 0f : lidOpenAngle;
            if (Mathf.Approximately(_lidAngle, target))
            {
                return;
            }
            _lidAngle = Mathf.MoveTowards(_lidAngle, target, lidSpeed * Time.deltaTime);
            lid.localRotation = _lidClosed * Quaternion.Euler(_lidAngle, 0f, 0f);
        }

#if UNITY_EDITOR
        // Solo para el builder de islas fijas.
        public void EditorSetup(IslandChestLoot table, string prompt, string leftovers, Transform point, Transform lidTransform)
        {
            loot = table;
            displayName = prompt;
            leftoversPrompt = leftovers;
            interactPoint = point;
            lid = lidTransform;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.5f, 0.2f, 0.4f);
            Gizmos.DrawWireSphere(InteractPoint, interactRange);
        }
#endif
    }
}
