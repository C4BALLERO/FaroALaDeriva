using FaroALaDeriva.Interaction;
using UnityEngine.UIElements;

namespace FaroALaDeriva.UI
{
    // Aviso de interacción: "[E] Mesa de trabajo" cerca de algo usable, "[E] Cerrar Mesa de trabajo" con su ventana
    // abierta. Solo lee PlayerInteractor.LocalTarget / LocalFocus. Se oculta mientras hay una ventana abierta.
    public class HudPrompt
    {
        private readonly UiTexts _texts;
        private readonly VisualElement _root;
        private readonly Label _key;
        private readonly Label _text;
        private PlayerInteractor _interactor;
        private bool _suppressed;

        public HudPrompt(VisualElement root, UiTexts texts)
        {
            _texts = texts;
            _root = root.Q("prompt");
            _key = root.Q<Label>("promptKey");
            _text = root.Q<Label>("promptText");
            _key.text = texts.interactKey;
        }

        public string CurrentText => _root.ClassListContains("hud-hidden") ? string.Empty : $"[{_key.text}] {_text.text}";

        public void Bind(PlayerInteractor interactor)
        {
            Unbind();
            _interactor = interactor;
            if (_interactor != null)
            {
                _interactor.OnLocalTargetChanged += HandleChanged;
                _interactor.OnLocalFocusChanged += HandleChanged;
            }
            Refresh();
        }

        public void Unbind()
        {
            if (_interactor != null)
            {
                _interactor.OnLocalTargetChanged -= HandleChanged;
                _interactor.OnLocalFocusChanged -= HandleChanged;
            }
            _interactor = null;
            Refresh();
        }

        // Con una ventana abierta no se dibuja (la ventana dice cómo cerrarse).
        public void SetSuppressed(bool suppressed)
        {
            _suppressed = suppressed;
            Refresh();
        }

        private void HandleChanged(IInteractable _) => Refresh();

        // Cada frame: algunos avisos cambian sin cambiar de objetivo (F2-14: "Cargar Aceite de Luz (N)").
        // Solo se toca la etiqueta si el texto cambió.
        public void Tick()
        {
            if (_interactor == null || _suppressed || _interactor.LocalFocus != null)
            {
                return;
            }
            var target = _interactor.LocalTarget;
            if (target != null && target.InteractPrompt != _text.text)
            {
                Refresh();
            }
        }

        private void Refresh()
        {
            string text = null;
            if (_interactor != null && !_suppressed)
            {
                var focus = _interactor.LocalFocus;
                var target = _interactor.LocalTarget;
                if (focus != null)
                {
                    text = UiTexts.Format(_texts.interactCloseFormat, focus.InteractPrompt);
                }
                else if (target != null)
                {
                    text = target.InteractPrompt;
                }
            }
            _root.EnableInClassList("hud-hidden", string.IsNullOrEmpty(text));
            _text.text = text ?? string.Empty;
        }
    }
}
