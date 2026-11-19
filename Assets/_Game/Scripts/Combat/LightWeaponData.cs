using FaroALaDeriva.Items;
using UnityEngine;

namespace FaroALaDeriva.Combat
{
    // Datos de diseño de un arma de luz que se mantiene encendida (F3-08: linterna; GDD §5 "Armas de luz").
    // El item de inventario es un ItemData de categoría Weapon; este asset lo enlaza con sus números.
    // CombatConfig.lightWeapons lista las que existen. Item y modelo en la mano vienen de EquippableData.
    // Forma: cono horizontal delante del cuerpo del guardafaros (alcance + ángulo), medido desde sus pies, con una
    // tolerancia de altura respecto a originHeight. No hace daño: aturde a los ecos dentro (pulsos) y cuenta como
    // "dentro de una luz" para el ×2 de las armas cuerpo a cuerpo (LightBeamQuery).
    [CreateAssetMenu(fileName = "LightWeaponData", menuName = "Faro a la Deriva/Combat/Light Weapon Data")]
    public class LightWeaponData : EquippableData
    {
        [Header("Munición")]
        [Tooltip("Item que gasta (Aceite de Luz). Se quita 1 del inventario del jugador cada fuelSeconds encendida.")]
        public ItemData fuelItem;

        [Tooltip("Segundos de luz por cada unidad de fuelItem. Al encender sin carga se paga una unidad; lo que " +
                 "sobra al apagar se guarda para la próxima vez.")]
        [Min(0.5f)] public float fuelSeconds = 8f;

        [Header("Cono")]
        [Tooltip("Alcance horizontal (m) desde el centro del guardafaros hasta el borde del eco.")]
        [Min(0.5f)] public float range = 7f;

        [Tooltip("Ancho del cono (grados, total), centrado en el frente del cuerpo.")]
        [Range(5f, 120f)] public float coneAngle = 40f;

        [Tooltip("Altura (m) sobre los pies desde la que se mide la diferencia de altura (la linterna en la mano).")]
        [Min(0f)] public float originHeight = 1.2f;

        [Tooltip("Diferencia de altura máxima (m) entre originHeight y el centro del eco (Trepadores en la pared, " +
                 "ecos en la orilla).")]
        [Min(0.1f)] public float maxHeightDifference = 3f;

        [Header("Aturdido")]
        [Tooltip("Segundos entre dos pulsos de aturdido mientras está encendida (el primero sale al encender).")]
        [Min(0.05f)] public float pulseInterval = 0.2f;

        [Tooltip("Segundos que el eco sigue aturdido después de salir del cono o de apagarse la linterna.")]
        [Min(0f)] public float lingerSeconds = 1.5f;

        [Tooltip("Cuenta como 'dentro de una luz' para el ×2 de las armas cuerpo a cuerpo (LightBeamQuery).")]
        public bool countsAsLight = true;

        [Header("Visual (local)")]
        [Tooltip("Color del foco (style.md: luz de armas #FFD34D).")]
        public Color lightColor = new Color(1f, 0.827f, 0.302f, 1f);

        [Tooltip("Intensidad del foco (style.md: armas de luz 3–3,5).")]
        [Range(0f, 8f)] public float lightIntensity = 3.25f;

        [Tooltip("Material del cono visible (shader FaroALaDeriva/Haz de Luz). Sin él solo se ve el foco.")]
        public Material coneMaterial;

        [Tooltip("Inclinación hacia abajo del cono visible y del foco (grados).")]
        [Range(-30f, 45f)] public float visualPitch = 6f;

        [Tooltip("Alto del cono visible (grados). El cono de juego solo mide en horizontal.")]
        [Range(2f, 90f)] public float visualVerticalAngle = 24f;

        [Tooltip("Fracción del ancho que ocupa el núcleo más brillante del cono visible.")]
        [Range(0.1f, 1f)] public float visualCoreWidth = 0.45f;

        [Tooltip("Segundos del fundido al encender y apagar.")]
        [Min(0.01f)] public float fadeSeconds = 0.08f;

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (item != null && item.Category != ItemCategory.Weapon)
            {
                Debug.LogWarning($"[Combat] {name}: el item '{item.name}' no es de categoría Weapon.", this);
            }
        }
#endif
    }
}
