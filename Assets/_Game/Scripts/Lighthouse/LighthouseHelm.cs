using FaroALaDeriva.Interaction;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Rueda del timón en el piso 3 (F4-02). No es un objeto de red: va como hijo del faro dentro de Piso3_Timon (que
    // LighthouseFloors enciende al construir el piso 3), como FloorBuildSite y las mesas.
    // E (PlayerInteractor -> InteractHost en el host): toma el timón si está libre o lo suelta si ya lo lleva.
    // El estado (timonel, isla elegida, rumbo) es [Networked] en LighthouseNavigation; el aviso [E] lo muestra.
    public class LighthouseHelm : MonoBehaviour, IInteractable
    {
        [SerializeField] private LighthouseNavigationConfig config;

        [Tooltip("Pies del timonel (hijo del faro), eje Z hacia la rueda.")]
        [SerializeField] private Transform standPoint;

        [Tooltip("Centro de la rueda: desde aquí se mide el alcance.")]
        [SerializeField] private Transform interactPoint;

        // Timón activo (solo hay uno; null mientras el piso 3 no existe).
        public static LighthouseHelm Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        // Pose del timonel con el faro tal como está ahora (simulación: pose del tick; LateUpdate: pose dibujada).
        public Pose StandPose => standPoint != null
            ? new Pose(standPoint.position, standPoint.rotation)
            : new Pose(transform.position, transform.rotation);

        public Vector3 InteractPoint => interactPoint != null ? interactPoint.position : transform.position;

        public float InteractRange => config != null ? config.helmRange : 2.2f;

        public float HostRange => InteractRange + (config != null ? config.helmRangeTolerance : 0.75f);

        public string InteractPrompt
        {
            get
            {
                var navigation = LighthouseNavigation.Instance;
                if (config == null || navigation == null || !navigation.IsReady)
                {
                    return string.Empty;
                }
                var status = navigation.DescribeStatus();
                var local = PlayerHelmsman.Local;
                if (local != null && local.IsReady && local.AtHelm)
                {
                    var selected = navigation.SelectedDestination;
                    navigation.EstimateTrip(selected, out var distance, out var seconds);
                    return LighthouseNavigation.SafeFormat(config.promptHolding, navigation.DestinationName(selected),
                        distance, seconds, status);
                }
                return LighthouseNavigation.SafeFormat(navigation.HasHelmsman ? config.promptBusy : config.promptTake, status);
            }
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            var navigation = LighthouseNavigation.Instance;
            return interactor != null && interactor.CanAct && navigation != null && navigation.IsReady
                   && interactor.GetComponent<PlayerHelmsman>() != null;
        }

        public void InteractHost(PlayerInteractor interactor)
        {
            var navigation = LighthouseNavigation.Instance;
            var helmsman = interactor != null ? interactor.GetComponent<PlayerHelmsman>() : null;
            if (navigation == null || helmsman == null || !helmsman.IsReady)
            {
                return;
            }
            if (helmsman.AtHelm)
            {
                navigation.HostReleaseHelm(helmsman, "pulsa E");
                return;
            }
            var distance = interactor.DistanceTo(this);
            if (distance > HostRange)
            {
                Debug.Log($"[Timón] {interactor.Object.InputAuthority} demasiado lejos ({distance:0.00} m > {HostRange:0.00} m).", this);
                return;
            }
            navigation.HostTakeHelm(helmsman);
        }

        // Nada local: el timón es estado de red.
        public void InteractLocal(PlayerInteractor interactor)
        {
        }

        private void OnEnable()
        {
            Instance = this;
            InteractableRegistry.Register(this);
        }

        private void OnDisable()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            InteractableRegistry.Unregister(this);
        }

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Lighthouse/FloorsBuilder.cs).
        public void EditorSetup(LighthouseNavigationConfig newConfig, Transform newStandPoint, Transform newInteractPoint)
        {
            config = newConfig;
            standPoint = newStandPoint;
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
