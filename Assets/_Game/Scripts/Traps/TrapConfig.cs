using System.Collections.Generic;
using FaroALaDeriva.Enemies;
using UnityEngine;

namespace FaroALaDeriva.Traps
{
    // Reglas comunes de las trampas de la cubierta (F4-09): rejilla, límite, alcance y contacto con los ecos.
    // Los números de cada trampa están en su TrapData. Lo referencian CombatConfig.traps y cada prefab DeckTrap.
    [CreateAssetMenu(fileName = "TrapConfig", menuName = "Faro a la Deriva/Traps/Trap Config")]
    public class TrapConfig : ScriptableObject
    {
        [Header("Trampas")]
        public TrapData[] traps = new TrapData[0];

        [Tooltip("Geometría de la cubierta (Assets/_Game/Data/Enemies/LighthouseDeckLayout.asset): altura, octógono " +
                 "de la barrera y obstáculos (torre, lámpara, mesa, cofre, escalera).")]
        public LighthouseDeckLayout deck;

        [Header("Rejilla de la cubierta (espacio local del faro)")]
        [Tooltip("Lado de cada casilla (m). Casilla (0,0) = centro del faro; x hacia +X local, z hacia +Z local.")]
        [Min(0.5f)] public float cellSize = 1f;

        [Tooltip("Medio ancho de una trampa (m): debe caber entera dentro de la barrera y fuera de los obstáculos.")]
        [Min(0.1f)] public float trapHalfSize = 0.45f;

        [Tooltip("Obstáculos de la cubierta que no están en LighthouseDeckLayout (los ecos no los esquivan, pero una trampa " +
                 "no debe quedar debajo): p. ej. el cabrestante del amarre del bote. Mismo formato (rumbo, distancia, radio).")]
        public List<DeckObstacle> extraObstacles = new List<DeckObstacle>();

        [Tooltip("Margen extra (m) con los obstáculos de la cubierta.")]
        [Min(0f)] public float obstacleMargin = 0.1f;

        [Tooltip("Trampas colocadas a la vez en todo el faro (todas las clases). Las que se rompen dejan hueco.")]
        [Min(1)] public int maxTraps = 12;

        [Header("Colocación")]
        [Tooltip("Distancia (m) delante del jugador, en la dirección de la cámara, de la casilla que se apunta.")]
        [Min(0f)] public float aimDistance = 1.6f;

        [Tooltip("Distancia máxima (m, en el plano) entre el jugador y el centro de la casilla. El host la comprueba.")]
        [Min(0.5f)] public float placeReach = 3f;

        [Tooltip("Altura de los pies del jugador respecto a la cubierta para estar \"sobre la cubierta\" (mín., máx.).")]
        public Vector2 playerDeckBand = new Vector2(-0.5f, 1f);

        [Header("Contacto con los ecos (host)")]
        [Tooltip("Altura del pivote del eco respecto a la cubierta para que la trampa lo toque (mín., máx.). Los que " +
                 "vuelan por encima (Bebedor de camino a la lámpara) o saltan el borde no la tocan.")]
        public Vector2 contactHeightBand = new Vector2(-0.35f, 0.6f);

        [Tooltip("Parte del radio del cuerpo del eco (EnemyData.hurtboxRadius) que se suma al radio de la trampa.")]
        [Range(0f, 1f)] public float bodyRadiusFactor = 0.5f;

        [Tooltip("Trepador en la pared: alcance extra (m) desde su punto del borde de la cubierta hasta el centro de " +
                 "unas púas.")]
        [Min(0f)] public float climberRimReach = 0.6f;

        [Tooltip("Trepador en la pared: altura mínima respecto a la cubierta para asomar por el borde (las púas lo pinchan).")]
        public float climberMinHeightAboveDeck = -0.3f;

        [Header("Previsualización (local)")]
        [Tooltip("Material translúcido de la previsualización en una casilla válida.")]
        public Material previewValid;

        [Tooltip("Material translúcido de la previsualización en una casilla no válida.")]
        public Material previewInvalid;

        [Header("Registro (consola)")]
        public bool logTraps = true;

        private Dictionary<ushort, TrapData> _byItemId;

        private void OnEnable() => _byItemId = null;

        // Trampa del item (null si el item no es una trampa).
        public bool TryGetTrap(ushort itemId, out TrapData trap)
        {
            trap = null;
            if (itemId == 0)
            {
                return false;
            }
            if (_byItemId == null)
            {
                _byItemId = new Dictionary<ushort, TrapData>();
                foreach (var t in traps)
                {
                    if (t != null && t.ItemId != 0 && !_byItemId.ContainsKey(t.ItemId))
                    {
                        _byItemId.Add(t.ItemId, t);
                    }
                }
            }
            return _byItemId.TryGetValue(itemId, out trap);
        }

        public TrapData GetTrap(ushort itemId) => TryGetTrap(itemId, out var trap) ? trap : null;

#if UNITY_EDITOR
        private void OnValidate()
        {
            _byItemId = null;
            if (contactHeightBand.y < contactHeightBand.x) contactHeightBand.y = contactHeightBand.x;
            if (playerDeckBand.y < playerDeckBand.x) playerDeckBand.y = playerDeckBand.x;
        }
#endif
    }
}
