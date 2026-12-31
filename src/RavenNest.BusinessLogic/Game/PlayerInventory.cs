using Microsoft.Extensions.Logging;
using RavenNest.BusinessLogic.Data;
using RavenNest.BusinessLogic.Extended;
using RavenNest.BusinessLogic.Extensions;
using RavenNest.BusinessLogic.Game;
using RavenNest.BusinessLogic.Game.Enchantment;
using RavenNest.DataModels;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;

namespace RavenNest.BusinessLogic.Game
{
    public class PlayerInventory
    {
        private readonly Guid characterId;
        private readonly ILogger logger;
        private readonly GameData gameData;
        private readonly object mutex = new object();
        private readonly InventoryItemCollection items;

        private readonly HashSet<Guid> locked = new HashSet<Guid>();

        private static readonly TimeSpan PatreonRewardFrequency = TimeSpan.FromDays(1);
        private static readonly Random random = new Random();
        public Guid CharacterId => characterId;

        public PlayerInventory(ILogger logger, GameData gameData, Guid characterId)
        {
            this.logger = logger;
            this.gameData = gameData;
            this.characterId = characterId;
            items = new InventoryItemCollection(gameData, GetInventoryItems(characterId));
            //AddPatreonTierRewards();
            //MergeItems(this.items.ToList());
        }

        /// <summary>
        /// Called to check if the inventory items in this inventory matches with gameData
        /// </summary>
        private void ValidateInventory([CallerMemberName] string callerMemberName = null)
        {
            try
            {
                List<InventoryItem> missingItems = null;
                List<InventoryItem> emptyStacks = null;
                List<InventoryItem> duplicateStacks = null;
                List<InventoryItem> itemsWithBadAmount = null;

                var emptyStackCount = 0;
                var duplicatedStackCount = 0;
                var errorMessage = new System.Text.StringBuilder();
                var knownPlayerItems = gameData.GetAllPlayerItems(characterId).ToDictionary(x => x.Id, x => x);
                var itemCountDelta = 0;
                if (knownPlayerItems.Count != items.Count)
                {
                    itemCountDelta = knownPlayerItems.Count - items.Count;
                    errorMessage.AppendLine($"Item count mismatch '{items.Count}' found, expected {knownPlayerItems.Count}.");

                    // check if there are duplicate unequipped stacks
                    // and if there are any unequipped stacks with 0 amount

                    var unequippedStacks = new Dictionary<System.Guid, int>();
                    foreach (var item in knownPlayerItems)
                    {
                        if (item.Value.Equipped) continue;
                        if (unequippedStacks.TryGetValue(item.Value.ItemId, out var i))
                        {
                            unequippedStacks[item.Value.ItemId] = i + 1;
                            if (duplicateStacks == null) duplicateStacks = new List<InventoryItem>();
                            duplicateStacks.Add(item.Value);
                            duplicatedStackCount++;
                        }
                        else
                        {
                            unequippedStacks[item.Value.ItemId] = 1;
                        }

                        if (item.Value.Amount == 0)
                        {
                            emptyStackCount++;
                            if (emptyStacks == null) emptyStacks = new List<InventoryItem>();
                            emptyStacks.Add(item.Value);
                        }
                    }
                }

                for (var i = 0; i < items.Count; i++)
                {
                    var invItem = items[i];
                    if (!knownPlayerItems.TryGetValue(invItem.Id, out var dbItem))
                    {
                        if (missingItems == null) missingItems = new List<InventoryItem>();
                        missingItems.Add(invItem);
                        continue;
                    }

                    if (dbItem.Amount != invItem.Amount)
                    {
                        if (itemsWithBadAmount == null) itemsWithBadAmount = new List<InventoryItem>();
                        itemsWithBadAmount.Add(invItem);
                    }
                }

                if (missingItems != null)
                {
                    errorMessage.AppendLine("======== " + missingItems.Count + " Missing Items =======");
                    errorMessage.AppendLine(Newtonsoft.Json.JsonConvert.SerializeObject(missingItems));
                    foreach (var stack in missingItems)
                    {
                        errorMessage.AppendLine("# " + gameData.GetItem(stack.ItemId).Name);
                        errorMessage.AppendLine(Newtonsoft.Json.JsonConvert.SerializeObject(stack));
                    }
                    errorMessage.AppendLine();
                }

                if (duplicateStacks != null)
                {
                    errorMessage.AppendLine("======== " + duplicateStacks.Count + " Duplicate Items =======");
                    errorMessage.AppendLine(Newtonsoft.Json.JsonConvert.SerializeObject(duplicateStacks));
                    foreach (var stack in duplicateStacks)
                    {
                        errorMessage.AppendLine("# " + gameData.GetItem(stack.ItemId).Name);
                        errorMessage.AppendLine(Newtonsoft.Json.JsonConvert.SerializeObject(stack));
                    }
                    errorMessage.AppendLine();
                }

                if (emptyStacks != null)
                {
                    errorMessage.AppendLine("======== " + emptyStacks.Count + " Empty Items =======");
                    foreach (var stack in emptyStacks)
                    {
                        errorMessage.AppendLine("# " + gameData.GetItem(stack.ItemId).Name);
                        errorMessage.AppendLine(Newtonsoft.Json.JsonConvert.SerializeObject(stack));
                    }
                    errorMessage.AppendLine();
                }

                if (itemsWithBadAmount != null)
                {
                    errorMessage.AppendLine("======== " + itemsWithBadAmount.Count + " Items with wrong amount =======");
                    errorMessage.AppendLine(Newtonsoft.Json.JsonConvert.SerializeObject(itemsWithBadAmount));
                    foreach (var stack in itemsWithBadAmount)
                    {
                        errorMessage.AppendLine("# " + gameData.GetItem(stack.ItemId).Name);
                        errorMessage.AppendLine(Newtonsoft.Json.JsonConvert.SerializeObject(stack));
                    }
                    errorMessage.AppendLine();
                }
                if (errorMessage.Length > 0)
                {
                    var error = errorMessage.ToString();

                    var folder = System.IO.Path.Combine(FolderPaths.GeneratedDataPath, FolderPaths.BadInventory);
                    var dataFolder = new DirectoryInfo(folder);
                    if (!System.IO.Directory.Exists(folder))
                    {
                        dataFolder = Directory.CreateDirectory(folder);
                    }
                    var c = gameData.GetCharacter(characterId);

                    System.IO.File.WriteAllText(Path.Combine(dataFolder.FullName, c.Name + "-" + c.CharacterIndex + ".txt"), error);

                    var badAmountCount = itemsWithBadAmount?.Count ?? 0;
                    var missingItemCount = missingItems?.Count ?? 0;

                    logger.LogError(callerMemberName + " - (Add: " + items.LastAddResult + " Remove: " + items.LastRemoveResult + ")" + c.Name + "#" + c.CharacterIndex + " inventory validation failed. Item Stack Delta: " + itemCountDelta + ", "
                        + duplicatedStackCount + " duplicate stacks, "
                        + emptyStackCount + " empty stacks, "
                        + badAmountCount + " mismatch amount, "
                        + missingItemCount + " missing stacks");
                }
            }
            catch (Exception exc)
            {
                var c = gameData.GetCharacter(characterId);

                logger.LogError(c.Name + "#" + c.CharacterIndex + " inventory validation threw an exception: " + exc);
            }
            // log a short message to db, but save full list to disk.
        }


        private List<InventoryItem> GetInventoryItems(Guid characterId)
        {
            var output = new List<InventoryItem>();
            var equippedTypes = new Dictionary<int, DataModels.InventoryItem>();
            var invItems = gameData?.GetAllPlayerItems(characterId)?.ToList() ?? new List<InventoryItem>();
            foreach (var i in invItems)
            {
                /* Make sure we unequipped items of same type. */

                if (i.Equipped)
                {
                    // a main hand and an off-hand of one weapon type are two different things (dual wielding)
                    var itemType = gameData.GetItem(i.ItemId).Type * 2 + (RavenNest.Models.InventoryItemFlags.IsOffHand(i.Flags.GetValueOrDefault()) ? 1 : 0);
                    if (equippedTypes.ContainsKey(itemType))
                    {
                        i.Equipped = false;
                    }
                    else
                    {
                        equippedTypes[itemType] = i;
                    }
                }

                output.Add(i);
            }
            return output;
        }

        public int GetCraftingBonus()
        {
            var dict = GetSkillBonuses();
            return (int)dict[RavenNest.Models.Skill.Crafting];
        }

        public int GetMiningBonus()
        {
            var dict = GetSkillBonuses();
            return (int)dict[RavenNest.Models.Skill.Mining];
        }
        public int GetFishingBonus()
        {
            var dict = GetSkillBonuses();
            return (int)dict[RavenNest.Models.Skill.Fishing];
        }

        public int GetAlchemyBonus()
        {
            var dict = GetSkillBonuses();
            return (int)dict[RavenNest.Models.Skill.Alchemy];
        }
        public int GetFarmingBonus()
        {
            var dict = GetSkillBonuses();
            return (int)dict[RavenNest.Models.Skill.Farming];
        }
        public int GetGatheringBonus()
        {
            var dict = GetSkillBonuses();
            return (int)dict[RavenNest.Models.Skill.Gathering];
        }
        public int GetWoodcuttingBonus()
        {
            var dict = GetSkillBonuses();
            return (int)dict[RavenNest.Models.Skill.Woodcutting];
        }
        public int GetCookingBonus()
        {
            var dict = GetSkillBonuses();
            return (int)dict[RavenNest.Models.Skill.Cooking];
        }
        public int GetSlayerBonus()
        {
            var dict = GetSkillBonuses();
            return (int)dict[RavenNest.Models.Skill.Slayer];
        }
        public int GetSailingBonus()
        {
            var dict = GetSkillBonuses();
            return (int)dict[RavenNest.Models.Skill.Sailing];
        }
        public Dictionary<RavenNest.Models.Skill, double> GetSkillBonuses()
        {
            var character = gameData.GetCharacter(characterId);
            var dict = new Dictionary<RavenNest.Models.Skill, double>();
            foreach (var value in Enum.GetValues<RavenNest.Models.Skill>())
            {
                dict[value] = 0;
            }

            var equipped = GetEquippedItems();
            var skills = ModelMapper.MapForWebsite(gameData.GetCharacterSkills(character.SkillsId));
            var playerSkills = skills.AsList();
            foreach (var item in equipped)
            {
                var bonuses = item.GetSkillBonuses(playerSkills, gameData);
                foreach (var bonus in bonuses)
                {
                    if (Enum.TryParse<RavenNest.Models.Skill>(bonus.Skill.Name, true, out var result))
                    {
                        dict[result] += bonus.Bonus;
                    }
                }
            }
            return dict;
        }

        public void EquipBestItems()
        {
            EquipBestItems(null);
        }

