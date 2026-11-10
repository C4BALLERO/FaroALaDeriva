using UnityEngine;

namespace FaroALaDeriva.Items
{
    // Base común de lo que el guardafaros lleva en la mano al seleccionarlo en la barra rápida: armas
    // (WeaponData, F3-07) y herramientas (ToolData, F2-07). Enlaza el item de inventario con su modelo
    // (Hand_R_Socket) y la velocidad del clip de golpe. Los números propios (daño, tipo de herramienta...)
    // van en cada clase derivada.
    public abstract class EquippableData : ScriptableObject
    {
        [Header("Item")]
        [Tooltip("Item de inventario (pila 1). Seleccionarlo en la barra rápida lo equipa.")]
        public ItemData item;

        [Header("Golpe (animación)")]
        [Tooltip("Velocidad del clip de golpe (parámetro AttackSpeed). En las armas, el impacto llega a " +
                 "PlayerAnimator.AttackImpactSeconds / attackSpeed segundos del inicio.")]
        [Range(0.25f, 3f)] public float attackSpeed = 1f;

        [Header("Visual (local)")]
        [Tooltip("Modelo que se cuelga del Hand_R_Socket (origen = empuñadura, +Z = punta). Sin lógica ni colliders.")]
        public GameObject visualPrefab;

        [Tooltip("Ajuste fino de la posición local respecto al socket (m).")]
        public Vector3 holdPosition = Vector3.zero;

        [Tooltip("Ajuste fino de la rotación local respecto al socket (grados).")]
        public Vector3 holdEuler = Vector3.zero;

        public ushort ItemId => item != null ? item.Id : ItemStack.EmptyId;
        public string DisplayName => item != null ? item.DisplayName : name;
    }
}
