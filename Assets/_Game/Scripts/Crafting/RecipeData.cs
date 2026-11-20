using System;
using System.Collections.Generic;
using FaroALaDeriva.Items;
using UnityEngine;

namespace FaroALaDeriva.Crafting
{
    // Categoría de una receta (GDD §3). Solo dato: no cambiar los valores (se guardan en los assets).
    public enum RecipeCategory : byte
    {
        Tool = 0,
        Weapon = 1,
        Consumable = 2,
        Trap = 3,
        LighthousePart = 4
    }

    // Tipo de mesa donde se craftea (GDD §3: se craftea en mesas de los pisos del faro; §4: piso 1 mesa de trabajo,
    // piso 2 Taller). No cambiar los valores (se guardan en los assets): las mesas nuevas se añaden al final.
    public enum CraftingStationType : byte
    {
        Workbench = 0, // mesa de trabajo (piso 1, Base)
        Workshop = 1   // mesa del Taller (piso 2, F3-12): herramientas y armas de metal; trampas (F4-09)
    }

    // Un ingrediente: item y unidades.
    [Serializable]
    public struct RecipeIngredient
    {
        public ItemData item;
        [Min(1)] public int amount;

        public RecipeIngredient(ItemData item, int amount)
        {
            this.item = item;
            this.amount = amount;
        }

        public ushort ItemId => item != null ? item.Id : ItemStack.EmptyId;
    }

    // Datos de diseño de una receta (F2-08). En red solo viaja Id; el asset se recupera con RecipeDatabase.TryGet.
    [CreateAssetMenu(fileName = "RecipeData", menuName = "Faro a la Deriva/Crafting/Recipe Data")]
    public class RecipeData : ScriptableObject
    {
        public const int MaxIngredients = 4;

        [Header("Identidad")]
        [Tooltip("Id numérico estable y único (1..65535). 0 = ninguna. No cambiarlo ni reutilizarlo: viaja por RPC " +
                 "y lo podrá guardar la partida. Rangos: 1–49 herramientas, 50–99 armas, 100–149 consumibles, " +
                 "150–199 trampas, 200–249 piezas del faro.")]
        [SerializeField] private ushort id;

        [SerializeField] private RecipeCategory category = RecipeCategory.Tool;

        [Header("Resultado")]
        [SerializeField] private ItemData result;
        [Min(1)] [SerializeField] private int resultAmount = 1;

        [Header("Ingredientes (máx. 4, sin repetir item)")]
        [SerializeField] private List<RecipeIngredient> ingredients = new List<RecipeIngredient>();

        [Header("Dónde y cuándo")]
        [Tooltip("Mesa en la que se craftea.")]
        [SerializeField] private CraftingStationType station = CraftingStationType.Workbench;

        [Tooltip("Piso del faro que la desbloquea (1 = Base). La mesa usada debe estar en ese piso o más arriba.")]
        [Min(1)] [SerializeField] private int requiredFloor = 1;

        [Tooltip("Zona del mar que la desbloquea (1 = Zona 1).")]
        [Min(1)] [SerializeField] private int unlockZone = 1;

        [Tooltip("Segundos de crafteo. 0 = instantáneo. Por ahora todas son instantáneas: el valor aún no se aplica.")]
        [Min(0f)] [SerializeField] private float craftSeconds;

        public ushort Id => id;
        public RecipeCategory Category => category;
        public ItemData Result => result;
        public int ResultAmount => resultAmount;
        public ushort ResultId => result != null ? result.Id : ItemStack.EmptyId;
        public IReadOnlyList<RecipeIngredient> Ingredients => ingredients;
        public CraftingStationType Station => station;
        public int RequiredFloor => requiredFloor;
        public int UnlockZone => unlockZone;
        public float CraftSeconds => craftSeconds;
        public string DisplayName => result != null ? result.DisplayName : name;

        // Errores de configuración de esta receta. Lista vacía = correcta.
        public void Validate(List<string> errors)
        {
            if (id == 0)
            {
                errors.Add($"'{name}' tiene id 0 (reservado)");
            }
            if (result == null)
            {
                errors.Add($"'{name}' no tiene resultado");
            }
            if (ingredients.Count == 0)
            {
                errors.Add($"'{name}' no tiene ingredientes");
            }
            if (ingredients.Count > MaxIngredients)
            {
                errors.Add($"'{name}' tiene {ingredients.Count} ingredientes (máx. {MaxIngredients})");
            }
            for (var i = 0; i < ingredients.Count; i++)
            {
                var ingredient = ingredients[i];
                if (ingredient.item == null)
                {
                    errors.Add($"'{name}': ingrediente {i} sin item");
                    continue;
                }
                if (ingredient.amount <= 0)
                {
                    errors.Add($"'{name}': ingrediente {ingredient.item.DisplayName} con cantidad {ingredient.amount}");
                }
                if (result != null && ingredient.item == result)
                {
                    errors.Add($"'{name}': el resultado no puede ser ingrediente");
                }
                for (var j = 0; j < i; j++)
                {
                    if (ingredients[j].item == ingredient.item)
                    {
                        errors.Add($"'{name}': {ingredient.item.DisplayName} repetido (súmalo en un solo ingrediente)");
                    }
                }
            }
        }

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Crafting/CraftingBuilder.cs).
        public void EditorSetup(ushort newId, RecipeCategory newCategory, ItemData newResult, int newResultAmount,
                                IEnumerable<RecipeIngredient> newIngredients, CraftingStationType newStation,
                                int newRequiredFloor, int newUnlockZone, float newCraftSeconds)
        {
            id = newId;
            category = newCategory;
            result = newResult;
            resultAmount = Mathf.Max(1, newResultAmount);
            ingredients = new List<RecipeIngredient>(newIngredients);
            station = newStation;
            requiredFloor = Mathf.Max(1, newRequiredFloor);
            unlockZone = Mathf.Max(1, newUnlockZone);
            craftSeconds = Mathf.Max(0f, newCraftSeconds);
        }

        private void OnValidate()
        {
            var errors = new List<string>();
            Validate(errors);
            foreach (var error in errors)
            {
                Debug.LogWarning($"[Crafteo] {error}", this);
            }
        }
#endif
    }
}