        /// <summary>
        ///     Wears the best of everything. With an <paramref name="outfit"/> ("!equip tank", "!equip rogue": v0.9.7)
        ///     the armor is chosen for that role or line instead of for the task the character has. A role is
        ///     "equip best" as if its skill were trained, and then the class gear of that skill is worn whatever
        ///     other armor is worth; a line by name is <see cref="EquipLine"/> alone, and nothing else changes.
        ///     Null is what every game before 0.9.7 asks for.
        /// </summary>
        public void EquipBestItems(RavenNest.Models.GearOutfit outfit)
        {
            if (outfit != null && outfit.OnlyLine)
            {
                EquipLine(outfit.Line, null);
                return;
            }

            try
            {
                lock (mutex)
                {
                    var character = gameData.GetCharacter(characterId);

                    // what is worn now, by item: everything is taken off first, and between equal sets or pieces the
                    // one that was worn stays, as in the game (GearScore.OneLine, GearScore.PickOfLine)
                    var wornBefore = new HashSet<Guid>(GetEquippedItems().Select(x => x.ItemId));
                    // the Rogue line worn before anything moves: its wearers prefer daggers (RavenNest.Combat.Daggers.Prefers)
                    var roguePiecesWorn = RoguePiecesWorn();

                    // a dual wielder stays one (the game's docs/dual-wield-design.md): the best one-handed weapon in the
                    // main hand and the best other one in the off-hand, and no shield in its place
                    var offHandBefore = GetEquippedItem(EquipmentSlot.Shield);
                    var dualWielding = offHandBefore.IsNotNull() && RavenNest.Models.InventoryItemFlags.IsOffHand(offHandBefore.Flags)
                        && SkillTreeManager.BuildOf(gameData, characterId).DualWield;

                    UnequipAllItems(ItemCategory.Pet);

                    var skills = gameData.GetCharacterSkills(character.SkillsId);
                    var inventoryItems = GetUnequippedItems()
                        //.Select(x => new { InventoryItem = x, Item = x.Item })
                        .Where(x => CanEquipItem(x.Item, skills))
                        .OrderByDescending(x => GetItemValue(x))
                        .ToList();

                    // every melee weapon (one-handed axes and spears too), as the outfits' best rule counts them
                    // (RavenNest.Models.OutfitRules.SlotOf): the two pick the same weapon. Daggers (the game's
                    // docs/daggers-design.md) count as the sword of their metal, a little under it, and over it for those
                    // who prefer them (the Rogue line worn or asked for): RavenNest.Combat.Daggers.Score, the game's rule
                    // too. Equal ones go by name, then by id, so the game and the server pick the same. The one in the
                    // main hand stays unless another is worth more.
                    var prefersDaggers = RavenNest.Combat.Daggers.Prefers(roguePiecesWorn, outfit != null && outfit.Line == RavenNest.Models.ItemLine.Rogue);
                    int MeleeValue(ReadOnlyInventoryItem x) => WeaponValue(x, prefersDaggers);
                    var mainBefore = GetEquippedItem(EquipmentSlot.MeleeWeapon);
                    var meleeWeaponToEquip = inventoryItems
                        .Where(x => x.Item.Category == (int)ItemCategory.Weapon && (x.Item.Type == (int)ItemType.OneHandedSword || x.Item.Type == (int)ItemType.TwoHandedSword || x.Item.Type == (int)ItemType.TwoHandedAxe || x.Item.Type == (int)ItemType.OneHandedAxe || x.Item.Type == (int)ItemType.TwoHandedSpear)
                            && (!dualWielding || RavenNest.Models.InventoryItemFlags.CanBeOffHand((RavenNest.Models.ItemType)(int)x.Item.Type)))
                        .OrderByDescending(MeleeValue)
                        .ThenBy(x => x.Item.Name, StringComparer.Ordinal)
                        .ThenBy(x => x.ItemId)
                        .FirstOrDefault();
                    if (meleeWeaponToEquip.IsNotNull() && (mainBefore.IsNull() || MeleeValue(meleeWeaponToEquip) > MeleeValue(mainBefore)))
                        EquipItem(meleeWeaponToEquip);

                    if (dualWielding)
                    {
                        // the best one-handed weapon left, when it beats the one in the off-hand
                        var held = GetEquippedItem(EquipmentSlot.Shield);
                        var heldValue = held.IsNotNull() && RavenNest.Models.InventoryItemFlags.IsOffHand(held.Flags) ? MeleeValue(held) : -1;
                        var offHand = GetUnequippedItems()
                            .Where(x => x.Item != null && RavenNest.Models.InventoryItemFlags.CanBeOffHand((RavenNest.Models.ItemType)(int)x.Item.Type) && CanEquipItem(x.Item, gameData.GetCharacterSkills(character.SkillsId)))
                            .OrderByDescending(MeleeValue)
                            .ThenBy(x => x.Item.Name, StringComparer.Ordinal)
                            .ThenBy(x => x.ItemId)
                            .FirstOrDefault();
                        if (offHand.IsNotNull() && MeleeValue(offHand) > heldValue)
                            EquipOffHand(Get(offHand));
                    }

                    var rangedWeaponToEquip = inventoryItems.FirstOrDefault(x => x.Item.Category == (int)ItemCategory.Weapon && x.Item.Type == (int)ItemType.TwoHandedBow);
                    if (rangedWeaponToEquip.IsNotNull())
                        EquipItem(rangedWeaponToEquip);

                    var magicWeaponToEquip = inventoryItems.FirstOrDefault(x => x.Item.Category == (int)ItemCategory.Weapon && x.Item.Type == (int)ItemType.TwoHandedStaff);
                    if (magicWeaponToEquip.IsNotNull())
                        EquipItem(magicWeaponToEquip);

                    // attempt equipping a pet if we dont have one equipped already
                    var equippedPetInventoryItem = GetEquippedItem(ItemCategory.Pet);
                    if (equippedPetInventoryItem.IsNull())
                    {
                        var petToEquip = GetUnequippedItem(ItemCategory.Pet);
                        if (petToEquip.IsNotNull())
                        {
                            EquipItem(petToEquip);
                        }
                    }

                    // we already attempted equipping weapon and pets, so no need to attempt equipping them again
                    // we should avoid any cosmetic items as well since they will never provide any stats.

                    // class gear is ranked by what the character trains (RavenNest.Models.GearScore, the game's rule too)
                    var state = gameData.GetCharacterState(character.StateId);
                    // the lines that fit it, as a set: several can (Attack: Melee, Rogue, Samurai)
                    // (or the role that was asked for, whatever is trained)
                    var trainedFits = outfit != null ? outfit.Fits : RavenNest.Models.GearScore.FitsFor(state?.Task, state?.TaskArgument);
                    // one line for the whole outfit: the fitting line whose pieces are worth the most together
                    {
                        // (one stack of an item counts as the one that was worn)
                        var wornLeft = new HashSet<Guid>(wornBefore);
                        var armor = inventoryItems
                            .Where(x => x.IsNotNull() && x.Item != null && RavenNest.Models.ItemLines.IsClassGear(MaterialOf(x)))
                            .Select(x => (Item: x, Worn: wornLeft.Remove(x.ItemId)))
                            .ToList();
                        if (armor.Count > 0)
                        {
                            trainedFits = RavenNest.Models.GearScore.OneLine(trainedFits,
                                outfit != null ? outfit.Line : RavenNest.Models.ItemLine.Plate,
                                armor.Select(x => MaterialOf(x.Item)).ToArray(),
                                armor.Select(x => GetItemValue(x.Item)).ToArray(),
                                armor.Select(x => (int)ReadOnlyInventoryItem.GetEquipmentSlot((DataModels.ItemType)x.Item.Item.Type)).ToArray(),
                                armor.Select(x => x.Worn).ToArray());
                        }
                    }

                    foreach (var itemGroup in inventoryItems
                        .Where(x =>
                            x.Item.Category != (int)ItemCategory.Weapon &&
                            x.Item.Category != (int)ItemCategory.Pet)
                        .GroupBy(x => x.Item.Type))
                    {
                        // get currently equipped item, check if stats are better with this new one or not.
                        var equipmentSlot = ReadOnlyInventoryItem.GetEquipmentSlot((DataModels.ItemType)itemGroup.Key);
                        // the shield's slot holds the off-hand weapon of a dual wielder, and nothing with a weapon of
                        // both hands
                        if (equipmentSlot == EquipmentSlot.Shield && (dualWielding || HoldsTwoHanded())) continue;
                        if (equipmentSlot != EquipmentSlot.None)
                        {
                            var equippedItem = GetEquippedItem(equipmentSlot);
                            ReadOnlyInventoryItem itemToEquip;
                            if (equippedItem.IsNotNull())
                            {
                                // training nothing that names a line: the line of the class piece worn here is kept
                                var fits = RavenNest.Models.GearScore.KeepWorn(trainedFits, MaterialOf(equippedItem));
                                var wornMaterial = MaterialOf(equippedItem);
                                var wornValue = GetItemValue(equippedItem);
                                // the best that beats what is worn; between two fitting lines of one tier the worn one stays
                                itemToEquip = itemGroup
                                    .OrderByDescending(x => GetItemValue(x, fits))
                                    .FirstOrDefault(x => RavenNest.Models.GearScore.Beats(MaterialOf(x), GetItemValue(x), wornMaterial, wornValue, fits));
                            }
                            else
                            {
                                itemToEquip = itemGroup
                                    .OrderByDescending(x => GetItemValue(x, trainedFits))
                                    .FirstOrDefault();
                            }

                            if (itemToEquip.IsNotNull())
                            {
                                EquipItem(itemToEquip);
                            }
                        }
                        else
                        {
                            // old path, we would still need to check so we dont equip an item if we already got the same slot equipped.
                            // but hopefully first path will fix that.
                            var itemToEquip = itemGroup
                                .OrderByDescending(x => GetItemValue(x))
                                .FirstOrDefault();

                            if (itemToEquip.IsNotNull())
                            {
                                EquipItem(itemToEquip);
                            }
                        }

                    }

                    // a role that was asked for: its line is worn whatever other armor is worth
                    if (outfit != null)
                    {
                        var lines = RavenNest.Models.ItemLines.In(trainedFits);
                        if (lines.Length == 1) EquipLine(lines[0], wornBefore);
                    }
                }
            }
            catch (Exception exc)
            {
                MessageBus.Shared.Send("OnUnhandledException", new UnhandledExceptionMessage
                {
                    CharacterId = characterId,
                    Exception = exc,
                    Message = "Error while equipping best items",
                    StackTrace = exc.StackTrace,
                });
            }
            finally
            {
                ValidateInventory();
            }
        }

