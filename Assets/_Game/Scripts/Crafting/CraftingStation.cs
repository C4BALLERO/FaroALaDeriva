using System.Collections.Generic;
using FaroALaDeriva.Interaction;
using UnityEngine;

namespace FaroALaDeriva.Crafting
{
    // Mesa de crafteo colocada en un piso del faro (F2-08; GDD §3 y §4: la mesa de trabajo está en el piso 1).
    // No es un objeto de red: va como hijo del faro (Faro_Placeholder, objeto de red de escena) y se mueve con él
    // en todas las instancias. El host mide la distancia a InteractPoint en su simulación al validar cada petición.
    // Con E (PlayerInteractor) abre o cierra en local el panel de crafteo del jugador (PlayerCrafting).
    public class CraftingStation : MonoBehaviour, IInteractable
    {
        [SerializeField] private CraftingConfig config;
        [SerializeField] private CraftingStationType stationType = CraftingStationType.Workbench;

        [Tooltip("Piso del faro en el que está (1 = Base).")]
        [Min(1)] [SerializeField] private int floor = 1;

        [Tooltip("Nombre visible (aviso \"[E] ...\" y título del panel).")]
        [SerializeField] private string displayName = "Mesa de trabajo";

        [Tooltip("Punto desde el que se mide el alcance (delante de la mesa, a la altura del pecho). " +
                 "Sin asignar: el propio objeto.")]
        [SerializeField] private Transform interactPoint;

        private static readonly List<CraftingStation> s_all = new List<CraftingStation>();

        // Mesas activas en esta instancia (el host las recorre al validar).
        public static IReadOnlyList<CraftingStation> All => s_all;

        public CraftingStationType StationType => stationType;
        public int Floor => floor;
        public string DisplayName => displayName;

        public string InteractPrompt => displayName;
        public Vector3 InteractPoint => interactPoint != null ? interactPoint.position : transform.position;
        public float InteractRange => config != null ? config.stationInteractRange : 2.5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => s_all.Clear();

        private void OnEnable()
        {
            if (!s_all.Contains(this))
            {
                s_all.Add(this);
            }
            InteractableRegistry.Register(this);
        }

        private void OnDisable()
        {
            s_all.Remove(this);
            InteractableRegistry.Unregister(this);
        }

        public bool CanInteract(PlayerInteractor interactor) => interactor != null && interactor.CanAct;

        // El crafteo se valida en cada petición (PlayerCrafting.RequestCraft): abrir la mesa no cambia estado de red.
        public void InteractHost(PlayerInteractor interactor)
        {
        }

        public void InteractLocal(PlayerInteractor interactor)
        {
            var crafting = interactor != null ? interactor.GetComponent<PlayerCrafting>() : null;
            if (crafting != null)
            {
                crafting.ToggleStationLocal(this);
            }
        }

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Crafting/CraftingBuilder.cs).
        public void EditorSetup(CraftingConfig newConfig, CraftingStationType newType, int newFloor, string newName,
                                Transform newInteractPoint)
        {
            config = newConfig;
            stationType = newType;
            floor = Mathf.Max(1, newFloor);
            displayName = newName;
            interactPoint = newInteractPoint;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.5f);
            Gizmos.DrawWireSphere(InteractPoint, InteractRange);
        }
#endif
    }
}
