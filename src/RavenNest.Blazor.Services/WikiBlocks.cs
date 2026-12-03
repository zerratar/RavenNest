using RavenNest.BusinessLogic;
using RavenNest.BusinessLogic.Data;
using RavenNest.BusinessLogic.Extensions;
using RavenNest.BusinessLogic.Game;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace RavenNest.Blazor.Services
{
    /// <summary>
    ///     Live data in wiki pages (the game's docs/wiki-design.md, step 3): blocks a writer puts in a page's Markdown that
    ///     are filled from the game's data each time the page is shown, so prices, stats and recipes are never typed by
    ///     hand and never go stale.
    ///
    ///     <list type="bullet">
    ///       <item><c>{{item:Rune Sword}}</c> an item's card: picture, kind, what it needs, its stats, enchant slots and
    ///       sockets, what the vendor pays, how it is made and where it drops.</item>
    ///       <item><c>[[Item:Rune Sword]]</c> or <c>[[Item:Rune Sword|the sword]]</c> the item's name with its picture in
    ///       a sentence; hovering shows a small card.</item>
    ///       <item><c>{{price:Rune Sword}}</c> what the vendor pays, <c>{{stat:Rune Sword|power}}</c> one number
    ///       (aim, power, armor, level, price).</item>
    ///       <item><c>{{recipe:Golden Leaf}}</c> how an item is made.</item>
    ///       <item><c>{{items:type=bow}}</c> a table of items: <c>type</c> (sword, 2h sword, axe, 2h axe, spear, bow, staff,
    ///       helmet, chest, gloves, leggings, boots, shield, ring, amulet, food, potion, pet, hat, mask, mining, fishing...),
    ///       <c>material</c> (bronze, rune, elder dragon...), <c>category</c>, <c>name</c> (part of the name),
    ///       <c>levels</c> (100-300), <c>sort</c> (level, name, price, power).</item>
    ///       <item><c>{{recipes:cooking}}</c> a table of a skill's recipes (cooking, crafting, alchemy), with
    ///       <c>levels</c> and <c>name</c>.</item>
    ///     </list>
    ///
    ///     Nothing a writer puts in a block reaches the page as HTML: names and values are looked up and the HTML is made
    ///     here, every text encoded. A block inside code (`...` or a fenced block) is left as it is, so pages can show the
    ///     syntax.
    /// </summary>
    public partial class WikiBlocks
    {
        private readonly GameData gameData;
        private readonly ItemService itemService;
        private readonly HighScoreManager highScores;

        private Dictionary<string, RavenNest.Models.Item> byName;
        private DateTime builtAt;

        public WikiBlocks(GameData gameData, ItemService itemService, HighScoreManager highScores)
        {
            this.gameData = gameData;
            this.itemService = itemService;
            this.highScores = highScores;
        }

        // code spans and fenced blocks first (left alone), then the blocks and item links
        private static readonly Regex Syntax = new(
            @"(?<code>```[\s\S]*?```|`[^`\n]*`)|\{\{\s*(?<kind>[a-zA-Z]+)\s*:(?<arg>[^{}\n]*)\}\}|\[\[\s*(?<ns>Item|Talent|Pet)\s*:(?<item>[^\]\|\n]+)(?:\|(?<label>[^\]\n]+))?\]\]",
            RegexOptions.Compiled);

        /// <summary>
        ///     Puts a placeholder for every block in the Markdown and keeps the block's HTML; <see cref="Fill"/> puts the
        ///     HTML in after Markdig has made the page.
        /// </summary>
        public string Expand(string markdown, List<string> html)
        {
            if (string.IsNullOrEmpty(markdown) || (markdown.IndexOf("{{", StringComparison.Ordinal) < 0 && markdown.IndexOf("[[", StringComparison.Ordinal) < 0))
                return markdown;
            EnsureLookup();
            return Syntax.Replace(markdown, m =>
            {
                if (m.Groups["code"].Success) return m.Value;
                string made;
                try
                {
                    var label = m.Groups["label"].Success ? m.Groups["label"].Value.Trim() : null;
                    made = !m.Groups["item"].Success ? Block(m.Groups["kind"].Value.Trim().ToLowerInvariant(), m.Groups["arg"].Value.Trim())
                        : m.Groups["ns"].Value.Equals("Talent", StringComparison.OrdinalIgnoreCase) ? TalentLink(m.Groups["item"].Value.Trim(), label)
                        : m.Groups["ns"].Value.Equals("Pet", StringComparison.OrdinalIgnoreCase) ? PetLink(m.Groups["item"].Value.Trim(), label)
                        : ItemLink(m.Groups["item"].Value.Trim(), label);
                }
                catch (Exception exc)
                {
                    made = Problem("This block could not be shown (" + exc.GetType().Name + ").");
                }
                if (made == null) return m.Value;
                html.Add(made);
                return Token(html.Count - 1);
            });
        }

        private static string Token(int i) => "wkblk" + i.ToString(CultureInfo.InvariantCulture) + "x";

        private static readonly Regex TokenInParagraph = new(@"<p>(wkblk\d+x)</p>", RegexOptions.Compiled);
        private static readonly Regex AnyToken = new(@"wkblk(\d+)x", RegexOptions.Compiled);

        /// <summary>The blocks' HTML in place of their placeholders (a block alone on its line replaces its paragraph).</summary>
        public static string Fill(string html, List<string> blocks)
        {
            if (blocks.Count == 0) return html;
            html = TokenInParagraph.Replace(html, m => blocks[int.Parse(m.Groups[1].Value.Substring(5).TrimEnd('x'), CultureInfo.InvariantCulture)]);
            return AnyToken.Replace(html, m => blocks[int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture)]);
        }

        private string Block(string kind, string arg) => kind switch
        {
            "item" => ItemCard(arg),
            "price" => Inline(arg, i => Coins(i.ShopSellPrice)),
            "stat" => Stat(arg),
            "recipe" => RecipeCard(arg),
            "items" => ItemTable(arg),
            "recipes" => RecipeTable(arg),
            _ => GameBlock(kind, arg), // the rest (WikiBlocks.Game.cs), or not ours: left as written
        };

        // ---- looking items up ------------------------------------------------------------------------------------

        /// <summary>Item names for the editor's search: the ones that start with the words first, then the rest.</summary>
        public IReadOnlyList<RavenNest.Models.Item> SearchItems(string query, int count)
        {
            if (string.IsNullOrWhiteSpace(query) || query.Trim().Length < 2) return Array.Empty<RavenNest.Models.Item>();
            var q = query.Trim();
            return itemService.GetItems().Where(i => i?.Name != null && i.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(i => i.Name.StartsWith(q, StringComparison.OrdinalIgnoreCase) ? 0 : 1).ThenBy(i => i.Name.Length).ThenBy(i => i.Name)
                .Take(count).ToList();
        }

        /// <summary>The item names in a page's blocks and item links that no item has (for the editor's checks).</summary>
        public IReadOnlyList<string> UnknownItems(string markdown)
        {
            var unknown = new List<string>();
            if (string.IsNullOrEmpty(markdown)) return unknown;
            EnsureLookup();
            foreach (Match m in Syntax.Matches(markdown))
            {
                if (m.Groups["code"].Success) continue;
                string name = null;
                if (m.Groups["item"].Success)
                {
                    if (!m.Groups["ns"].Value.Equals("Item", StringComparison.OrdinalIgnoreCase)) continue;
                    name = m.Groups["item"].Value.Trim();
                }
                else
                {
                    var kind = m.Groups["kind"].Value.Trim().ToLowerInvariant();
                    if (kind is "item" or "price" or "stat" or "recipe") name = m.Groups["arg"].Value.Split('|')[0].Trim();
                }
                if (name != null && Find(name) == null && !unknown.Contains(name)) unknown.Add(name);
            }
            return unknown;
        }


        private void EnsureLookup()
        {
            if (byName != null && DateTime.UtcNow - builtAt < TimeSpan.FromMinutes(1)) return;
            var map = new Dictionary<string, RavenNest.Models.Item>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in itemService.GetItems())
            {
                if (item?.Name == null) continue;
                map.TryAdd(Key(item.Name), item);
            }
            byName = map;
            builtAt = DateTime.UtcNow;
        }

        private static string Key(string name) => Regex.Replace(name.Replace("'", "").Trim(), @"\s+", " ").ToLowerInvariant();

        private RavenNest.Models.Item Find(string name) =>
            string.IsNullOrWhiteSpace(name) ? null : byName.TryGetValue(Key(name), out var item) ? item : null;

        private static string Problem(string text) => "<span class=\"rf-wikiblock__problem\">" + E(text) + "</span>";

        private static string Unknown(string name) => Problem("No item is called \"" + name + "\".");

        private static string E(string text) => WebUtility.HtmlEncode(text ?? "");

        private static string Coins(long value) => value.ToString("N0", CultureInfo.InvariantCulture) + " coins";

        private string Image(RavenNest.Models.Item item)
        {
            var path = itemService.GetItemImage(item.Id.ToString(), item.Name);
            if (string.IsNullOrEmpty(path)) return null;
            return path.StartsWith("/") ? path : "/" + path;
        }

        private static string ItemUrl(RavenNest.Models.Item item) => "/items/" + item.Id;

        private string Inline(string name, Func<RavenNest.Models.Item, string> value)
        {
            var item = Find(name);
            return item == null ? Unknown(name) : "<span class=\"rf-wikiblock__value\">" + E(value(item)) + "</span>";
        }

        private string Stat(string arg)
        {
            var parts = arg.Split('|');
            var item = Find(parts[0]);
            if (item == null) return Unknown(parts[0]);
            var stat = parts.Length > 1 ? parts[1].Trim().ToLowerInvariant() : "power";
            string value = stat switch
            {
                "aim" or "accuracy" => Math.Max(item.WeaponAim, Math.Max(item.RangedAim, item.MagicAim)).ToString("N0"),
                "power" => Math.Max(item.WeaponPower, Math.Max(item.RangedPower, item.MagicPower)).ToString("N0"),
                "armor" => item.ArmorPower.ToString("N0"),
                "level" => Requirement(item),
                "price" or "vendor" => Coins(item.ShopSellPrice),
                _ => null,
            };
            return value == null ? Problem("No stat called \"" + stat + "\" (aim, power, armor, level or price).") : "<span class=\"rf-wikiblock__value\">" + E(value) + "</span>";
        }

        // ---- what an item is ---------------------------------------------------------------------------------------

        private string Kind(RavenNest.Models.Item item)
        {
            var material = itemService.GetMaterialName(item);
            var type = item.Type == RavenNest.Models.ItemType.None ? "Item" : itemService.GetTypeName(item);
            return string.IsNullOrWhiteSpace(material) || material == "-" ? type : type + ", " + material;
        }

        private static IEnumerable<(string Skill, int Level)> Requirements(RavenNest.Models.Item item)
        {
            if (item.RequiredAttackLevel > 0) yield return ("Attack", item.RequiredAttackLevel);
            if (item.RequiredDefenseLevel > 0) yield return ("Defense", item.RequiredDefenseLevel);
            if (item.RequiredRangedLevel > 0) yield return ("Ranged", item.RequiredRangedLevel);
            if (item.RequiredMagicLevel > 0) yield return ("Magic or Healing", item.RequiredMagicLevel);
            if (item.RequiredSlayerLevel > 0) yield return ("Slayer", item.RequiredSlayerLevel);
            var taming = RavenNest.Models.ItemLines.TamingLevelFor(item.Material, item.Level);
            if (taming > 0) yield return ("Taming", taming);
        }

        private static string Requirement(RavenNest.Models.Item item)
        {
            var list = Requirements(item).Select(r => r.Skill + " " + r.Level.ToString("N0")).ToList();
            return list.Count == 0 ? "-" : string.Join(", ", list);
        }

        private static IEnumerable<(string Name, int Value)> Stats(RavenNest.Models.Item item)
        {
            if (item.WeaponAim > 0) yield return ("Melee accuracy", item.WeaponAim);
            if (item.WeaponPower > 0) yield return ("Melee power", item.WeaponPower);
            if (item.RangedAim > 0) yield return ("Ranged accuracy", item.RangedAim);
            if (item.RangedPower > 0) yield return ("Ranged power", item.RangedPower);
            if (item.MagicAim > 0) yield return ("Magic accuracy", item.MagicAim);
            if (item.MagicPower > 0) yield return ("Magic power", item.MagicPower);
            if (item.ArmorPower > 0) yield return ("Armor", item.ArmorPower);
        }

        private static IReadOnlyList<string> Extras(RavenNest.Models.Item item) =>
            ItemGearStats.DescribeExtras(item.Stats).ToList();

        private static RavenNest.Combat.GemSlot? SlotOf(RavenNest.Models.Item item) => item.Type switch
        {
            RavenNest.Models.ItemType.TwoHandedSword or RavenNest.Models.ItemType.OneHandedSword or RavenNest.Models.ItemType.TwoHandedAxe
                or RavenNest.Models.ItemType.OneHandedAxe or RavenNest.Models.ItemType.TwoHandedStaff or RavenNest.Models.ItemType.TwoHandedBow
                or RavenNest.Models.ItemType.TwoHandedSpear => RavenNest.Combat.GemSlot.Weapon,
            RavenNest.Models.ItemType.Helmet or RavenNest.Models.ItemType.Chest or RavenNest.Models.ItemType.Gloves or RavenNest.Models.ItemType.Boots
                or RavenNest.Models.ItemType.Leggings or RavenNest.Models.ItemType.Shield => RavenNest.Combat.GemSlot.Armor,
            RavenNest.Models.ItemType.Ring or RavenNest.Models.ItemType.Amulet => RavenNest.Combat.GemSlot.Jewellery,
            _ => null,
        };

        private static int ItemLevel(RavenNest.Models.Item item) =>
            RavenNest.Combat.Gems.ItemLevel(item.RequiredAttackLevel, item.RequiredDefenseLevel, item.RequiredMagicLevel, item.RequiredRangedLevel, item.RequiredSlayerLevel, item.Level);

        private static int Sockets(RavenNest.Models.Item item)
        {
            var legend = RavenNest.Combat.Legendary.Get(item.Id);
            if (legend != null) return RavenNest.Combat.Legendary.Sockets(1, (int)item.Type);
            var slot = SlotOf(item);
            return slot == null ? 0 : RavenNest.Combat.Gems.Sockets(ItemLevel(item), slot.Value, (int)item.Type);
        }

        private static int EnchantSlots(RavenNest.Models.Item item) =>
            EnchantmentManager.CanBeEnchanted(item) ? GameMath.GetMaxEnchantingAttributeCount(GameMath.GetItemLevel(item)) : 0;

        // ---- an item's card and link ---------------------------------------------------------------------------------

        private string Picture(RavenNest.Models.Item item, string css)
        {
            var src = Image(item);
            return src == null ? "<span class=\"" + css + " is-empty\" aria-hidden=\"true\"></span>" : "<img class=\"" + css + "\" src=\"" + E(src) + "\" alt=\"\" loading=\"lazy\" />";
        }

        private string ItemCard(string name)
        {
            var item = Find(name);
            if (item == null) return Unknown(name);
            var sb = new StringBuilder();
            sb.Append("<div class=\"rf-wikiitem\">");
            sb.Append("<div class=\"rf-wikiitem__head\">").Append(Picture(item, "rf-wikiitem__pic"));
            sb.Append("<div><a class=\"rf-wikiitem__name\" href=\"").Append(E(ItemUrl(item))).Append("\">").Append(E(item.Name)).Append("</a>");
            sb.Append("<span class=\"rf-wikiitem__kind\">").Append(E(Kind(item))).Append("</span></div></div>");
            if (!string.IsNullOrWhiteSpace(item.Description))
                sb.Append("<p class=\"rf-wikiitem__desc\">").Append(E(item.Description)).Append("</p>");
            sb.Append("<dl class=\"rf-wikiitem__facts\">");
            Fact(sb, "Needs", Requirement(item));
            foreach (var (stat, value) in Stats(item)) Fact(sb, stat, value.ToString("N0"));
            foreach (var extra in Extras(item)) Fact(sb, "Also", extra);
            var slots = EnchantSlots(item);
            if (slots > 0) Fact(sb, "Enchantments", slots.ToString());
            var sockets = Sockets(item);
            if (sockets > 0) Fact(sb, "Gem sockets", sockets.ToString());
            Fact(sb, "The vendor pays", Coins(item.ShopSellPrice));
            var made = MadeFrom(item);
            if (made != null) FactHtml(sb, "Made from", made);
            var where = WhereFrom(item);
            if (where != null) Fact(sb, "Found", where);
            sb.Append("</dl>");
            sb.Append("<a class=\"rf-wikiitem__more\" href=\"").Append(E(ItemUrl(item))).Append("\">More on the item list</a>");
            sb.Append("</div>");
            return sb.ToString();
        }

        private static void Fact(StringBuilder sb, string name, string value)
        {
            if (string.IsNullOrEmpty(value) || value == "-") return;
            sb.Append("<div><dt>").Append(E(name)).Append("</dt><dd>").Append(E(value)).Append("</dd></div>");
        }

        private static void FactHtml(StringBuilder sb, string name, string html) =>
            sb.Append("<div><dt>").Append(E(name)).Append("</dt><dd>").Append(html).Append("</dd></div>");

        private string ItemLink(string name, string label)
        {
            var item = Find(name);
            if (item == null) return Unknown(name);
            var sb = new StringBuilder();
            sb.Append("<span class=\"rf-wikiitemlink\" tabindex=\"0\"><a href=\"").Append(E(ItemUrl(item))).Append("\">")
              .Append(Picture(item, "rf-wikiitemlink__pic")).Append(E(label ?? item.Name)).Append("</a>");
            // the small card on hover or focus
            sb.Append("<span class=\"rf-wikiitemlink__tip\" role=\"tooltip\"><b>").Append(E(item.Name)).Append("</b><span>").Append(E(Kind(item))).Append("</span>");
            var req = Requirement(item);
            if (req != "-") sb.Append("<span>Needs ").Append(E(req)).Append("</span>");
            foreach (var (stat, value) in Stats(item)) sb.Append("<span>").Append(E(stat)).Append(" ").Append(value.ToString("N0")).Append("</span>");
            foreach (var extra in Extras(item)) sb.Append("<span>").Append(E(extra)).Append("</span>");
            sb.Append("<span>The vendor pays ").Append(E(Coins(item.ShopSellPrice))).Append("</span></span></span>");
            return sb.ToString();
        }

        // ---- how an item is made and where it comes from ------------------------------------------------------------

        private static string SkillName(int skill) => ((RavenNest.Models.Skill)skill).ToString();

        private string MadeFrom(RavenNest.Models.Item item)
        {
            var recipe = gameData.GetItemRecipeByItem(item.Id);
            if (recipe == null) return null;
            return Ingredients(recipe) + " <span class=\"rf-wikiblock__quiet\">(" + E(SkillName(recipe.RequiredSkill)) + " " + recipe.RequiredLevel.ToString("N0") + ")</span>";
        }

        private string Ingredients(DataModels.ItemRecipe recipe)
        {
            var parts = new List<string>();
            foreach (var ingredient in gameData.GetRecipeIngredients(recipe.Id))
            {
                var item = itemService.GetItem(ingredient.ItemId);
                if (item == null) continue;
                parts.Add((ingredient.Amount > 1 ? ingredient.Amount.ToString("N0") + " &times; " : "") + MiniLink(item));
            }
            return string.Join(", ", parts);
        }

        private string MiniLink(RavenNest.Models.Item item) =>
            "<a class=\"rf-wikiblock__mini\" href=\"" + E(ItemUrl(item)) + "\">" + Picture(item, "rf-wikiblock__minipic") + E(item.Name) + "</a>";

        private string WhereFrom(RavenNest.Models.Item item)
        {
            var places = new List<string>();
            var gathered = itemService.GetResourceItemDrop(item.Id);
            if (gathered != null) places.Add("gathered with " + gathered.RequiredSkill + " from level " + gathered.LevelRequirement.ToString("N0"));
            if (itemService.GetRaidAndDungeonDrops().TryGetValue(item.Id, out var drops) && drops.Count > 0)
            {
                var slayer = drops.Max(d => d.SlayerLevelRequirement);
                places.Add("raid and dungeon rewards" + (slayer > 0 ? " (Slayer " + slayer.ToString("N0") + ")" : ""));
            }
            if (RavenNest.Combat.Legendary.Get(item.Id) != null) places.Add("a Legendary find (see the Hall of Legends)");
            return places.Count == 0 ? null : char.ToUpperInvariant(places[0][0]) + string.Join("; ", places).Substring(1);
        }

        /// <summary>A recipe's chance of working: at its level, 50 levels on and 100 levels on (GameMath.CalculateSuccessRate).</summary>
        private static string Chance(DataModels.ItemRecipe recipe)
        {
            if (recipe.FailedItemId == null || recipe.MinSuccessRate >= 1) return "Always works";
            if (recipe.FixedSuccessRate) return Percent(recipe.MaxSuccessRate) + " to work";
            var at = recipe.RequiredLevel;
            var steps = new[] { 0, 50, 100 }.Select(d => Percent(GameMath.CalculateSuccessRate(at + d, at, recipe.MinSuccessRate, recipe.MaxSuccessRate)) + " at level " + (at + d).ToString("N0"));
            return string.Join(", ", steps.Distinct());
        }

        private static string Percent(double value) => Math.Round(Math.Clamp(value, 0, 1) * 100).ToString("0", CultureInfo.InvariantCulture) + "%";

        private string RecipeCard(string name)
        {
            var item = Find(name);
            if (item == null) return Unknown(name);
            var recipe = gameData.GetItemRecipeByItem(item.Id);
            if (recipe == null) return Problem(item.Name + " is not made from a recipe.");
            var sb = new StringBuilder();
            sb.Append("<div class=\"rf-wikiitem is-recipe\"><div class=\"rf-wikiitem__head\">").Append(Picture(item, "rf-wikiitem__pic"));
            sb.Append("<div><a class=\"rf-wikiitem__name\" href=\"").Append(E(ItemUrl(item))).Append("\">").Append(E(item.Name)).Append("</a>");
            sb.Append("<span class=\"rf-wikiitem__kind\">").Append(E(SkillName(recipe.RequiredSkill))).Append(" ").Append(recipe.RequiredLevel.ToString("N0")).Append("</span></div></div>");
            sb.Append("<dl class=\"rf-wikiitem__facts\">");
            FactHtml(sb, "Ingredients", Ingredients(recipe));
            var yield = Math.Max(1, recipe.Amount);
            if (yield > 1) Fact(sb, "Makes", yield.ToString("N0") + " at a time");
            Fact(sb, "Chance", Chance(recipe));
            if (recipe.FailedItemId is Guid failedId && itemService.GetItem(failedId) is RavenNest.Models.Item failed)
                FactHtml(sb, "When it fails", MiniLink(failed));
            Fact(sb, "The vendor pays", Coins(item.ShopSellPrice));
            sb.Append("</dl></div>");
            return sb.ToString();
        }

        // ---- tables ----------------------------------------------------------------------------------------------------

        private static Dictionary<string, string> Options(string arg)
        {
            var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var first = true;
            foreach (var raw in arg.Split('|'))
            {
                var part = raw.Trim();
                if (part.Length == 0) continue;
                var eq = part.IndexOf('=');
                if (eq < 0) { options[first ? "" : part] = first ? part : "yes"; }
                else options[part.Substring(0, eq).Trim()] = part.Substring(eq + 1).Trim();
                first = false;
            }
            return options;
        }

        private static readonly Dictionary<string, RavenNest.Models.ItemType[]> TypeWords = new(StringComparer.OrdinalIgnoreCase)
        {
            ["sword"] = new[] { RavenNest.Models.ItemType.OneHandedSword },
            ["2h sword"] = new[] { RavenNest.Models.ItemType.TwoHandedSword },
            ["axe"] = new[] { RavenNest.Models.ItemType.OneHandedAxe },
            ["2h axe"] = new[] { RavenNest.Models.ItemType.TwoHandedAxe },
            ["spear"] = new[] { RavenNest.Models.ItemType.TwoHandedSpear },
            ["bow"] = new[] { RavenNest.Models.ItemType.TwoHandedBow },
            ["staff"] = new[] { RavenNest.Models.ItemType.TwoHandedStaff },
            ["melee"] = new[] { RavenNest.Models.ItemType.OneHandedSword, RavenNest.Models.ItemType.TwoHandedSword, RavenNest.Models.ItemType.OneHandedAxe, RavenNest.Models.ItemType.TwoHandedAxe, RavenNest.Models.ItemType.TwoHandedSpear },
            ["weapon"] = new[] { RavenNest.Models.ItemType.OneHandedSword, RavenNest.Models.ItemType.TwoHandedSword, RavenNest.Models.ItemType.OneHandedAxe, RavenNest.Models.ItemType.TwoHandedAxe, RavenNest.Models.ItemType.TwoHandedSpear, RavenNest.Models.ItemType.TwoHandedBow, RavenNest.Models.ItemType.TwoHandedStaff },
            ["armor"] = new[] { RavenNest.Models.ItemType.Helmet, RavenNest.Models.ItemType.Chest, RavenNest.Models.ItemType.Gloves, RavenNest.Models.ItemType.Leggings, RavenNest.Models.ItemType.Boots, RavenNest.Models.ItemType.Shield },
            ["jewelry"] = new[] { RavenNest.Models.ItemType.Ring, RavenNest.Models.ItemType.Amulet },
        };

        private static bool TypeMatches(RavenNest.Models.Item item, string words)
        {
            foreach (var word in words.Split(',').Select(w => w.Trim()).Where(w => w.Length > 0))
            {
                if (TypeWords.TryGetValue(word, out var types) && types.Contains(item.Type)) return true;
                var plain = word.Replace(" ", "");
                if (string.Equals(item.Type.ToString(), plain, StringComparison.OrdinalIgnoreCase)) return true;
                if (plain.EndsWith("s") && string.Equals(item.Type.ToString(), plain.TrimEnd('s'), StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private static (int From, int To) Levels(string text)
        {
            var m = Regex.Match(text ?? "", @"^\s*(\d+)\s*(?:-\s*(\d+))?\s*$");
            if (!m.Success) return (0, int.MaxValue);
            var from = int.Parse(m.Groups[1].Value);
            return (from, m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : from);
        }

        private static int SortLevel(RavenNest.Models.Item item)
        {
            var req = Requirements(item).Select(r => r.Level).DefaultIfEmpty(0).Max();
            return req > 0 ? req : item.Level;
        }

        private string ItemTable(string arg)
        {
            var o = Options(arg);
            if (o.TryGetValue("", out var bare) && !o.ContainsKey("type")) o["type"] = bare;
            IEnumerable<RavenNest.Models.Item> items = itemService.GetItems();
            if (o.TryGetValue("type", out var type)) items = items.Where(i => TypeMatches(i, type));
            if (o.TryGetValue("material", out var material))
            {
                var wanted = material.Split(',').Select(w => w.Trim()).Where(w => w.Length > 0).ToList();
                items = items.Where(i => wanted.Any(w => string.Equals(itemService.GetMaterialName(i), w, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(i.Material.ToString(), w.Replace(" ", ""), StringComparison.OrdinalIgnoreCase)));
            }
            if (o.TryGetValue("category", out var category)) items = items.Where(i => string.Equals(i.Category.ToString(), category.Replace(" ", ""), StringComparison.OrdinalIgnoreCase));
            if (o.TryGetValue("name", out var part))
            {
                // several with commas: name=Owls Eye,Windcallers
                var names = part.Split(',').Select(w => w.Trim()).Where(w => w.Length > 0).ToList();
                items = items.Where(i => names.Any(n => i.Name.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0));
            }
            if (o.TryGetValue("levels", out var levels))
            {
                var (from, to) = Levels(levels);
                items = items.Where(i => SortLevel(i) >= from && SortLevel(i) <= to);
            }
            if (!o.ContainsKey("type") && !o.ContainsKey("material") && !o.ContainsKey("category") && !o.ContainsKey("name"))
                return Problem("Say which items: type=, material=, category= or name=.");
            var list = items.ToList();
            if (list.Count == 0) return Problem("No items match " + arg + ".");
            if (list.Count > 300) return Problem("That is " + list.Count + " items; narrow it down (300 at most).");
            list = (o.TryGetValue("sort", out var sort) ? sort.ToLowerInvariant() : "level") switch
            {
                "name" => list.OrderBy(i => i.Name).ToList(),
                "price" => list.OrderByDescending(i => i.ShopSellPrice).ThenBy(i => i.Name).ToList(),
                "power" => list.OrderByDescending(i => Stats(i).Sum(s => s.Value)).ThenBy(i => i.Name).ToList(),
                _ => list.OrderBy(SortLevel).ThenBy(i => i.Name).ToList(),
            };

            // only the columns some row has
            var statNames = new[] { "Melee accuracy", "Melee power", "Ranged accuracy", "Ranged power", "Magic accuracy", "Magic power", "Armor" }
                .Where(s => list.Any(i => Stats(i).Any(x => x.Name == s))).ToList();
            var anyReq = list.Any(i => Requirements(i).Any());
            var anyExtra = list.Any(i => Extras(i).Count > 0);
            var anySlots = list.Any(i => EnchantSlots(i) > 0);
            var anySockets = list.Any(i => Sockets(i) > 0);
            var anyRecipe = list.Any(i => gameData.GetItemRecipeByItem(i.Id) != null);
            var anyFound = list.Any(i => WhereFrom(i) != null);

            var sb = new StringBuilder();
            sb.Append("<div class=\"rf-wiki__table\"><table class=\"rf-wikiblock__table\"><thead><tr><th></th><th>Item</th>");
            if (anyReq) sb.Append("<th>Needs</th>");
            foreach (var s in statNames) sb.Append("<th>").Append(E(s)).Append("</th>");
            if (anyExtra) sb.Append("<th>Also</th>");
            if (anySlots) sb.Append("<th>Enchants</th>");
            if (anySockets) sb.Append("<th>Sockets</th>");
            if (anyRecipe) sb.Append("<th>Made from</th>");
            if (anyFound) sb.Append("<th>Found</th>");
            sb.Append("<th>Vendor pays</th></tr></thead><tbody>");
            foreach (var item in list)
            {
                sb.Append("<tr><td>").Append(Picture(item, "rf-wikiblock__rowpic")).Append("</td>");
                sb.Append("<td><a href=\"").Append(E(ItemUrl(item))).Append("\">").Append(E(item.Name)).Append("</a></td>");
                if (anyReq) sb.Append("<td>").Append(E(Requirement(item))).Append("</td>");
                var stats = Stats(item).ToDictionary(x => x.Name, x => x.Value);
                foreach (var s in statNames) sb.Append("<td>").Append(stats.TryGetValue(s, out var v) ? v.ToString("N0") : "").Append("</td>");
                if (anyExtra) sb.Append("<td>").Append(E(string.Join(", ", Extras(item)))).Append("</td>");
                if (anySlots) sb.Append("<td>").Append(EnchantSlots(item) is int n && n > 0 ? n.ToString() : "").Append("</td>");
                if (anySockets) sb.Append("<td>").Append(Sockets(item) is int k && k > 0 ? k.ToString() : "").Append("</td>");
                if (anyRecipe)
                {
                    var recipe = gameData.GetItemRecipeByItem(item.Id);
                    sb.Append("<td>").Append(recipe == null ? "" : Ingredients(recipe) + " <span class=\"rf-wikiblock__quiet\">(" + E(SkillName(recipe.RequiredSkill)) + " " + recipe.RequiredLevel.ToString("N0") + ")</span>").Append("</td>");
                }
                if (anyFound) sb.Append("<td>").Append(E(WhereFrom(item) ?? "")).Append("</td>");
                sb.Append("<td>").Append(item.ShopSellPrice.ToString("N0")).Append("</td></tr>");
            }
            sb.Append("</tbody></table></div>");
            return sb.ToString();
        }

        private string RecipeTable(string arg)
        {
            var o = Options(arg);
            if (!o.TryGetValue("", out var skillWord) && !o.TryGetValue("skill", out skillWord))
                return Problem("Say which skill: {{recipes:cooking}}, crafting or alchemy.");
            if (!Enum.TryParse<RavenNest.Models.Skill>(skillWord.Trim(), true, out var skill))
                return Problem("No skill called \"" + skillWord + "\".");
            IEnumerable<DataModels.ItemRecipe> recipes = gameData.GetItemRecipes().Where(r => r.RequiredSkill == (int)skill);
            if (o.TryGetValue("levels", out var levels))
            {
                var (from, to) = Levels(levels);
                recipes = recipes.Where(r => r.RequiredLevel >= from && r.RequiredLevel <= to);
            }
            var rows = recipes.Select(r => (Recipe: r, Item: itemService.GetItem(r.ItemId))).Where(x => x.Item != null).ToList();
            if (o.TryGetValue("name", out var part)) rows = rows.Where(x => x.Item.Name.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            if (rows.Count == 0) return Problem("No recipes match " + arg + ".");
            if (rows.Count > 300) return Problem("That is " + rows.Count + " recipes; narrow it down with levels= (300 at most).");
            rows = rows.OrderBy(x => x.Recipe.RequiredLevel).ThenBy(x => x.Item.Name).ToList();
            var anyYield = rows.Any(x => x.Recipe.Amount > 1);
            var anyChance = rows.Any(x => x.Recipe.FailedItemId != null && x.Recipe.MinSuccessRate < 1);

            var sb = new StringBuilder();
            sb.Append("<div class=\"rf-wiki__table\"><table class=\"rf-wikiblock__table\"><thead><tr><th>Level</th><th></th><th>Item</th><th>Ingredients</th>");
            if (anyYield) sb.Append("<th>Makes</th>");
            if (anyChance) sb.Append("<th>Chance</th>");
            sb.Append("<th>Vendor pays</th></tr></thead><tbody>");
            foreach (var (recipe, item) in rows)
            {
                sb.Append("<tr><td>").Append(recipe.RequiredLevel.ToString("N0")).Append("</td><td>").Append(Picture(item, "rf-wikiblock__rowpic")).Append("</td>");
                sb.Append("<td><a href=\"").Append(E(ItemUrl(item))).Append("\">").Append(E(item.Name)).Append("</a></td>");
                sb.Append("<td>").Append(Ingredients(recipe)).Append("</td>");
                if (anyYield) sb.Append("<td>").Append(Math.Max(1, recipe.Amount).ToString("N0")).Append("</td>");
                if (anyChance) sb.Append("<td>").Append(E(Chance(recipe))).Append("</td>");
                sb.Append("<td>").Append(item.ShopSellPrice.ToString("N0")).Append("</td></tr>");
            }
            sb.Append("</tbody></table></div>");
            return sb.ToString();
        }
    }
}
