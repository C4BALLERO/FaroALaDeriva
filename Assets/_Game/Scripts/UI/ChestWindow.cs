using System;
using System.Collections.Generic;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Items;
using FaroALaDeriva.Storage;
using UnityEngine;
using UnityEngine.UIElements;

namespace FaroALaDeriva.UI
{
    // Ventana del cofre compartido: ranuras del cofre arriba, inventario del jugador abajo y "Guardar recursos".
    // Clic en el cofre = sacar la pila (RequestWithdraw); clic en el inventario = depositarla (RequestDeposit);
    // clic derecho = la mitad. Arrastrar del inventario al cofre deposita, del cofre al inventario saca (el destino lo
    // elige el host: apila y luego primera vacía) y dentro del inventario mueve (RequestMove).
    // Dentro del cofre no se reordena: no hay petición para eso todavía.
    public class ChestWindow : ISlotHost
    {
        private readonly VisualElement _root;
        private readonly UiTexts _texts;
        private readonly HudConfig _config;
        private readonly DragGhost _ghost;
        private readonly ItemTooltip _tooltip;
        private readonly VisualElement _chestGrid;
        private readonly Label _title;
        private readonly Label _users;
        private readonly Label _slotsLabel;
        private readonly Label _result;
        private readonly InventorySlotGrid _grid;
        private readonly List<ItemSlotElement> _chestSlots = new List<ItemSlotElement>();
        private readonly List<float> _chestPendingUntil = new List<float>();
        private PlayerStorage _storage;
        private PlayerInventory _inventory;
        private SharedChest _chest;
        private float _resultHideAt;

        public ChestWindow(VisualElement hudRoot, UiTexts texts, HudConfig config, DragGhost ghost, ItemTooltip tooltip,
                           Action onClose)
        {
            _root = hudRoot.Q("chestWindow");
            _texts = texts;
            _config = config;
            _ghost = ghost;
            _tooltip = tooltip;
            _chestGrid = _root.Q("chestGrid");
            _title = _root.Q<Label>("chestTitle");
            _users = _root.Q<Label>("chestUsers");
            _slotsLabel = _root.Q<Label>("chestSlotsLabel");
            _result = _root.Q<Label>("chestResult");
            _root.Q<Label>("chestBackpackLabel").text = texts.chestInventoryLabel;
            _root.Q<Label>("chestHint").text = texts.chestHint;
            var close = _root.Q<Button>("chestClose");
            close.text = texts.closeButton;
            close.focusable = false;
            close.clicked += onClose;
            var deposit = _root.Q<Button>("depositResources");
            deposit.text = texts.depositResourcesButton;
            deposit.focusable = false;
            deposit.clicked += () => DepositResources();
            HudLayout.AddRivets(_root);
            _grid = new InventorySlotGrid(_root.Q("chestBackpackGrid"), _root.Q("chestHotbarGrid"), texts, this, ghost,
                config);
        }

        public bool IsOpen => !_root.ClassListContains("hud-hidden");
        public SharedChest Chest => _chest;
        public InventorySlotGrid Grid => _grid;
        public ItemSlotElement ChestSlot(int index) => index >= 0 && index < _chestSlots.Count ? _chestSlots[index] : null;
        public string ResultText => _result.text;

        public void Bind(PlayerStorage storage, PlayerInventory inventory)
        {
            _storage = storage;
            _inventory = inventory;
            _grid.Bind(inventory);
        }

        public void Show(SharedChest chest)
        {
            SetChest(chest);
            SetResult(null, NoticeKind.Neutral);
            _root.RemoveFromClassList("hud-hidden");
            _grid.Refresh();
            RefreshChest();
        }

        public void Hide()
        {
            SetChest(null);
            _root.AddToClassList("hud-hidden");
            _tooltip.Hide();
        }

        private void SetChest(SharedChest chest)
        {
            if (_chest == chest)
            {
                return;
            }
            if (_chest != null)
            {
                _chest.OnChestChanged -= RefreshChest;
                _chest.OnUsersChanged -= HandleUsers;
            }
            _chest = chest;
            if (_chest == null)
            {
                return;
            }
            _chest.OnChestChanged += RefreshChest;
            _chest.OnUsersChanged += HandleUsers;
            _title.text = _chest.DisplayName;
            BuildChestSlots(_chest.SlotCount);
        }

        private void BuildChestSlots(int count)
        {
            if (_chestSlots.Count == count)
            {
                return;
            }
            _chestGrid.Clear();
            _chestSlots.Clear();
            _chestPendingUntil.Clear();
            for (var i = 0; i < count; i++)
            {
                var slot = new ItemSlotElement(SlotZone.Chest, i);
                slot.AddManipulator(new SlotPointerManipulator(this, _ghost, _config.dragThreshold));
                _chestGrid.Add(slot);
                _chestSlots.Add(slot);
                _chestPendingUntil.Add(0f);
            }
        }

