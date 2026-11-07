using UnityEngine;
using UnityEngine.InputSystem;

namespace FaroALaDeriva.Inventory
{
    // Provisional hasta la HUD de inventario (@ui, F2-10): dibuja con OnGUI las 22 ranuras del jugador local
    // en la esquina superior derecha (mochila 2×8 arriba, barra rápida 1–6 abajo, la seleccionada con borde).
    // Solo visual: lee PlayerInventory, no cambia estado. Se apaga con InventoryConfig.showDebugView o su tecla.
    [RequireComponent(typeof(PlayerInventory))]
    public class PlayerInventoryDebugView : MonoBehaviour
    {
        [SerializeField] private InventoryConfig config;

        private const int BackpackColumns = 8;
        private const float Margin = 12f, Gap = 4f, RowGap = 10f;

        private PlayerInventory _inventory;
        private bool _visible = true;
        private GUIStyle _nameStyle, _countStyle, _indexStyle;

        private void Awake()
        {
            _inventory = GetComponent<PlayerInventory>();
        }

        private bool IsLocal => _inventory != null && _inventory.IsReady && _inventory.HasInputAuthority;

        private void Update()
        {
            if (!IsLocal)
            {
                return;
            }
#if UNITY_EDITOR
            InventoryDebug.PumpMppmCommands();
#endif
            var keyboard = Keyboard.current;
            if (config != null && config.debugToggleKey != Key.None && keyboard != null
                && keyboard[config.debugToggleKey].wasPressedThisFrame)
            {
                _visible = !_visible;
            }
        }

        private void OnGUI()
        {
            if (config == null || !config.showDebugView || !_visible || !IsLocal)
            {
                return;
            }
            EnsureStyles();
            var size = config.debugSlotSize;
            var gridWidth = BackpackColumns * size + (BackpackColumns - 1) * Gap;
            var left = Screen.width - Margin - gridWidth;
            var top = Margin;

            // Mochila: índices 6–21 en 2 filas de 8
            for (var i = 0; i < PlayerInventory.BackpackSize; i++)
            {
                var col = i % BackpackColumns;
                var row = i / BackpackColumns;
                var rect = new Rect(left + col * (size + Gap), top + row * (size + Gap), size, size);
                DrawSlot(rect, PlayerInventory.BackpackStart + i, false);
            }

            // Barra rápida: índices 0–5, debajo y centrada
            var backpackRows = Mathf.CeilToInt(PlayerInventory.BackpackSize / (float)BackpackColumns);
            var hotbarTop = top + backpackRows * (size + Gap) + RowGap;
            var hotbarWidth = PlayerInventory.HotbarSize * size + (PlayerInventory.HotbarSize - 1) * Gap;
            var hotbarLeft = left + (gridWidth - hotbarWidth) * 0.5f;
            for (var i = 0; i < PlayerInventory.HotbarSize; i++)
            {
                var rect = new Rect(hotbarLeft + i * (size + Gap), hotbarTop, size, size);
                DrawSlot(rect, i, i == _inventory.SelectedSlot);
            }

            var hint = $"[debug] Inventario ({config.debugToggleKey}: ocultar)";
            GUI.Label(new Rect(left, hotbarTop + size + 2f, gridWidth, 20f), hint, _indexStyle);
        }

        private void DrawSlot(Rect rect, int index, bool selected)
        {
            var previous = GUI.color;
            GUI.color = selected ? config.debugSelectedColor : new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);

            var inner = new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, rect.height - 6f);
            GUI.color = new Color(0.12f, 0.14f, 0.18f, 0.85f);
            GUI.DrawTexture(inner, Texture2D.whiteTexture);

            var stack = _inventory.GetSlot(index);
            if (!stack.IsEmpty)
            {
                var db = _inventory.Database;
                var item = db != null ? db.Get(stack.ItemId) : null;
                GUI.color = item != null ? item.PlaceholderColor : Color.magenta;
                GUI.DrawTexture(new Rect(inner.x + 2f, inner.y + 2f, inner.width - 4f, inner.height - 4f), Texture2D.whiteTexture);
                GUI.color = previous;
                var label = item != null ? Abbreviate(item.DisplayName) : $"#{stack.ItemId}";
                GUI.Label(inner, label, _nameStyle);
                GUI.Label(inner, stack.Count.ToString(), _countStyle);
            }
            GUI.color = previous;
            // Número de ranura: 1–6 en la barra rápida, índice real en la mochila
            var number = PlayerInventory.IsHotbarSlot(index) ? (index + 1).ToString() : index.ToString();
            GUI.Label(new Rect(inner.x + 2f, inner.y, inner.width, 14f), number, _indexStyle);
        }

        private static string Abbreviate(string name)
        {
            const int maxChars = 6;
            return string.IsNullOrEmpty(name) || name.Length <= maxChars ? name : name.Substring(0, maxChars);
        }

        private void EnsureStyles()
        {
            if (_nameStyle != null)
            {
                return;
            }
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
