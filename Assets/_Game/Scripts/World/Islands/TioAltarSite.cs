using UnityEngine;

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
    public class TioAltarSite : MonoBehaviour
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
