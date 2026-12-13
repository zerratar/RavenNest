using System;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;
using RavenNest.DataModels;
using HeadMask = RavenNest.Models.HeadMask;
using ItemMaterial = RavenNest.Models.ItemMaterial;

namespace RavenNest.BusinessLogic.Data
{
    /// <summary>
    ///     Event looks and event pets (the game's docs/event-cosmetics-and-pets-design.md, the owner's calls of
    ///     2026-12-13). A look is a Skin item with no stats: it is never worn alone, "!equip santa coat" puts it on what is
    ///     worn in its slot (RavenNest.Models.Transmog), and it stays in the slot when the gear under it changes. Armor
    ///     looks are kit parts and a material like class gear (Yuletide, Elfin); weapon looks and the Elf Hat have a model
    ///     of their own, and the game shows the piece's own look while a model is not in a build yet. The event pets are
    ///     pet items, soulbound, with a species of their own in RavenNest.Combat. All of it is sold only while its event
    ///     runs ("season:christmas"), back every year at the same price. Fixed ids; the code is the record: a row that
    ///     differs is put right at the next start.
    /// </summary>
    public partial class GameData
    {
        private sealed class EventItem
        {
            public Guid Id;
            public string Name;
            public string Description;
            public ItemCategory Category;
            public ItemType Type;
            public ItemMaterial Material;
            public string Models;
            public HeadMask Mask;
            public string Prefab;
            public bool Soulbound;
            public int Price;
        }

        private static EventItem Look(string id, string name, ItemType type, ItemMaterial material, string models, HeadMask mask, int price, string description) =>
            new EventItem { Id = new Guid(id), Name = name, Description = description, Category = ItemCategory.Skin, Type = type, Material = material, Models = models, Mask = mask, Price = price };

        private static EventItem PrefabLook(string id, string name, ItemType type, string prefab, int price, string description, ItemMaterial material = ItemMaterial.None) =>
            new EventItem { Id = new Guid(id), Name = name, Description = description, Category = ItemCategory.Skin, Type = type, Material = material, Prefab = prefab, Price = price };

        private static EventItem EventPet(string id, string name, string prefab, int price, string description) =>
            new EventItem { Id = new Guid(id), Name = name, Description = description, Category = ItemCategory.Pet, Type = ItemType.Pet, Prefab = prefab, Soulbound = true, Price = price };

        private const string LookNote = " A look: !equip it to wear it over what you have on in that slot.";

        /// <summary>The winter festival's looks and pets (update 1). The Santa Hat is an old item, newly sold (EnsureSeasonalRedeems).</summary>
        private static readonly EventItem[] ChristmasItems =
        {
            Look("6b03fdfa-d38f-4358-b190-18d6b36c63f8", "Santa Coat", ItemType.Chest, ItemMaterial.Yuletide, "4,20,18,0", HeadMask.NoShoulderPads | HeadMask.NoElbowPads, 30,
                "Red, warm and trimmed in white. Ho ho ho." + LookNote),
            Look("35fa547a-2c78-4b67-8d6d-aae8022d198d", "Santa Trousers", ItemType.Leggings, ItemMaterial.Yuletide, "6", HeadMask.None, 20,
                "Roomy, for after the cookies." + LookNote),
            Look("c2948221-063c-4f7e-bfb4-427f0bfaa53d", "Santa Mittens", ItemType.Gloves, ItemMaterial.Yuletide, "13,18", HeadMask.None, 10,
                "Good for snowballs, bad for tying bows." + LookNote),
            Look("7b155239-de88-435b-b872-6ca5c776525e", "Santa Boots", ItemType.Boots, ItemMaterial.Yuletide, "4", HeadMask.None, 15,
                "Black, shiny and a little sooty from the chimney." + LookNote),
            PrefabLook("a8c1605e-e0ef-47e2-9253-fe60372b4066", "Elf Hat", ItemType.Hat, "Character/Appearance/Head/Elf Hat", 15,
                "Pointy, green and with a bell on the end." + LookNote, ItemMaterial.Elfin),
            Look("2249dd5e-b379-40b6-a2ab-ec14b32c9418", "Elf Tunic", ItemType.Chest, ItemMaterial.Elfin, "14,20,10,0", HeadMask.NoShoulderPads | HeadMask.NoElbowPads, 25,
                "Workshop green, with room in the pockets for tools and candy." + LookNote),
            Look("748a3fab-8328-4fd5-9d35-1c4475089b17", "Elf Leggings", ItemType.Leggings, ItemMaterial.Elfin, "6", HeadMask.None, 20,
                "Striped where it counts." + LookNote),
            Look("9d4f86f8-7b88-49bd-af76-f22a49be3192", "Elf Shoes", ItemType.Boots, ItemMaterial.Elfin, "4", HeadMask.None, 15,
                "Curled at the toes. Nobody knows why." + LookNote),

            PrefabLook("72d7cc46-32b9-4e76-9c80-64796a6657e2", "Candy Cane", ItemType.OneHandedSword, "Character/Weapons/Festive/Candy Cane", 20,
                "A look for a one-handed sword. Minty." + LookNote),
            PrefabLook("a8a7d6dd-7a65-44c7-8ee6-2759c47181ca", "Candy Cane Staff", ItemType.TwoHandedStaff, "Character/Weapons/Festive/Candy Cane Staff", 25,
                "A look for a staff. The spells taste of peppermint." + LookNote),
            PrefabLook("2839f6d4-bc9f-4189-b567-b2c75f00c429", "Wreath Shield", ItemType.Shield, "Character/Weapons/Festive/Wreath Shield", 20,
                "A look for a shield. Hang it on the door after the fight." + LookNote),
            PrefabLook("40666d4a-ac9d-40fd-af82-2f0d0eaa4ea9", "Holly Bow", ItemType.TwoHandedBow, "Character/Weapons/Festive/Holly Bow", 20,
                "A look for a bow, green with red berries." + LookNote),
            PrefabLook("95f98c42-060f-4e12-b8f4-cd82b1606b90", "Icicle Greatsword", ItemType.TwoHandedSword, "Character/Weapons/Festive/Icicle Greatsword", 25,
                "A look for a two-handed sword. Do not lick it." + LookNote),

            EventPet("c2ccf30b-2c5e-49b3-9e47-9e1104d9c6c9", "Gingerbread Man", "Pets/Christmas/Gingerbread Man", 80,
                "An Epic pet. A healer that throws hot crumbs and heals with its Fresh Batch. Grows into the Gingerbread Knight and the Gingerbread King. Bound to its owner."),
            EventPet("736b8348-8f5f-4e3b-92cf-3ac2e3d908b5", "Frostwing", "Pets/Christmas/Frostwing", 120,
                "A Legendary pet. A little ice dragon whose Winter's Breath slows everything in front of it. Grows into the Frostwing Drake and the Winter Wyrm. Bound to its owner."),
        };