        /// <summary>
        ///     One class gear line ("!equip rogue", "!equip plate", and the line of a role that was asked for): the
        ///     best piece of that line in each armor slot, among what is worn and what the character could wear, even
        ///     when other armor is worth more. Slots the line has nothing for stay as they are, and so does
        ///     everything that is not armor. The pick is RavenNest.Models.GearScore.PickOfLine, the game's rule too.
        /// </summary>
        /// <param name="wornBefore">The items that count as worn for the pick, when what is equipped now is not
        /// what the character wore (after "equip best" took everything off); null for what is equipped now.</param>
        /// <returns>How many pieces of the line are worn afterwards.</returns>
        public int EquipLine(RavenNest.Models.ItemLine line, HashSet<Guid> wornBefore)
        {
            var wornOfLine = 0;
            try
            {
                lock (mutex)
                {
                    var character = gameData.GetCharacter(characterId);
                    var skills = gameData.GetCharacterSkills(character.SkillsId);
                    foreach (var slot in new[] { EquipmentSlot.Head, EquipmentSlot.Chest, EquipmentSlot.Gloves, EquipmentSlot.Leggings, EquipmentSlot.Boots })
                    {
                        var pieces = new List<ReadOnlyInventoryItem>();
                        var worn = new List<bool>();
                        var equippedItem = GetEquippedItem(slot);
                        if (equippedItem.IsNotNull() && IsPieceOfLine(equippedItem, line))
                        {
                            pieces.Add(equippedItem);
                            worn.Add(wornBefore == null || wornBefore.Contains(equippedItem.ItemId));
                        }
                        foreach (var item in GetUnequippedItems())
                        {
                            if (item.IsNull() || item.Item == null) continue;
                            if (ReadOnlyInventoryItem.GetEquipmentSlot((DataModels.ItemType)item.Item.Type) != slot) continue;
                            if (!IsPieceOfLine(item, line) || !CanEquipItem(item.Item, skills)) continue;
                            pieces.Add(item);
                            worn.Add(wornBefore != null && wornBefore.Contains(item.ItemId));
                        }

                        var pick = RavenNest.Models.GearScore.PickOfLine(
                            pieces.Select(x => GetItemValue(x)).ToArray(),
                            worn.ToArray(),
                            pieces.Select(x => x.Item.Name).ToArray());
                        if (pick < 0) continue;
                        if ((equippedItem.IsNotNull() && pieces[pick].Id == equippedItem.Id) || EquipItem(pieces[pick])) wornOfLine++;
                    }
                }
            }
            catch (Exception exc)
            {
                MessageBus.Shared.Send("OnUnhandledException", new UnhandledExceptionMessage
                {
                    CharacterId = characterId,
                    Exception = exc,
                    Message = "Error while equipping a class gear line",
                    StackTrace = exc.StackTrace,
                });
            }
            finally
            {
                ValidateInventory();
            }
            return wornOfLine;
        }

        // armor of a line: class gear of that line, or for plate any armor that is not class gear
        // (hats and masks that are not class gear are looks, as for "equip best")
        private bool IsPieceOfLine(ReadOnlyInventoryItem i, RavenNest.Models.ItemLine line)
        {
            var item = i.Item ?? gameData.GetItem(i.ItemId);
            if (item == null || item.Category != (int)ItemCategory.Armor) return false;
            var material = (RavenNest.Models.ItemMaterial)item.Material;
            if (!RavenNest.Models.ItemLines.IsOf(line, material)) return false;
            return RavenNest.Models.ItemLines.IsClassGear(material) || (item.Type != (int)ItemType.Hat && item.Type != (int)ItemType.Mask);
        }

        internal bool ContainsItem(Guid itemId, int minAmount = 1)
        {
            lock (mutex)
            {
                if (minAmount > 1)
                {
                    var count = 0L;
                    foreach (var i in GetAllItems())
                    {
                        if (i.ItemId == itemId) count += i.Amount;
                    }

                    return count >= minAmount;
                }

                foreach (var i in GetAllItems())
                {
                    if (i.ItemId == itemId)
                        return true;
                }
            }
            return false;
        }

        internal void AddPatreonTierRewards(int? tierReward = null)
        {
            try
            {
                lock (mutex)
                {
                    var character = gameData.GetCharacter(characterId);
                    if (character == null || character.CharacterIndex > 0) return;
                    var user = gameData.GetUser(character.UserId);
                    if (user == null) return;

                    var lastReward = user.LastReward.GetValueOrDefault();
                    var elapsedSinceLastReward = DateTime.UtcNow - lastReward;
                    // in case you update your tier, we also give you the reward right away.
                    if (elapsedSinceLastReward < PatreonRewardFrequency && tierReward <= user.PatreonTier)
                        return;

                    var tier = tierReward ?? user.PatreonTier ?? 0;
                    if (tier >= 3)
                    {
                        var expScroll = Guid.Parse("DA0179BE-2EF0-412D-8E18-D0EE5A9510C7");
                        // tier 3 (dragon)  = 2 exp scroll per day
                        // tier 4 (abraxas) = 4 exp scrolls per day
                        // tier 5 (phantom) = 6 exp scrolls per day
                        var scrollAmount = (tier - 2) * 2;
                        AddItem(expScroll, scrollAmount, soulbound: true);
                    }

                    if (tier >= 2)
                    {
                        var dungeonScroll = Guid.Parse("C95AC1D6-108E-4B2F-9DB2-2EF00C092BFE");
                        // tier 2 (rune)    = 2 dungeon scrolls per day
                        // tier 3 (dragon)  = 4 dungeon scrolls per day
                        // tier 4 (abraxas) = 6 dungeon scrolls per day
                        // tier 5 (phantom) = 8 dungeon scrolls per day
                        var scrollAmount = 2 + ((tier - 2) * 2);
                        AddItem(dungeonScroll, scrollAmount, soulbound: true);
                    }

                    if (tier >= 1)
                    {
                        var raidScroll = Guid.Parse("061BAA06-5B73-4BBB-A9E1-AEA4907CD309");
                        // tier 1 (mithril) = 2 raid scrolls per day
                        // tier 2 (rune)    = 4 raid scrolls per day
                        // tier 3 (dragon)  = 6 raid scrolls per day
                        // tier 4 (abraxas) = 8 raid scrolls per day
                        // tier 5 (phantom) = 10 raid scrolls per day
                        var scrollAmount = tier * 2;
                        AddItem(raidScroll, scrollAmount, soulbound: true);
                        user.LastReward = DateTime.UtcNow;
                    }
                }
            }
            finally
            {
                ValidateInventory();
            }
        }

        public IReadOnlyList<ReadOnlyInventoryItem> GetAllItems()
        {
            lock (mutex)
            {
                return items.Select(x => x.AsReadOnly(gameData)).ToList();
            }
        }

        public bool EquipItem(ReadOnlyInventoryItem invItem) => EquipItem(invItem, true);

        public bool EquipItem(ReadOnlyInventoryItem invItem, bool moveLook)
        {
            lock (mutex)
            {
                var item = this.Get(invItem);
                if (item == null) return false;
                return EquipItem(item, moveLook);
            }
        }

        public bool EquipItem(InventoryItem item) => EquipItem(item, true);

        /// <param name="moveLook">
        ///     False when the look on the piece coming off stays on it: an outfit switch where the outfit going off keeps
        ///     that look and puts it back on when it comes on again.
        /// </param>
        public bool EquipItem(InventoryItem item, bool moveLook)
        {
            try
            {
                lock (mutex)
                {
                    // No stack exists. That means we dont own that item.

                    if (items.All(x => x.Id != item.Id))
                    {
                        return false;
                    }

                    //var existingStacks = items.Where(x => CanBeStacked(x, item)).ToArray();
                    //if (existingStacks == null || existingStacks.Length == 0)
                    //{
                    //    return false;
                    //}

                    if (item.Equipped)
                    {
                        return false;
                    }

                    var dbItem = gameData.GetItem(item.ItemId);
                    if (dbItem == null) return false;

                    var character = gameData.GetCharacter(characterId);
                    var skills = gameData.GetCharacterSkills(character.SkillsId);

                    if (!CanEquipItem(dbItem, skills)) return false;

                    // a shield goes in the off-hand: not while a weapon of both hands is held (the owner, 2026-11-30)
                    if (dbItem.Type == (int)ItemType.Shield && HoldsTwoHanded()) return false;

                    var equipmentSlot = ReadOnlyInventoryItem.GetEquipmentSlot((ItemType)dbItem.Type);
                    var alreadyEquippedItem = GetEquippedItem(equipmentSlot);

                    // Equip first, then unequipped any already equipped items
                    // this will allow us to update the correct stack, otherwise we may
                    // try to update the stack we currently equipping with if the item id are the same.
                    var worn = item;
                    if (item.Amount == 1)
                    {
                        item.Equipped = true;
                    }
                    else
                    {
                        item.Amount--;

                        var newStack = Copy(item, 1);
                        newStack.Equipped = true;
                        this.items.Add(newStack);
                        worn = newStack;
                    }

                    // Finally, unequip.
                    if (alreadyEquippedItem.IsNotNull())
                    {
                        // the look on the piece coming off goes to the new one (the owner's call 8, 2026-12-13)
                        if (moveLook) MoveLook(Get(alreadyEquippedItem), worn);
                        UnequipItem(alreadyEquippedItem);
                    }

                    // a weapon of both hands (sword, axe or spear) takes off what is in the off-hand: a shield or a
                    // weapon held there (the owner, 2026-11-30: "shield goes in off hand")
                    if (RavenNest.Models.InventoryItemFlags.IsTwoHanded((RavenNest.Models.ItemType)(int)dbItem.Type)) UnequipOffHandSlot();

                    return true;
                }
            }
            finally
            {
                ValidateInventory();
            }
        }

        /// <summary>
        ///     A one-handed melee weapon into the off-hand (dual wielding; the caller checked the character has learned
        ///     Twin Blades): the shield or the weapon already there comes off, and a two-handed main hand refuses it.
        /// </summary>
        public bool EquipOffHand(InventoryItem item)
        {
            try
            {
                lock (mutex)
                {
                    if (item == null || item.Equipped || items.All(x => x.Id != item.Id)) return false;
                    var dbItem = gameData.GetItem(item.ItemId);
                    if (dbItem == null || !RavenNest.Models.InventoryItemFlags.CanBeOffHand((RavenNest.Models.ItemType)(int)dbItem.Type)) return false;
                    var character = gameData.GetCharacter(characterId);
                    var skills = gameData.GetCharacterSkills(character.SkillsId);
                    if (!CanEquipItem(dbItem, skills)) return false;

                    var main = GetEquippedItem(EquipmentSlot.MeleeWeapon);
                    if (main.IsNotNull() && RavenNest.Models.InventoryItemFlags.IsTwoHanded((RavenNest.Models.ItemType)(int)main.Item.Type)) return false;
                    var there = GetEquippedItem(EquipmentSlot.Shield);

                    InventoryItem held;
                    if (item.Amount == 1)
                    {
                        held = item;
                    }
                    else
                    {
                        item.Amount--;
                        held = Copy(item, 1);
                        this.items.Add(held);
                    }
                    held.Flags = held.Flags.GetValueOrDefault() | RavenNest.Models.InventoryItemFlags.OffHand;
                    held.Equipped = true;

                    if (there.IsNotNull())
                    {
                        MoveLook(Get(there), held); // a shield's look never fits a sword, so it stays on the shield
                        UnequipItem(there);
                    }
                    return true;
                }
            }
            finally
            {
                ValidateInventory();
            }
        }

