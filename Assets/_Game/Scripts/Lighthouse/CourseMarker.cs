using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Solo visual (F4-02): columna de luz sobre la isla del rumbo, visible para todos.
    // - Alguien lleva el timón: marca la isla elegida (más fina si aún no es el rumbo).
    // - Navegando: marca el destino.
    // - Anclado sin timonel: oculta.
    // Va en la raíz de la escena (no es hija del faro: las islas no se mueven). Lee LighthouseNavigation.
    public class CourseMarker : MonoBehaviour
    {
        [SerializeField] private LighthouseNavigationConfig config;

        [Tooltip("Pieza visible (cilindro de 2 m de alto centrado, sin collider).")]
        [SerializeField] private Transform column;

        private Renderer[] _renderers = new Renderer[0];
        private bool _visible = true;

        private void Awake()
        {
            _renderers = column != null ? column.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            SetVisible(false);
        }

        private void LateUpdate()
        {
            var navigation = LighthouseNavigation.Instance;
            if (config == null || column == null || navigation == null || !navigation.IsReady)
            {
                SetVisible(false);
                return;
            }
            var active = navigation.IsSailing ? navigation.Destination : LighthouseNavigation.NoDestination;
            var selected = navigation.HasHelmsman ? navigation.SelectedDestination : LighthouseNavigation.NoDestination;
            var index = selected != LighthouseNavigation.NoDestination ? selected : active;
            if (index == LighthouseNavigation.NoDestination || !navigation.TryGetDestination(index, out var destination))
            {
                SetVisible(false);
                return;
            }
            var width = config.markerWidth * (index == active ? 1f : config.markerPreviewScale);
            var height = config.markerHeight;
            transform.position = new Vector3(destination.Center.x, 0f, destination.Center.y);
            column.localPosition = new Vector3(0f, height * 0.5f, 0f);
            column.localScale = new Vector3(width, height * 0.5f, width);
            SetVisible(true);
        }

        private void SetVisible(bool visible)
        {
            if (_visible == visible)
            {
                return;
            }
            _visible = visible;
            foreach (var r in _renderers)
            {
                if (r != null)
                {
                    r.enabled = visible;
                }
            }
        }

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Lighthouse/FloorsBuilder.cs).
        public void EditorSetup(LighthouseNavigationConfig newConfig, Transform newColumn)
        {
            config = newConfig;
            column = newColumn;
        }
#endif
    }
}
