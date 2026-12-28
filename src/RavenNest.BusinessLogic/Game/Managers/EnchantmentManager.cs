using Microsoft.Extensions.Logging;
using RavenNest.BusinessLogic.Data;
using RavenNest.BusinessLogic.Providers;
using RavenNest.DataModels;
using RavenNest.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RavenNest.BusinessLogic.Game
{
    public class EnchantmentManager
    {
        private readonly ILogger<EnchantmentManager> logger;
        private readonly GameData gameData;
        private readonly Random random;
        private const double EnchantmentInterval = 60;
        private const double MinEnchantmentTime = 30;

        public EnchantmentManager(ILogger<EnchantmentManager> logger, GameData gameData)
        {
            this.logger = logger;
            this.gameData = gameData;
            this.random = new System.Random();
        }

        public ItemEnchantmentResult DisenchantItem(
            Guid sessionId,
            Character character,
            PlayerInventory inventory,
            ReadOnlyInventoryItem item)
        {
            if (inventory.IsLocked(item.Id))
                return ItemEnchantmentResult.Error();

            try
            {
                var invItem = inventory.Get(item, true);
                if (invItem == null)
                {
                    return ItemEnchantmentResult.Error();
                }

                if (string.IsNullOrEmpty(invItem.Enchantment))
                {
                    return ItemEnchantmentResult.Error();
                }

                // the rare attribute Substitution came with the item (never enchanted): it stays, and with nothing else on
                // the item there is nothing to take off
                var rolled = RavenNest.Combat.Substitution.WithoutAttribute(invItem.Enchantment, out var substitution);
                if (string.IsNullOrEmpty(rolled))
                {
                    return ItemEnchantmentResult.Error();
                }

                if (inventory.RemoveItem(item, 1))
                {
                    // everything but the enchantment stays: a Legendary's awakening (the tag), the gems, the look; the
                    // enchanted name ("Rune Platebody of Power +12") goes with it (0.9.7 kept it, so a disenchanted item
                    // still looked enchanted, Discord 2026-11-30)
                    var name = NameAfterDisenchant(gameData.GetItem(item.ItemId)?.Name, invItem.Name, substitution);
                    var disenchantedItem = inventory.AddItem(item.ItemId, amount: 1, equipped: item.Equipped, tag: invItem.Tag, soulbound: StaysSoulbound(gameData.GetItem(item.ItemId)),
                        enchantment: substitution, name: name, transmogrificationId: invItem.TransmogrificationId, flags: invItem.Flags, sockets: invItem.Sockets).FirstOrDefault();
                    return new ItemEnchantmentResult
                    {
                        EnchantedItem = DataMapper.Map<RavenNest.Models.InventoryItem, DataModels.InventoryItem>(disenchantedItem),
                        OldItemStack = DataMapper.Map<RavenNest.Models.InventoryItem, DataModels.InventoryItem>(invItem),
                        Result = ItemEnchantmentResultValue.Success
                    };
                }

                return ItemEnchantmentResult.Error();
            }
            finally
            {
                inventory.Unlock(item.Id);
            }
        }

        /// <summary>
        ///     Whether an item is still soulbound once its enchantment is off. Enchanting is what bound most of them, so
        ///     they are free again (0.9.7 kept them bound, XTERMY on Discord, 2026-12-27); what is soulbound by itself
        ///     stays it: Legendaries and the like, and what a quest chain gave.
        /// </summary>
        public static bool StaysSoulbound(DataModels.Item item) => item == null || item.Soulbound || QuestChains.IsReward(item.Name);

        /// <summary>
        ///     An item's name once its enchantment is off: an enchanted name ("Rune Platebody of Power +12", made by
        ///     <see cref="GetEnchantedName"/>) goes back to the plain one (null), or to "Rune Platebody of Substitution"
        ///     when the found attribute stays (SubstitutionManager's name). Any other name is kept.
        /// </summary>
        public static string NameAfterDisenchant(string itemName, string name, string keptSubstitution)
        {
            if (string.IsNullOrEmpty(itemName) || string.IsNullOrEmpty(name)) return name;
            if (!IsEnchantedName(itemName, name) && !string.Equals(name, itemName + " of Substitution", StringComparison.OrdinalIgnoreCase)) return name;
            return string.IsNullOrEmpty(keptSubstitution) ? null : itemName + " of Substitution";
        }

        /// <summary>Is this the name enchanting gives the item: "{item} of {Attribute} +{n}".</summary>
        public static bool IsEnchantedName(string itemName, string name)
        {
            if (string.IsNullOrEmpty(itemName) || string.IsNullOrEmpty(name)) return false;
            var prefix = itemName + " of ";
            if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
            var rest = name.Substring(prefix.Length);
            var plus = rest.LastIndexOf(" +", StringComparison.Ordinal);
            return plus > 0 && int.TryParse(rest.Substring(plus + 2), out _);
        }

        public static bool CanBeEnchanted(RavenNest.Models.Item i)
        {
            return i.Category == RavenNest.Models.ItemCategory.Weapon ||
                    i.Category == RavenNest.Models.ItemCategory.Armor ||
                    i.Category == RavenNest.Models.ItemCategory.Cosmetic ||
                    i.Category == RavenNest.Models.ItemCategory.Ring ||
                    i.Category == RavenNest.Models.ItemCategory.Amulet;
        }

        public static bool CanBeEnchanted(RavenNest.DataModels.Item i)
        {
            return i.Category == (int)DataModels.ItemCategory.Weapon ||
                    i.Category == (int)DataModels.ItemCategory.Armor ||
                    i.Category == (int)DataModels.ItemCategory.Cosmetic ||
                    i.Category == (int)DataModels.ItemCategory.Ring ||
                    i.Category == (int)DataModels.ItemCategory.Amulet;
        }

        public ItemEnchantmentResult EnchantItem(
            System.Guid sessionId,
            DataModels.ClanSkill clanSkill,
            Character character,
            PlayerInventory inventory,
            ReadOnlyInventoryItem item,
            DataModels.Resources resources)
        {
            if (inventory.IsLocked(item.Id))
                return ItemEnchantmentResult.Error();

            try
            {
                var user = gameData.GetUser(character.UserId);
                var invItem = inventory.Get(item, true);
                if (invItem == null)
                {
                    // No such item in our inventory
                    return ItemEnchantmentResult.Error();
                }

                var i = item.Item;
                var enchantable =
                    // i.Type == (int)DataModels.ItemCategory.Pet || // in the future. :)
                    i.Category == (int)DataModels.ItemCategory.Weapon ||
                    i.Category == (int)DataModels.ItemCategory.Armor ||
                    i.Category == (int)DataModels.ItemCategory.Ring ||
                    i.Category == (int)DataModels.ItemCategory.Cosmetic ||
                    i.Category == (int)DataModels.ItemCategory.Amulet;

                if (!enchantable)
                {
                    return ItemEnchantmentResult.NotEnchantable;
                }

                var cd = gameData.GetClanSkillCooldown(character.Id, clanSkill.Id);

                //var characterSessionState = gameData.GetCharacterSessionState(sessionId, character.Id);
                if (cd.CooldownEnd > DateTime.UnixEpoch && cd.CooldownEnd > DateTime.UtcNow)
                {
                    return ItemEnchantmentResult.NotReady(cd.CooldownEnd);
                }

                var itemLvReq = GameMath.GetItemLevel(i);
                var itemMaxAttrCount = GameMath.GetMaxEnchantingAttributeCount(itemLvReq);

                var isStack = item.Amount > 1;
                var success = clanSkill.Level / (float)itemLvReq;
                var targetAttributeCount = 0;
                var rng = random.NextDouble();
                var cooldownFactor = Math.Min(1d, 1d / success);
                // Enchanter's Patience (the Artisan skill tree): the wait before the next enchant is up to 15% shorter
                var patience = RavenNest.Combat.TradeSkills.EnchantWaitFactor(SkillTreeManager.BuildOf(gameData, character.Id));

                if (rng <= success)
                {
                    targetAttributeCount = Math.Max(1, itemMaxAttrCount);
                }
                else if (rng <= success * 1.33f)
                {
                    targetAttributeCount = Math.Max(1, (int)Math.Floor(itemMaxAttrCount * 0.5f));
                }
                else if (rng <= success * 2f)
                {
                    targetAttributeCount = Math.Max(1, (int)Math.Floor(itemMaxAttrCount * 0.33f));
                }
                else if (rng >= 0.75f)
                {
                    targetAttributeCount = 1;
                }

                var maxEnchantments = GameMath.GetMaxEnchantmentCountBySkill(clanSkill.Level);

                targetAttributeCount = Math.Max(0, Math.Min(maxEnchantments, targetAttributeCount));

                // if the success chance is higher or equal to 5%, there is a low level luck of always succeeding with minimum 50% chance when below level 10.
                // if the success chance is higher or equal to 10%, there is a low level luck of always succeeding with minimum 25% chance when below level 20.

                if (targetAttributeCount == 0)
                {
                    if (success >= 0.05 && clanSkill.Level < 10 && rng <= 0.5)
                    {
                        targetAttributeCount = 1;
                    }

                    if (success >= 0.1 && clanSkill.Level < 20 && rng <= 0.25)
                    {
                        targetAttributeCount = 1;
                    }
                }

                if (targetAttributeCount == 0)
                {
                    cd.CooldownStart = DateTime.UtcNow;
                    cd.CooldownEnd = GetCooldown(clanSkill.Level, user, cooldownFactor * 0.1d, patience);
                    return ItemEnchantmentResult.Failed(cd.CooldownEnd);
                }

                DataModels.InventoryItem enchantedItem = null;
                if (isStack)
                {
                    if (!inventory.RemoveItem(item, 1))
                    {
                        return ItemEnchantmentResult.Error();
                    }

                    enchantedItem = inventory.AddItemStack(item, 1);
                }
                else
                {
                    enchantedItem = invItem;
                }

                var enchantmentAttributes = inventory.CreateRandomAttributes(enchantedItem, targetAttributeCount);
                enchantedItem.Soulbound = true;
                // the rare attribute Substitution is the item's own (found, never rolled): enchanting keeps it
                RavenNest.Combat.Substitution.WithoutAttribute(enchantedItem.Enchantment, out var keptSubstitution);
                enchantedItem.Enchantment = RavenNest.Combat.Substitution.WithAttribute(FormatEnchantment(enchantmentAttributes), keptSubstitution);

                var itemName = gameData.GetItem(item.ItemId)?.Name;

                // Really stupid naming right now.
                enchantedItem.Name = GetEnchantedName(itemName, enchantmentAttributes);

                var gainedExp = GameMath.GetEnchantingExperience(clanSkill.Level, targetAttributeCount, itemLvReq);

                // the runestone's Craft blessing (a streamer's story line, VillageStoryManager) in the stream this happens in
                if (character.UserIdLock is Guid streamer && gameData.GetStreamerUnlocks(streamer).Any(u => u.Key == "perk_runestone_2"))
                {
                    gainedExp *= 1.05;
                }
                gainedExp = Math.Truncate(gainedExp);
                var nextLevelReq = GameMath.ExperienceForLevel(clanSkill.Level + 1);

                // 1. Add exp whenever user successefully enchants an item

                clanSkill.Experience = Math.Floor(clanSkill.Experience + gainedExp);

                var gainedLevels = 0;

                while (clanSkill.Experience >= nextLevelReq)
                {
                    // The level goes up before the next requirement is read, which is the order the
                    // clan and village loops use. It was the other way round here, so the
                    // requirement was recomputed from the level the skill was leaving rather than
                    // the one it had reached, and every level after the first in a single gain was
                    // charged the previous level's price.
                    clanSkill.Experience -= nextLevelReq;
                    ++clanSkill.Level;
                    ++gainedLevels;
                    nextLevelReq = GameMath.ExperienceForLevel(clanSkill.Level + 1);
                }

                // TODO: 2. Send exp update to clients where players in same clan is regarding current state of the clan skill
                // Set a time limit on how often/frequently a player can use enchanting after they have enchanted an item.
                // Success: add n Hours based on what type of item
                // Fail: Add 10% of n Hours based on what type of item

                cd.CooldownStart = DateTime.UtcNow;
                cd.CooldownEnd = GetCooldown(clanSkill.Level, user, cooldownFactor, patience);

                return new ItemEnchantmentResult()
                {
                    GainedExperience = gainedExp,
                    GainedLevels = gainedLevels,
                    EnchantedItem = DataMapper.Map<RavenNest.Models.InventoryItem, DataModels.InventoryItem>(enchantedItem),
                    OldItemStack = Transform(item),//DataMapper.Map<RavenNest.Models.InventoryItem, DataModels.InventoryItem>(invItem),
                    Result = ItemEnchantmentResultValue.Success,
                    Cooldown = cd.CooldownEnd
                };
            }
            finally
            {
                inventory.Unlock(item.Id);
            }
        }

        private static RavenNest.Models.InventoryItem Transform(ReadOnlyInventoryItem item)
        {
            return new RavenNest.Models.InventoryItem
            {
                Id = item.Id,
                Amount = item.Amount,
                Enchantment = item.Enchantment,
                Sockets = item.Sockets,
                Equipped = item.Equipped,
                Flags = item.Flags,
                ItemId = item.ItemId,
                Name = item.Name,
                Soulbound = item.Soulbound,
                Tag = item.Tag,
                TransmogrificationId = item.TransmogrificationId
            };
        }

        private string GetEnchantedName(string itemName, List<MagicItemAttribute> attributes)
        {
            var highestValueAttribute = attributes.OrderByDescending(x => x.DoubleValue).FirstOrDefault();
            var attrName = highestValueAttribute.Attribute.Name.ToLower();

            attrName = char.ToUpper(attrName[0]) + attrName[1..];

            var totalPlus = attributes.Sum(x => (int)Math.Floor(x.DoubleValue));

            var outputName = itemName + " of " + attrName + " +" + totalPlus;

            //var rank = attributes.Count > 1 ? " +" + (attributes.Count - 1) : "";

            return outputName;
        }

        /// <param name="patience">What is left of the wait with Enchanter's Patience (1 without, 0.85 at five ranks); the shortest wait stays what it is.</param>
        private static DateTime GetCooldown(int clanSkillLevel, DataModels.User user, double scale = 1d, double patience = 1d)
        {
#if DEBUG
            if (user != null && (user.IsAdmin.GetValueOrDefault() || user.IsModerator.GetValueOrDefault()))
            {
                //random *= 0.f;
                scale *= 0.5f;
                return DateTime.UtcNow.AddSeconds(EnchantmentInterval * scale * patience);
            }
#endif
            var seconds = (EnchantmentInterval * scale * 60 - clanSkillLevel) * patience;
            return DateTime.UtcNow.AddSeconds(Math.Max(MinEnchantmentTime, seconds));
        }

        private static string FormatEnchantment(List<MagicItemAttribute> magicItemAttributes)
        {
            return String.Join(";", magicItemAttributes.Select(x => x.Attribute.Name + ":" + x.Value.ToString().Replace(',', '.')));
        }
    }
}