        /// <summary>
        ///     A look follows its slot (RavenNest.Models.Transmog.Follows, the game's docs/event-cosmetics-and-pets-design.md):
        ///     the look on the piece coming off goes to the piece going on when that one has none and it fits. The game does
        ///     the same in Inventory.Equip, so the two agree. Called under the lock.
        /// </summary>
        private bool MoveLook(InventoryItem from, InventoryItem to)
        {
            if (from == null || to == null || from.Id == to.Id || from.TransmogrificationId == null) return false;
            var look = gameData.GetItem(from.TransmogrificationId.Value);
            var piece = gameData.GetItem(to.ItemId);
            if (look == null || piece == null) return false;
            if (!RavenNest.Models.Transmog.Follows((RavenNest.Models.ItemCategory)look.Category, (RavenNest.Models.ItemType)look.Type,
                (RavenNest.Models.ItemCategory)piece.Category, (RavenNest.Models.ItemType)piece.Type, to.TransmogrificationId != null)) return false;
            to.TransmogrificationId = from.TransmogrificationId;
            from.TransmogrificationId = null;
            return true;
        }

        /// <summary>The melee weapon held is one of both hands.</summary>
        public bool HoldsTwoHanded()
        {
            lock (mutex)
            {
                var main = GetEquippedItem(EquipmentSlot.MeleeWeapon);
                return main.IsNotNull() && RavenNest.Models.InventoryItemFlags.IsTwoHanded((RavenNest.Models.ItemType)(int)main.Item.Type);
            }
        }

        /// <summary>Whatever is in the off-hand comes off: a shield, or a weapon held there.</summary>
        public bool UnequipOffHandSlot()
        {
            lock (mutex)
            {
                var there = GetEquippedItem(EquipmentSlot.Shield);
                return there.IsNotNull() && UnequipItem(there);
            }
        }

        /// <summary>Whatever weapon is held in the off-hand comes off (Twin Blades unlearned).</summary>
        public bool UnequipOffHand()
        {
            lock (mutex)
            {
                var there = GetEquippedItem(EquipmentSlot.Shield);
                if (there.IsNull() || !RavenNest.Models.InventoryItemFlags.IsOffHand(there.Flags)) return false;
                return UnequipItem(there);
            }
        }

        public bool UnequipItem(InventoryItem item)
        {
            try
            {
                lock (mutex)
                {
                    // No stack exists. That means we dont own that item.
                    if (items.All(x => x.Id != item.Id))
                    {
                        return false;
                    }


                    if (!item.Equipped)
                    {
                        return false;
                    }

                    item.Equipped = false;
                    // out of the off-hand it is a plain weapon again (dual wielding)
                    if (RavenNest.Models.InventoryItemFlags.IsOffHand(item.Flags.GetValueOrDefault())) item.Flags = item.Flags.GetValueOrDefault() & ~RavenNest.Models.InventoryItemFlags.OffHand;

                    if (!string.IsNullOrEmpty(item.Enchantment))
                    {
                        return true;
                    }

                    var existingStacks = items.AsList(x => CanBeStacked(x, item));
                    if (existingStacks.Count > 0)
                    {
                        var otherStack = existingStacks.FirstOrDefault(x => x.Id != item.Id && !x.Equipped);
                        if (otherStack != null)
                        {
                            otherStack.Amount++;
                            RemoveStack(item);
                        }
                    }

                    return true;
                }
            }
            finally
            {
                ValidateInventory();
            }
        }

        public bool UnequipItem(ReadOnlyInventoryItem item)
        {
            lock (mutex)
            {
                if (!item.Equipped)
                    return false;

                var inventoryItem = Get(item);
                if (inventoryItem == null) return false;
                return UnequipItem(inventoryItem);
            }
        }

        public ReadOnlyInventoryItem GetEquippedItem(EquipmentSlot slot)
        {
            return GetEquippedItems().FirstOrDefault(x => x.EquipmentSlot == slot);
        }

        public ReadOnlyInventoryItem GetEquippedItem(ItemCategory itemCategory)
        {
            lock (mutex)
            {
                var item = items
                    .FirstOrDefault(x => x.Equipped && gameData.GetItem(x.ItemId)?.Category == (int)itemCategory);
                if (item != null)
                    return item.AsReadOnly(gameData);
                return default;
            }
        }

        public ReadOnlyInventoryItem GetUnequippedItem(ItemCategory itemCategory)
        {
            lock (mutex)
            {
                var item = items
                    .FirstOrDefault(x => !x.Equipped && gameData.GetItem(x.ItemId)?.Category == (int)itemCategory);
                if (item != null)
                    return item.AsReadOnly(gameData);
                return default;
            }
        }

        public IReadOnlyList<ReadOnlyInventoryItem> GetUnequippedItems(ItemCategory itemCategory)
        {
            lock (mutex)
            {
                return items.SelectWhere(
                    x => !x.Equipped && gameData.GetItem(x.ItemId)?.Category == (int)itemCategory,
                    x => x.AsReadOnly(gameData));
            }
        }

        //public IReadOnlyList<ReadOnlyInventoryItem> GetUnequippedItems()
        //{
        //    lock (mutex)
        //    {
        //        return items.SelectWhere(
        //            x => !x.Equipped,
        //            x => x.AsReadOnly(gameData));
        //    }
        //}


        public ReadOnlyInventoryItem GetEquippedItem(int itemCategory, int itemType)
        {
            lock (mutex)
            {
                var result = items.FirstOrDefault(x =>
                {
                    var item = gameData.GetItem(x.ItemId);
                    return x.Equipped && item.Category == itemCategory && item.Type == itemType;
                });

                if (result != null)
                    return result.AsReadOnly(gameData);

                return default;
            }
        }

        public DataModels.InventoryItem AddItemInstance(RavenNest.Models.AddItemRequest itemInstanceToCopy, long amount = 1)
        {
            try
            {
                lock (mutex)
                {
                    var i = itemInstanceToCopy;
                    // in this case, unless its Id is Empty guid, we even want to use the ID. GIven, there is no such id already present in the game.
                    InventoryItem resultStack = null;
                    if (CanBeStacked(i))
                    {
                        var existing = GetUnequipped(i);
                        if (existing != null)
                        {
                            existing.Amount += amount;
                            resultStack = existing;
                            return resultStack;
                        }
                    }
                    resultStack = Copy(i, amount);
                    this.items.Add(resultStack);
                    return resultStack;
                }
            }
            finally
            {
                ValidateInventory();
            }
        }
        public DataModels.InventoryItem AddItemInstance(RavenNest.Models.InventoryItem itemInstanceToCopy, long amount = 1)
        {
            try
            {
                lock (mutex)
                {
                    var i = itemInstanceToCopy;
                    // in this case, unless its Id is Empty guid, we even want to use the ID. GIven, there is no such id already present in the game.
                    InventoryItem resultStack = null;
                    if (CanBeStacked(i))
                    {
                        var existing = GetUnequipped(i);
                        if (existing != null)
                        {
                            existing.Amount += amount;
                            resultStack = existing;
                            return resultStack;
                        }
                    }
                    resultStack = Copy(i, amount);
                    this.items.Add(resultStack);
                    return resultStack;
                }
            }
            finally
            {
                ValidateInventory();
            }
        }

        public DataModels.InventoryItem AddItem(DataModels.UserBankItem itemToCopy, long amount)
        {
            lock (mutex)
            {
                InventoryItem resultStack = null;
                if (CanBeStacked(itemToCopy))
                {
                    var existing = GetUnequipped(itemToCopy);
                    if (existing != null)
                    {
                        existing.Amount += amount;
                        resultStack = existing;
                        return resultStack;
                    }
                }

                resultStack = Copy(itemToCopy, amount);
                this.items.Add(resultStack);
                return resultStack;
            }
        }

        public DataModels.InventoryItem AddItem(DataModels.InventoryItem itemToCopy, long amount)
        {
            lock (mutex)
            {
                InventoryItem resultStack = null;
                if (CanBeStacked(itemToCopy))
                {
                    var existing = GetUnequipped(itemToCopy);
                    if (existing != null)
                    {
                        existing.Amount += amount;
                        resultStack = existing;
                        return resultStack;
                    }
                }

                resultStack = Copy(itemToCopy, amount);
                this.items.Add(resultStack);
                return resultStack;
            }
        }
        public bool TryAddItem(ReadOnlyInventoryItem itemToCopy, long amount)
        {
            return TryAddItem(itemToCopy, amount, out _);
        }

        public bool TryAddItem(ReadOnlyInventoryItem itemToCopy, long amount, out InventoryItem result)
        {
            lock (mutex)
            {
                if (CanBeStacked(itemToCopy))
                {
                    var existing = GetUnequipped(itemToCopy);
                    if (existing != null)
                    {
                        existing.Amount += amount;
                        result = existing;
                        return true;
                    }
                }
                result = AddItemStack(itemToCopy, amount);
                return result != null;
            }
        }
        //public bool TryAddItem(Guid itemId, long amount, out InventoryItem result)
        //{
        //    lock (mutex)
        //    {
        //        var ai = new AddItemRequest
        //        {
        //            ItemId = itemId
        //        };

        //        if (CanBeStacked(ai))
        //        {
        //            var existing = GetUnequipped(ai);
        //            if (existing != null)
        //            {
        //                existing.Amount += amount;
        //                result = existing;
        //                return true;
        //            }
        //        }
        //        result = AddItem(itemId, amount);
        //        return result != null;
        //    }
        //}
        public InventoryItem AddItemStack(InventoryItem itemToCopy, long amount)
        {
            lock (mutex)
            {
                var resultStack = Copy(itemToCopy, amount);
                this.items.Add(resultStack);
                return resultStack;
            }
        }

        public InventoryItem AddItemStack(ReadOnlyInventoryItem itemToCopy, long amount)
        {
            lock (mutex)
            {
                var resultStack = Copy(itemToCopy, amount);
                this.items.Add(resultStack);
                return resultStack;
            }
        }

        private InventoryItem Copy(RavenNest.Models.AddItemRequest item, long amount)
        {
            var itemToCopy = gameData.GetItem(item.ItemId);
            return new InventoryItem
            {
                Id = Guid.NewGuid(),
                CharacterId = this.characterId,
                ItemId = itemToCopy.Id,
                Name = itemToCopy.Name,
                Amount = amount,
                Soulbound = itemToCopy.Soulbound,
            };
        }
        private InventoryItem Copy(RavenNest.Models.InventoryItem itemToCopy, long amount)
        {
            return new InventoryItem
            {
                Id = Guid.NewGuid(),
                CharacterId = this.characterId,
                Enchantment = itemToCopy.Enchantment,
                Sockets = itemToCopy.Sockets,
                Flags = itemToCopy.Flags,
                ItemId = itemToCopy.ItemId,
                Name = itemToCopy.Name,
                Amount = amount,
                Soulbound = itemToCopy.Soulbound,
                Tag = itemToCopy.Tag,
                TransmogrificationId = itemToCopy.TransmogrificationId,
            };
        }

