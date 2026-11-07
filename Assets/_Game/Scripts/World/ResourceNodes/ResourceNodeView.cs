using System;
using UnityEngine;

namespace FaroALaDeriva.World.ResourceNodes
{
    // Nodo de recurso colocado en el mundo (F2-05): solo datos y visual, sin red.
    // Lo crea ResourceNodePlacer en todas las instancias igual (a partir de la semilla de las islas) y le da
    // un NodeId estable: 0..N-1 en orden de generación, idéntico en host y clientes. F2-06 sincroniza el
    // estado agotado con un array [Networked] indexado por NodeId y llama a SetDepleted en cada instancia.
    [DisallowMultipleComponent]
    public class ResourceNodeView : MonoBehaviour
    {
        [SerializeField] private ResourceNodeData data;
        [Tooltip("Visual y collider del nodo entero.")]
        [SerializeField] private GameObject fullVisual;
        [Tooltip("Visual agotado (tocón, cascotes). Vacío = el nodo desaparece al agotarse.")]
        [SerializeField] private GameObject depletedVisual;
        [Tooltip("Punto de golpe/interacción (donde apunta la herramienta y salen las partículas).")]
        [SerializeField] private Transform hitPoint;

        // Asignados al colocarlo (no se serializan en el prefab: -1 = sin colocar).
        [NonSerialized] private int _nodeId = -1;
        [NonSerialized] private int _islandIndex = -1;
        [NonSerialized] private int _slotIndex = -1;

        public ResourceNodeData Data => data;
        public ResourceNodeType NodeType => data != null ? data.NodeType : ResourceNodeType.Tree;
        // Id estable en todas las instancias con la misma semilla (índice en ResourceNodeRegistry).
        public int NodeId => _nodeId;
        // Isla (ProceduralIsland.Index) o -1 si flota en el mar.
        public int IslandIndex => _islandIndex;
        // En isla: IslandMarker.Index del marcador Resource; en el mar: orden del resto flotante.
        public int SlotIndex => _slotIndex;
        public bool IsDepleted { get; private set; }
        // Posición de colocación (los restos flotantes se mueven con las olas solo en visual).
        public Vector3 RestPosition { get; private set; }
        // Punto de golpe en reposo: el que debe usar el host para validar distancias (igual en todas las instancias).
        public Vector3 RestHitPosition { get; private set; }
        // Punto de golpe actual (visual; en los restos flotantes oscila con las olas).
        public Vector3 HitPosition => hitPoint != null ? hitPoint.position : transform.position;
        public Transform HitPoint => hitPoint;
        // Visual del nodo entero (F2-06 lo sacude en local al recibir un golpe).
        public GameObject FullVisual => fullVisual;
        public float InteractRange => data != null ? data.InteractRange : 2.5f;

        // Se lanza en local al cambiar el estado visual agotado (para partículas y sonido de F2-06/audio).
        public event Action<ResourceNodeView, bool> DepletedChanged;

        // Lo llama ResourceNodePlacer justo después de colocarlo.
        public void Initialize(int nodeId, int islandIndex, int slotIndex)
        {
            _nodeId = nodeId;
            _islandIndex = islandIndex;
            _slotIndex = slotIndex;
            RestPosition = transform.position;
            RestHitPosition = HitPosition;
            name = $"{name.Replace("(Clone)", string.Empty)}_#{nodeId:00}";
            ApplyVisual(false);
        }

        // Solo visual y local: F2-06 lo llama en todas las instancias desde el estado [Networked].
        public void SetDepleted(bool depleted)
        {
            if (IsDepleted == depleted)
            {
                return;
            }
            ApplyVisual(depleted);
            DepletedChanged?.Invoke(this, depleted);
        }

        private void ApplyVisual(bool depleted)
        {
            IsDepleted = depleted;
            if (fullVisual != null) fullVisual.SetActive(!depleted);
            if (depletedVisual != null) depletedVisual.SetActive(depleted);
        }

        // Distancia (plano + altura) del punto de golpe en reposo a una posición.
        public float DistanceFromRest(Vector3 position)
        {
            return Vector3.Distance(RestHitPosition, position);
        }

        private void OnDestroy()
        {
            ResourceNodeRegistry.Unregister(this);
        }

#if UNITY_EDITOR
        // Solo para el builder de prefabs.
        public void EditorSetup(ResourceNodeData nodeData, GameObject full, GameObject depleted, Transform hit)
        {
            data = nodeData;
            fullVisual = full;
            depletedVisual = depleted;
            hitPoint = hit;
        }

        private void OnDrawGizmosSelected()
        {
            var p = HitPosition;
            Gizmos.color = new Color(0.2f, 0.8f, 1f);
            Gizmos.DrawWireSphere(p, 0.15f);
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.35f);
            Gizmos.DrawWireSphere(p, InteractRange);
        }
#endif
    }
}
