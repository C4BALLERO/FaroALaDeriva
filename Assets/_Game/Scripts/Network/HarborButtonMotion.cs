using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FaroALaDeriva.Network
{
    public sealed class HarborButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler, ISubmitHandler
    {
        private HarborButtonIcon icon;
        private Text caption;
        private Button button;
        private bool hovered, selected, pressed;
        private float focus, pulse, elapsed;
        private const float Duration = .24f;

        public void Bind(HarborButtonIcon graphic, Text label)
        {
            icon = graphic;
            caption = label;
            button = GetComponent<Button>();
            elapsed = Duration;
        }

        public void OnPointerEnter(PointerEventData e) => hovered = true;
        public void OnPointerExit(PointerEventData e) { hovered = false; pressed = false; }
        public void OnSelect(BaseEventData e) => selected = true;
        public void OnDeselect(BaseEventData e) => selected = false;
        public void OnPointerDown(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) pressed = true; }
        public void OnPointerUp(PointerEventData e)
        {
            if (pressed && hovered && button.IsInteractable()) elapsed = 0;
            pressed = false;
        }
        public void OnSubmit(BaseEventData e) { if (button.IsInteractable()) elapsed = 0; }

        private void Update()
        {
            if (!button) return;
            if (MainMenuView.ReducedMotion)
            {
                icon.rectTransform.localRotation = Quaternion.identity;
                icon.rectTransform.localScale = caption.rectTransform.localScale = Vector3.one;
                elapsed = Duration;
                return;
            }
            elapsed = Mathf.Min(Duration, elapsed + Time.unscaledDeltaTime);
            bool active = button.IsInteractable();
            focus = Mathf.MoveTowards(focus, active && (hovered || selected) ? 1 : 0, Time.unscaledDeltaTime * 9);
            pulse = Mathf.MoveTowards(pulse, active && pressed ? 1 : 0, Time.unscaledDeltaTime * 18);
            float t = elapsed / Duration;
            float bounce = active ? Mathf.Sin(t * Mathf.PI * 2) * (1 - t) : 0;
            icon.rectTransform.localRotation = Quaternion.Euler(0, 0, 5 * focus + 10 * bounce);
            icon.rectTransform.localScale = new Vector3(1 + .12f * focus + .12f * pulse, 1 + .12f * focus - .16f * pulse + .13f * bounce, 1);
            caption.rectTransform.localScale = Vector3.one * (1 + .025f * focus - .045f * pulse);
        }

        private void OnDisable()
        {
            hovered = selected = pressed = false;
            focus = pulse = 0;
            elapsed = Duration;
            if (icon) { icon.rectTransform.localScale = Vector3.one; icon.rectTransform.localRotation = Quaternion.identity; }
            if (caption) caption.rectTransform.localScale = Vector3.one;
        }
    }
}
