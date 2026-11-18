using System.Collections.Generic;
using FaroALaDeriva.Crafting;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Items;
using UnityEngine;
using UnityEngine.UIElements;

namespace FaroALaDeriva.UI
{
    // Sección de crafteo de la ventana de inventario. Se ve siempre; "Craftear" solo se activa con una mesa abierta
    // (PlayerCrafting.OpenStation, E en la mesa), la receta desbloqueada y los ingredientes en el inventario.
    // Pide la receta con PlayerCrafting.RequestCraft: el host valida y responde (OnCraftResult).
    public class CraftingPanel
    {
        private class Row
        {
            public RecipeData Recipe;
            public VisualElement Root;
            public ItemSlotElement Result;
            public Label[] Ingredients;
            public Label Locked;
            public Button Craft;
        }

        private readonly UiTexts _texts;
        private readonly HudConfig _config;
        private readonly Label _station;
        private readonly ScrollView _list;
        private readonly Label _result;
        private readonly List<Row> _rows = new List<Row>();
        private PlayerCrafting _crafting;
        private CraftingStation _listedFor;
        private bool _listed;
        private float _waitUntil;
        private float _resultHideAt;

        public CraftingPanel(VisualElement root, UiTexts texts, HudConfig config)
        {
            _texts = texts;
            _config = config;
            root.Q<Label>("craftTitle").text = texts.craftTitle;
            _station = root.Q<Label>("craftStation");
            _list = root.Q<ScrollView>("recipeList");
            _result = root.Q<Label>("craftResult");
        }

        public void Bind(PlayerCrafting crafting)
        {
            _crafting = crafting;
            _listed = false;
            _waitUntil = 0f;
            SetResult(null, NoticeKind.Neutral);
        }

        public PlayerCrafting Crafting => _crafting;
        public int RowCount => _rows.Count;

        // Recetas de la mesa abierta; sin mesa, todas (para consultar costes).
        public void Refresh()
        {
            if (_crafting == null || !_crafting.IsReady)
            {
                return;
            }
            var station = _crafting.OpenStation;
            if (!_listed || station != _listedFor)
            {
                Rebuild(station);
            }
            _station.text = station != null
                ? UiTexts.Format(_texts.craftAtStationFormat, station.DisplayName, station.Floor)
                : _texts.craftNeedStation;
            _station.EnableInClassList("craft-station--active", station != null);

            var inventory = _crafting.Inventory;
            var waiting = Time.unscaledTime < _waitUntil;
            foreach (var row in _rows)
            {
                var recipe = row.Recipe;
                var unlocked = CraftingRules.IsUnlocked(recipe, _crafting.UnlockedFloor, _crafting.UnlockedZone);
                var hasAll = CraftingRules.HasIngredients(recipe, inventory);
                row.Root.EnableInClassList("recipe-row--locked", !unlocked);
                row.Locked.style.display = unlocked ? DisplayStyle.None : DisplayStyle.Flex;
                row.Locked.text = UiTexts.Format(_texts.recipeLockedFormat, recipe.RequiredFloor, recipe.UnlockZone);
                row.Result.Set(new ItemStack(recipe.ResultId, recipe.ResultAmount), recipe.Result);
                for (var i = 0; i < row.Ingredients.Length; i++)
                {
                    var ingredient = recipe.Ingredients[i];
                    if (ingredient.item == null)
                    {
                        continue;
                    }
                    var have = inventory != null ? inventory.Count(ingredient.item.Id) : 0;
                    var ok = have >= ingredient.amount;
                    row.Ingredients[i].text = UiTexts.Format(_texts.ingredientFormat, ingredient.item.DisplayName, have,
                        ingredient.amount);
                    row.Ingredients[i].EnableInClassList("ingredient--ok", ok);
                    row.Ingredients[i].EnableInClassList("ingredient--missing", !ok);
                }
                var canCraft = station != null && CraftingRules.StationFits(recipe, station) && unlocked && hasAll
                               && !waiting;
                row.Craft.SetEnabled(canCraft);
            }
        }