        private InventoryItem Copy(UserBankItem itemToCopy, long amount)
        {
            return new InventoryItem
            {
                Id = Guid.NewGuid(),
                CharacterId = this.characterId,
                Enchantment = itemToCopy.Enchantment,
                Sockets = itemToCopy.Sockets,
                Flags = itemToCopy.Flags,
                ItemId = itemToCopy.ItemId,
                Name = itemToCopy.Name,
                Amount = amount,
                Soulbound = itemToCopy.Soulbound,
                Tag = itemToCopy.Tag,
                TransmogrificationId = itemToCopy.TransmogrificationId,
            };
        }

        private InventoryItem Copy(ReadOnlyInventoryItem itemToCopy, long amount)
        {
            return new InventoryItem
            {
                Id = Guid.NewGuid(),
                CharacterId = this.characterId,
                Enchantment = itemToCopy.Enchantment,
                Sockets = itemToCopy.Sockets,
                Flags = itemToCopy.Flags,
                ItemId = itemToCopy.ItemId,
                Name = itemToCopy.Name,
                Amount = amount,
                Soulbound = itemToCopy.Soulbound,
                Tag = itemToCopy.Tag,
                TransmogrificationId = itemToCopy.TransmogrificationId,
            };
        }
        private InventoryItem Copy(InventoryItem itemToCopy, long amount)
        {
            return new InventoryItem
            {
                Id = Guid.NewGuid(),
                CharacterId = this.characterId,
                Enchantment = itemToCopy.Enchantment,
                Sockets = itemToCopy.Sockets,
                Flags = itemToCopy.Flags,
                ItemId = itemToCopy.ItemId,
                Name = itemToCopy.Name,
                Amount = amount,
                Soulbound = itemToCopy.Soulbound,
                Tag = itemToCopy.Tag,
                TransmogrificationId = itemToCopy.TransmogrificationId,
            };
        }

        internal bool RemoveTransmogrification(InventoryItem inventoryItem, out ReadOnlyInventoryItem[] affectedItemStacks)
        {
            lock (mutex)
            {
                affectedItemStacks = new ReadOnlyInventoryItem[0];
                if (inventoryItem == null)
                {
                    return false;
                }
                if (inventoryItem.TransmogrificationId != null)
                {
                    var targetItem = inventoryItem;
                    var skinId = inventoryItem.TransmogrificationId;
                    inventoryItem.TransmogrificationId = null;

                    if (!inventoryItem.Equipped)
                    {
                        // add to existing stack if possible.
                        if (CanBeStacked(inventoryItem))
                        {
                            var existingStack = GetUnequippedItem(inventoryItem.ItemId, includeSkinned: false);
                            if (existingStack.IsNotNull())
                            {
                                RemoveStack(inventoryItem.Id);
                                targetItem = AddItem(inventoryItem, 1);
                            }
                        }
                    }

                    // add the transmogrified item as a item in backpack
                    var itemDetails = gameData.GetItem(skinId.GetValueOrDefault());


                    var returnedItem = AddItem(skinId.GetValueOrDefault(), 1, equipped: false, soulbound: itemDetails.Soulbound)
                        .FirstOrDefault();

                    affectedItemStacks = new ReadOnlyInventoryItem[2]
                    {
                        targetItem.AsReadOnly(gameData),
                        returnedItem.AsReadOnly(gameData)
                    };
                }
                return true;
            }
        }

        /// <param name="gemsToo">
        ///     True when the player picked this look by hand and was told a gem in it is used up; an outfit putting its
        ///     looks on never takes a piece with gems. Enchanted pieces are never taken (<see cref="PickSkin"/>).
        /// </param>
        internal bool AddTransmogrification(InventoryItem inventoryItem, Guid transmogrificationId, out ReadOnlyInventoryItem[] affectedItemStacks, bool gemsToo = false)
        {
            lock (mutex)
            {
                affectedItemStacks = new ReadOnlyInventoryItem[0];
                if (inventoryItem == null)
                    return false;

                // the rule of looks (RavenNest.Models.Transmog): the same type, or both worn on the head; a look item takes none
                var look = gameData.GetItem(transmogrificationId);
                var piece = gameData.GetItem(inventoryItem.ItemId);
                if (look == null || piece == null || !RavenNest.Models.Transmog.CanSkin(
                    (RavenNest.Models.ItemCategory)look.Category, (RavenNest.Models.ItemType)look.Type,
                    (RavenNest.Models.ItemCategory)piece.Category, (RavenNest.Models.ItemType)piece.Type))
                    return false;

                // the item that is used up; without one nothing changes, and the look that is on stays
                var skin = PickSkin(items.Where(x => !IsLocked(x.Id)), transmogrificationId, inventoryItem.Id, gemsToo);
                if (skin == null)
                    return false;

                var unequipped = skin.AsReadOnly(gameData);
                var skinsOwnLook = skin.TransmogrificationId;

                var itemToAddSkinTo = inventoryItem;
                if (inventoryItem.Amount > 1)
                {
                    if (!RemoveItem(itemToAddSkinTo, 1))
                        return false;
                    itemToAddSkinTo = AddItemStack(inventoryItem, 1);
                }

                if (inventoryItem.Equipped)
                {
                    itemToAddSkinTo.Equipped = true;
                }

                // Remove the skin item from inventory
                if (!RemoveItem(skin, 1))
                    return false;

                // Set the new transmogrification
                var before = itemToAddSkinTo.TransmogrificationId;
                itemToAddSkinTo.TransmogrificationId = transmogrificationId;

                // the look that was on goes back into the bag, and so does one the used up piece had on itself
                foreach (var back in new[] { before, skinsOwnLook })
                {
                    if (back != null) AddItem(back.Value, 1, equipped: false, soulbound: gameData.GetItem(back.Value)?.Soulbound ?? false);
                }

                affectedItemStacks = new ReadOnlyInventoryItem[2]
                {
                    itemToAddSkinTo.AsReadOnly(gameData),
                    unequipped
                };

                return true;
            }
        }

        /// <summary>
        ///     The stack that pays for a skin: one that is not worn and not enchanted, and the plainest of those (no gems,
        ///     no look of its own). It used to be the first one found, and that ate enchanted gear: an outfit with an
        ///     Atlarus Dagger look took the enchanted dagger that had just come off (ZaCarry on Discord, 2026-12-31).
        /// </summary>
        /// <param name="target">The piece that gets the look; it never pays for its own.</param>
        /// <param name="gemsToo">Whether one with gems may be used when there is no other.</param>
        public static InventoryItem PickSkin(IEnumerable<InventoryItem> stacks, Guid look, Guid target, bool gemsToo)
        {
            InventoryItem best = null;
            var bestCost = int.MaxValue;
            foreach (var x in stacks)
            {
                if (x == null || x.ItemId != look || x.Id == target || x.Equipped || x.Amount.GetValueOrDefault() <= 0) continue;
                if (!string.IsNullOrEmpty(x.Enchantment)) continue;
                var gems = !string.IsNullOrEmpty(x.Sockets);
                if (gems && !gemsToo) continue;
                var cost = (gems ? 2 : 0) + (x.TransmogrificationId != null ? 1 : 0);
                if (cost >= bestCost) continue;
                best = x;
                bestCost = cost;
            }
            return best;
        }

        /// <summary>
        ///     The stack a recipe uses up: never one that is worn, enchanted, gemmed or has a look on it (some recipes take
        ///     a Gold Ring or a Gold Amulet); the biggest of the rest. Nothing (amount 0) when there is none.
        /// </summary>
        internal ReadOnlyInventoryItem GetIngredient(Guid itemId)
        {
            lock (mutex)
            {
                return PickIngredient(items.Where(x => !IsLocked(x.Id)), itemId)?.AsReadOnly(gameData) ?? default;
            }
        }

        public static InventoryItem PickIngredient(IEnumerable<InventoryItem> stacks, Guid itemId)
        {
            return stacks
                .Where(x => x != null && x.ItemId == itemId && !x.Equipped && string.IsNullOrEmpty(x.Enchantment) && string.IsNullOrEmpty(x.Sockets) && x.TransmogrificationId == null)
                .OrderByDescending(x => x.Amount.GetValueOrDefault())
                .FirstOrDefault();
        }

        public ReadOnlyInventoryItem AddItem(
            Guid itemId,
            long amount,
            bool soulbound)
        {
            lock (mutex)
            {
                var s = CreateInventoryItem(itemId, amount, false, null, soulbound, null, null, null, null);
                items.Add(s);
                return s.AsReadOnly(gameData);
            }
        }

        public List<InventoryItem> AddItem(
            Guid itemId,
            long amount = 1,
            bool equipped = false,
            string tag = null,
            bool soulbound = false,
            string enchantment = null,
            string name = null,
            Guid? transmogrificationId = null,
            int? flags = null,
            string sockets = null)
        {
            TryAddItem(itemId, amount, out var output, equipped, tag, soulbound, enchantment, name, transmogrificationId, flags, sockets);
            return output;
        }

        /// <summary>
        /// Adds an item and reports whether it actually reached the data layer.
        /// </summary>
        /// <remarks>
        /// <see cref="AddItem(Guid, long, bool, string, bool, string, string, Guid?, int?)"/> cannot
        /// fail as far as a caller is concerned. A rejected add still lands in the in-memory list, so
        /// the rest of the session behaves as though the player owns the item and it is gone the next
        /// time the inventory is read. Anything that takes payment first has to know, so it calls
        /// this instead.
        ///
        /// <para>
        /// Merging into an existing stack is also verified, because the stack could have been
        /// removed from the data layer while this inventory still holds a reference to it. Adding to
        /// an orphan would be lost the same way.
        /// </para>
        /// </remarks>
        public bool TryAddItem(
            Guid itemId,
            long amount,
            out List<InventoryItem> added,
            bool equipped = false,
            string tag = null,
            bool soulbound = false,
            string enchantment = null,
            string name = null,
            Guid? transmogrificationId = null,
            int? flags = null,
            string sockets = null)
        {
            var output = new List<InventoryItem>();
            added = output;

            lock (mutex)
            {
                var item = gameData.GetItem(itemId);

                // An item whose definition is soulbound is bound on every stack (startup marks the
                // old ones, see GameData.MergeInventoryItems), so a caller that did not say so still
                // gets the bound stack rather than a second, unbound one beside it.
                if (item != null && item.Soulbound)
                {
                    soulbound = true;
                }

                // if the added item is to be equipped, then unequip existing item of same slot
                // then add the new item as equipped.

                if (equipped)
                {
                    var eqSlot = ReadOnlyInventoryItem.GetEquipmentSlot((ItemType)item.Type);
                    var equippedItem = GetEquippedItem(eqSlot);
                    if (equippedItem.IsNotNull())
                    {
                        UnequipItem(Get(equippedItem));
                    }

                    var invItem = CreateInventoryItem(itemId, amount, true, tag, soulbound, enchantment, name, transmogrificationId, flags, sockets);
                    output.Add(invItem);
                    items.Add(invItem);
                    return VerifyLastAdd(invItem);
                }

                // if it is not going to be equipped, check if we already have a stack
                // fill it += the amount or create a new stack.

                // Matched on the item id alone, ignoring every other argument this method was
                // handed. So adding a tagged, enchanted, skinned or renamed item merged it into
                // whatever plain stack of that item happened to be lying around, and the tag, the
                // enchantment and the skin were silently dropped on the floor.
                //
                // Streamer tokens are the case that bites: they are tagged with the streamer they
                // came from, so buying one on the market while holding an untagged stack of the
                // same token merged the two and lost which streamer it was for.
                //
                // It now looks for a stack that matches the one it is about to create. Nothing
                // matching means a new stack, which is the correct outcome and was always the
                // intent: the commented out call next to it was reaching for exactly this.
                //
                // Soulbound is part of the match: a bound reward (the speckled egg chain's Dragon
                // Spark Egg, a patron's scrolls) added beside a tradeable stack of the same item
                // used to merge into it and become tradeable, and the other way round.
                var key = new StackKey(itemId, tag, enchantment, transmogrificationId, name, flags, sockets, soulbound);
                var stack = GetUnequipped(key);
                if (stack != null)
                {
                    if (gameData.GetInventoryItem(stack.Id) == null)
                    {
                        logger.LogError($"[{characterId}] Refusing to merge {amount}x '{gameData.GetItem(itemId)?.Name}' into stack '{stack.Id}', which is no longer in the data layer.");
                        return false;
                    }

                    stack.Amount += amount;
                    output.Add(stack);
                    return true;
                }

                var newStack = CreateInventoryItem(itemId, amount, false, tag, soulbound, enchantment, name, transmogrificationId, flags, sockets);
                output.Add(newStack);
                items.Add(newStack);
                return VerifyLastAdd(newStack);
            }
        }

