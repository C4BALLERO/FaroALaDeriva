using UnityEngine;
using UnityEngine.UIElements;

namespace FaroALaDeriva.UI
{
    // Bocadillo de Vela en la HUD (F3-15, UI Toolkit: velaBubble en Hud.uxml, estilo .vela-* en Hud.uss).
    // Si Vela se ve en pantalla y está cerca, el bocadillo sale de su SpeechAnchor (con pico); si no (lejos, detrás de
    // la cámara, ventana abierta), queda fijo a la izquierda de la pantalla. Solo visual y local.
    public class VelaSpeech
    {
        private const float ScreenMargin = 16f;
        private static readonly RaycastHit[] s_hits = new RaycastHit[8];

        private readonly UiTexts _texts;
        private readonly VelaTutorialConfig _config;
        private readonly VisualElement _bubble;
        private readonly Label _name;
        private readonly Label _step;
        private readonly Label _text;
        private readonly VisualElement _continue;
        private readonly VisualElement _skip;
        private bool _shown;
        private bool _docked = true;

        public bool IsShown => _shown;
        public bool IsDocked => _docked;
        public string CurrentText => _shown ? _text.text : string.Empty;
        public VisualElement Element => _bubble;

        public VelaSpeech(VisualElement root, UiTexts texts, VelaTutorialConfig config)
        {
            _texts = texts;
            _config = config;
            _bubble = root.Q("velaBubble");
            _name = root.Q<Label>("velaName");
            _step = root.Q<Label>("velaStep");
            _text = root.Q<Label>("velaText");
            _continue = root.Q("velaContinue");
            _skip = root.Q("velaSkip");
            if (_bubble == null)
            {
                Debug.LogError("[Vela] Falta velaBubble en Hud.uxml.");
                return;
            }
            _name.text = texts.velaName;
            root.Q<Label>("velaContinueKey").text = texts.velaContinueKey;
            root.Q<Label>("velaContinueLabel").text = texts.velaContinueLabel;
            root.Q<Label>("velaSkipKey").text = texts.velaSkipKey;
            root.Q<Label>("velaSkipLabel").text = texts.velaSkipLabel;
            _bubble.AddToClassList("vela-bubble--docked");
            Hide();
        }

        public bool IsValid => _bubble != null;

        // step <= 0: sin contador (líneas sueltas fuera del tutorial).
        public void Show(string text, int step, int totalSteps, bool showContinue, bool showSkip)
        {
            if (_bubble == null || string.IsNullOrEmpty(text))
            {
                Hide();
                return;
            }
            _text.text = text;
            _step.text = step > 0 ? UiTexts.Format(_texts.velaStepFormat, step, totalSteps) : string.Empty;
            _continue.EnableInClassList("hud-hidden", !showContinue);
            _skip.EnableInClassList("hud-hidden", !showSkip);
            _bubble.RemoveFromClassList("vela-bubble--hidden");
            _shown = true;
        }

        public void Hide()
        {
            if (_bubble == null)
            {
                return;
            }
            _bubble.AddToClassList("vela-bubble--hidden");
            _shown = false;
        }

        // Cada frame (Update de GameHud): coloca el bocadillo sobre Vela o en su sitio fijo.
        // ignoreRoot: el jugador local (su cuerpo no tapa a Vela a efectos del bocadillo).
        public void Tick(Transform anchor, bool forceDocked, Transform ignoreRoot)
        {
            if (_bubble == null || !_shown)
            {
                return;
            }
            var panel = _bubble.panel;
            var cam = Camera.main;
            var dock = forceDocked || anchor == null || cam == null || panel == null;
            Vector2 panelPoint = default;
            if (!dock)
            {
                var world = anchor.position;
                var toAnchor = world - cam.transform.position;
                var inFront = Vector3.Dot(toAnchor, cam.transform.forward) > 0.2f;
                var near = toAnchor.sqrMagnitude <= _config.anchorMaxDistance * _config.anchorMaxDistance;
                var viewport = cam.WorldToViewportPoint(world);
                var onScreen = viewport.x > 0.05f && viewport.x < 0.95f && viewport.y > 0.1f && viewport.y < 0.98f;
                dock = !(inFront && near && onScreen) || IsOccluded(cam.transform.position, world, ignoreRoot);
                if (!dock)
                {
                    panelPoint = RuntimePanelUtils.CameraTransformWorldToPanel(panel, world, cam);
                }
            }

            SetDocked(dock);
            if (dock)
            {
                return;
            }
            var width = _bubble.resolvedStyle.width;
            var height = _bubble.resolvedStyle.height;
            if (float.IsNaN(width) || float.IsNaN(height) || width <= 0f)
            {
                return;
            }
            var bounds = _bubble.parent != null ? _bubble.parent.contentRect : panel.visualTree.contentRect;
            var left = Mathf.Clamp(panelPoint.x - width * 0.5f, ScreenMargin, Mathf.Max(ScreenMargin, bounds.width - width - ScreenMargin));
            var top = Mathf.Clamp(panelPoint.y - height - _config.anchorGap, ScreenMargin, Mathf.Max(ScreenMargin, bounds.height - height - ScreenMargin));
            _bubble.style.left = left;
            _bubble.style.top = top;
        }

        // Una pared entre la cámara y Vela (p. ej. la lámpara dentro de la base del faro): bocadillo fijo.
        private static bool IsOccluded(Vector3 from, Vector3 to, Transform ignoreRoot)
        {
            var dir = to - from;
            var distance = dir.magnitude;
            if (distance < 0.01f)
            {
                return false;
            }
            var count = Physics.RaycastNonAlloc(from, dir / distance, s_hits, distance - 0.1f, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var t = s_hits[i].transform;
                if (ignoreRoot == null || !t.IsChildOf(ignoreRoot))
                {
                    return true;
                }
            }
            return false;
        }

        private void SetDocked(bool docked)
        {
            if (docked == _docked)
            {
                return;
            }
            _docked = docked;
            _bubble.EnableInClassList("vela-bubble--docked", docked);
            if (docked)
            {
                // Vuelve a la posición fija de Hud.uss
                _bubble.style.left = StyleKeyword.Null;
                _bubble.style.top = StyleKeyword.Null;
            }
        }
    }
}
