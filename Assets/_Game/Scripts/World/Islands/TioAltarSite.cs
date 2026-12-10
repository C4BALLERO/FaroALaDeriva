using UnityEngine;
using FaroALaDeriva.DayNight;
using FaroALaDeriva.Interaction;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Lighthouse;

namespace FaroALaDeriva.World.Islands
{
    // Sitio preparado del altar del Tío en la mina de la Zona 2 (F4-05, GDD: "mina en ruinas con el altar del Tío").
    // SIN lógica ni red: solo marca dónde va cada cosa para las tareas siguientes.
    //   F4-06 (@personajes): poner el prefab visual del Tío como hijo de TioAnchor (sentado en el banco, mirando a +Z
    //     local del ancla = hacia la boca de la mina) y apagar o borrar el placeholder (Placeholder).
    //   F4-12 (@ia): ofrendas y bendiciones. El collider del altar está en este mismo objeto: basta con añadir aquí un
    //     IInteractable (lo encuentra PlayerInteractor) y usar OfferingPoint como punto de uso. Estado en red en un
    //     NetworkObject de escena (como IslandChestNetState), no aquí: la isla es local y se rehace al cambiar de zona.
    // Se busca con GetComponentInChildren<TioAltarSite>() en las islas del campo (FixedIsland con IslandId Z2_MinaTio).
    [DisallowMultipleComponent]
    public class TioAltarSite : MonoBehaviour, IInteractable
    {
        [Tooltip("Id estable del altar (lo usarán ofrendas y guardado).")]
        [SerializeField] private string altarId = "Z2_MinaTio_Altar";
        [Tooltip("Ancla del Tío: sentado en el banco del altar, +Z hacia la boca de la mina.")]
        [SerializeField] private Transform tioAnchor;
        [Tooltip("Punto de uso de las ofrendas (sobre la mesa con el aguayo).")]
        [SerializeField] private Transform offeringPoint;
        [Tooltip("Luz de las velas (naranja, sin sombras). Parpadeo y efectos: @audio.")]
        [SerializeField] private Light candleLight;
        [Tooltip("Placeholder del Tío hasta F4-06 (se puede borrar al poner el modelo).")]
        [SerializeField] private GameObject placeholder;

        public string AltarId => altarId;
        public Transform TioAnchor => tioAnchor;
        public Transform OfferingPoint => offeringPoint;
        public Light CandleLight => candleLight;
        public GameObject Placeholder => placeholder;

        private const ushort Metal = 3;
        private const int OfferingCost = 2;
        public Vector3 InteractPoint => offeringPoint != null ? offeringPoint.position : transform.position;
        public float InteractRange => 2.5f;

        private static bool HoldingPick(PlayerInventory inventory)
        {
            var item = inventory.SelectedStack.ItemId;
            return item == 101 || item == 111;
        }

        public string InteractPrompt
        {
            get
            {
                var cycle = DayNightCycle.Instance;
                var faro = LighthouseState.Instance;
                if (cycle == null || !cycle.IsReady || faro == null || !faro.IsReady) return "Altar del Tío";
                if (faro.TioPactDay == cycle.NightNumber) return "Bendición del Tío · esta noche se consume un 25 % menos de aceite";
                if (faro.TioPactDay == -cycle.NightNumber) return "El Tío está furioso · esta noche se consume un 25 % más de aceite";
                if (cycle.IsNight) return "El Tío espera hasta el amanecer";
                var inventory = PlayerInventory.Local;
                if (inventory == null || !inventory.IsReady) return "Altar del Tío";
                if (HoldingPick(inventory)) return "Robar 1 metal con el pico · esta noche gastaréis un 25 % más de aceite";
                return $"Ofrendar 2 metales ({inventory.Count(Metal)}/2) · ahorrar un 25 % de aceite esta noche";
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => interactor != null && interactor.CanAct;
        private void OnEnable()
        {
            InteractableRegistry.Register(this);
            LighthouseState.OnTioPactConfirmed += PresentPact;
        }
        private void OnDisable()
        {
            InteractableRegistry.Unregister(this);
            LighthouseState.OnTioPactConfirmed -= PresentPact;
        }
        public void InteractLocal(PlayerInteractor interactor) { }

        public void InteractHost(PlayerInteractor interactor)
        {
            var cycle = DayNightCycle.Instance;
            var faro = LighthouseState.Instance;
            if (!CanInteract(interactor) || !interactor.HasStateAuthority || interactor.DistanceTo(this) > InteractRange
                || cycle == null || !cycle.IsReady || cycle.IsNight || faro == null || !faro.IsReady
                || !faro.HasStateAuthority || Mathf.Abs(faro.TioPactDay) == cycle.NightNumber) return;
            var inventory = interactor.GetComponent<PlayerInventory>();
            if (inventory == null || !inventory.IsReady) return;
            bool theft = HoldingPick(inventory);
            if (theft)
            {
                if (!inventory.HasSpaceFor(Metal, 1) || !inventory.TryAdd(Metal, 1, out _)) return;
            }
            else if (!inventory.TryRemove(Metal, OfferingCost)) return;
            faro.HostRecordTioPact(cycle.NightNumber, theft);
        }

        private AudioSource voice;
        private float candleBase, candlePulse;
        private bool blessing;
        private void Awake()
        {
            if (candleLight != null) candleBase = candleLight.intensity;
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 1;
            voice.minDistance = 3;
            voice.maxDistance = 20;
        }

        private void Update()
        {
            if (candlePulse > 0 && candleLight != null)
            {
                candlePulse = Mathf.Max(0, candlePulse - Time.deltaTime / .8f);
                float wave = blessing ? Mathf.Sin(Mathf.PI * candlePulse) :
                    Mathf.Abs(Mathf.Sin(2 * Mathf.PI * candlePulse)) * candlePulse;
                candleLight.intensity = candleBase * (1 + (blessing ? .7f : -.6f) * wave);
            }
        }

        private void PresentPact(bool theft)
        {
            blessing = !theft;
            candlePulse = 1;
            var animator = tioAnchor != null ? tioAnchor.GetComponentInChildren<Animator>() : null;
            if (animator != null) animator.SetTrigger(blessing ? "Bless" : "Angry");
            var cue = Resources.Load<AudioClip>(blessing ? "OfrendaTio" : "RoboTio");
            if (cue != null && AudioListener.volume > 0) voice.PlayOneShot(cue);
        }

#if UNITY_EDITOR
        // Solo para el builder (ArtSource/Environment/Islands/FixedIslandsZona2Builder.cs).
        public void EditorSetup(string id, Transform anchor, Transform offering, Light light, GameObject tioPlaceholder)
        {
            altarId = id;
            tioAnchor = anchor;
            offeringPoint = offering;
            candleLight = light;
            placeholder = tioPlaceholder;
        }

        private void OnDrawGizmos()
        {
            if (tioAnchor != null)
            {
                Gizmos.color = new Color(0.9f, 0.4f, 0.25f);
                Gizmos.DrawWireCube(tioAnchor.position + Vector3.up * 0.8f, new Vector3(0.9f, 1.6f, 0.7f));
                Gizmos.DrawLine(tioAnchor.position + Vector3.up * 0.8f, tioAnchor.position + Vector3.up * 0.8f + tioAnchor.forward);
            }
            if (offeringPoint != null)
            {
                Gizmos.color = new Color(1f, 0.55f, 0.25f);
                Gizmos.DrawWireSphere(offeringPoint.position, 0.15f);
            }
        }
#endif
    }
}
