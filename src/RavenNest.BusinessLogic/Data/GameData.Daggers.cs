using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using RavenNest.DataModels;

namespace RavenNest.BusinessLogic.Data
{
    /// <summary>
    ///     Daggers (the game's docs/daggers-design.md, the owner's calls of 2026-12-13): one for every weapon metal, 28,
    ///     with the fixed ids of RavenNest.Combat.Daggers. A dagger is a one-handed sword in the item list and follows the
    ///     sword of its metal at every start: the sword's required Attack and aim, its power times Daggers.PowerShare
    ///     (more for the Elder metals), its element, and in its own stats more attack speed and less threat. Crafted
    ///     from 2 of the sword's bars and 1 Leather at the sword's Crafting level less one; Black and Elder Black have no
    ///     recipe and drop where their swords do, as often (the Elder one in tier 4 with Slayer 100). The code is the record: a row that differs is put right at the next
    ///     start. Made after the class gear (which makes the Leather) and before the vendor prices (which price a dagger
    ///     from its recipe).
    /// </summary>
    public partial class GameData
    {
        private const int DaggerBars = 2;
        private const int DaggerLeather = 1;

        private void EnsureDaggers()
        {
            // the swords' elements first (they run later at startup; a new database would get the daggers' a start late)
            EnsureThemedGearStats();

            var byName = new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase);
            foreach (var existing in items.Entities)
            {
                if (!string.IsNullOrEmpty(existing.Name)) byName[existing.Name] = existing;
            }

            if (!byName.TryGetValue("Leather", out var leather))
            {
                logger.LogError("Daggers: there is no Leather to make them from; none were made.");
                return;
            }