        /// <summary>Makes the event items, or puts them right, and returns them by name.</summary>
        private Dictionary<string, Item> EnsureEventItems(IEnumerable<EventItem> wanted)
        {
            var byName = new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase);
            foreach (var existing in items.Entities)
            {
                if (!string.IsNullOrEmpty(existing.Name)) byName[existing.Name] = existing;
            }

            var made = new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase);
            var created = 0;
            var corrected = 0;
            foreach (var info in wanted)
            {
                if (byName.TryGetValue(info.Name, out var sameName) && sameName.Id != info.Id)
                {
                    logger.LogError("Event items: '{Name}' is already the name of another item ({Id}); the event item was not made.", info.Name, sameName.Id);
                    continue;
                }

                var item = GetItem(info.Id);
                var isNew = item == null;
                if (isNew)
                {
                    item = new Item
                    {
                        Id = info.Id,
                        Name = info.Name,
                        RequiredCraftingLevel = 1000, // the old columns, as on every item made here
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
                Fix(item.Description, info.Description, v => item.Description = v);
                Fix(item.Category, (int)info.Category, v => item.Category = v);
                Fix(item.Type, (int)info.Type, v => item.Type = v);
                Fix(item.Material, (int)info.Material, v => item.Material = v);
                Fix(item.Level, 1, v => item.Level = v);
                Fix(item.MaleModelId, info.Models, v => item.MaleModelId = v);
                Fix(item.FemaleModelId, info.Models, v => item.FemaleModelId = v);
                Fix(item.HeadMask, (int)info.Mask, v => item.HeadMask = v);
                Fix(item.GenericPrefab, info.Prefab, v => item.GenericPrefab = v);
                Fix(item.MalePrefab, null, v => item.MalePrefab = v);
                Fix(item.FemalePrefab, null, v => item.FemalePrefab = v);
                Fix(item.IsGenericModel, info.Prefab != null, v => item.IsGenericModel = v);
                // a look has no stats and needs no levels: it is only ever worn over real gear
                Fix(item.ArmorPower, 0, v => item.ArmorPower = v);
                Fix(item.WeaponAim, 0, v => item.WeaponAim = v);
                Fix(item.WeaponPower, 0, v => item.WeaponPower = v);
                Fix(item.MagicAim, 0, v => item.MagicAim = v);
                Fix(item.MagicPower, 0, v => item.MagicPower = v);
                Fix(item.RangedAim, 0, v => item.RangedAim = v);
                Fix(item.RangedPower, 0, v => item.RangedPower = v);
                Fix(item.ExtraStats, null, v => item.ExtraStats = v);
                Fix(item.RequiredAttackLevel, 0, v => item.RequiredAttackLevel = v);
                Fix(item.RequiredDefenseLevel, 0, v => item.RequiredDefenseLevel = v);
                Fix(item.RequiredMagicLevel, 0, v => item.RequiredMagicLevel = v);
                Fix(item.RequiredRangedLevel, 0, v => item.RequiredRangedLevel = v);
                Fix(item.RequiredSlayerLevel, 0, v => item.RequiredSlayerLevel = v);
                Fix(item.ShopBuyPrice, 0L, v => item.ShopBuyPrice = v); // tokens, not coins
                // the pets are bound to whoever redeems them (the owner's call 3); a look trades until it is put on gear
                Fix(item.Soulbound, info.Soulbound, v => item.Soulbound = v);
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
                made[info.Name] = item;
            }

            if (created > 0 || corrected > 0)
                logger.LogInformation("Event items: {Created} made, {Corrected} put right.", created, corrected);
            return made;
        }

        /// <summary>The winter festival's new items, in Santa's Workshop while the festival runs.</summary>
        private void EnsureChristmasShop(Item christmasToken, Item santaHat)
        {
            var window = RavenNest.Combat.Seasons.Window(RavenNest.Combat.Seasons.Christmas);
            var made = EnsureEventItems(ChristmasItems);
            foreach (var info in ChristmasItems)
            {
                if (made.TryGetValue(info.Name, out var item))
                    EnsureRedeemable(item, christmasToken, info.Price, window: window);
            }

            // the old Santa Hat, only a rare December drop until now
            if (santaHat != null) EnsureRedeemable(santaHat, christmasToken, 15, window: window);
        }
    }
}
