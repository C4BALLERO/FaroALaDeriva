using FaroALaDeriva.Boat;
using FaroALaDeriva.Combat;
using FaroALaDeriva.Crafting;
using FaroALaDeriva.Enemies;
using FaroALaDeriva.Gathering;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Lighthouse;
using FaroALaDeriva.Storage;
using FaroALaDeriva.World.ResourceNodes;

namespace FaroALaDeriva.UI
{
    // Convierte los resultados que manda el host (recolección, combate, crafteo, cofre) en el texto de los avisos.
    // Los textos salen de UiTexts. null = no se avisa.
    public static class HudMessages
    {
        public static string Gather(UiTexts t, GatherNotice notice, PlayerInventory inventory, GatheringConfig config,
                                    out NoticeKind kind)
        {
            kind = NoticeKind.Bad;
            switch (notice.Result)
            {
                case GatherResult.Gathered:
                    kind = NoticeKind.Good;
                    var name = ItemName(inventory, notice.ItemId);
                    return notice.Lost > 0
                        ? UiTexts.Format(t.gatheredLostFormat, notice.Amount, name, notice.Lost)
                        : UiTexts.Format(t.gatheredFormat, notice.Amount, name);
                case GatherResult.NeedTool:
                    var minTier = ToolData.MinTier;
                    if (ResourceNodeRegistry.TryGet(notice.NodeId, out var node) && node.Data != null)
                    {
                        minTier = node.Data.MinToolTier;
                    }
                    var tool = config != null
                        ? config.RequiredToolName(notice.Tool, minTier)
                        : GatheringConfig.TypeName(notice.Tool);
                    return UiTexts.Format(t.needToolFormat, tool);
                case GatherResult.InventoryFull:
                    return t.inventoryFull;
                default:
                    return null; // NoTarget, Soul, NotReady: sin aviso
            }
        }

        public static string Attack(UiTexts t, AttackNotice notice, out NoticeKind kind)
        {
            kind = NoticeKind.Neutral;
            if (notice.Hits <= 0)
            {
                return null; // golpe al aire: sin aviso
            }
            var damage = UnityEngine.Mathf.RoundToInt(notice.Damage);
            var text = notice.Hits == 1
                ? UiTexts.Format(t.hitOneFormat, damage)
                : UiTexts.Format(t.hitManyFormat, damage, notice.Hits);
            if (notice.Kills == 1)
            {
                text += t.killOneSuffix;
            }
            else if (notice.Kills > 1)
            {
                text += UiTexts.Format(t.killManySuffix, notice.Kills);
            }
            if (notice.BeamHits > 0)
            {
                text += t.beamSuffix;
            }
            return text;
        }

        public static string Craft(UiTexts t, CraftNotice notice, RecipeDatabase db, out NoticeKind kind)
        {
            kind = notice.Result == CraftResult.Crafted ? NoticeKind.Good : NoticeKind.Bad;
            RecipeData recipe = null;
            var hasRecipe = db != null && db.TryGet(notice.RecipeId, out recipe) && recipe != null;
            var name = hasRecipe ? recipe.DisplayName : $"#{notice.RecipeId}";
            switch (notice.Result)
            {
                case CraftResult.Crafted:
                    return UiTexts.Format(t.craftedFormat, hasRecipe ? recipe.ResultAmount : 1, name);
                case CraftResult.MissingIngredients: return UiTexts.Format(t.craftMissingFormat, name);
                case CraftResult.NoSpace: return UiTexts.Format(t.craftNoSpaceFormat, name);
                case CraftResult.NotAtStation: return t.craftNotAtStation;
                case CraftResult.Soul: return t.craftSoul;
                case CraftResult.Locked: return UiTexts.Format(t.craftLockedFormat, name);
                default: return t.craftUnknown;
            }
        }

