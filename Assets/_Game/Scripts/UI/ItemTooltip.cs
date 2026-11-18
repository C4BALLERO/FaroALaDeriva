using UnityEngine;
using UnityEngine.UIElements;

namespace FaroALaDeriva.UI
{
    // Ficha del item bajo el ratón en las ventanas: nombre, categoría, cantidad/pila y descripción.
    public class ItemTooltip
    {
        private const float Offset = 14f;

        private readonly VisualElement _root;
        private readonly VisualElement _layer;
        private readonly Label _name;
        private readonly Label _meta;
        private readonly Label _text;
        private readonly UiTexts _texts;
        private ItemSlotElement _slot;

        public ItemTooltip(VisualElement root, UiTexts texts)
        {
            _root = root.Q("tooltip");
            _layer = root;
            _name = root.Q<Label>("tooltipName");
            _meta = root.Q<Label>("tooltipMeta");
            _text = root.Q<Label>("tooltipText");
            _texts = texts;
        }

        public void Show(ItemSlotElement slot)
        {
            if (slot == null || slot.Item == null)
            {
                Hide();
                return;
            }
            _slot = slot;
            var item = slot.Item;
            _name.text = item.DisplayName;
            _meta.text = UiTexts.Format(_texts.tooltipMetaFormat, _texts.CategoryName(item.Category), slot.Stack.Count,
                item.MaxStack);
            _text.text = item.Description;
            _text.style.display = string.IsNullOrEmpty(item.Description) ? DisplayStyle.None : DisplayStyle.Flex;
            _root.RemoveFromClassList("hud-hidden");
            _root.BringToFront();
            // Al lado de la ranura; si no cabe a la derecha, a la izquierda.
            _root.schedule.Execute(Place);
            Place();
        }

        public void Hide(ItemSlotElement slot = null)
        {
            if (slot != null && slot != _slot)
            {
                return;
            }
            _slot = null;
            _root.AddToClassList("hud-hidden");
        }

        // Refresca si el item de la ranura mostrada cambió (llegó el estado del host).
        public void Refresh()
        {
            if (_slot != null)
            {
                Show(_slot);
            }
        }

        private void Place()
        {
            if (_slot == null || _slot.panel == null)
            {
                return;
            }
            var bound = _layer.WorldToLocal(_slot.worldBound);
            var width = float.IsNaN(_root.resolvedStyle.width) ? 320f : _root.resolvedStyle.width;
            var height = float.IsNaN(_root.resolvedStyle.height) ? 120f : _root.resolvedStyle.height;
            var layerWidth = _layer.resolvedStyle.width;
            var layerHeight = _layer.resolvedStyle.height;
            var x = bound.xMax + Offset;
            if (x + width > layerWidth)
            {
                x = bound.xMin - Offset - width;
            }
            var y = Mathf.Clamp(bound.yMin, 0f, Mathf.Max(0f, layerHeight - height));
            _root.style.left = x;
            _root.style.top = y;
        }
    }
}