        /// <summary>
        /// Checks the result the data layer gave for the stack just handed to <c>items.Add</c>.
        /// Anything other than success means the row was rejected and will never be persisted.
        /// </summary>
        private bool VerifyLastAdd(InventoryItem stack)
        {
            if (items.LastAddResult == AddEntityResult.Success)
            {
                return true;
            }

            logger.LogError($"[{characterId}] Failed to add {stack.Amount}x '{gameData.GetItem(stack.ItemId)?.Name}' (stack '{stack.Id}'). Data layer said: {items.LastAddResult}.");
            return false;
        }

        public List<MagicItemAttribute> CreateRandomAttributes(DataModels.InventoryItem targetItem, int attributeCount)
        {
#warning Enchantment for Health has been disabled. FIX ME!
            var availableAttributes = gameData.GetItemAttributes().AsList(x => x.Name.ToUpper() != "HEALTH");
            var addedAttrId = new HashSet<Guid>();

            if (availableAttributes.Count == 0)
                return new List<MagicItemAttribute>();

            var output = new List<MagicItemAttribute>();
            var maxAttempts = availableAttributes.Count * 10;
            // make sure we dont get stuck in an infinite loop.
            attributeCount = Math.Min(attributeCount, availableAttributes.Count);
            var item = gameData.GetItem(targetItem.ItemId);
            for (var i = 0; i < attributeCount; ++i)
            {
                ItemAttribute attr = null;

                var attempt = 0;
                do
                {
                    attr = availableAttributes[random.Next(0, availableAttributes.Count)];
                    ++attempt;
                }
                while (BadEnchantment(item, attr) || addedAttrId.Contains(attr.Id) && attempt < maxAttempts);

                if (attempt >= maxAttempts)
                {
                    // we failed to add this attribute.  Maybe we dont have enough attributes available.
                    continue;
                }

                if (addedAttrId.Add(attr.Id))
                {
                    var strValue = GenerateRandomAttributeValue(attr, out var dblValue);
                    output.Add(new MagicItemAttribute
                    {
                        Attribute = attr,
                        Value = strValue,
                        DoubleValue = dblValue
                    });
                }
            }
            return output;
        }

        private bool BadEnchantment(Item item, ItemAttribute attr)
        {
            return (attr.Name == "ARMOR" && item.ArmorPower == 0) ||
                   (attr.Name == "POWER" && ((item.MagicPower + item.RangedPower + item.WeaponPower) == 0)) ||
                   (attr.Name == "AIM" && ((item.MagicAim + item.RangedAim + item.WeaponAim) == 0)) ||
                   !Data.GameData.MagicalAttributeFits(attr.Name, (RavenNest.Models.ItemCategory)item.Category, (RavenNest.Models.ItemType)item.Type);
        }

        //public List<InventoryItemAttribute> CreateRandomAttributes(InventoryItem s)
        //{
        //    var item = gameData.GetItem(s.ItemId);
        //    var totReq = item.RequiredAttackLevel + item.RequiredDefenseLevel + item.RequiredMagicLevel + item.RequiredRangedLevel + item.RequiredSlayerLevel;
        //    var attrCount = (int)Math.Floor(Math.Floor(totReq / 10f) / 5);
        //    return CreateRandomAttributes(s.AsReadOnly(gameData), attrCount);
        //}

        private string GenerateRandomAttributeValue(ItemAttribute attr, out double value)
        {
            var minValue = GetValue(attr.MinValue, out var minAttrValType);
            var maxValue = GetValue(attr.MaxValue, out var maxAttrValType);
            var ran = random.NextDouble();
            // give a chance for max to hit, it might not do so otherwise as we floor the value afterwards
            if (ran > 0.985) ran = 1;
            value = Math.Floor(Math.Max(minValue, (double)ran * maxValue));
            return maxAttrValType == RavenNest.Models.AttributeValueType.Percent ? $"{value}%" : value.ToString();
        }

        public static double GetValue(string val, out RavenNest.Models.AttributeValueType valueType)
        {
            if (val.Contains(':'))
            {
                val = val.Split(':')[1];
            }

            valueType = RavenNest.Models.AttributeValueType.Number;
            val = val.Replace(',', '.');
            if (string.IsNullOrEmpty(val))
            {
                return 0d;
            }
            else
            {
                if (val.EndsWith("%"))
                {
                    if (TryParse(val.Replace("%", ""), out var value))
                    {
                        valueType = RavenNest.Models.AttributeValueType.Percent;
                        //return value / 100d;
                        return value;
                    }
                }

                TryParse(val, out var number);
                return number;
            }
        }


        private static bool TryParse(string val, out double value)
        {
            if (double.TryParse(val, out value))
                return true;

            if (double.TryParse(val.Replace(',', '.'), out value))
                return true;

            return double.TryParse(val.Replace('.', ','), out value);
        }

        //public ReadOnlyInventoryItem AddItem(ReadOnlyInventoryItem invItem, long amount, bool? equipped)
        //{
        //    lock (mutex)
        //    {
        //        var eq = equipped ?? invItem.Equipped;

        //        var stack = Get(invItem) ?? Get(invItem.ItemId, eq, invItem.Tag);
        //        var soulbound = invItem.Soulbound;

        //        //if (stack == null && !eq && noMagicAttr)
        //        //{
        //        //    stack = Get(invItem.ItemId, eq, invItem.Tag);
        //        //}

        //        if (stack != null && !eq)
        //        {
        //            stack.Amount += amount;
        //            return stack.AsReadOnly(gameData);
        //        }
        //        else
        //        {
        //            var i = CreateInventoryItem(invItem, amount, eq, soulbound);
        //            items.Add(i);
        //            stack = i;
        //        }
        //        return stack.AsReadOnly(gameData);
        //    }
        //}

        private InventoryItem CreateInventoryItem(ReadOnlyInventoryItem invItem, long amount, bool eq, bool soulbound)
        {
            return CreateInventoryItem(invItem.ItemId, amount, eq, invItem.Tag, soulbound, invItem.Enchantment, invItem.Name, invItem.TransmogrificationId, invItem.Flags, invItem.Sockets);
        }

        public bool RemoveItem(ReadOnlyInventoryItem item, long amount, out long remainder)
        {
            var invItem = Get(item);
            if (invItem == null)
            {
                logger.LogError($"[{characterId}] Error removing item, item could not be found in backpack. Name='{item.Name}', InstanceID='{item.Id}', ItemID='{item.ItemId}'");
                remainder = 0;
                return false;
            }
            return RemoveItem(invItem, amount, out remainder);
        }

        public bool RemoveItem(ReadOnlyInventoryItem item, long amount)
        {
            var invItem = Get(item);
            if (invItem == null)
            {
                logger.LogError($"[{characterId}] Error removing item, item could not be found in backpack. Name='{item.Name}', InstanceID='{item.Id}', ItemID='{item.ItemId}'");
                return false;
            }
            return RemoveItem(invItem, amount, out long _);
        }

        public bool TryRemoveItem(ReadOnlyInventoryItem item, long amount, out InventoryItem removedOrUpdatedStack)
        {
            var invItem = Get(item);
            if (invItem == null)
            {
                logger.LogError($"[{characterId}] Error removing item, item could not be found in backpack. Name='{item.Name}', InstanceID='{item.Id}', ItemID='{item.ItemId}'");
                removedOrUpdatedStack = null;
                return false;
            }
            return RemoveItem(invItem, amount, out removedOrUpdatedStack);
        }

        public bool RemoveItem(InventoryItem stack, long amount)
        {
            return RemoveItem(stack, amount, out long _);
        }

        public bool RemoveItem(InventoryItem stack, long amount, out InventoryItem remainder)
        {
            lock (mutex)
            {
                remainder = stack;
                if (stack == null || stack.Amount < amount)
                {
                    if (stack.Amount <= 0)
                    {
                        stack.Amount = 0;
                        RemoveStack(stack);
                    }

                    return false;
                }

                stack.Amount -= amount;
                if (stack.Amount <= 0)
                {
                    RemoveStack(stack);
                }

                return true;
            }
        }

        public bool RemoveItem(InventoryItem stack, long amount, out long remainder)
        {
            lock (mutex)
            {
                remainder = 0;
                try
                {
                    if (stack == null)
                    {
                        logger.LogError($"Error removing item, stack provided was null.");
                        return false;
                    }

                    if (stack.Amount < amount)
                    {
                        if (stack.Amount <= 0)
                        {
                            return RemoveStack(stack);
                        }

                        return false;
                    }

                    stack.Amount -= amount;
                    if (stack.Amount <= 0)
                    {
                        remainder = Math.Abs(stack.Amount.Value);
                        RemoveStack(stack);
                    }

                    return true;

                }
                catch (Exception ex)
                {
                    logger.LogError($"Error removing item, stack may have been null. {ex}");
                    return false;
                }
            }
        }

        public ReadOnlyInventoryItem GetEquippedItem(Guid itemId, string tag = null)
        {
            lock (mutex)
            {
                return items
                    .FirstOrDefault(x => x.ItemId == itemId && x.Equipped == true && (x.Tag == tag || tag == null))
                    .AsReadOnly(gameData);
            }
        }

