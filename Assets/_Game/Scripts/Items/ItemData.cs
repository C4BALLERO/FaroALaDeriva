using UnityEngine;

namespace FaroALaDeriva.Items
{
    // Datos de diseño de un tipo de item. En red y en el guardado solo viaja Id (ver ItemStack);
    // el asset se recupera con ItemDatabase.TryGet(id).
    [CreateAssetMenu(fileName = "ItemData", menuName = "Faro a la Deriva/Items/Item Data")]
    public class ItemData : ScriptableObject
    {
        [Header("Identidad")]
        [Tooltip("Id numérico estable y único (1..65535). 0 = espacio vacío. " +
                 "No cambiarlo ni reutilizarlo nunca: lo guardan el inventario en red y las partidas guardadas. " +
                 "Rangos: 1–99 recursos, 100–149 herramientas, 150–199 armas, 200–299 consumibles, 300–349 trampas.")]
        [SerializeField] private ushort id;

        [Tooltip("Nombre visible en español.")]
        [SerializeField] private string displayName = "Item";

        [Tooltip("Descripción breve para la UI.")]
        [TextArea(2, 4)]
        [SerializeField] private string description = string.Empty;

        [SerializeField] private ItemCategory category = ItemCategory.Resource;

        [Header("Inventario")]
        [Tooltip("Unidades máximas por espacio de inventario.")]
        [Min(1)]
        [SerializeField] private int maxStack = DefaultResourceStack;

        [Header("Visual (UI)")]
        [Tooltip("Icono del inventario. Puede quedar vacío: la UI pinta placeholderColor.")]
        [SerializeField] private Sprite icon;

        [Tooltip("Color de relleno cuando no hay icono.")]
        [SerializeField] private Color placeholderColor = Color.gray;

        // Pila por defecto de los recursos (GDD §2: se apilan hasta 50).
        public const int DefaultResourceStack = 50;

        public ushort Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public ItemCategory Category => category;
        public int MaxStack => maxStack;
        public Sprite Icon => icon;
        public Color PlaceholderColor => placeholderColor;

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Items/ItemsBuilder.cs).
        public void EditorSetup(ushort newId, string newName, string newDescription, ItemCategory newCategory,
                                int newMaxStack, Color newPlaceholderColor)
        {
            id = newId;
            displayName = newName;
            description = newDescription;
            category = newCategory;
            maxStack = Mathf.Clamp(newMaxStack, 1, ItemStack.MaxCount);
            placeholderColor = newPlaceholderColor;
        }

        private void OnValidate()
        {
            maxStack = Mathf.Clamp(maxStack, 1, ItemStack.MaxCount);
            if (id == ItemStack.EmptyId)
            {
                Debug.LogWarning($"[Items] '{name}' tiene id 0 (reservado para vacío). Asígnale un id único.", this);
            }
        }
#endif
    }
}
