using FaroALaDeriva.Items;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Traps
{
    // Tipo de trampa. Los valores se guardan en los assets y en la partida: no cambiar ni reordenar.
    public enum TrapKind : byte
    {
        Spikes = 0, // púas: daño a los ecos que las pisan
        Net = 1     // red: inmoviliza (aturde) a los ecos que la pisan
    }

    // Datos de diseño de una trampa de la cubierta del faro (F4-09). El item de inventario (pila > 1) se coloca con el
    // clic; el host hace Runner.Spawn de 'prefab' (DeckTrap). Todos los números de la trampa están aquí.
    [CreateAssetMenu(fileName = "TrapData", menuName = "Faro a la Deriva/Traps/Trap Data")]
    public class TrapData : ScriptableObject
    {
        [Header("Item y prefab")]
        [Tooltip("Item de inventario de la trampa (categoría Trap).")]
        public ItemData item;

        public TrapKind kind = TrapKind.Spikes;

        [Tooltip("Prefab de red (NetworkObject + DeckTrap) que el host crea al colocarla.")]
        public NetworkObject prefab;

        [Tooltip("Modelo sin lógica (el mismo que lleva el prefab como \"Visual\"). La previsualización lo pinta con el " +
                 "material de TrapConfig.previewValid / previewInvalid.")]
        public GameObject visualPrefab;

        [Header("Durabilidad")]
        [Tooltip("Usos hasta romperse. Púas: un uso por eco dañado en cada pinchazo. Red: un uso por cada vez que atrapa.")]
        [Min(1)] public int uses = 30;

        [Tooltip("Segundos que se ve rota antes de desaparecer (Runner.Despawn).")]
        [Min(0f)] public float breakSeconds = 0.6f;

        [Header("Contacto")]
        [Tooltip("Radio (m) del área que dispara la trampa, desde su centro, en el plano de la cubierta. Se le suma " +
                 "parte del cuerpo del eco (TrapConfig.bodyRadiusFactor).")]
        [Min(0.1f)] public float triggerRadius = 0.5f;

        [Header("Púas")]
        [Tooltip("Daño a cada eco que está encima en cada pinchazo.")]
        [Min(0f)] public float damage = 10f;

        [Tooltip("Segundos entre pinchazos mientras haya ecos encima. El primero es al pisarlas.")]
        [Min(0.1f)] public float pulseSeconds = 0.75f;

        [Tooltip("Multiplicador de daño si el eco está dentro de una luz (GDD: dentro del haz reciben el doble).")]
        [Min(1f)] public float beamDamageMultiplier = 2f;

        [Tooltip("Las púas en el borde de la cubierta pinchan a los Trepadores que asoman por la pared justo debajo.")]
        public bool hitsClimbers = true;

        [Header("Red")]
        [Tooltip("Segundos de aturdido (inmovilizado) de cada eco atrapado. Se escala con EnemyData.stunDurationScale " +
                 "(Ahogado ×0,5; jefes inmunes).")]
        [Min(0f)] public float stunSeconds = 3.5f;

        [Tooltip("Segundos que tarda en volver a atrapar tras soltar a los ecos (se cuenta desde que atrapa).")]
        [Min(0.1f)] public float rearmSeconds = 5f;

        [Header("Visual (local)")]
        [Tooltip("Color del anillo de la base cuando la trampa está nueva (legible de noche: con emisión).")]
        public Color ringColor = new Color(0.8f, 0.35f, 0.2f);

        public ushort ItemId => item != null ? item.Id : ItemStack.EmptyId;
        public string DisplayName => item != null ? item.DisplayName : name;
        public bool IsSpikes => kind == TrapKind.Spikes;
        public bool IsNet => kind == TrapKind.Net;

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (item != null && item.Category != ItemCategory.Trap)
            {
                Debug.LogWarning($"[Trampas] '{name}': el item {item.name} no es de categoría Trap.", this);
            }
        }
#endif
    }
}