            var created = 0;
            var corrected = 0;
            foreach (var info in RavenNest.Combat.Daggers.All)
            {
                if (!byName.TryGetValue(info.SwordName, out var sword) || sword.Type != (int)ItemType.OneHandedSword)
                {
                    logger.LogError("Daggers: there is no {Sword} to follow; the {Name} was not made.", info.SwordName, info.Name);
                    continue;
                }
                if (byName.TryGetValue(info.Name, out var sameName) && sameName.Id != info.ItemId)
                {
                    logger.LogError("Daggers: '{Name}' is already the name of another item ({Id}); the dagger was not made.", info.Name, sameName.Id);
                    continue;
                }

                // the sword's recipe: its level and its bar (Black and Elder Black have none: they drop)
                var swordRecipe = GetItemRecipeByItem(sword.Id);
                Item bar = null;
                if (swordRecipe != null)
                {
                    var ingredient = GetRecipeIngredients(swordRecipe.Id).OrderByDescending(x => x.Amount).FirstOrDefault();
                    if (ingredient != null) bar = GetItem(ingredient.ItemId);
                }
                var craftingLevel = swordRecipe != null ? Math.Max(1, swordRecipe.RequiredLevel - 1) : 0;

                var item = GetItem(info.ItemId);
                var isNew = item == null;
                if (isNew)
                {
                    item = new Item
                    {
                        Id = info.ItemId,
                        Name = info.Name,
                        RequiredCraftingLevel = 1000, // the old columns, as on every item made here: the recipe is the record
                        RequiredCookingLevel = 1000,
                        Craftable = false,
                    };
                }

                var changed = false;
                void Fix<T>(T current, T wanted, Action<T> set)
                {
                    if (EqualityComparer<T>.Default.Equals(current, wanted)) return;
                    set(wanted);
                    changed = true;
                }

                var description = RavenNest.Combat.Daggers.Description(info.Metal);
                Fix(item.Name, info.Name, v => item.Name = v);
                Fix(item.Description, description, v => item.Description = v);
                Fix(item.Category, (int)ItemCategory.Weapon, v => item.Category = v);
                Fix(item.Type, (int)ItemType.OneHandedSword, v => item.Type = v);
                Fix(item.Material, sword.Material, v => item.Material = v);
                // a crafted one's level is its recipe's (the recipe raises it); a dropped one has the sword's
                Fix(item.Level, swordRecipe != null ? craftingLevel : Math.Max(1, sword.Level), v => item.Level = v);
                Fix(item.MaleModelId, null, v => item.MaleModelId = v);
                Fix(item.FemaleModelId, null, v => item.FemaleModelId = v);
                Fix(item.HeadMask, 0, v => item.HeadMask = v);
                // its own model; the game shows the sword's while that one is not in a build yet
                Fix(item.GenericPrefab, info.Prefab, v => item.GenericPrefab = v);
                Fix(item.MalePrefab, null, v => item.MalePrefab = v);
                Fix(item.FemalePrefab, null, v => item.FemalePrefab = v);
                Fix(item.IsGenericModel, true, v => item.IsGenericModel = v);
                Fix(item.ArmorPower, 0, v => item.ArmorPower = v);
                Fix(item.WeaponAim, sword.WeaponAim, v => item.WeaponAim = v);
                Fix(item.WeaponPower, RavenNest.Combat.Daggers.Power(sword.WeaponPower, info.Elder), v => item.WeaponPower = v);
                Fix(item.MagicAim, 0, v => item.MagicAim = v);
                Fix(item.MagicPower, 0, v => item.MagicPower = v);
                Fix(item.RangedAim, 0, v => item.RangedAim = v);
                Fix(item.RangedPower, 0, v => item.RangedPower = v);
                Fix(item.ExtraStats, RavenNest.Combat.Daggers.ExtraStats(sword.ExtraStats), v => item.ExtraStats = v);
                Fix(item.RequiredAttackLevel, sword.RequiredAttackLevel, v => item.RequiredAttackLevel = v);
                Fix(item.RequiredDefenseLevel, 0, v => item.RequiredDefenseLevel = v);
                Fix(item.RequiredMagicLevel, 0, v => item.RequiredMagicLevel = v);
                Fix(item.RequiredRangedLevel, 0, v => item.RequiredRangedLevel = v);
                Fix(item.RequiredSlayerLevel, 0, v => item.RequiredSlayerLevel = v);
                Fix(item.ShopBuyPrice, 0L, v => item.ShopBuyPrice = v); // made or found, not bought
                // a dropped one has no recipe to be priced from: a share of its sword's price (ApplyVendorPrices keeps it)
                if (swordRecipe == null && sword.ShopSellPrice > 1)
                    Fix(item.ShopSellPrice, Math.Max(1L, (long)Math.Round(sword.ShopSellPrice * info.PowerShare)), v => item.ShopSellPrice = v);
                Fix(item.Soulbound, false, v => item.Soulbound = v);
                Fix(item.Hidden, false, v => item.Hidden = v);

                if (isNew)
                {
                    item.Modified = DateTime.UtcNow;
                    Add(item);
                    created++;
                }
                else if (changed)
                {
                    item.Modified = DateTime.UtcNow;
                    corrected++;
                }
                byName[info.Name] = item;

                if (swordRecipe != null && bar != null)
                {
                    var recipe = EnsureExactCraftingRecipe(craftingLevel, item,
                        new Ingredient { Item = bar, Amount = DaggerBars },
                        new Ingredient { Item = leather, Amount = DaggerLeather });
                    if (recipe.Name != item.Name) recipe.Name = item.Name;
                    if (recipe.Description != item.Description) recipe.Description = item.Description;
                }
                else
                {
                    // a sword nobody crafts (Black, Elder Black): the dagger drops where the sword does, as often
                    var swordDrop = itemDrops[nameof(Item), sword.Id].FirstOrDefault();
                    if (swordDrop != null)
                        EnsureDrop(swordDrop.DropStartMonth, swordDrop.DropDurationMonths, item, swordDrop.MaxDropRate, swordDrop.MinDropRate, swordDrop.Tier, swordDrop.SlayerLevelRequirement);
                    else
                        logger.LogWarning("Daggers: {Sword} is neither crafted nor dropped, so the {Name} cannot be had.", info.SwordName, info.Name);
                }
            }

            if (created > 0 || corrected > 0)
                logger.LogInformation("Daggers: {Created} made, {Corrected} put right.", created, corrected);
        }
    }
}
