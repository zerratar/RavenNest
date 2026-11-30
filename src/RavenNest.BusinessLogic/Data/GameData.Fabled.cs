using System;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;
using RavenNest.DataModels;

namespace RavenNest.BusinessLogic.Data
{
    /// <summary>
    ///     The Fabled items (the game's docs/bonds-design.md; RavenNest.Combat.Fabled has the ids): the Golden Axe and
    ///     the Silver Axe of the honest woodcutter, given once by the quest chain "honest" and bound to the character.
    ///     One-handed axes for Attack 300, a little over the ladder's own at that level (Ether 280: 135 and 152, Ancient
    ///     340: 167 and 188), the golden one for power, the silver one for aim. Like the Dark Fortress gear the code is
    ///     the record: a row that differs is put right at the next start.
    /// </summary>
    public partial class GameData
    {
        private sealed class FabledPiece
        {
            public string Key;
            public string Description;
            public ItemType Type;
            public string Prefab;
            public int Level;
            public int Accuracy;
            public int Power;
            public string Extra;
            public long SellPrice;
        }

        private static readonly FabledPiece[] FabledPieces =
        {
            new FabledPiece { Key = RavenNest.Combat.Fabled.GoldenAxe, Type = ItemType.OneHandedAxe, Prefab = "Character/Weapons/Fabled/Golden Axe",
                Description = "Fabled. The axe a spirit of the pond offers to those who lost their own. It was never yours, which is why you have it. Its bond is with the Silver Axe.",
                Level = RavenNest.Combat.Fabled.AxeLevel, Accuracy = 148, Power = 176, Extra = "CRIT_DAMAGE:10%", SellPrice = 1 },
            new FabledPiece { Key = RavenNest.Combat.Fabled.SilverAxe, Type = ItemType.OneHandedAxe, Prefab = "Character/Weapons/Fabled/Silver Axe",
                Description = "Fabled. The second axe the spirit of the pond held up. You said it was not yours either. Its bond is with the Golden Axe.",
                Level = RavenNest.Combat.Fabled.AxeLevel, Accuracy = 172, Power = 156, Extra = "CRIT_CHANCE:3%", SellPrice = 1 },
        };

        private void EnsureFabled()
        {
            var created = 0;
            var corrected = 0;
            foreach (var piece in FabledPieces)
            {
                var info = System.Array.Find(RavenNest.Combat.Fabled.All, f => f.Key == piece.Key);
                if (info == null) continue;
                var id = info.ItemId;
                Item sameName = null;
                foreach (var existing in items.Entities)
                {
                    if (existing.Id != id && string.Equals(existing.Name, info.Name, StringComparison.OrdinalIgnoreCase)) sameName = existing;
                }
                if (sameName != null)
                {
                    logger.LogError("Fabled: '{Name}' is already the name of another item ({Id}); the piece was not made.", info.Name, sameName.Id);
                    continue;
                }

                var item = GetItem(id);
                var isNew = item == null;
                if (isNew)
                {
                    item = new Item
                    {
                        Id = id,
                        Name = info.Name,
                        RequiredCraftingLevel = 1000,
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

                Fix(item.Name, info.Name, v => item.Name = v);
                Fix(item.Description, piece.Description, v => item.Description = v);
                Fix(item.Category, (int)ItemCategory.Weapon, v => item.Category = v);
                Fix(item.Type, (int)piece.Type, v => item.Type = v);
                Fix(item.Material, (int)ItemMaterial.None, v => item.Material = v);
                Fix(item.Level, piece.Level, v => item.Level = v);
                Fix(item.MaleModelId, null, v => item.MaleModelId = v);
                Fix(item.FemaleModelId, null, v => item.FemaleModelId = v);
                Fix(item.GenericPrefab, piece.Prefab, v => item.GenericPrefab = v);
                Fix(item.MalePrefab, null, v => item.MalePrefab = v);
                Fix(item.FemalePrefab, null, v => item.FemalePrefab = v);
                Fix(item.IsGenericModel, true, v => item.IsGenericModel = v);
                Fix(item.ArmorPower, 0, v => item.ArmorPower = v);
                Fix(item.WeaponAim, piece.Accuracy, v => item.WeaponAim = v);
                Fix(item.WeaponPower, piece.Power, v => item.WeaponPower = v);
                Fix(item.MagicAim, 0, v => item.MagicAim = v);
                Fix(item.MagicPower, 0, v => item.MagicPower = v);
                Fix(item.RangedAim, 0, v => item.RangedAim = v);
                Fix(item.RangedPower, 0, v => item.RangedPower = v);
                Fix(item.ExtraStats, piece.Extra, v => item.ExtraStats = v);
                Fix(item.RequiredAttackLevel, piece.Level, v => item.RequiredAttackLevel = v);
                Fix(item.RequiredMagicLevel, 0, v => item.RequiredMagicLevel = v);
                Fix(item.RequiredRangedLevel, 0, v => item.RequiredRangedLevel = v);
                Fix(item.RequiredDefenseLevel, 0, v => item.RequiredDefenseLevel = v);
                Fix(item.RequiredSlayerLevel, 0, v => item.RequiredSlayerLevel = v);
                Fix(item.ShopBuyPrice, 0L, v => item.ShopBuyPrice = v);
                Fix(item.ShopSellPrice, piece.SellPrice, v => item.ShopSellPrice = v);
                // earned once by the quest, and the character's own
                Fix(item.Soulbound, true, v => item.Soulbound = v);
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
            }

            if (created > 0 || corrected > 0)
                logger.LogInformation("Fabled items: {Created} made, {Corrected} put right.", created, corrected);
        }
    }
}
