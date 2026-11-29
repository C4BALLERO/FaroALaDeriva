using UnityEngine;

namespace FaroALaDeriva.World.ResourceNodes
{
    // Datos de colocación de los nodos de recurso (F2-05). Distancias en metros; el faro está en el origen.
    // Cambiar valores cambia la colocación de TODAS las instancias por igual (el asset va en la build);
    // lo único que viaja por red es la semilla de las islas.
    [CreateAssetMenu(fileName = "ResourceNodeLayout", menuName = "Faro a la Deriva/World/Resource Node Layout")]
    public class ResourceNodeLayout : ScriptableObject
    {
        [Header("Prefabs (con ResourceNodeView)")]
        [Tooltip("Árboles para suelo de arena (orilla baja). Se elige por altura del marcador.")]
        public ResourceNodeView[] sandTreePrefabs;
        [Tooltip("Árboles para la zona de vegetación (más alta).")]
        public ResourceNodeView[] vegetationTreePrefabs;
        public ResourceNodeView[] rockPrefabs;
        public ResourceNodeView[] debrisPrefabs;

        [Header("Islas (sobre los marcadores Resource)")]
        [Tooltip("Probabilidad de árbol (si no, roca) en cada marcador a partir del tercero.")]
        [Range(0f, 1f)] public float treeChance = 0.55f;
        [Tooltip("Con 2 o más marcadores, la isla tiene al menos un árbol y una roca.")]
        public bool ensureTreeAndRock = true;
        [Header("Metal (F4-04, solo Zona 2: decisión Metal solo en la Zona 2)")]
        [Tooltip("Vetas de metal. Vacío = sin metal (Zona 1).")]
        public ResourceNodeView[] metalPrefabs = new ResourceNodeView[0];
        [Tooltip("Probabilidad de veta de metal en los marcadores que no son árbol (sale de la misma tirada que árbol/roca).")]
        [Range(0f, 1f)] public float metalChance;
        [Tooltip("Con 2 o más marcadores, el segundo de cada isla es una veta de metal (en vez de la roca asegurada).")]
        public bool ensureMetal;

        [Tooltip("Escala aleatoria uniforme (min, max).")]
        public Vector2 scaleRange = new Vector2(0.9f, 1.1f);
        [Tooltip("Cuánto se hunde el pivote en el suelo (m): que no flote en las pendientes.")]
        [Min(0f)] public float groundSink = 0.12f;

        [Header("Restos flotantes en el mar")]
        public Vector2Int floatingDebrisCount = new Vector2Int(4, 8);
        [Tooltip("De estos, cuántos van cerca del faro (alcanzables nadando desde la rampa sin pasar por islas).")]
        [Min(0)] public int debrisNearLighthouse = 2;
        [Tooltip("Distancia al centro del faro de los restos cercanos (min, max).")]
        public Vector2 nearLighthouseDistance = new Vector2(16f, 24f);
        [Tooltip("Distancia al centro del faro del resto (min, max).")]
        public Vector2 debrisDistance = new Vector2(16f, 40f);
        [Tooltip("Separación mínima entre restos.")]
        [Min(0f)] public float debrisMinSpacing = 6f;
        [Tooltip("Distancia mínima a la orilla de cualquier isla (sobre la playa sumergida el agua ya cubre > 1 m).")]
        [Min(0f)] public float debrisShoreClearance = 2.5f;
        [Tooltip("Nado máximo (m) desde la rampa del faro o desde la orilla de una isla hasta el resto.")]
        [Min(1f)] public float debrisMaxSwim = 22f;
        [Min(1)] public int debrisPlacementAttempts = 80;

        [Header("Solo editor")]
        [Tooltip("Escribe en consola la semilla, el número de nodos y el hash (para comparar host y cliente).")]
        public bool logPlacement = true;
    }
}
