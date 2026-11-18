using FaroALaDeriva.Inventory;

namespace FaroALaDeriva.Crafting
{
    // Resultado de una petición de crafteo (lo decide el host). No cambiar los valores: viajan por RPC.
    public enum CraftResult : byte
    {
        Crafted = 0,            // se quitaron los ingredientes y entró el resultado
        MissingIngredients = 1, // falta algún ingrediente: sin cambios
        NoSpace = 2,            // el resultado no cabe ni contando los huecos que dejan los ingredientes: sin cambios
        NotAtStation = 3,       // no hay mesa del tipo y piso de la receta al alcance (medido en el host)
        Soul = 4,               // el Alma no craftea
        Locked = 5,             // receta de un piso o zona aún no desbloqueados
        UnknownRecipe = 6       // id que no está en RecipeDatabase
    }

    // Aviso de una petición para el jugador local (HUD, audio). Llega por RPC del host al que pidió.
    public readonly struct CraftNotice
    {
        public readonly CraftResult Result;
        public readonly ushort RecipeId;

        public CraftNotice(CraftResult result, ushort recipeId)
        {
            Result = result;
            RecipeId = recipeId;
        }

        public override string ToString() => $"{Result} receta={RecipeId}";
    }

    // Reglas puras del crafteo (sin red): las usan el host, el panel y la depuración.
    public static class CraftingRules
    {
        // Receta desbloqueada con el piso del faro y la zona alcanzados.
        public static bool IsUnlocked(RecipeData recipe, int floor, int zone) =>
            recipe != null && recipe.RequiredFloor <= floor && recipe.UnlockZone <= zone;

        // La mesa sirve para la receta: mismo tipo y en el piso de la receta o más arriba.
        public static bool StationFits(RecipeData recipe, CraftingStation station) =>
            recipe != null && station != null && station.StationType == recipe.Station
            && station.Floor >= recipe.RequiredFloor;

        // El inventario tiene todos los ingredientes (lectura: vale en cualquier instancia).
        public static bool HasIngredients(RecipeData recipe, PlayerInventory inventory)
        {
            if (recipe == null || inventory == null)
            {
                return false;
            }
            foreach (var ingredient in recipe.Ingredients)
            {
                if (ingredient.item == null || inventory.Count(ingredient.item.Id) < ingredient.amount)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
