using FaroALaDeriva.Cameras;
using FaroALaDeriva.Inventory;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FaroALaDeriva.Storage
{
    // Provisional hasta la ventana del cofre (@ui, F2-10): panel OnGUI del jugador local con las ranuras del cofre
    // abierto (PlayerStorage.OpenChest) y las de su inventario. Clic en una ranura del cofre = sacarla; clic en una del
    // inventario = depositarla (clic derecho: la mitad). Botón "Depositar recursos". Solo visual y local: pide los
    // movimientos por PlayerStorage (los valida el host).
    // Mientras está abierto pide el cursor libre (UiCursor): la cámara no lo bloquea y los clics no golpean.
    // Se cierra con E (PlayerInteractor), con StorageConfig.debugCloseKey, con su botón, al alejarse o como Alma.
    // Se apaga con StorageConfig.showDebugPanel.
    [RequireComponent(typeof(PlayerStorage))]
    public class PlayerStorageDebugView : MonoBehaviour
    {
        [SerializeField] private StorageConfig config;

        private const int Columns = 8;
        private const float Margin = 12f, Gap = 4f, RowHeight = 22f;

        private PlayerStorage _storage;
        private bool _cursorRequested;
        private GUIStyle _titleStyle, _rowStyle, _nameStyle, _countStyle, _indexStyle, _noticeStyle;

        private static readonly Color GoodColor = new Color(0.85f, 1f, 0.75f, 1f);
        private static readonly Color BadColor = new Color(1f, 0.75f, 0.55f, 1f);

        private void Awake()
        {
            _storage = GetComponent<PlayerStorage>();
        }

        private bool IsLocal => _storage != null && _storage.IsReady && _storage.HasInputAuthority;
        private bool Visible => config != null && config.showDebugPanel && IsLocal && _storage.OpenChest != null;

        private void Update()
        {
#if UNITY_EDITOR
            if (IsLocal)
            {
                StorageDebug.PumpMppmCommands();
            }
#endif
            var visible = Visible;
            if (visible && config.debugCloseKey != Key.None && Keyboard.current != null
                && Keyboard.current[config.debugCloseKey].wasPressedThisFrame)
            {
                _storage.CloseChestLocal();
                visible = false;
            }
            SetCursorRequest(visible);
        }

        private void OnDisable() => SetCursorRequest(false);

        private void SetCursorRequest(bool free)
        {
            if (_cursorRequested == free)
            {
                return;
            }
            _cursorRequested = free;
            UiCursor.Request(this, free);
        }

        private void OnGUI()
        {
            if (!Visible)
            {
                return;
            }
            EnsureStyles();
            var chest = _storage.OpenChest;
            var inventory = _storage.Inventory;
            var size = config.debugSlotSize;
            var gridWidth = Columns * size + (Columns - 1) * Gap;
            var chestRows = Mathf.CeilToInt(chest.SlotCount / (float)Columns);
            var backpackRows = Mathf.CeilToInt(PlayerInventory.BackpackSize / (float)Columns);
            // Título, cofre, cabecera del inventario, mochila, barra rápida, ayuda y aviso
            var height = Margin + RowHeight * 4.3f + (chestRows + backpackRows + 1) * (size + Gap) + Gap * 2f;
            var area = new Rect(Margin, Screen.height * 0.16f, gridWidth + Margin * 2f, height);
            GUI.Box(area, GUIContent.none);

            var x = area.x + Margin;
            var y = area.y + Margin * 0.5f;
            GUI.Label(new Rect(x, y, gridWidth - 70f, RowHeight),
                $"[debug] {chest.DisplayName} {chest.UsedSlotCount()}/{chest.SlotCount} · lo usan {chest.UserCount}",
                _titleStyle);
            if (GUI.Button(new Rect(x + gridWidth - 64f, y, 64f, RowHeight - 2f), "Cerrar"))
            {
                _storage.CloseChestLocal();
                return;
            }
            y += RowHeight * 1.2f;

            // Cofre: clic = sacar
            for (var i = 0; i < chest.SlotCount; i++)
            {
                var rect = new Rect(x + (i % Columns) * (size + Gap), y + (i / Columns) * (size + Gap), size, size);
                if (DrawSlot(rect, chest.GetSlot(i), i.ToString(), inventory, out var half))
                {
                    var stack = chest.GetSlot(i);
                    _storage.RequestWithdraw(chest, i, half ? Mathf.Max(1, stack.Count / 2) : 0);
                }
            }
            y += chestRows * (size + Gap) + Gap;

            GUI.Label(new Rect(x, y, gridWidth - 170f, RowHeight), "Tu inventario (clic: depositar)", _rowStyle);
            if (GUI.Button(new Rect(x + gridWidth - 160f, y, 160f, RowHeight - 2f), "Depositar recursos"))
            {
                _storage.RequestDepositResources(chest);
            }
            y += RowHeight * 1.1f;

            // Mochila (6–21) y barra rápida (0–5) debajo, como en la vista del inventario
            for (var i = 0; i < PlayerInventory.BackpackSize; i++)
            {
                var index = PlayerInventory.BackpackStart + i;
                var rect = new Rect(x + (i % Columns) * (size + Gap), y + (i / Columns) * (size + Gap), size, size);
                if (DrawSlot(rect, inventory.GetSlot(index), index.ToString(), inventory, out var half))
                {
                    RequestDeposit(chest, index, half);
                }
            }
            y += backpackRows * (size + Gap) + Gap;
            for (var i = 0; i < PlayerInventory.HotbarSize; i++)
            {
                var rect = new Rect(x + i * (size + Gap), y, size, size);
                if (DrawSlot(rect, inventory.GetSlot(i), (i + 1).ToString(), inventory, out var half))
                {
                    RequestDeposit(chest, i, half);
                }
            }
            y += size + Gap;

            GUI.Label(new Rect(x, y, gridWidth, RowHeight),
                $"Clic: pila entera · Clic derecho: la mitad · {config.debugCloseKey} o E: cerrar", _indexStyle);
            y += RowHeight;

            if (_storage.HasNotice && Time.unscaledTime - _storage.LastNoticeTime <= config.resultNoticeSeconds)
            {
                var notice = _storage.LastNotice;
                var previous = GUI.color;
                GUI.color = notice.Success ? GoodColor : BadColor;
                GUI.Label(new Rect(x, y, gridWidth, RowHeight), NoticeText(notice, chest), _noticeStyle);
                GUI.color = previous;
            }
        }

        private void RequestDeposit(SharedChest chest, int slot, bool half)
        {
            var stack = _storage.Inventory.GetSlot(slot);
            _storage.RequestDeposit(chest, slot, half ? Mathf.Max(1, stack.Count / 2) : 0);
        }

        // Dibuja una ranura y devuelve true si se hizo clic en ella (half = clic derecho).
        private bool DrawSlot(Rect rect, Items.ItemStack stack, string number, PlayerInventory inventory, out bool half)
        {
            half = false;
            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            var inner = new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, rect.height - 6f);
            GUI.color = new Color(0.12f, 0.14f, 0.18f, 0.85f);
            GUI.DrawTexture(inner, Texture2D.whiteTexture);
            if (!stack.IsEmpty)
            {
                var db = inventory.Database;
                var item = db != null ? db.Get(stack.ItemId) : null;
                GUI.color = item != null ? item.PlaceholderColor : Color.magenta;
                GUI.DrawTexture(new Rect(inner.x + 2f, inner.y + 2f, inner.width - 4f, inner.height - 4f), Texture2D.whiteTexture);
                GUI.color = previous;
                GUI.Label(inner, item != null ? Abbreviate(item.DisplayName) : $"#{stack.ItemId}", _nameStyle);
                GUI.Label(inner, stack.Count.ToString(), _countStyle);
            }
            GUI.color = previous;
            GUI.Label(new Rect(inner.x + 2f, inner.y, inner.width, 14f), number, _indexStyle);

            var e = Event.current;
            if (e.type == EventType.MouseDown && rect.Contains(e.mousePosition) && !stack.IsEmpty)
            {
                half = e.button == 1;
                e.Use();
                return true;
            }
            return false;
        }

        private string NoticeText(StorageNotice notice, SharedChest chest)
        {
            var name = notice.ItemId != 0 ? chest.ItemName(notice.ItemId) : "recursos";
            var verb = notice.Action == StorageAction.Withdraw ? "Sacas" : "Guardas";
            switch (notice.Result)
            {
                case StorageResult.Moved: return $"{verb} {notice.Moved} de {name}";
                case StorageResult.Partial:
                    return $"{verb} {notice.Moved} de {name}; el resto no cabe" +
                           (notice.Action == StorageAction.Withdraw ? " en tu inventario" : " en el cofre");
                case StorageResult.ChestFull: return "El cofre está lleno";
                case StorageResult.InventoryFull: return "Tu inventario está lleno";
                case StorageResult.TooFar: return "Acércate al cofre";
                case StorageResult.Soul: return "Un Alma no puede usar el cofre";
                case StorageResult.NothingToDeposit: return "No llevas recursos";
                case StorageResult.EmptySlot: return "Esa ranura está vacía";
                default: return $"No se pudo ({notice.Result})";
            }
        }

        private static string Abbreviate(string name)
        {
            const int maxChars = 6;
            return string.IsNullOrEmpty(name) || name.Length <= maxChars ? name : name.Substring(0, maxChars);
        }

        private void EnsureStyles()
        {
            if (_titleStyle != null)
            {
                return;
            }
            _titleStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 15 };
            _rowStyle = new GUIStyle(GUI.skin.label) { fontSize = 13 };
            _noticeStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 14 };
            _nameStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter, fontSize = 11, fontStyle = FontStyle.Bold,
                normal = { textColor = Color.black }
            };
            _countStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.LowerRight, fontSize = 12, fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            _indexStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.UpperLeft, fontSize = 10,
                normal = { textColor = new Color(1f, 1f, 1f, 0.8f) }
            };
        }
    }
}
