using FaroALaDeriva.Inventory;
using UnityEngine;
using UnityEngine.UIElements;

namespace FaroALaDeriva.UI
{
    // Las 22 ranuras del inventario local dentro de una ventana: mochila (6–21) y barra rápida (0–5). La usan la
    // ventana de inventario y la del cofre. Marca las ranuras "pendientes" mientras el host responde a una petición
    // (mover y partir no se predicen: una ida y vuelta).
    public class InventorySlotGrid
    {
        private readonly ItemSlotElement[] _slots = new ItemSlotElement[PlayerInventory.SlotCount];
        private readonly float[] _pendingUntil = new float[PlayerInventory.SlotCount];
        private PlayerInventory _inventory;

        public InventorySlotGrid(VisualElement backpackGrid, VisualElement hotbarGrid, UiTexts texts, ISlotHost host,
                                 DragGhost ghost, HudConfig config)
        {
            for (var i = PlayerInventory.BackpackStart; i < PlayerInventory.SlotCount; i++)
            {
                _slots[i] = Create(i, backpackGrid, host, ghost, config);
            }
            for (var i = 0; i < PlayerInventory.HotbarSize; i++)
            {
                _slots[i] = Create(i, hotbarGrid, host, ghost, config);
                _slots[i].SetKey(texts.HotbarKey(i));
            }
        }

        private static ItemSlotElement Create(int index, VisualElement parent, ISlotHost host, DragGhost ghost,
                                              HudConfig config)
        {
            var slot = new ItemSlotElement(SlotZone.Inventory, index);
            slot.AddManipulator(new SlotPointerManipulator(host, ghost, config.dragThreshold));
            parent.Add(slot);
            return slot;
        }

        public PlayerInventory Inventory => _inventory;

        public ItemSlotElement this[int index] =>
            index >= 0 && index < _slots.Length ? _slots[index] : null;

        public void Bind(PlayerInventory inventory)
        {
            _inventory = inventory;
            ClearPending();
            Refresh();
        }

        public void Refresh()
        {
            if (_inventory == null || !_inventory.IsReady)
            {
                return;
            }
            var db = _inventory.Database;
            var selected = _inventory.SelectedSlot;
            for (var i = 0; i < _slots.Length; i++)
            {
                var stack = _inventory.GetSlot(i);
                _slots[i].Set(stack, db != null ? db.Get(stack.ItemId) : null);
                _slots[i].EnableInClassList("item-slot--selected", i == selected);
            }
            // Llegó estado nuevo del host: lo pendiente ya se ve resuelto.
            ClearPending();
        }

        public void RefreshSelection()
        {
            if (_inventory == null || !_inventory.IsReady)
            {
                return;
            }
            var selected = _inventory.SelectedSlot;
            for (var i = 0; i < _slots.Length; i++)
            {
                _slots[i].EnableInClassList("item-slot--selected", i == selected);
            }
        }

        public void MarkPending(int index, float seconds)
        {
            if (index < 0 || index >= _slots.Length)
            {
                return;
            }
            _pendingUntil[index] = Time.unscaledTime + seconds;
            _slots[index].AddToClassList("item-slot--pending");
        }

        public void ClearPending()
        {
            for (var i = 0; i < _slots.Length; i++)
            {
                _pendingUntil[i] = 0f;
                _slots[i].RemoveFromClassList("item-slot--pending");
            }
        }

        // El host puede rechazar sin cambiar nada: la marca se quita sola pasado el tiempo.
        public void Tick()
        {
            var now = Time.unscaledTime;
            for (var i = 0; i < _slots.Length; i++)
            {
                if (_pendingUntil[i] > 0f && now >= _pendingUntil[i])
                {
                    _pendingUntil[i] = 0f;
                    _slots[i].RemoveFromClassList("item-slot--pending");
                }
            }
        }

        public bool IsPending(int index) => index >= 0 && index < _pendingUntil.Length && _pendingUntil[index] > 0f;
    }
}
