using System;
using FaroALaDeriva.Crafting;
using FaroALaDeriva.Inventory;
using UnityEngine.UIElements;

namespace FaroALaDeriva.UI
{
    // Ventana de inventario + crafteo (una sola ventana, GDD "Interfaz"). Mochila y barra rápida a la izquierda,
    // recetas a la derecha (CraftingPanel). Arrastrar = RequestMove (mover, juntar o intercambiar); clic derecho =
    // RequestSplit; clic en la barra rápida = RequestSelectSlot. Todo lo valida el host.
    public class InventoryWindow : ISlotHost
    {
        private readonly VisualElement _root;
        private readonly HudConfig _config;
        private readonly ItemTooltip _tooltip;
        private readonly InventorySlotGrid _grid;
        private readonly CraftingPanel _crafting;
        private PlayerInventory _inventory;

        public InventoryWindow(VisualElement hudRoot, UiTexts texts, HudConfig config, DragGhost ghost,
                               ItemTooltip tooltip, Action onClose)
        {
            _root = hudRoot.Q("inventoryWindow");
            _config = config;
            _tooltip = tooltip;
            _root.Q<Label>("inventoryTitle").text = texts.inventoryTitle;
            _root.Q<Label>("backpackLabel").text = texts.backpackLabel;
            _root.Q<Label>("hotbarLabel").text = texts.hotbarLabel;
            _root.Q<Label>("inventoryHint").text = texts.inventoryHint;
            var close = _root.Q<Button>("inventoryClose");
            close.text = texts.closeButton;
            close.focusable = false;
            close.clicked += onClose;
            HudLayout.AddRivets(_root);
            _grid = new InventorySlotGrid(_root.Q("backpackGrid"), _root.Q("windowHotbarGrid"), texts, this, ghost, config);
            _crafting = new CraftingPanel(_root.Q("craftPanel"), texts, config);
        }

        public bool IsOpen => !_root.ClassListContains("hud-hidden");
        public InventorySlotGrid Grid => _grid;
        public CraftingPanel Crafting => _crafting;

        public void Bind(PlayerInventory inventory, PlayerCrafting crafting)
        {
            _inventory = inventory;
            _grid.Bind(inventory);
            _crafting.Bind(crafting);
        }

        public void Show()
        {
            _root.RemoveFromClassList("hud-hidden");
            _grid.Refresh();
            _crafting.Refresh();
        }

        public void Hide()
        {
            _root.AddToClassList("hud-hidden");
            _tooltip.Hide();
        }

        public void OnInventoryChanged()
        {
            _grid.Refresh();
            _crafting.Refresh();
            _tooltip.Refresh();
        }

        public void OnSelectedChanged() => _grid.RefreshSelection();

        public void Tick()
        {
            _grid.Tick();
            _crafting.Tick();
        }

        // ---------- ISlotHost (ratón; también lo usan las pruebas) ----------

        public bool CanDrag(ItemSlotElement slot) => slot != null && !slot.Stack.IsEmpty;

        public void OnSlotClick(ItemSlotElement slot, int button)
        {
            if (_inventory == null || slot == null)
            {
                return;
            }
            if (button == 1)
            {
                if (slot.Stack.Count >= 2 && _inventory.RequestSplit(slot.Index))
                {
                    _grid.MarkPending(slot.Index, _config.pendingTimeout);
                }
                return;
            }
            if (PlayerInventory.IsHotbarSlot(slot.Index))
            {
                _inventory.RequestSelectSlot(slot.Index);
            }
        }

        public void OnSlotDrop(ItemSlotElement from, ItemSlotElement to)
        {
            if (_inventory == null || from == null || to == null || to.Zone != SlotZone.Inventory || to.Index == from.Index)
            {
                return;
            }
            if (_inventory.RequestMove(from.Index, to.Index))
            {
                _grid.MarkPending(from.Index, _config.pendingTimeout);
                _grid.MarkPending(to.Index, _config.pendingTimeout);
            }
        }

        public void OnSlotHover(ItemSlotElement slot, bool entered)
        {
            if (entered)
            {
                _tooltip.Show(slot);
            }
            else
            {
                _tooltip.Hide(slot);
            }
        }
    }
}