        public ReadOnlyInventoryItem GetUnequippedItem(Guid itemId, string tag = null, bool includeSkinned = true)
        {
            lock (mutex)
            {
                return items
                    .FirstOrDefault(x => x.ItemId == itemId && x.Equipped == false && (x.Tag == tag || tag == null)
                    && ((!includeSkinned && x.TransmogrificationId == null) || includeSkinned))
                    .AsReadOnly(gameData);
            }
        }

        internal void AddStreamerTokens(GameSession session, int amount)
        {
            lock (mutex)
            {
                var streamer = gameData.GetUser(session.UserId);
                var tokenTag = streamer.UserId;
                var item = gameData.GetItems().FirstOrDefault(x => x.Category == (int)ItemCategory.StreamerToken);
                AddItem(item.Id, amount, tag: tokenTag, soulbound: true);
            }
        }

        internal ReadOnlyInventoryItem GetByItemId(Guid itemId)
        {
            lock (mutex)
            {
                return items.FirstOrDefault(x => x.ItemId == itemId)?.AsReadOnly(gameData) ?? default;
            }
        }

        internal IReadOnlyList<ReadOnlyInventoryItem> GetStreamerTokens(GameSession session)
        {
            lock (mutex)
            {
                var streamer = gameData.GetUser(session.UserId);
                if (streamer == null) return new List<ReadOnlyInventoryItem>();
                return items.SelectWhere(
                    x => gameData.GetItem(x.ItemId).Category == (int)ItemCategory.StreamerToken && (x.Tag == streamer.UserId || x.Tag == null),
                    x => x.AsReadOnly(gameData));
            }
        }

