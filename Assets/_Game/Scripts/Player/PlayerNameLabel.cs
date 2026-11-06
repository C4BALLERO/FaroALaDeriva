using Fusion;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace FaroALaDeriva.Player
{
    // Etiqueta con el nombre sobre la cabeza (Canvas en World Space, solo visual y local).
    // Va dentro del hijo visual del jugador, así sigue la misma corrección de plataforma que el modelo.
    // Mira siempre a la cámara local y escala con la distancia para leerse a un tamaño constante.
    // La del jugador propio se oculta (ver NameLabelConfig.hideOwnLabel). Se dibuja por encima de la geometría
    // (material de instancia con ZTest Always, NameLabelConfig.drawOnTop) para encontrar a los compañeros tras la torre.
    [DefaultExecutionOrder(200)] // después de la cámara (ThirdPersonCamera = 100)
    [RequireComponent(typeof(PlayerIdentity))]
    public class PlayerNameLabel : NetworkBehaviour
    {
        [SerializeField] private NameLabelConfig config;

        [Tooltip("Raíz de la etiqueta (Canvas en World Space), hija del visual del jugador.")]
        [SerializeField] private Transform labelRoot;

        [SerializeField] private Text label;
        [SerializeField] private Outline outline;

        // UI/Default lee el ZTest de esta propiedad (no está en su bloque Properties: no se puede guardar en un .mat).
        private static readonly int ZTestModeId = Shader.PropertyToID("unity_GUIZTestMode");

        private PlayerIdentity _identity;
        private Camera _camera;
        private Material _onTopMaterial;
        private bool _visible;

        private void Awake()
        {
            _identity = GetComponent<PlayerIdentity>();
            if (labelRoot != null)
            {
                labelRoot.gameObject.SetActive(false);
            }
        }

        public override void Spawned()
        {
            if (config == null || labelRoot == null || label == null)
            {
                Debug.LogWarning("[NameLabel] Falta configurar la etiqueta de nombre en el prefab del jugador.", this);
                return;
            }

            labelRoot.localPosition = Vector3.up * config.heightAboveFeet;
            label.fontSize = config.fontSize;
            label.supportRichText = false; // el nombre viene de otro jugador: sin etiquetas de formato
            label.color = _identity.SlotColor;
            if (outline != null)
            {
                outline.effectColor = config.outlineColor;
                outline.effectDistance = new Vector2(config.outlineDistance, -config.outlineDistance);
            }
            if (config.drawOnTop)
            {
                _onTopMaterial = new Material(label.material) { name = "NameLabel_OnTop (instancia)" };
                _onTopMaterial.SetInt(ZTestModeId, (int)CompareFunction.Always);
                label.material = _onTopMaterial;
            }

            _visible = !(HasInputAuthority && config.hideOwnLabel);
            labelRoot.gameObject.SetActive(_visible);

            SetName(_identity.DisplayName);
            _identity.OnNameChanged += SetName;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _identity.OnNameChanged -= SetName;
            _visible = false;
            if (labelRoot != null)
            {
                labelRoot.gameObject.SetActive(false);
            }
            if (_onTopMaterial != null)
            {
                if (label != null)
                {
                    label.material = null;
                }
                Destroy(_onTopMaterial);
                _onTopMaterial = null;
            }
        }

        private void SetName(string displayName)
        {
            if (label.text == displayName)
            {
                return;
            }
            label.text = displayName;
#if UNITY_EDITOR
            // Solo editor: permite comprobar con MPPM qué nombre ve cada instancia.
            var peer = Runner.IsServer ? "Host" : "Client";
            var state = _visible ? "visible" : "oculta (propia)";
            Debug.Log($"[NameLabel][{peer}] {Object.InputAuthority} '{displayName}' #{ColorUtility.ToHtmlStringRGB(label.color)} {state}");
#endif
        }

        private void LateUpdate()
        {
            if (!_visible)
            {
                return;
            }
            if (_camera == null || !_camera.isActiveAndEnabled)
            {
                _camera = Camera.main;
                if (_camera == null)
                {
                    return;
                }
            }

            var cameraTransform = _camera.transform;
            labelRoot.rotation = cameraTransform.rotation;
            var distance = Vector3.Distance(cameraTransform.position, labelRoot.position);
            var scale = config.scalePerMeter * Mathf.Clamp(distance, config.minScaleDistance, config.maxScaleDistance);
            labelRoot.localScale = Vector3.one * scale;
        }
    }
}
