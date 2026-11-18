using System.Collections.Generic;
using FaroALaDeriva.Items;
using UnityEngine;

namespace FaroALaDeriva.Crafting
{
    // Catálogo de todas las recetas (F2-08). Resuelve id -> RecipeData en O(1) (diccionario al primer uso).
    // Acceso: NetworkLauncher.Instance.Settings.recipeDatabase, o el campo de PlayerCrafting (lo asigna PlayerBuilder).
    [CreateAssetMenu(fileName = "RecipeDatabase", menuName = "Faro a la Deriva/Crafting/Recipe Database")]
    public class RecipeDatabase : ScriptableObject
    {
        [Tooltip("Todas las recetas. Ids únicos y distintos de 0 (ver RecipeData.Id).")]
        [SerializeField] private List<RecipeData> recipes = new List<RecipeData>();

        private Dictionary<ushort, RecipeData> _byId;

        public IReadOnlyList<RecipeData> Recipes => recipes;
        public int Count => recipes.Count;

        public bool TryGet(ushort id, out RecipeData recipe)
        {
            recipe = null;
            if (id == 0)
            {
                return false;
            }
            EnsureLookup();
            return _byId.TryGetValue(id, out recipe);
        }

        public RecipeData Get(ushort id) => TryGet(id, out var recipe) ? recipe : null;

        private void EnsureLookup()
        {
            if (_byId != null)
            {
                return;
            }
            _byId = new Dictionary<ushort, RecipeData>(recipes.Count);
            foreach (var recipe in recipes)
            {
                // Nulos, id 0 y duplicados los avisa Validate(); aquí gana la primera.
                if (recipe != null && recipe.Id != 0 && !_byId.ContainsKey(recipe.Id))
                {
                    _byId.Add(recipe.Id, recipe);
                }
            }
        }

        private void OnEnable() => _byId = null;

        // Errores de configuración: huecos vacíos, ids 0 o duplicados, recetas mal hechas (sin resultado,
        // ingredientes nulos o repetidos, más de 4) y, si se pasa el catálogo, items que no están en él.
        public List<string> Validate(ItemDatabase items = null)
        {
            var errors = new List<string>();
            var seen = new Dictionary<ushort, RecipeData>();
            for (var i = 0; i < recipes.Count; i++)
            {
                var recipe = recipes[i];
                if (recipe == null)
                {
                    errors.Add($"Hueco {i} vacío");
                    continue;
                }
                recipe.Validate(errors);
                if (recipe.Id != 0)
                {
                    if (seen.TryGetValue(recipe.Id, out var other))
                    {
                        errors.Add(other != recipe
                            ? $"Id {recipe.Id} duplicado: '{other.name}' y '{recipe.name}'"
                            : $"'{recipe.name}' está dos veces en la lista");
                    }
                    else
                    {
                        seen.Add(recipe.Id, recipe);
                    }
                }
                if (items == null)
                {
                    continue;
                }
                if (recipe.Result != null && !items.Contains(recipe.Result.Id))
                {
                    errors.Add($"'{recipe.name}': el resultado {recipe.Result.name} no está en ItemDatabase");
                }
                foreach (var ingredient in recipe.Ingredients)
                {
                    if (ingredient.item != null && !items.Contains(ingredient.item.Id))
                    {
                        errors.Add($"'{recipe.name}': el ingrediente {ingredient.item.name} no está en ItemDatabase");
                    }
                }
            }
            return errors;
        }

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Crafting/CraftingBuilder.cs).
        public void EditorSetRecipes(IEnumerable<RecipeData> newRecipes)
        {
            recipes = new List<RecipeData>(newRecipes);
            _byId = null;
        }

        private void OnValidate()
        {
            _byId = null;
            foreach (var error in Validate())
            {
                Debug.LogWarning($"[Crafteo] RecipeDatabase '{name}': {error}", this);
            }
        }
#endif
    }
}
