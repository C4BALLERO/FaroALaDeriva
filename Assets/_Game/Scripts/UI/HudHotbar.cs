using FaroALaDeriva.Inventory;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FaroALaDeriva.UI
{
    // Barra rápida de la HUD (abajo al centro): las 6 primeras ranuras del inventario local con su tecla, la
    // seleccionada resaltada y el nombre del item al cambiar. Solo lee: la selección se cambia con 1–6 y la rueda
    // (input de red de PlayerInputProvider), no desde aquí.
    public class HudHotbar
    {
        private readonly UiTexts _texts;
        private readonly HudConfig _config;
        private readonly ItemSlotElement[] _slots = new ItemSlotElement[PlayerInventory.HotbarSize];
        private readonly Label _selectedName;
        private PlayerInventory _inventory;
        private int _selected = -1;
        private float _hideNameAt;
        private Dictionary<ushort, int> previous = new Dictionary<ushort, int>();
        private Dictionary<ushort, int> current = new Dictionary<ushort, int>();
        private bool hasSnapshot;

        public HudHotbar(VisualElement root, UiTexts texts, HudConfig config)
        {
            _texts = texts;
            _config = config;
            _selectedName = root.Q<Label>("selectedName");
            var bar = root.Q("hotbar");
            for (var i = 0; i < _slots.Length; i++)
            {
                var slot = new ItemSlotElement(SlotZone.Inventory, i) { pickingMode = PickingMode.Ignore };
                slot.AddToClassList("item-slot--hotbar");
                slot.SetKey(texts.HotbarKey(i));
                _slots[i] = slot;
                bar.Add(slot);
            }
        }

        public void Bind(PlayerInventory inventory)
        {
            Unbind();
            _inventory = inventory;
            if (_inventory == null)
            {
                return;
            }
            _inventory.OnInventoryChanged += Refresh;
            _inventory.OnSelectedSlotChanged += HandleSelected;
            _selected = -1;
            hasSnapshot = false;
            Refresh();
            HandleSelected(_inventory.SelectedSlot);
        }

        public void Unbind()
        {
            if (_inventory != null)
            {
                _inventory.OnInventoryChanged -= Refresh;
                _inventory.OnSelectedSlotChanged -= HandleSelected;
            }
            _inventory = null;
        }

        private void Refresh()
        {
            if (_inventory == null || !_inventory.IsReady)
            {
                return;
            }
            var db = _inventory.Database;
            current.Clear();
            for (int i = 0; i < PlayerInventory.SlotCount; i++)
            {
                var stack = _inventory.GetSlot(i);
                if (stack.IsEmpty) continue;
                current.TryGetValue(stack.ItemId, out int total);
                current[stack.ItemId] = total + stack.Count;
            }
            if (hasSnapshot && db != null)
            {
                foreach (var entry in current)
                {
                    previous.TryGetValue(entry.Key, out int before);
                    Report(entry.Key, entry.Value - before);
                }
                foreach (var entry in previous)
                    if (!current.ContainsKey(entry.Key)) Report(entry.Key, -entry.Value);
            }
            (previous, current) = (current, previous);
            hasSnapshot = true;
            for (var i = 0; i < _slots.Length; i++)
            {
                var stack = _inventory.GetSlot(i);
                _slots[i].Set(stack, db != null ? db.Get(stack.ItemId) : null);
            }
        }

        private void Report(ushort id, int delta)
        {
            var item = _inventory.Database.Get(id);
            if (delta == 0 || item == null) return;
            string action = delta > 0 ? "Recibido" : "Retirado";
            GameHud.Instance?.Notices?.Push($"{action} · {Mathf.Abs(delta)} {item.DisplayName}",
                delta > 0 ? NoticeKind.Good : NoticeKind.Neutral, item.Icon);
        }

        private void HandleSelected(int slot)
        {
            if (slot == _selected)
            {
                return;
            }
            var first = _selected < 0;
            if (_selected >= 0 && _selected < _slots.Length)
            {
                _slots[_selected].RemoveFromClassList("item-slot--selected");
            }
            _selected = slot;
            if (_selected >= 0 && _selected < _slots.Length)
            {
                _slots[_selected].AddToClassList("item-slot--selected");
            }
            // Nombre del item elegido unos segundos (no al aparecer).
            var item = _selected >= 0 && _selected < _slots.Length ? _slots[_selected].Item : null;
            if (!first && item != null && _config.selectedNameSeconds > 0f)
            {
                _selectedName.text = item.DisplayName;
                _selectedName.RemoveFromClassList("selected-name--hidden");
                _hideNameAt = Time.unscaledTime + _config.selectedNameSeconds;
            }
            else
            {
                _selectedName.AddToClassList("selected-name--hidden");
            }
        }

        public void Tick()
        {
            if (_hideNameAt > 0f && Time.unscaledTime >= _hideNameAt)
            {
                _hideNameAt = 0f;
                _selectedName.AddToClassList("selected-name--hidden");
            }
        }
    }
}
