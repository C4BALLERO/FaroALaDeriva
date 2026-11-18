using System.Collections.Generic;
using System.Text;
using FaroALaDeriva.Cameras;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FaroALaDeriva.Crafting
{
    // Provisional hasta la ventana de crafteo (@ui, F2-10): panel OnGUI del jugador local con las recetas de la mesa
    // abierta (PlayerCrafting.OpenStation): coste, cuántos tienes de cada ingrediente, botón para craftear y el
    // último resultado. Solo visual y local: pide el crafteo por PlayerCrafting.RequestCraft (lo valida el host).
    // Mientras está abierto pide el cursor libre (UiCursor): la cámara no lo bloquea y los clics no golpean.
    // Se cierra con E (PlayerInteractor), con CraftingConfig.debugCloseKey, con su botón o al alejarse de la mesa.
    // Se apaga con CraftingConfig.showDebugPanel.
    [RequireComponent(typeof(PlayerCrafting))]
    public class PlayerCraftingDebugView : MonoBehaviour
    {
        [SerializeField] private CraftingConfig config;

        private const float Margin = 12f, RowHeight = 22f, ButtonWidth = 90f;

        private PlayerCrafting _crafting;
        private readonly List<RecipeData> _recipes = new List<RecipeData>();
        private readonly StringBuilder _sb = new StringBuilder();
        private CraftingStation _listedFor;
        private bool _cursorRequested;
        private GUIStyle _titleStyle, _rowStyle, _noticeStyle;

        private static readonly Color GoodColor = new Color(0.85f, 1f, 0.75f, 1f);
        private static readonly Color BadColor = new Color(1f, 0.75f, 0.55f, 1f);
        private static readonly Color LockedColor = new Color(0.7f, 0.7f, 0.7f, 1f);

        private void Awake()
        {
            _crafting = GetComponent<PlayerCrafting>();
        }

        private bool IsLocal => _crafting != null && _crafting.IsReady && _crafting.HasInputAuthority;
        private bool Visible => config != null && config.showDebugPanel && IsLocal && _crafting.OpenStation != null;

        private void Update()
        {
#if UNITY_EDITOR
            if (IsLocal)
            {
                CraftingDebug.PumpMppmCommands();
            }
#endif
            var visible = Visible;
            if (visible && config.debugCloseKey != Key.None && Keyboard.current != null
                && Keyboard.current[config.debugCloseKey].wasPressedThisFrame)
            {
                _crafting.CloseStationLocal();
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

        private void RefreshRecipes(CraftingStation station)
        {
            _listedFor = station;
            _recipes.Clear();
            var db = _crafting.Database;
            if (db == null || station == null)
            {
                return;
            }
            foreach (var recipe in db.Recipes)
            {
                if (recipe != null && recipe.Station == station.StationType)
                {
                    _recipes.Add(recipe);
                }
            }
        }

        private void OnGUI()
        {
            if (!Visible)
            {
                return;
            }
            var station = _crafting.OpenStation;
            if (station != _listedFor)
            {
                RefreshRecipes(station);
            }
            EnsureStyles();
            var inventory = _crafting.Inventory;
            var width = config.debugPanelWidth;
            var rowsPerRecipe = 2;
            var height = RowHeight * (3 + _recipes.Count * rowsPerRecipe) + Margin * 2f;
            var area = new Rect(Margin, Screen.height * 0.18f, width, height);
            GUI.Box(area, GUIContent.none);

            var y = area.y + Margin * 0.5f;
            var x = area.x + Margin;
            var inner = width - Margin * 2f;
            GUI.Label(new Rect(x, y, inner - 70f, RowHeight), $"[debug] {station.DisplayName} (piso {station.Floor})", _titleStyle);
            if (GUI.Button(new Rect(area.xMax - Margin - 64f, y, 64f, RowHeight - 2f), "Cerrar"))
            {
                _crafting.CloseStationLocal();
                return;
            }
            y += RowHeight * 1.2f;

            foreach (var recipe in _recipes)
            {
                var unlocked = CraftingRules.IsUnlocked(recipe, _crafting.UnlockedFloor, _crafting.UnlockedZone);
                var hasAll = CraftingRules.HasIngredients(recipe, inventory);
                var previous = GUI.color;
                GUI.color = !unlocked ? LockedColor : hasAll ? GoodColor : Color.white;
                GUI.Label(new Rect(x, y, inner - ButtonWidth, RowHeight),
                    $"#{recipe.Id} {recipe.DisplayName}{(recipe.ResultAmount > 1 ? $" x{recipe.ResultAmount}" : "")}" +
                    (unlocked ? string.Empty : $"  (bloqueada: piso {recipe.RequiredFloor}, zona {recipe.UnlockZone})"),
                    _rowStyle);
                GUI.color = previous;
                GUI.enabled = unlocked;
                if (GUI.Button(new Rect(area.xMax - Margin - ButtonWidth, y, ButtonWidth, RowHeight - 2f), "Craftear"))
                {
                    _crafting.RequestCraft(recipe.Id);
                }
                GUI.enabled = true;
                y += RowHeight;
                GUI.Label(new Rect(x + 14f, y, inner - 14f, RowHeight), Cost(recipe), _rowStyle);
                y += RowHeight;
            }

            if (_crafting.HasNotice && Time.unscaledTime - _crafting.LastNoticeTime <= config.resultNoticeSeconds)
            {
                var notice = _crafting.LastNotice;
                var previous = GUI.color;
                GUI.color = notice.Result == CraftResult.Crafted ? GoodColor : BadColor;
                GUI.Label(new Rect(x, y + RowHeight * 0.3f, inner, RowHeight), NoticeText(notice), _noticeStyle);
                GUI.color = previous;
            }
        }

        // "Madera 3/4 · Piedra 2/2"
        private string Cost(RecipeData recipe)
        {
            _sb.Clear();
            var inventory = _crafting.Inventory;
            foreach (var ingredient in recipe.Ingredients)
            {
                if (ingredient.item == null)
                {
                    continue;
                }
                if (_sb.Length > 0)
                {
                    _sb.Append("  ·  ");
                }
                var have = inventory != null ? inventory.Count(ingredient.item.Id) : 0;
                _sb.Append($"{ingredient.item.DisplayName} {have}/{ingredient.amount}");
            }
            return _sb.ToString();
        }

        private string NoticeText(CraftNotice notice)
        {
            var db = _crafting.Database;
            var name = db != null && db.TryGet(notice.RecipeId, out var recipe) ? recipe.DisplayName : $"#{notice.RecipeId}";
            switch (notice.Result)
            {
                case CraftResult.Crafted: return $"+ {name}";
                case CraftResult.MissingIngredients: return $"Faltan ingredientes para {name}";
                case CraftResult.NoSpace: return "Inventario lleno";
                case CraftResult.NotAtStation: return "Acércate a la mesa";
                case CraftResult.Soul: return "Un Alma no puede craftear";
                case CraftResult.Locked: return $"{name}: receta bloqueada";
                default: return $"Receta desconocida ({notice.RecipeId})";
            }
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
        }
    }
}
