using System;
using Microsoft.Extensions.Logging;
using RavenNest.BusinessLogic.Game;

namespace RavenNest.BusinessLogic.Data
{
    public partial class GameData
    {
        /// <summary>
        ///     Items disenchanted on 0.9.7.0a kept their enchanted name ("Rune Platebody of Power +12") with nothing
        ///     enchanted left on them, so they still looked enchanted (Discord, 2026-11-30). Their names go back: the
        ///     plain one, or "{item} of Substitution" when the found attribute stayed (EnchantmentManager.NameAfterDisenchant).
        ///     Only names enchanting made, on items with no rolled attribute left; does nothing once done.
        /// </summary>
        private void EnsureDisenchantedNames()
        {
            var fixedCount = 0;
            string Fix(Guid itemId, string name, string enchantment)
            {
                var item = GetItem(itemId);
                if (item == null || !EnchantmentManager.IsEnchantedName(item.Name, name)) return name;
                var rolled = RavenNest.Combat.Substitution.WithoutAttribute(enchantment, out var substitution);
                if (!string.IsNullOrEmpty(rolled)) return name; // still enchanted: the name is right
                ++fixedCount;
                return EnchantmentManager.NameAfterDisenchant(item.Name, name, substitution);
            }

            try
            {
                foreach (var i in inventoryItems.Entities)
                {
                    if (string.IsNullOrEmpty(i.Name)) continue;
                    var name = Fix(i.ItemId, i.Name, i.Enchantment);
                    if (name != i.Name) i.Name = name;
                }
                foreach (var i in userBankItems.Entities)
                {
                    if (string.IsNullOrEmpty(i.Name)) continue;
                    var name = Fix(i.ItemId, i.Name, i.Enchantment);
                    if (name != i.Name) i.Name = name;
                }
                foreach (var i in marketItems.Entities)
                {
                    if (string.IsNullOrEmpty(i.Name)) continue;
                    var name = Fix(i.ItemId, i.Name, i.Enchantment);
                    if (name != i.Name) i.Name = name;
                }

                if (fixedCount > 0)
                {
                    logger.LogWarning("Disenchanted items' names put back: " + fixedCount + " stack(s) still had their enchanted name.");
                }
            }
            catch (Exception exc)
            {
                logger.LogError("Putting disenchanted items' names back failed: " + exc);
            }
        }

        /// <summary>
        ///     Items disenchanted from 0.9.7 to 0.9.8 stayed soulbound, which only enchanting had made them (XTERMY on
        ///     Discord, 2026-12-27). Freed here: gear with nothing enchanted on it that is neither soulbound by itself nor
        ///     a quest chain's reward (EnchantmentManager.StaysSoulbound). Does nothing once done.
        /// </summary>
        private void EnsureDisenchantedFreed()
        {
            bool Freed(Guid itemId, string enchantment)
            {
                var item = GetItem(itemId);
                if (item == null || !EnchantmentManager.CanBeEnchanted(item) || EnchantmentManager.StaysSoulbound(item)) return false;
                return string.IsNullOrEmpty(RavenNest.Combat.Substitution.WithoutAttribute(enchantment, out _));
            }

            try
            {
                var freed = 0;
                foreach (var i in inventoryItems.Entities)
                {
                    if (!i.Soulbound || !Freed(i.ItemId, i.Enchantment)) continue;
                    i.Soulbound = false;
                    ++freed;
                }
                foreach (var i in userBankItems.Entities)
                {
                    if (!i.Soulbound || !Freed(i.ItemId, i.Enchantment)) continue;
                    i.Soulbound = false;
                    ++freed;
                }
                if (freed > 0) logger.LogWarning("Disenchanted items freed: " + freed + " stack(s) were still soulbound from their enchantment.");
            }
            catch (Exception exc)
            {
                logger.LogError("Freeing disenchanted items failed: " + exc);
            }
        }
    }
}
