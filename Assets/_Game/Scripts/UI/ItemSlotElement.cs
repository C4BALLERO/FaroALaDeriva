using FaroALaDeriva.Items;
using UnityEngine;
using UnityEngine.UIElements;

namespace FaroALaDeriva.UI
{
    // De qué contenedor es una ranura de la UI.
    public enum SlotZone : byte
    {
        Inventory = 0, // inventario del jugador local (0–5 barra rápida, 6–21 mochila)
        Chest = 1      // cofre abierto
    }

    // Ranura de item reutilizable (barra rápida de la HUD, ventana de inventario, cofre y recetas). Solo pinta: icono si
    // ItemData.Icon existe; si no, el color de relleno (PlaceholderColor) con el nombre corto. Cantidad abajo a la
    // derecha y, opcional, la tecla arriba a la izquierda.
    public class ItemSlotElement : VisualElement
    {
        public const string SlotClass = "item-slot";

        public SlotZone Zone { get; }
        public int Index { get; }
        public ItemStack Stack { get; private set; }
        public ItemData Item { get; private set; }

        private readonly VisualElement _swatch;
        private readonly VisualElement _icon;
        private readonly Label _name;
        private readonly Label _count;
        private Label _key;

        public ItemSlotElement(SlotZone zone, int index)
        {
            Zone = zone;
            Index = index;
            AddToClassList(SlotClass);
            _swatch = new VisualElement { pickingMode = PickingMode.Ignore };
            _swatch.AddToClassList("slot-swatch");
            _name = new Label { pickingMode = PickingMode.Ignore };
            _name.AddToClassList("slot-name");
            _swatch.Add(_name);
            Add(_swatch);
            _icon = new VisualElement { pickingMode = PickingMode.Ignore };
            _icon.AddToClassList("slot-icon");
            Add(_icon);
            _count = new Label { pickingMode = PickingMode.Ignore };
            _count.AddToClassList("slot-count");
            Add(_count);
            Set(ItemStack.Empty, null);
        }

        public void SetKey(string key)
        {
            if (_key == null)
            {
                _key = new Label { pickingMode = PickingMode.Ignore };
                _key.AddToClassList("slot-key");
                Add(_key);
            }
            _key.text = key;
        }

        public void Set(ItemStack stack, ItemData item)
        {
            Stack = stack;
            Item = stack.IsEmpty ? null : item;
            var empty = stack.IsEmpty;
            var hasIcon = !empty && item != null && item.Icon != null;
            EnableInClassList("item-slot--occupied", !empty);

            _swatch.style.display = empty || hasIcon ? DisplayStyle.None : DisplayStyle.Flex;
            _icon.style.display = hasIcon ? DisplayStyle.Flex : DisplayStyle.None;
            if (hasIcon)
            {
                _icon.style.backgroundImage = new StyleBackground(item.Icon);
            }
            else if (!empty)
            {
                // Color por item: es dato del ItemData, no estilo fijo.
                var color = item != null ? item.PlaceholderColor : Color.gray;
                _swatch.style.backgroundColor = color;
                _name.style.color = ItemVisuals.TextColorOn(color);
                _name.text = item != null ? ItemVisuals.ShortName(item) : $"#{stack.ItemId}";
            }
            _count.text = !empty && stack.Count > 1 ? stack.Count.ToString() : string.Empty;
            _count.style.display = _count.text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }

    public static class ItemVisuals
    {
        private static readonly Color DarkText = new Color(0.12f, 0.08f, 0.05f, 1f);
        private static readonly Color LightText = new Color(0.953f, 0.914f, 0.824f, 1f); // #F3E9D2

        // Nombre corto para la ranura: la primera palabra ("Hacha de madera" -> "Hacha", "Remo-garrote" -> "Remo").
        public static string ShortName(ItemData item)
        {
            var name = item != null ? item.DisplayName : string.Empty;
            if (string.IsNullOrEmpty(name))
            {
                return "?";
            }
            var cut = name.IndexOfAny(new[] { ' ', '-' });
            return cut > 0 ? name.Substring(0, cut) : name;
        }

        // Texto claro u oscuro según la luminancia del relleno (legible sobre cualquier color de item).
        public static Color TextColorOn(Color background)
        {
            var linear = background.linear;
            var luminance = 0.2126f * linear.r + 0.7152f * linear.g + 0.0722f * linear.b;
            return luminance > 0.22f ? DarkText : LightText;
        }

        // Ranura bajo un punto del panel (o null). Sube por los padres desde el elemento elegido.
        public static ItemSlotElement SlotAt(IPanel panel, Vector2 panelPosition)
        {
            var picked = panel?.Pick(panelPosition);
            while (picked != null && !(picked is ItemSlotElement))
            {
                picked = picked.parent;
            }
            return picked as ItemSlotElement;
        }
    }
}
