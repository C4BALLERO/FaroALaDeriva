using FaroALaDeriva.Items;
using UnityEngine;

namespace FaroALaDeriva.Gathering
{
    // Datos de diseño de una herramienta de recolección (F2-07, GDD §2: hacha, pico y red; niveles madera, metal
    // y cristal). El item de inventario es un ItemData de categoría Tool; este asset lo enlaza con su tipo y nivel.
    // GatheringConfig.tools lista las herramientas que existen. Item, velocidad del clip y modelo en la mano vienen
    // de EquippableData (compartido con WeaponData).
    // Una herramienta no es un arma: su clic va siempre a la recolección y no daña a los ecos.
    // Lo que da cada golpe lo decide el nodo (ResourceNodeData): con la herramienta de su tipo y nivel suficiente,
    // AmountPerHit; si no, como a mano (BareHandAmountPerHit).
    [CreateAssetMenu(fileName = "ToolData", menuName = "Faro a la Deriva/Gathering/Tool Data")]
    public class ToolData : EquippableData
    {
        public const int MinTier = 1;
        public const int MaxTier = 3;

        [Header("Herramienta")]
        [Tooltip("Tipo: hacha (árboles), pico (rocas) o red (restos flotantes).")]
        public ToolType toolType = ToolType.Axe;

        [Tooltip("Nivel: 1 madera, 2 metal, 3 cristal. El nodo pide un nivel mínimo (ResourceNodeData.MinToolTier).")]
        [Range(MinTier, MaxTier)] public int tier = MinTier;

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (item != null && item.Category != ItemCategory.Tool)
            {
                Debug.LogWarning($"[Recolección] {name}: el item '{item.name}' no es de categoría Tool.", this);
            }
            if (toolType == ToolType.None)
            {
                Debug.LogWarning($"[Recolección] {name}: toolType es None (no sirve para ningún nodo).", this);
            }
        }
#endif
    }
}