        //public 
        public ReadOnlyInventoryItem Get(Guid inventoryItemId)
        {
            lock (mutex)
            {
                return items.FirstOrDefault(x => x.Id == inventoryItemId)?.AsReadOnly(gameData) ?? default;
            }
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private InventoryItem GetUnequipped(RavenNest.Models.AddItemRequest i)
        {
            // The request has no soulbound flag. The stack it would make takes the item
            // definition's (Copy(AddItemRequest)), so that is the stack it may merge into.
            var soulbound = gameData.GetItem(i.ItemId)?.Soulbound ?? false;
            lock (mutex) return items.FirstOrDefault(x => CanBeStacked(x, i) && !x.Equipped && x.Soulbound == soulbound);
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private InventoryItem GetUnequipped(RavenNest.Models.InventoryItem i)
        {
            lock (mutex) return items.FirstOrDefault(x => CanBeStacked(x, i) && !x.Equipped);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private InventoryItem GetUnequipped(DataModels.UserBankItem i)
        {
            lock (mutex) return items.FirstOrDefault(x => CanBeStacked(x, i) && !x.Equipped);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private InventoryItem GetUnequipped(DataModels.InventoryItem i)
        {
            lock (mutex) return items.FirstOrDefault(x => CanBeStacked(x, i) && !x.Equipped);
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private InventoryItem GetUnequipped(ReadOnlyInventoryItem i)
        {
            lock (mutex) return items.FirstOrDefault(x => CanBeStacked(x, i) && !x.Equipped);
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        /// <summary>
        ///     The unequipped stack that a stack with this key would merge into, or null when
        ///     there is none and a new stack is needed.
        /// </summary>
        private InventoryItem GetUnequipped(StackKey key)
        {
            if (!key.IsStackable)
            {
                return null;
            }

            lock (mutex)
            {
                return items.FirstOrDefault(x => x != null && !x.Equipped && StackKey.CanMerge(x.Key(), key));
            }
        }

        /*  GetUnequipped(Guid itemId) was here. It matched on the item id alone, which is the bug
            that lost tags and enchantments when TryAddItem used it to find a stack to merge into.
            TryAddItem asks GetUnequipped(StackKey) now, and nothing else ever called this, so it is
            deleted rather than left lying around as the easy wrong answer to reach for. */

        public InventoryItem Get(Guid itemId, bool equipped, string tag)
        {
            lock (mutex)
            {
                return items.FirstOrDefault(x => x.ItemId == itemId && x.Equipped == equipped && (x.Tag == tag || tag == null));
            }
        }

        public InventoryItem Get(ReadOnlyInventoryItem item, bool lockItem = false)
        {
            lock (mutex)
            {
                var i = items.FirstOrDefault(x => x.Id == item.Id);

                if (lockItem)
                {
                    locked.Add(i.Id);
                }

                return i;
            }
        }

        public bool IsLocked(Guid inventoryItemId)
        {
            lock (mutex)
            {
                return locked.Contains(inventoryItemId);
            }
        }

        public void Unlock(Guid inventoryItemId)
        {
            lock (mutex)
            {
                locked.Remove(inventoryItemId);
            }
        }

        public ReadOnlyInventoryItem GetEquippedItem(Guid itemId)
        {
            lock (mutex)
            {
                var item = items.FirstOrDefault(x => x.Equipped && x.ItemId == itemId);
                if (item != null)
                    return item.AsReadOnly(gameData);
                return default;
            }
        }

        public IReadOnlyList<ReadOnlyInventoryItem> GetEquippedItems()
        {
            lock (mutex)
            {
                return items.SelectWhere(x => x.Equipped, x => x.AsReadOnly(gameData));
            }
        }

        public IReadOnlyList<ReadOnlyInventoryItem> GetEquippedItems(int category, int itemType)
        {
            lock (mutex)
            {
                return items.SelectWhere(x =>
                {
                    var item = gameData.GetItem(x.ItemId);
                    return x.Equipped && item.Category == category && item.Type == itemType;
                }, x => x.AsReadOnly(gameData));
            }
        }

        public IReadOnlyList<ReadOnlyInventoryItem> GetUnequippedItems()
        {
            lock (mutex)
            {
                return items.SelectWhere(x => !x.Equipped, x => x.AsReadOnly(gameData));
            }
        }


        public bool RemoveStack(ReadOnlyInventoryItem stack)
        {
            return RemoveStack(Get(stack));
        }

        public bool RemoveStack(InventoryItem stack)
        {
            lock (mutex)
            {
                if (!items.Remove(stack))
                {
                    var existing = items.FirstOrDefault(x => x.Id == stack.Id);
                    if (existing != null)
                    {
                        return items.Remove(existing);
                    }

                    return false;
                }

                return true;
            }
        }

        public bool RemoveStack(Guid inventoryItemId)
        {
            lock (mutex)
            {
                var stack = items.FirstOrDefault(x => x.Id == inventoryItemId);
                if (stack == null)
                {
                    return false;
                }
                return RemoveStack(stack);
            }
        }

        /// <summary>
        /// Unequip all equipped items except for the excluded item categories.
        /// </summary>
        /// <param name="excluded"></param>
        public void UnequipAllItems(params ItemCategory[] excluded)
        {
            lock (mutex)
            {
                var hasFilter = excluded != null && excluded.Length > 0;
                var filter = new HashSet<int>();
                if (hasFilter) excluded.ForEach(x => filter.Add((int)x));
                var equippedItems = items.AsList(x => x.Equipped);
                foreach (var equippedItem in equippedItems)
                {
                    if (hasFilter)
                    {
                        var eqItem = gameData.GetItem(equippedItem.ItemId);
                        if (eqItem != null && filter.Contains(eqItem.Category))
                        {
                            continue;
                        }
                    }
                    UnequipItem(equippedItem);
                }
            }
        }

        private InventoryItem CreateInventoryItem(Guid itemId, long amount, bool equipped, string tag, bool soulbound, string enchantment, string name, Guid? transmogrificationId, int? flags, string sockets = null)
        {
            return new InventoryItem
            {
                Id = Guid.NewGuid(),
                CharacterId = characterId,
                Amount = amount,
                ItemId = itemId,
                Equipped = equipped,
                Tag = tag,
                Enchantment = enchantment,
                Sockets = sockets,
                Name = name,
                TransmogrificationId = transmogrificationId,
                Flags = flags,
                Soulbound = soulbound
            };
        }


        #region Helper Code

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool CanEquipItem(RavenNest.Models.Item item, WebsitePlayer skills)
        {
            if (item == null)
                return false;

            if (item.Category == RavenNest.Models.ItemCategory.Resource ||
                   item.Category == RavenNest.Models.ItemCategory.StreamerToken ||
                   item.Category == RavenNest.Models.ItemCategory.Scroll ||
                   item.Category == RavenNest.Models.ItemCategory.Potion ||
                   item.Category == RavenNest.Models.ItemCategory.Food ||
                   item.Category == RavenNest.Models.ItemCategory.LootBox ||
                   item.Category == RavenNest.Models.ItemCategory.QuestItem ||
                   item.Category == RavenNest.Models.ItemCategory.Skin) // a look is worn over gear, never alone (Transmog)
                return false;

            return
                   item.RequiredSlayerLevel <= skills.Skills.SlayerLevel &&
                   (item.RequiredMagicLevel <= skills.Skills.MagicLevel || item.RequiredMagicLevel <= skills.Skills.HealingLevel) &&
                   item.RequiredRangedLevel <= skills.Skills.RangedLevel &&
                   item.RequiredDefenseLevel <= skills.Skills.DefenseLevel && //GameMath.ExperienceToLevel(skills.Defense) &&
                   item.RequiredAttackLevel <= skills.Skills.AttackLevel && //GameMath.ExperienceToLevel(skills.Attack);
                   RavenNest.Models.ItemLines.TamingLevelFor(item.Material, item.Level) <= skills.Skills.TamingLevel; // the Beastmaster line
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool CanEquipItem(Item item, Skills skills)
        {
            if (item == null)
                return false;

            if (item.Category == (int)ItemCategory.Resource ||
                   item.Category == (int)ItemCategory.StreamerToken ||
                   item.Category == (int)ItemCategory.Scroll ||
                   item.Category == (int)ItemCategory.Food ||
                   item.Category == (int)ItemCategory.Potion ||
                   item.Category == (int)ItemCategory.QuestItem ||
                   item.Category == (int)ItemCategory.LootBox ||
                   item.Category == (int)ItemCategory.Skin) // a look is worn over gear, never alone (Transmog)
                return false;

            return
                   item.RequiredSlayerLevel <= skills.SlayerLevel &&
                   (item.RequiredMagicLevel <= skills.MagicLevel || item.RequiredMagicLevel <= skills.HealingLevel) &&
                   item.RequiredRangedLevel <= skills.RangedLevel &&
                   item.RequiredDefenseLevel <= skills.DefenseLevel && //GameMath.ExperienceToLevel(skills.Defense) &&
                   item.RequiredAttackLevel <= skills.AttackLevel && //GameMath.ExperienceToLevel(skills.Attack);
                   RavenNest.Models.ItemLines.TamingLevelFor((RavenNest.Models.ItemMaterial)item.Material, item.Level) <= skills.TamingLevel; // the Beastmaster line
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsItemBetter(Item itemA, Item itemB)
        {
            var valueA = GetItemValue(itemA);
            var valueB = GetItemValue(itemB);
            return valueA > valueB;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetItemValue(ReadOnlyInventoryItem i)
        {
            var item = i.Item;

            if (item == null)
            {
                item = gameData.GetItem(i.ItemId);
            }
            if (item == null)
            {
                return 0;
            }

            var eqStats = item.WeaponAim + item.WeaponPower + item.ArmorPower + item.MagicAim + item.MagicPower + item.RangedAim + item.RangedPower;

            // An enchanted item is worth its own stats and what a Power, Aim or Armor enchantment adds to them: what
            // the game counts (ItemExtension.GetItemStats). Before v0.9.7 this was the enchantment's part ALONE, so
            // an enchanted piece ranked far below a plain one, and a ring with a skill enchantment was worth nothing:
            // "equip best" took a Phantom Ring of Woodcutting off for a plain Archers Ring III, the game put it back
            // on, and the two disagreed from then on (seen in the first play test of "!equip tank", 2026-11-22).
            if (!string.IsNullOrEmpty(i.Enchantment))
            {
                var availableAttributes = gameData.GetItemAttributes();
                var enchantments = i.GetItemEnchantments(availableAttributes);
                var powerBonus = 0;
                var aimBonus = 0;
                var armorBonus = 0;
                foreach (var e in enchantments)
                {
                    var key = (e.Name ?? string.Empty).ToUpperInvariant();
                    var percent = e.ValueType == RavenNest.Models.AttributeValueType.Percent;
                    // a percentage is a share here (17% is 0.17); the game reads a value of 1 or more as percent too
                    var share = percent && e.Value >= 1 ? e.Value / 100d : e.Value;
                    if (key == "POWER")
                    {
                        powerBonus = percent
                            ? (int)(item.WeaponPower * share) + (int)(item.MagicPower * share) + (int)(item.RangedPower * share)
                            : (int)e.Value;
                    }
                    else if (key == "AIM")
                    {
                        aimBonus = percent
                            ? (int)(item.WeaponAim * share) + (int)(item.MagicAim * share) + (int)(item.RangedAim * share)
                            : (int)e.Value;
                    }
                    else if (key == "ARMOUR" || key == "ARMOR")
                    {
                        armorBonus = percent ? (int)(item.ArmorPower * share) : (int)e.Value;
                    }
                }

                eqStats += powerBonus + aimBonus + armorBonus;
            }

            return eqStats;
        }

        /// <summary>
        ///     An item's worth when the best is picked, with class gear ranked by the lines that fit
        ///     (RavenNest.Models.GearScore, a set of lines): the value above for everything else.
        /// </summary>
        public int GetItemValue(ReadOnlyInventoryItem i, int fits)
        {
            return RavenNest.Models.GearScore.Value(MaterialOf(i), GetItemValue(i), fits);
        }

        /// <summary>
        ///     A melee weapon's worth for "equip best": <see cref="GetItemValue(ReadOnlyInventoryItem)"/>, with a dagger
        ///     counted as the sword of its metal, a little under it, or over it for those who prefer daggers
        ///     (RavenNest.Combat.Daggers.Score, the game's rule too).
        /// </summary>
        private int WeaponValue(ReadOnlyInventoryItem i, bool prefersDaggers)
        {
            if (i.IsNull()) return -1;
            var value = GetItemValue(i);
            if (!RavenNest.Combat.Daggers.IsDagger(i.ItemId)) return value;
            var item = i.Item ?? gameData.GetItem(i.ItemId);
            return item == null ? value : RavenNest.Combat.Daggers.Score(i.ItemId, value, item.WeaponPower, prefersDaggers);
        }

        /// <summary>How many pieces of the Rogue line are worn (daggers are preferred from RavenNest.Combat.Daggers.RoguePiecesToPrefer).</summary>
        private int RoguePiecesWorn()
        {
            var count = 0;
            foreach (var worn in GetEquippedItems())
            {
                if (RavenNest.Models.ItemLines.IsOf(RavenNest.Models.ItemLine.Rogue, MaterialOf(worn))) count++;
            }
            return count;
        }

        /// <summary>
        ///     "!equip daggers" (the game's docs/daggers-design.md): the best dagger the character can wield in the main
        ///     hand and, with Twin Blades, the next one (or a second of the same) in the off-hand; without Twin Blades
        ///     the shield stays. Picked by RavenNest.Combat.Daggers.Pick, as the game picks for its reply. Nothing else
        ///     changes. False when there is no dagger to hold or the pick is worn already.
        /// </summary>
        public bool EquipDaggers()
        {
            lock (mutex)
            {
                var character = gameData.GetCharacter(characterId);
                if (character == null) return false;
                var skills = gameData.GetCharacterSkills(character.SkillsId);
                var twinBlades = SkillTreeManager.BuildOf(gameData, characterId).DualWield;
                var owned = new List<RavenNest.Combat.Daggers.Owned>();
                foreach (var stack in items)
                {
                    if (!RavenNest.Combat.Daggers.IsDagger(stack.ItemId) || stack.Amount <= 0) continue;
                    var item = gameData.GetItem(stack.ItemId);
                    if (item == null || !CanEquipItem(item, skills)) continue;
                    var ro = stack.AsReadOnly(gameData);
                    owned.Add(new RavenNest.Combat.Daggers.Owned { ItemId = stack.ItemId, Name = item.Name, Score = WeaponValue(ro, true), Amount = (long)stack.Amount });
                }
                RavenNest.Combat.Daggers.Pick(owned, twinBlades, out var mainId, out var offId);
                if (mainId == Guid.Empty) return false;

                var main = GetEquippedItem(EquipmentSlot.MeleeWeapon);
                var off = GetEquippedItem(EquipmentSlot.Shield);
                var offIsWeapon = off.IsNotNull() && RavenNest.Models.InventoryItemFlags.IsOffHand(off.Flags);
                var mainDone = main.IsNotNull() && main.ItemId == mainId;
                var offDone = offId == Guid.Empty || (offIsWeapon && off.ItemId == offId);
                if (mainDone && offDone) return false;

                // the off-hand weapon comes off first, so its stack can go to either hand
                if (offIsWeapon && !offDone) UnequipItem(off);
                if (!mainDone)
                {
                    // (EquipItem takes off the one there)
                    var toMain = GetUnequippedItem(mainId);
                    if (toMain.IsNull()) return false;
                    EquipItem(toMain);
                }
                if (offId != Guid.Empty && !offDone)
                {
                    var toOff = GetUnequippedItem(offId);
                    if (toOff.IsNotNull()) EquipOffHand(Get(toOff));
                }
                return true;
            }
        }

        private RavenNest.Models.ItemMaterial MaterialOf(ReadOnlyInventoryItem i)
        {
            if (i.IsNull()) return RavenNest.Models.ItemMaterial.None;
            var item = i.Item ?? gameData.GetItem(i.ItemId);
            return item == null ? RavenNest.Models.ItemMaterial.None : (RavenNest.Models.ItemMaterial)item.Material;
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int GetItemValue(Item item)
        {
            return item.WeaponAim + item.WeaponPower + item.ArmorPower + item.MagicAim + item.MagicPower + item.RangedAim + item.RangedPower;
        }

        /* All of these are one rule, said twelve times because there are five representations of
           an item stack and any comparison of two of them needed its own overload. They now
           project to StackKey and ask it, so there is one definition of "same stack" rather than
           twelve copies that could drift apart.

           The behaviour is unchanged. See StackKey for the two things the rule does not look at,
           Name and Flags, and why they are still not looked at here. */

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool CanBeStacked(DataModels.UserBankItem a, RavenNest.Models.InventoryItem b)
        {
            return a != null && b != null && StackKey.CanMerge(a.Key(), b.Key());
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool CanBeStacked(DataModels.UserBankItem a, DataModels.InventoryItem b)
        {
            return a != null && b != null && StackKey.CanMerge(a.Key(), b.Key());
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool CanBeStacked(DataModels.InventoryItem a, RavenNest.Models.InventoryItem b)
        {
            return a != null && b != null && StackKey.CanMerge(a.Key(), b.Key());
        }

        /// <summary>
        ///     An add request has an item id and nothing else, so there is no tag to compare and
        ///     nothing on it that could make it unstackable. Left as it was: a request is allowed
        ///     to merge into a tagged stack today, and tightening that here would be a behaviour
        ///     change hidden inside a refactor.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool CanBeStacked(DataModels.InventoryItem a, RavenNest.Models.AddItemRequest b)
        {
            return a != null && b != null && a.Key().IsStackable && a.ItemId == b.ItemId;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool CanBeStacked(DataModels.InventoryItem a, ReadOnlyInventoryItem b)
        {
            return a != null && !b.IsNull() && StackKey.CanMerge(a.Key(), b.Key());
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool CanBeStacked(DataModels.InventoryItem a, DataModels.InventoryItem b)
        {
            return a != null && b != null && StackKey.CanMerge(a.Key(), b.Key());
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool CanBeStacked(DataModels.InventoryItem a, DataModels.UserBankItem b)
        {
            return a != null && b != null && StackKey.CanMerge(a.Key(), b.Key());
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool CanBeStacked(DataModels.UserBankItem item)
        {
            return item != null && item.Key().IsStackable;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool CanBeStacked(ReadOnlyInventoryItem item)
        {
            return !item.IsNull() && item.Key().IsStackable;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool CanBeStacked(DataModels.InventoryItem item)
        {
            return item != null && item.Key().IsStackable;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool CanBeStacked(RavenNest.Models.InventoryItem item)
        {
            return item != null && item.Key().IsStackable;
        }

        public static bool CanBeStacked(RavenNest.Models.AddItemRequest itemAdd)
        {
            return true;
        }


        public static IReadOnlyList<RavenNest.Models.ItemEnchantment> GetItemEnchantments(string enchantmentString)
        {
            List<RavenNest.Models.ItemEnchantment> enchantments = null;

            if (enchantmentString == null)
            {
                return enchantments;
            }

            if (!string.IsNullOrEmpty(enchantmentString))
            {
                enchantments = new List<RavenNest.Models.ItemEnchantment>();
                var en = enchantmentString.Split(';');
                foreach (var e in en)
                {
                    var data = e.Split(':');
                    var key = data[0];
                    var value = GetValue(data[1], out var type);

                    //var attr = availableAttributes.FirstOrDefault(x => x.Name == key);
                    string description;

                    if (type == RavenNest.Models.AttributeValueType.Percent)
                    {
                        //if (attr != null)
                        //{
                        //    description = attr.Description.Replace(attr.MaxValue, value + "%");
                        //}

                        description = "Increases " + key.ToLower() + " by " + value + "%";
                        value = value / 100d;
                    }
                    else
                    {
                        description = "Increases " + key.ToLower() + " by " + value;
                        //if (attr != null)
                        //{
                        //    description = attr.Description.Replace(attr.MaxValue, value.ToString());
                        //}
                    }

                    enchantments.Add(new RavenNest.Models.ItemEnchantment
                    {
                        Name = (key[0] + key.ToLower().Substring(1)),
                        Value = value,
                        ValueType = type,
                        Description = description,
                    });
                }
            }
            return enchantments;
        }


        #endregion
    }
}
