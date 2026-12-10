using FaroALaDeriva.Items;
using UnityEngine;

namespace FaroALaDeriva.Combat
{
    // Datos de diseño de una ballesta (F4-10; GDD §5 "ballesta de cristal (a distancia)"). Dispara virotes de luz con el
    // clic (PlayerCombat). Cada disparo gasta Aceite de Luz: una unidad de fuelItem carga shotsPerFuel virotes (la carga
    // que sobra se guarda, como la de la linterna). CombatConfig.crossbows lista las que existen.
    // Disparo: lo resuelve el host al momento (sin proyectil de red): busca el eco más alineado con la mira (ViewYaw del
    // input) dentro de un cono horizontal estrecho y a cualquier altura hasta maxElevation (apuntado vertical
    // automático: el input no lleva inclinación), con línea de visión. Los clientes ven el virote por RPC.
    [CreateAssetMenu(fileName = "CrossbowData", menuName = "Faro a la Deriva/Combat/Crossbow Data")]
    public class CrossbowData : EquippableData
    {
        [Header("Munición")]
        [Tooltip("Item que gasta (Aceite de Luz).")]
        public ItemData fuelItem;

        [Tooltip("Virotes por cada unidad de fuelItem. Al disparar sin carga se paga una unidad.")]
        [Min(1)] public int shotsPerFuel = 3;

        [Header("Daño")]
        [Tooltip("Daño por virote.")]
        [Min(0f)] public float damage = 40f;

        [Tooltip("Multiplicador del daño a ecos dentro de una luz (haz, linterna, bengala).")]
        [Min(1f)] public float beamDamageMultiplier = 2f;

        [Tooltip("Empuje (m/s) que aleja al eco si sobrevive. 0 = sin empuje.")]
        [Min(0f)] public float knockbackSpeed = 2f;

        [Header("Alcance y puntería")]
        [Tooltip("Alcance (m) desde la ballesta hasta el borde del eco.")]
        [Min(1f)] public float range = 28f;

        [Tooltip("Ancho del cono de puntería (grados, total) alrededor de la mira, medido en horizontal.")]
        [Range(1f, 60f)] public float aimConeDegrees = 16f;

        [Tooltip("Elevación máxima (grados, arriba o abajo) a la que apunta sola (Bebedor en vuelo, ecos en la orilla).")]
        [Range(0f, 89f)] public float maxElevationDegrees = 65f;

        [Tooltip("Altura de la ballesta sobre los pies (m): origen del disparo.")]
        [Min(0f)] public float muzzleHeight = 1.35f;

        [Header("Ritmo")]
        [Tooltip("Segundos entre dos disparos (recarga).")]
        [Min(0.1f)] public float cooldown = 1.1f;

        [Header("Visual (local)")]
        [Tooltip("Virote que vuela del arma al impacto (sin lógica ni colliders; CrossbowBoltVisual).")]
        public GameObject boltVisualPrefab;

        [Tooltip("Velocidad del virote dibujado (m/s). El daño ya se aplicó al disparar.")]
        [Min(5f)] public float boltVisualSpeed = 70f;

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
