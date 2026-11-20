using System.Collections.Generic;
using FaroALaDeriva.World.Chests;
using FaroALaDeriva.World.ResourceNodes;
using UnityEngine;

namespace FaroALaDeriva.World.Islands
{
    // Isla especial fija de una zona (F3-11, GDD: "2 islas especiales fijas con historia y una receta clave").
    // Es un prefab armado con piezas (IslandPiece), marcadores (IslandMarker: EnemySpawn y Chest), nodos de recurso
    // ya colocados (ResourceNodeView), cofres de botín (IslandChest) y un marcador de historia (IslandStoryMarker).
    // Va en la raíz junto a ProceduralIsland: así recursos, cofres, NavMesh y enemigos la tratan como cualquier isla.
    // IslandGenerator la instancia en local en su sitio fijo (IslandGenConfig.fixedIslands) antes que las procedurales,
    // que la esquivan. No tiene NetworkObject: con la misma config sale igual en todas las instancias.
    [RequireComponent(typeof(ProceduralIsland))]
    [DisallowMultipleComponent]
    public class FixedIsland : MonoBehaviour
    {
        [Tooltip("Id estable (no cambiar: lo usarán bitácoras y guardado). P. ej. Z1_PlayaTropical.")]
        [SerializeField] private string islandId = "Z1_Isla";
        [Tooltip("Nombre visible en español.")]
        [SerializeField] private string displayName = "Isla";
        [Tooltip("Zona del GDD (1 = Aguas Tranquilas).")]
        [Min(1)] [SerializeField] private int zone = 1;

        [Header("Medidas (m, en la línea de agua)")]
        [Tooltip("Radio medio de la orilla exterior (ProceduralIsland.Radius).")]
        [SerializeField] private float waterlineRadius = 12f;
        [Tooltip("Radio máximo de la orilla exterior desde el centro.")]
        [SerializeField] private float maxShoreRadius = 14f;
        [Tooltip("Radio mínimo de la orilla exterior desde el centro.")]
        [SerializeField] private float minShoreRadius = 10f;
        [Tooltip("Radio de todo lo que ocupa, playa sumergida y zócalo incluidos.")]
        [SerializeField] private float footprintRadius = 20f;
        [Tooltip("Altura de la cima sobre el nivel medio del mar.")]
        [SerializeField] private float hillHeight = 3f;

        [Header("Contenido (en orden: define NodeId y ChestId)")]
        [SerializeField] private List<ResourceNodeView> resourceNodes = new List<ResourceNodeView>();
        [SerializeField] private List<IslandChest> chests = new List<IslandChest>();
        [SerializeField] private IslandStoryMarker story;

        // Mallas de asset de la isla (no se borran al limpiar el campo de islas).
        private readonly HashSet<Mesh> _sourceMeshes = new HashSet<Mesh>();

        public string IslandId => islandId;
        public string DisplayName => displayName;
        public int Zone => zone;
        public float WaterlineRadius => waterlineRadius;
        public float MaxShoreRadius => maxShoreRadius;
        public float MinShoreRadius => minShoreRadius;
        public float FootprintRadius => footprintRadius;
        public float HillHeight => hillHeight;
        public IReadOnlyList<ResourceNodeView> ResourceNodes => resourceNodes;
        public IReadOnlyList<IslandChest> Chests => chests;
        public IslandStoryMarker Story => story;

        // Lo llama IslandGenerator al instanciarla, antes del static batching.
        public void CaptureSourceMeshes()
        {
            _sourceMeshes.Clear();
            foreach (var filter in GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh != null) _sourceMeshes.Add(filter.sharedMesh);
            }
            foreach (var collider in GetComponentsInChildren<MeshCollider>(true))
            {
                if (collider.sharedMesh != null) _sourceMeshes.Add(collider.sharedMesh);
            }
        }

        public bool IsSourceMesh(Mesh mesh) => mesh != null && _sourceMeshes.Contains(mesh);

#if UNITY_EDITOR
        // Solo para el builder (ArtSource/Environment/Islands/FixedIslandsBuilder.cs).
        public void EditorSetup(string id, string newName, int zoneNumber, float meanRadius, float maxRadius,
            float minRadius, float footprint, float height, List<ResourceNodeView> nodes,
            List<IslandChest> chestList, IslandStoryMarker storyMarker)
        {
            islandId = id;
            displayName = newName;
            zone = zoneNumber;
            waterlineRadius = meanRadius;
            maxShoreRadius = maxRadius;
            minShoreRadius = minRadius;
            footprintRadius = footprint;
            hillHeight = height;
            resourceNodes = nodes;
            chests = chestList;
            story = storyMarker;
        }

        private void OnDrawGizmosSelected()
        {
            var c = transform.position;
            UnityEditor.Handles.color = new Color(1f, 0.6f, 0.2f);
            UnityEditor.Handles.DrawWireDisc(c, Vector3.up, maxShoreRadius);
            UnityEditor.Handles.color = new Color(1f, 0.6f, 0.2f, 0.35f);
            UnityEditor.Handles.DrawWireDisc(c, Vector3.up, footprintRadius);
        }
#endif
    }
}
