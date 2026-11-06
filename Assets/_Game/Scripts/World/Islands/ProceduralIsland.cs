using System.Collections.Generic;
using UnityEngine;

namespace FaroALaDeriva.World.Islands
{
    // Raíz de una isla generada (local, estática). Da acceso a sus marcadores a otros sistemas
    // (recursos, cofres, IA) sin buscar por nombre.
    public class ProceduralIsland : MonoBehaviour
    {
        [SerializeField] private int index;
        [SerializeField] private float radius;
        [SerializeField] private float hillHeight;
        [SerializeField] private List<IslandMarker> markers = new List<IslandMarker>();

        // Orden de generación (el mismo en todas las instancias con la misma semilla).
        public int Index => index;
        // Radio medio en la línea de agua (m).
        public float Radius => radius;
        // Altura de la cima sobre el nivel medio del mar (m).
        public float HillHeight => hillHeight;
        public IReadOnlyList<IslandMarker> Markers => markers;

        public void Setup(int islandIndex, float waterlineRadius, float topHeight)
        {
            index = islandIndex;
            radius = waterlineRadius;
            hillHeight = topHeight;
        }

        public void AddMarker(IslandMarker marker)
        {
            markers.Add(marker);
        }

        // Marcadores de un tipo, en orden de generación.
        public void GetMarkers(IslandMarkerType type, List<IslandMarker> results)
        {
            foreach (var marker in markers)
            {
                if (marker != null && marker.Type == type)
                {
                    results.Add(marker);
                }
            }
        }
    }
}
