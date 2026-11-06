using UnityEngine;

namespace FaroALaDeriva.World.Islands
{
    public enum IslandMarkerType
    {
        Resource,   // nodo de recurso (F2-05/F2-06)
        Chest,      // cofre
        EnemySpawn  // aparición de enemigos (IA)
    }

    // Marcador vacío colocado por el generador sobre una isla. Sin lógica: lo leen otros sistemas.
    // Está en el suelo (Y = superficie de la isla) y mira hacia fuera de la isla.
    // Al ser local y determinista, el índice es el mismo en todas las instancias: el host puede
    // referirse a un marcador por (IslandIndex, Index) sin sincronizar objetos.
    public class IslandMarker : MonoBehaviour
    {
        [SerializeField] private IslandMarkerType type;
        [SerializeField] private int islandIndex;
        [SerializeField] private int index;

        public IslandMarkerType Type => type;
        // Isla a la que pertenece (orden de generación).
        public int IslandIndex => islandIndex;
        // Orden del marcador dentro de su isla (todos los tipos).
        public int Index => index;

        public void Setup(IslandMarkerType markerType, int island, int markerIndex)
        {
            type = markerType;
            islandIndex = island;
            index = markerIndex;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = type == IslandMarkerType.Resource ? new Color(0.2f, 0.8f, 1f)
                : type == IslandMarkerType.Chest ? new Color(1f, 0.5f, 0.2f)
                : new Color(0.8f, 0.1f, 0.4f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f, 0.5f);
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 1.5f);
        }
#endif
    }
}
