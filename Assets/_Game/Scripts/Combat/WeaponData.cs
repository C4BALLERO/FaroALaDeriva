using FaroALaDeriva.Items;
using FaroALaDeriva.Player;
using UnityEngine;

namespace FaroALaDeriva.Combat
{
    // Datos de diseño de un arma cuerpo a cuerpo (F3-07). El item de inventario es un ItemData de categoría Weapon;
    // este asset lo enlaza con sus números de combate. CombatConfig.weapons lista las armas que existen.
    // Forma del golpe: sector horizontal delante del cuerpo del guardafaros (alcance + arco), medido desde sus pies
    // y con una tolerancia vertical común (CombatConfig.verticalReach).
    [CreateAssetMenu(fileName = "WeaponData", menuName = "Faro a la Deriva/Combat/Weapon Data")]
    public class WeaponData : ScriptableObject
    {
        [Header("Item")]
        [Tooltip("Item de inventario de esta arma (categoría Weapon, pila 1). Seleccionarlo en la barra rápida la equipa.")]
        public ItemData item;

        [Header("Daño")]
        [Tooltip("Daño por golpe a cada eco alcanzado.")]
        [Min(0f)] public float damage = 12f;

        [Tooltip("Multiplicador del daño a ecos dentro de una luz (haz del faro, F3-01). GDD §5: doble.")]
        [Min(1f)] public float beamDamageMultiplier = 2f;

        [Tooltip("Ecos máximos alcanzados por un golpe (los más cercanos primero). Cada eco recibe como mucho un impacto por golpe.")]
        [Min(1)] public int maxTargets = 3;

        [Header("Forma del golpe")]
        [Tooltip("Alcance horizontal (m) desde el centro del guardafaros hasta el borde del eco.")]
        [Min(0.1f)] public float range = 1.8f;

        [Tooltip("Ancho del arco del golpe (grados, total), centrado en el frente del cuerpo.")]
        [Range(5f, 360f)] public float arcDegrees = 100f;

        [Header("Ritmo")]
        [Tooltip("Segundos mínimos entre dos golpes (cadencia). Nunca menos que el momento del impacto.")]
        [Min(0.1f)] public float cooldown = 0.6f;

        [Tooltip("Velocidad del clip de golpe (parámetro AttackSpeed). El impacto llega a " +
                 "PlayerAnimator.AttackImpactSeconds / attackSpeed segundos del inicio.")]
        [Range(0.25f, 3f)] public float attackSpeed = 1.2f;

        [Header("Efecto en el eco (opcional)")]
        [Tooltip("Empuje horizontal (m/s) que aleja al eco del guardafaros si sobrevive. 0 = sin empuje.")]
        [Min(0f)] public float knockbackSpeed = 0f;

        [Tooltip("Aturdimiento (s) si sobrevive. 0 = sin aturdir (solo el frenazo breve de EnemyData.hitStaggerDuration).")]
        [Min(0f)] public float stunSeconds = 0f;

        [Header("Recolección")]
        [Tooltip("Con esta arma en la mano, si no hay ningún eco cerca y hay un nodo de recurso delante, el clic " +
                 "recolecta a mano en vez de atacar (un solo golpe por clic).")]
        public bool gathersByHand = true;

        [Header("Visual (local)")]
        [Tooltip("Modelo que se cuelga del Hand_R_Socket (origen = empuñadura, +Z = punta). Sin lógica ni colliders.")]
        public GameObject visualPrefab;

        [Tooltip("Ajuste fino de la posición local respecto al socket (m).")]
        public Vector3 holdPosition = Vector3.zero;

        [Tooltip("Ajuste fino de la rotación local respecto al socket (grados).")]
        public Vector3 holdEuler = Vector3.zero;

        public ushort ItemId => item != null ? item.Id : ItemStack.EmptyId;
        public string DisplayName => item != null ? item.DisplayName : name;

        // Segundos desde el inicio del golpe hasta el impacto (mismo momento que el clip a esta velocidad).
        public float ImpactDelay => PlayerAnimator.AttackImpactSeconds / Mathf.Max(0.1f, attackSpeed);

        // Cadencia real: un golpe nuevo nunca empieza antes del impacto del anterior.
        public float EffectiveCooldown => Mathf.Max(cooldown, ImpactDelay);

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