        private void Rebuild(CraftingStation station)
        {
            _listed = true;
            _listedFor = station;
            _rows.Clear();
            _list.Clear();
            var db = _crafting.Database;
            if (db == null)
            {
                return;
            }
            foreach (var recipe in db.Recipes)
            {
                if (recipe == null || recipe.Result == null || (station != null && recipe.Station != station.StationType))
                {
                    continue;
                }
                _rows.Add(CreateRow(recipe));
            }
            if (_rows.Count == 0)
            {
                _list.Add(new Label(_texts.noRecipes));
            }
        }

        private Row CreateRow(RecipeData recipe)
        {
            var row = new Row { Recipe = recipe, Root = new VisualElement() };
            row.Root.AddToClassList("recipe-row");
            row.Result = new ItemSlotElement(SlotZone.Inventory, -1) { pickingMode = PickingMode.Ignore };
            row.Root.Add(row.Result);

            var info = new VisualElement();
            info.AddToClassList("recipe-info");
            var name = new Label(recipe.ResultAmount > 1 ? $"{recipe.DisplayName} ×{recipe.ResultAmount}" : recipe.DisplayName);
            name.AddToClassList("recipe-name");
            info.Add(name);
            var ingredients = new VisualElement();
            ingredients.AddToClassList("recipe-ingredients");
            row.Ingredients = new Label[recipe.Ingredients.Count];
            for (var i = 0; i < row.Ingredients.Length; i++)
            {
                var label = new Label();
                label.AddToClassList("ingredient");
                row.Ingredients[i] = label;
                ingredients.Add(label);
            }
            info.Add(ingredients);
            row.Locked = new Label();
            row.Locked.AddToClassList("recipe-locked");
            info.Add(row.Locked);
            row.Root.Add(info);

            row.Craft = new Button(() => Craft(recipe)) { text = _texts.craftButton, focusable = false };
            row.Craft.AddToClassList("wood-button");
            row.Root.Add(row.Craft);
            _list.Add(row.Root);
            return row;
        }

        // Mismo método que llama el botón "Craftear" (también para pruebas).
        public bool Craft(RecipeData recipe)
        {
            if (_crafting == null || recipe == null || !_crafting.RequestCraft(recipe.Id))
            {
                return false;
            }
            // Evita dobles clics mientras el host responde.
            _waitUntil = Time.unscaledTime + _config.pendingTimeout;
            Refresh();
            return true;
        }

        public bool CraftById(ushort recipeId)
        {
            foreach (var row in _rows)
            {
                if (row.Recipe.Id == recipeId)
                {
                    return row.Craft.enabledSelf && Craft(row.Recipe);
                }
            }
            return false;
        }

        public bool IsCraftEnabled(ushort recipeId)
        {
            foreach (var row in _rows)
            {
                if (row.Recipe.Id == recipeId)
                {
                    return row.Craft.enabledSelf;
                }
            }
            return false;
        }

        public void ShowResult(string text, NoticeKind kind)
        {
            _waitUntil = 0f;
            SetResult(text, kind);
            Refresh();
        }

        private void SetResult(string text, NoticeKind kind)
        {
            _result.text = text ?? string.Empty;
            _result.EnableInClassList("result-line--good", kind == NoticeKind.Good);
            _result.EnableInClassList("result-line--bad", kind == NoticeKind.Bad);
            _resultHideAt = string.IsNullOrEmpty(text) ? 0f : Time.unscaledTime + _config.resultSeconds;
        }

        public string ResultText => _result.text;

        public void Tick()
        {
            if (_resultHideAt > 0f && Time.unscaledTime >= _resultHideAt)
            {
                SetResult(null, NoticeKind.Neutral);
            }
            if (_waitUntil > 0f && Time.unscaledTime >= _waitUntil)
            {
                _waitUntil = 0f;
                Refresh();
            }
        }
    }
}
