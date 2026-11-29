using FaroALaDeriva.World.Islands;
using UnityEngine;

namespace FaroALaDeriva.World.ResourceNodes
{
    // Va junto a IslandField (Mar.unity). Cada vez que se generan las islas coloca en local los nodos de
    // recurso (árboles y rocas sobre los marcadores Resource, restos flotantes en el mar) y rellena
    // ResourceNodeRegistry. No es de red: como IslandField, solo depende de la semilla [Networked].
    // Se ejecuta dentro de IslandField.OnGenerated, antes de que EnemyDirector construya la NavMesh
    // (FixedUpdateNetwork siguiente): los colliders de árboles y rocas ya cuentan como obstáculos.
    [RequireComponent(typeof(IslandField))]
    [DisallowMultipleComponent]
    public class ResourceNodeField : MonoBehaviour
    {
        [SerializeField] private ResourceNodeLayout layout;

        private IslandField _field;
        private Transform _seaRoot;

        public ResourceNodeLayout Layout => layout;

        private void Awake()
        {
            _field = GetComponent<IslandField>();
            _field.OnGenerated += HandleGenerated;
            _field.OnCleared += HandleCleared;
        }

        private void Start()
        {
            // Por si las islas se generaron antes de suscribirse
            if (_field.IsGenerated && ResourceNodeRegistry.Seed != _field.Seed)
            {
                HandleGenerated(_field);
            }
        }

        private void OnDestroy()
        {
            if (_field != null)
            {
                _field.OnGenerated -= HandleGenerated;
                _field.OnCleared -= HandleCleared;
            }
            HandleCleared(_field);
        }

        private void HandleGenerated(IslandField field)
        {
            HandleCleared(field);
            _seaRoot = new GameObject("RestosFlotantes").transform;
            _seaRoot.SetParent(transform, false);
            // F4-04: cada zona puede traer su colocación (Zona 2: vetas de metal) y su centro (donde ancló el faro)
            var profile = field.GeneratedProfile;
            var zoneLayout = profile != null && profile.resources != null ? profile.resources : layout;
            var result = ResourceNodePlacer.Place(field.Seed, field.Islands, field.Config, zoneLayout, _seaRoot,
                field.GeneratedOrigin);
            ResourceNodeRegistry.Set(field.Seed, result.Hash, result.Nodes);
            if (layout == null || layout.logPlacement)
            {
                var runner = field.Runner;
                var peer = runner == null ? "Local" : runner.IsServer ? "Host" : "Client";
                Debug.Log($"[Recursos][{peer}] seed={field.Seed} hash=0x{result.Hash:X16} {result.Summary}");
            }
        }

        // Los nodos de isla se borran con sus islas; aquí se borran los restos y se vacía el registro.
        private void HandleCleared(IslandField field)
        {
            ResourceNodeRegistry.Clear();
            if (_seaRoot != null)
            {
                Destroy(_seaRoot.gameObject);
                _seaRoot = null;
            }
        }
    }
}