        private void RefreshChest()
        {
            if (_chest == null || !_chest.IsReady)
            {
                return;
            }
            BuildChestSlots(_chest.SlotCount);
            var db = _chest.Database;
            for (var i = 0; i < _chestSlots.Count; i++)
            {
                var stack = _chest.GetSlot(i);
                _chestSlots[i].Set(stack, db != null ? db.Get(stack.ItemId) : null);
                _chestPendingUntil[i] = 0f;
                _chestSlots[i].RemoveFromClassList("item-slot--pending");
            }
            _slotsLabel.text = UiTexts.Format(_texts.chestSlotsFormat, _chest.UsedSlotCount(), _chest.SlotCount);
            HandleUsers(_chest.UserCount);
            _tooltip.Refresh();
        }

        private void HandleUsers(int users)
        {
            _users.text = UiTexts.Format(_texts.chestUsersFormat, users);
        }

        public void OnInventoryChanged()
        {
            _grid.Refresh();
            _tooltip.Refresh();
        }

        public void OnSelectedChanged() => _grid.RefreshSelection();

        public void ShowResult(string text, NoticeKind kind) => SetResult(text, kind);

        private void SetResult(string text, NoticeKind kind)
        {
            _result.text = text ?? string.Empty;
            _result.EnableInClassList("result-line--good", kind == NoticeKind.Good);
            _result.EnableInClassList("result-line--bad", kind == NoticeKind.Bad);
            _resultHideAt = string.IsNullOrEmpty(text) ? 0f : Time.unscaledTime + _config.resultSeconds;
        }

        public void Tick()
        {
            _grid.Tick();
            var now = Time.unscaledTime;
            for (var i = 0; i < _chestSlots.Count; i++)
            {
                if (_chestPendingUntil[i] > 0f && now >= _chestPendingUntil[i])
                {
                    _chestPendingUntil[i] = 0f;
                    _chestSlots[i].RemoveFromClassList("item-slot--pending");
                }
            }
            if (_resultHideAt > 0f && now >= _resultHideAt)
            {
                SetResult(null, NoticeKind.Neutral);
            }
        }

        // ---------- Acciones (botones, ratón y pruebas) ----------

        public bool DepositResources() => _storage != null && _chest != null && _storage.RequestDepositResources(_chest);

        public bool Deposit(int inventorySlot, bool half)
        {
            var stack = _inventory != null ? _inventory.GetSlot(inventorySlot) : ItemStack.Empty;
            if (_storage == null || _chest == null || stack.IsEmpty)
            {
                return false;
            }
            if (!_storage.RequestDeposit(_chest, inventorySlot, half ? Mathf.Max(1, stack.Count / 2) : 0))
            {
                return false;
            }
            _grid.MarkPending(inventorySlot, _config.pendingTimeout);
            return true;
        }

        public bool Withdraw(int chestSlot, bool half)
        {
            var stack = _chest != null ? _chest.GetSlot(chestSlot) : ItemStack.Empty;
            if (_storage == null || _chest == null || stack.IsEmpty)
            {
                return false;
            }
            if (!_storage.RequestWithdraw(_chest, chestSlot, half ? Mathf.Max(1, stack.Count / 2) : 0))
            {
                return false;
            }
            if (chestSlot < _chestSlots.Count)
            {
                _chestPendingUntil[chestSlot] = Time.unscaledTime + _config.pendingTimeout;
                _chestSlots[chestSlot].AddToClassList("item-slot--pending");
            }
            return true;
        }

        // ---------- ISlotHost ----------

        public bool CanDrag(ItemSlotElement slot) => slot != null && !slot.Stack.IsEmpty;

        public void OnSlotClick(ItemSlotElement slot, int button)
        {
            if (slot == null || slot.Stack.IsEmpty)
            {
                return;
            }
            var half = button == 1;
            if (slot.Zone == SlotZone.Chest)
            {
                Withdraw(slot.Index, half);
            }
            else
            {
                Deposit(slot.Index, half);
            }
        }

        public void OnSlotDrop(ItemSlotElement from, ItemSlotElement to)
        {
            if (from == null || to == null || to == from)
            {
                return;
            }
            if (from.Zone == SlotZone.Inventory && to.Zone == SlotZone.Chest)
            {
                Deposit(from.Index, false);
            }
            else if (from.Zone == SlotZone.Chest && to.Zone == SlotZone.Inventory)
            {
                Withdraw(from.Index, false);
            }
            else if (from.Zone == SlotZone.Inventory && to.Zone == SlotZone.Inventory && _inventory != null
                     && _inventory.RequestMove(from.Index, to.Index))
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