        public static string Storage(UiTexts t, StorageNotice notice, PlayerInventory inventory, out NoticeKind kind)
        {
            kind = notice.Success ? NoticeKind.Good : NoticeKind.Bad;
            if (notice.Success)
            {
                string text;
                switch (notice.Action)
                {
                    case StorageAction.Withdraw:
                        text = UiTexts.Format(t.withdrawnFormat, notice.Moved, ItemName(inventory, notice.ItemId));
                        break;
                    case StorageAction.DepositResources:
                        text = UiTexts.Format(t.depositedResourcesFormat, notice.Moved);
                        break;
                    default:
                        text = UiTexts.Format(t.depositedFormat, notice.Moved, ItemName(inventory, notice.ItemId));
                        break;
                }
                return notice.Result == StorageResult.Partial ? text + t.partialSuffix : text;
            }
            switch (notice.Result)
            {
                case StorageResult.EmptySlot: return t.storageEmptySlot;
                case StorageResult.ChestFull: return t.storageChestFull;
                case StorageResult.InventoryFull: return t.storageInventoryFull;
                case StorageResult.TooFar: return t.storageTooFar;
                case StorageResult.Soul: return t.storageSoul;
                case StorageResult.InvalidSlot: return t.storageInvalidSlot;
                case StorageResult.NothingToDeposit: return t.storageNothingToDeposit;
                default: return t.storageNoChest;
            }
        }

        // Botín de un eco abatido (EnemyLoot): "+1 Aceite de Luz", parcial o perdido por inventario lleno.
        public static string Loot(UiTexts t, EnemyLootNotice notice, PlayerInventory inventory, out NoticeKind kind)
        {
            var name = ItemName(inventory, notice.ItemId);
            if (notice.Given <= 0)
            {
                kind = NoticeKind.Bad;
                return notice.Lost > 0 ? UiTexts.Format(t.lootLostFormat, notice.Lost, name) : null;
            }
            kind = NoticeKind.Good;
            return notice.Lost > 0
                ? UiTexts.Format(t.gatheredLostFormat, notice.Given, name, notice.Lost)
                : UiTexts.Format(t.gatheredFormat, notice.Given, name);
        }

        // Carga de Aceite de Luz en la lámpara del faro (F2-14). Solo llega al jugador que cargó.
        public static string Lamp(UiTexts t, LampLoadNotice notice, out NoticeKind kind)
        {
            kind = notice.Success ? NoticeKind.Good : NoticeKind.Bad;
            switch (notice.Result)
            {
                case LampLoadResult.Loaded:
                    return UiTexts.Format(t.lampLoadedFormat, UnityEngine.Mathf.RoundToInt(notice.FuelAdded), notice.Units);
                case LampLoadResult.NoOil: return t.lampNoOil;
                case LampLoadResult.Full: return t.lampFull;
                case LampLoadResult.TooFar: return t.lampTooFar;
                case LampLoadResult.Soul: return t.lampSoul;
                default: return t.lampNotReady;
            }
        }

        // Bote de remos (F3-10): botar un bote nuevo en el amarre. Solo llega al jugador que lo intentó.
        public static string BoatBuild(UiTexts t, BoatBuildNotice notice, out NoticeKind kind)
        {
            kind = notice.Success ? NoticeKind.Good : NoticeKind.Bad;
            switch (notice.Result)
            {
                case BoatBuildResult.Built: return notice.Replaced > 0 ? t.boatBuiltReplacedNote : t.boatBuilt;
                case BoatBuildResult.NoMaterials: return t.boatNoMaterials;
                case BoatBuildResult.Blocked: return t.boatBlocked;
                case BoatBuildResult.AllInUse: return t.boatAllInUse;
                case BoatBuildResult.TooFar: return t.boatTooFar;
                case BoatBuildResult.Soul: return t.boatSoul;
                default: return t.boatNotReady;
            }
        }

        // Linterna (F3-08): sin aceite. Solo llega al jugador de la linterna.
        public static string LightWeapon(UiTexts t, LightWeaponNotice notice, out NoticeKind kind)
        {
            kind = NoticeKind.Bad;
            switch (notice)
            {
                case LightWeaponNotice.NoOil: return t.flashlightNoOil;
                case LightWeaponNotice.RanOut: return t.flashlightRanOut;
                default: return null;
            }
        }

        private static string ItemName(PlayerInventory inventory, ushort itemId) =>
            inventory != null ? inventory.ItemName(itemId) : $"#{itemId}";
    }
}
