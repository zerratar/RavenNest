using System;
using System.Collections.Generic;
using System.Linq;

namespace RavenNest.Blazor.Services
{
    /// <summary>
    ///     What a small card says about an item where it is only named, such as a quest's reward: the same stats,
    ///     effects and needs as the item's own page (Pages/Front/Items.razor). Components/ItemHoverCard shows it.
    /// </summary>
    public sealed class ItemCardInfo
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Image { get; set; }
        public string RarityClass { get; set; }
        public string RarityName { get; set; }
        public string Kind { get; set; }
        public string Description { get; set; }
        public bool Soulbound { get; set; }
        public string LegendPower { get; set; }
        public string LegendColor { get; set; }
        public List<ItemCardLine> Stats { get; } = new List<ItemCardLine>();
        public List<ItemCardLine> Needs { get; } = new List<ItemCardLine>();
    }

    public sealed record ItemCardLine(string Icon, string Label, string Value);

    public partial class ItemService
    {
        private Dictionary<string, RavenNest.Models.Item> itemsByName;
        private int itemsByNameCount = -1;
        private readonly object itemsByNameLock = new object();

        /// <summary>
        ///     The item called this, ignoring case, apostrophes and a leading "a"/"an" ("a Tome of Forgetting"),
        ///     or null. Quest rewards are kept by name.
        /// </summary>
        public RavenNest.Models.Item FindItemByName(string name)
        {
            var key = NameKey(name);
            if (key.Length == 0) return null;
            var items = itemManager.GetAllItems();
            lock (itemsByNameLock)
            {
                if (itemsByName == null || itemsByNameCount != items.Count)
                {
                    var index = new Dictionary<string, RavenNest.Models.Item>();
                    foreach (var item in items)
                    {
                        var k = NameKey(item.Name);
                        if (k.Length > 0 && !index.ContainsKey(k)) index[k] = item;
                    }
                    itemsByName = index;
                    itemsByNameCount = items.Count;
                }
                if (itemsByName.TryGetValue(key, out var found)) return found;
                // "the Tower Boss Scroll"
                return key.StartsWith("the ") && itemsByName.TryGetValue(key.Substring(4), out found) ? found : null;
            }
        }

        private static string NameKey(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return string.Empty;
            var text = name.Trim().Replace("'", "").Replace("’", "").ToLowerInvariant();
            if (text.StartsWith("a ")) text = text.Substring(2);
            else if (text.StartsWith("an ")) text = text.Substring(3);
            return text.Trim();
        }

        /// <summary>The card of the item called this, or null when there is no such item.</summary>
        public ItemCardInfo GetItemCard(string name)
        {
            var item = FindItemByName(name);
            return item != null ? GetItemCard(item) : null;
        }

        public ItemCardInfo GetItemCard(RavenNest.Models.Item item)
        {
            if (item == null) return null;
            var material = GetMaterialName(item);
            material = string.IsNullOrWhiteSpace(material) || material == "-" ? null : material;
            var type = item.Type == RavenNest.Models.ItemType.None ? "Item" : GetTypeName(item);
            var legend = RavenNest.Combat.Legendary.Get(item.Id);
            var card = new ItemCardInfo
            {
                Id = item.Id,
                Name = item.Name,
                Image = GetItemImage(item.Id.ToString(), item.Name),
                RarityClass = GetRarityClass(item),
                RarityName = GetRarityName(item),
                Kind = material != null ? type + " · " + material : type,
                Description = string.IsNullOrWhiteSpace(item.Description) ? null : item.Description,
                Soulbound = item.Soulbound,
                LegendPower = legend != null ? legend.PowerName + ": " + RavenNest.Combat.Legendary.Describe(legend.Power, 1) : null,
                LegendColor = legend?.Color,
            };

            Stat(card, item.WeaponAim, "fa-solid fa-crosshairs", "Melee accuracy");
            Stat(card, item.WeaponPower, "fa-solid fa-swords", "Melee power");
            Stat(card, item.RangedAim, "fa-solid fa-crosshairs", "Ranged accuracy");
            Stat(card, item.RangedPower, "fa-solid fa-bow-arrow", "Ranged power");
            Stat(card, item.MagicAim, "fa-solid fa-wand", "Magic accuracy");
            Stat(card, item.MagicPower, "fa-solid fa-hand-holding-magic", "Magic power");
            Stat(card, item.ArmorPower, "fa-solid fa-shield", "Armor");
            // the gear's own effects, said for people ("+1.2% Magic Power"): keepsakes and class gear have them
            foreach (var extra in RavenNest.BusinessLogic.Extensions.ItemGearStats.DescribeExtras(item.Stats))
                card.Stats.Add(new ItemCardLine("fa-solid fa-sparkle", extra, ""));

            Need(card, item.RequiredAttackLevel, "fa-solid fa-swords", "Attack");
            Need(card, item.RequiredDefenseLevel, "fa-solid fa-shield", "Defense");
            Need(card, item.RequiredRangedLevel, "fa-solid fa-bow-arrow", "Ranged");
            Need(card, item.RequiredMagicLevel, "fa-solid fa-hand-holding-magic", "Magic or Healing");
            Need(card, item.RequiredSlayerLevel, "fa-solid fa-skull", "Slayer");
            Need(card, RavenNest.Models.ItemLines.TamingLevelFor(item.Material, item.Level), "fa-solid fa-paw", "Taming");
            return card;
        }

        private static void Stat(ItemCardInfo card, int value, string icon, string label)
        {
            if (value > 0) card.Stats.Add(new ItemCardLine(icon, label, value.ToString("N0")));
        }

        private static void Need(ItemCardInfo card, int level, string icon, string skill)
        {
            if (level > 0) card.Needs.Add(new ItemCardLine(icon, skill + " level", level.ToString("N0")));
        }
    }
}
