using FaroALaDeriva.Items;
using UnityEngine;

namespace FaroALaDeriva.World.ResourceNodes
{
    // Datos de diseño de un tipo de nodo de recurso (F2-05). Solo datos: la recolección en red,
    // el agotado y la regeneración los hace F2-06; las herramientas, F2-07.
    [CreateAssetMenu(fileName = "ResourceNodeData", menuName = "Faro a la Deriva/World/Resource Node Data")]
    public class ResourceNodeData : ScriptableObject
    {
        [Header("Identidad")]
        [SerializeField] private ResourceNodeType nodeType = ResourceNodeType.Tree;
        [Tooltip("Nombre visible en español (avisos de la UI).")]
        [SerializeField] private string displayName = "Nodo";

        [Header("Recurso")]
        [Tooltip("Item que da cada golpe (ItemData de Assets/_Game/Data/Items).")]
        [SerializeField] private ItemData item;
        [Tooltip("Unidades del item por golpe con la herramienta adecuada.")]
        [Min(1)] [SerializeField] private int amountPerHit = 1;
        [Tooltip("Golpes hasta agotarse.")]
        [Min(1)] [SerializeField] private int hitsToDeplete = 3;

        [Header("Herramienta (dato para F2-07)")]
        [SerializeField] private ToolType requiredTool = ToolType.None;
        [Tooltip("Nivel mínimo de la herramienta (GDD §2: 1 madera, 2 metal, 3 cristal).")]
        [Range(1, 3)] [SerializeField] private int minToolTier = 1;
        [Tooltip("Unidades por golpe sin la herramienta (a mano). 0 = no se puede sin herramienta.")]
        [Min(0)] [SerializeField] private int bareHandAmountPerHit;

        [Header("Regeneración e interacción")]
        [Tooltip("Segundos de juego desde que se agota hasta que vuelve (el día dura 480 s).")]
        [Min(0f)] [SerializeField] private float regenSeconds = 240f;
        [Tooltip("Distancia máxima (m) del jugador al punto de golpe para interactuar.")]
        [Min(0.5f)] [SerializeField] private float interactRange = 2.5f;

        public ResourceNodeType NodeType => nodeType;
        public string DisplayName => displayName;
        public ItemData Item => item;
        public int AmountPerHit => amountPerHit;
        public int HitsToDeplete => hitsToDeplete;
        public ToolType RequiredTool => requiredTool;
        public int MinToolTier => minToolTier;
        public int BareHandAmountPerHit => bareHandAmountPerHit;
        public float RegenSeconds => regenSeconds;
        public float InteractRange => interactRange;
        // Total que da el nodo entero con la herramienta adecuada.
        public int TotalYield => amountPerHit * hitsToDeplete;

#if UNITY_EDITOR
        // Solo para el builder (ArtSource/Environment/ResourceNodes/ResourceNodesBuilder.cs).
        public void EditorSetup(ResourceNodeType type, string newName, ItemData newItem, int perHit, int hits,
            ToolType tool, int tier, int bareHand, float regen, float range)
        {
            nodeType = type;
            displayName = newName;
            item = newItem;
            amountPerHit = Mathf.Max(1, perHit);
            hitsToDeplete = Mathf.Max(1, hits);
            requiredTool = tool;
            minToolTier = Mathf.Clamp(tier, 1, 3);
            bareHandAmountPerHit = Mathf.Max(0, bareHand);
            regenSeconds = Mathf.Max(0f, regen);
            interactRange = Mathf.Max(0.5f, range);
        }

        private void OnValidate()
        {
            if (item == null)
            {
                Debug.LogWarning($"[Recursos] '{name}' no tiene ItemData asignado.", this);
            }
        }
#endif
    }
}
