using UnityEngine;

namespace FaroALaDeriva.Interaction
{
    // Provisional hasta la HUD (@ui, F2-10): aviso OnGUI "[E] Mesa de trabajo" al jugador local cuando tiene un
    // interactuable al alcance, o "[E] Cerrar Mesa de trabajo" mientras lo está usando. Solo visual: lee
    // PlayerInteractor.LocalTarget / LocalFocus. Se apaga con InteractionConfig.showDebugPrompt.
    [RequireComponent(typeof(PlayerInteractor))]
    public class PlayerInteractPromptDebugView : MonoBehaviour
    {
        [SerializeField] private InteractionConfig config;

        private PlayerInteractor _interactor;
        private GUIStyle _style;

        private void Awake()
        {
            _interactor = GetComponent<PlayerInteractor>();
        }

        private void OnGUI()
        {
            if (config == null || !config.showDebugPrompt || _interactor == null || !_interactor.IsReady
                || !_interactor.HasInputAuthority)
            {
                return;
            }
            var focus = _interactor.LocalFocus;
            var target = _interactor.LocalTarget;
            string text;
            if (focus != null)
            {
                text = $"[{config.promptKeyLabel}] Cerrar {focus.InteractPrompt}";
            }
            else if (target != null)
            {
                text = $"[{config.promptKeyLabel}] {target.InteractPrompt}";
            }
            else
            {
                return;
            }
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    fontSize = config.promptFontSize
                };
            }
            var rect = new Rect(0f, Screen.height * config.promptScreenY, Screen.width, config.promptFontSize * 2f);
            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, _style);
            GUI.color = Color.white;
            GUI.Label(rect, text, _style);
            GUI.color = previous;
        }
    }
}
