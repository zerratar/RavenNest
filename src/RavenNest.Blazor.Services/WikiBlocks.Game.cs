using RavenNest.BusinessLogic.Game;
using RavenNest.Combat;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace RavenNest.Blazor.Services
{
    /// <summary>
    ///     The data blocks beyond items (see <see cref="WikiBlocks"/>): the game's rules as the server has them, so a page
    ///     about skill trees, battle pets, gems or auto join is right after every balance change.
    ///
    ///     <list type="bullet">
    ///       <item><c>{{tree:Bulwark}}</c> a skill tree's talents: when each opens, ranks, cost, what it does, the
    ///       capstones and their paths. <c>[[Talent:Iron Skin]]</c> a talent in a sentence with a hover card.</item>
    ///       <item><c>{{pet:Fox}}</c> a battle pet's card, <c>{{pets:tameable}}</c> (or companions, starters, all) a
    ///       table, <c>[[Pet:Fox]]</c> a pet in a sentence.</item>
    ///       <item><c>{{gem:Ruby}}</c> what a gem does in a weapon, armor and jewelry at every tier.</item>
    ///       <item><c>{{highscore:Healing|5}}</c> the top players of a skill right now.</item>
    ///       <item><c>{{value:autojoin.dungeon}}</c> one of the game's numbers (<see cref="Values"/>), and
    ///       <c>{{table:autojoin}}</c> the auto join perks by Patreon tier.</item>
    ///     </list>
    /// </summary>
    public partial class WikiBlocks
    {
        private string GameBlock(string kind, string arg) => kind switch
        {
            "tree" => TreeTable(arg),
            "pet" => PetCard(arg),
            "pets" => PetTable(arg),
            "gem" => GemTable(arg),
            "highscore" => Highscore(arg),
            "value" => Value(arg),
            "table" => NamedTable(arg),
            _ => null, // not ours: left as written
        };

        // ---- skill trees -----------------------------------------------------------------------------------------

        private static SkillNode FindTalent(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            var n = name.Trim();
            return SkillTrees.Get(n)
                ?? SkillTrees.All.FirstOrDefault(x => string.Equals(x.Name, n, StringComparison.OrdinalIgnoreCase))
                ?? SkillTrees.All.FirstOrDefault(x => !string.IsNullOrEmpty(x.Path) && string.Equals(x.Path, n, StringComparison.OrdinalIgnoreCase));
        }

        private static string TierText(SkillNode node) =>
            node.Tier >= 0 && node.Tier < SkillTrees.TierLevels.Length ? "level " + SkillTrees.TierLevels[node.Tier].ToString("N0") : "";

        private static string TalentEffect(SkillNode node)
        {
            var text = node.Description ?? "";
            if (node.Active != null)
            {
                var active = SkillTexts.Active(node.Active);
                if (!string.IsNullOrWhiteSpace(active) && !text.Contains(active)) text = (text + " " + active).Trim();
            }
            return text;
        }

        private string TreeTable(string arg)
        {
            if (!Enum.TryParse<SkillTree>(arg.Trim(), true, out var tree))
                return Problem("No skill tree is called \"" + arg + "\" (" + string.Join(", ", Enum.GetNames(typeof(SkillTree))) + ").");
            var nodes = SkillTrees.All.Where(n => n.Tree == tree).OrderBy(n => n.Tier).ThenBy(n => n.Capstone).ThenBy(n => n.Name).ToList();
            if (nodes.Count == 0) return Problem("The " + tree + " tree has no talents.");
            var sb = new StringBuilder();
            sb.Append("<div class=\"rf-wiki__table\"><table class=\"rf-wikiblock__table\"><thead><tr><th>Opens at</th><th>Talent</th><th>Ranks</th><th>Points</th><th>What it does</th><th>Needs</th></tr></thead><tbody>");
            foreach (var node in nodes)
            {
                sb.Append("<tr><td>").Append(E(TierText(node))).Append("</td><td><b>").Append(E(node.Name)).Append("</b>");
                if (node.Capstone) sb.Append(" <span class=\"rf-wikiblock__tag\">").Append(E(string.IsNullOrEmpty(node.Path) ? "ending" : node.Path + " ending")).Append("</span>");
                if (node.Active != null) sb.Append(" <span class=\"rf-wikiblock__tag\">active</span>");
                sb.Append("</td><td>").Append(node.MaxRank).Append("</td><td>").Append(node.Cost).Append(node.MaxRank > 1 ? " a rank" : "").Append("</td>");
                sb.Append("<td>").Append(E(TalentEffect(node))).Append("</td><td>");
                var needs = node.Requires.Select(SkillTrees.Get).Where(x => x != null).Select(x => x.Name).ToList();
                sb.Append(E(needs.Count == 0 ? "" : (node.NeedsAll ? string.Join(" and ", needs) : string.Join(" or ", needs))));
                sb.Append("</td></tr>");
            }
            sb.Append("</tbody></table></div>");
            return sb.ToString();
        }

        private string TalentLink(string name, string label)
        {
            var node = FindTalent(name);
            if (node == null) return Problem("No talent is called \"" + name + "\".");
            var sb = new StringBuilder();
            sb.Append("<span class=\"rf-wikiitemlink\" tabindex=\"0\"><a href=\"/skill-trees\">").Append(E(label ?? node.Name)).Append("</a>");
            sb.Append("<span class=\"rf-wikiitemlink__tip\" role=\"tooltip\"><b>").Append(E(node.Name)).Append("</b>");
            sb.Append("<span>").Append(E(node.Tree + " tree, " + TierText(node) + (node.MaxRank > 1 ? ", " + node.MaxRank + " ranks" : ""))).Append("</span>");
            sb.Append("<span class=\"rf-wikiitemlink__wrap\">").Append(E(TalentEffect(node))).Append("</span></span></span>");
            return sb.ToString();
        }

        // ---- battle pets -----------------------------------------------------------------------------------------

        private static PetSpecies FindPet(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            var n = name.Trim();
            return BattlePets.GetSpecies(n)
                ?? BattlePets.Species.FirstOrDefault(s => s.StageNames.Any(x => string.Equals(x, n, StringComparison.OrdinalIgnoreCase)))
                ?? BattlePets.Species.FirstOrDefault(s => string.Equals(s.Id, n.Replace(' ', '-'), StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>A pet skill's id as words ("lick-wounds": "Lick wounds").</summary>
        private static string Pretty(string id) =>
            string.IsNullOrEmpty(id) ? "" : char.ToUpperInvariant(id[0]) + id.Substring(1).Replace('-', ' ');

        private static string PetName(PetSpecies s) => s.StageNames.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? s.Id;

        private static string Stages(PetSpecies s) => string.Join(", then ", s.StageNames.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct());

        private static string PetSourceText(PetSpecies s) => s.Source switch
        {
            PetSource.Tamed => "Tamed (!tame)",
            PetSource.Companion => "A pet item woken to fight",
            _ => s.Source.ToString(),
        };

        private string PetCard(string name)
        {
            var s = FindPet(name);
            if (s == null) return Problem("No battle pet is called \"" + name + "\".");
            var sb = new StringBuilder();
            sb.Append("<div class=\"rf-wikiitem\"><div class=\"rf-wikiitem__head\"><div><a class=\"rf-wikiitem__name\" href=\"/pets\">").Append(E(PetName(s))).Append("</a>");
            sb.Append("<span class=\"rf-wikiitem__kind\">").Append(E(s.Role + ", " + s.Element)).Append("</span></div></div><dl class=\"rf-wikiitem__facts\">");
            Fact(sb, "Grows into", Stages(s));
            Fact(sb, "Role", s.Role.ToString());
            Fact(sb, "Element", s.Element.ToString());
            Fact(sb, "Comes from", PetSourceText(s));
            if (!string.IsNullOrWhiteSpace(s.Origin)) Fact(sb, "Where", s.Origin);
            if (s.Skills.Length > 0) Fact(sb, "Skills", string.Join(", ", s.Skills.Select(Pretty)));
            sb.Append("</dl><a class=\"rf-wikiitem__more\" href=\"/pets\">More on the battle pets page</a></div>");
            return sb.ToString();
        }

        private string PetLink(string name, string label)
        {
            var s = FindPet(name);
            if (s == null) return Problem("No battle pet is called \"" + name + "\".");
            return "<span class=\"rf-wikiitemlink\" tabindex=\"0\"><a href=\"/pets\">" + E(label ?? PetName(s)) + "</a><span class=\"rf-wikiitemlink__tip\" role=\"tooltip\"><b>"
                + E(PetName(s)) + "</b><span>" + E(s.Role + ", " + s.Element) + "</span><span>" + E(PetSourceText(s)) + "</span>"
                + (string.IsNullOrWhiteSpace(s.Origin) ? "" : "<span>" + E(s.Origin) + "</span>") + "</span></span>";
        }

        private string PetTable(string arg)
        {
            var which = arg.Trim().ToLowerInvariant();
            IEnumerable<PetSpecies> list = which switch
            {
                "tameable" or "tamed" => BattlePets.Tameable,
                "companions" or "companion" => BattlePets.Companions,
                "starters" or "starter" => BattlePets.Starters,
                "all" or "" => BattlePets.Species,
                _ => null,
            };
            if (list == null) return Problem("Say which pets: tameable, companions, starters or all.");
            var rows = list.OrderBy(s => s.Role).ThenBy(PetName).ToList();
            var sb = new StringBuilder();
            sb.Append("<div class=\"rf-wiki__table\"><table class=\"rf-wikiblock__table\"><thead><tr><th>Pet</th><th>Grows into</th><th>Role</th><th>Element</th><th>Where</th></tr></thead><tbody>");
            foreach (var s in rows)
            {
                sb.Append("<tr><td><b>").Append(E(PetName(s))).Append("</b></td><td>").Append(E(Stages(s))).Append("</td><td>").Append(E(s.Role.ToString()))
                  .Append("</td><td>").Append(E(s.Element.ToString())).Append("</td><td>").Append(E(string.IsNullOrWhiteSpace(s.Origin) ? PetSourceText(s) : s.Origin)).Append("</td></tr>");
            }
            sb.Append("</tbody></table></div>");
            return sb.ToString();
        }

        // ---- gems ---------------------------------------------------------------------------------------------------

        private string GemTable(string arg)
        {
            if (!Gems.TryParseKind(arg.Trim(), out var kind)) return Problem("No gem is called \"" + arg + "\".");
            var sb = new StringBuilder();
            sb.Append("<div class=\"rf-wiki__table\"><table class=\"rf-wikiblock__table\"><thead><tr><th>").Append(E(kind.ToString())).Append("</th><th>In a weapon</th><th>In armor</th><th>In jewelry</th></tr></thead><tbody>");
            foreach (GemTier tier in Enum.GetValues(typeof(GemTier)))
            {
                if (Gems.ItemId(kind, tier) == Guid.Empty) continue;
                sb.Append("<tr><td>").Append(E(Gems.Name(kind, tier))).Append("</td>");
                foreach (var slot in new[] { GemSlot.Weapon, GemSlot.Armor, GemSlot.Jewellery })
                    sb.Append("<td>").Append(Gems.FitsIn(kind, slot) ? E(Gems.Describe(kind, tier, slot)) : "-").Append("</td>");
                sb.Append("</tr>");
            }
            sb.Append("</tbody></table></div>");
            return sb.ToString();
        }

        // ---- highscores ---------------------------------------------------------------------------------------------

        private string Highscore(string arg)
        {
            var parts = arg.Split('|');
            var skill = parts[0].Trim();
            var count = parts.Length > 1 && int.TryParse(parts[1].Trim(), out var n) ? Math.Clamp(n, 1, 25) : 5;
            var scores = highScores.GetSkillHighScore(skill, 0, count, 0);
            if (scores?.Players == null || scores.Players.Count == 0) return Problem("No highscore for \"" + skill + "\".");
            var sb = new StringBuilder();
            sb.Append("<ol class=\"rf-wikiblock__highscore\">");
            foreach (var p in scores.Players)
                sb.Append("<li><b>").Append(E(p.PlayerName)).Append("</b> <span class=\"rf-wikiblock__quiet\">level ").Append(p.Level.ToString("N0")).Append("</span></li>");
            sb.Append("</ol><a class=\"rf-wikiitem__more\" href=\"/highscore\">The whole highscore</a>");
            return sb.ToString();
        }

        // ---- the game's numbers ---------------------------------------------------------------------------------------

        /// <summary>The numbers a page may show with {{value:name}}: one place to add more, all from the server's code.</summary>
        public static readonly IReadOnlyDictionary<string, Func<string>> Values = new Dictionary<string, Func<string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["autojoin.dungeon"] = () => AutoJoinPrices.DungeonPerLevel + " coins per combat level, at most " + AutoJoinPrices.DungeonMax.ToString("N0"),
            ["autojoin.raid"] = () => AutoJoinPrices.RaidPerLevel + " coins per combat level, at most " + AutoJoinPrices.RaidMax.ToString("N0"),
            ["autorest.cost"] = () => PlayerManager.AutoRestCostPerSecond.ToString("N0") + " coins a second",
            ["gems.combine"] = () => string.Join(", ", Gems.CombineFee.Select(f => f.ToString("N0"))) + " coins",
            ["skilltrees.tiers"] = () => string.Join(", ", SkillTrees.TierLevels.Select(l => l.ToString("N0"))),
            ["rookery.stable"] = () => "1 more place from level 100, 2 from level 300",
        };

        private static string Value(string name)
        {
            if (Values.TryGetValue(name.Trim(), out var get)) return "<span class=\"rf-wikiblock__value\">" + E(get()) + "</span>";
            return Problem("No value called \"" + name + "\" (" + string.Join(", ", Values.Keys) + ").");
        }

        private string NamedTable(string name)
        {
            switch (name.Trim().ToLowerInvariant())
            {
                case "autojoin":
                    var tiers = new[] { "None", "Mithril", "Rune", "Dragon", "Abraxas", "Phantom" };
                    var sb = new StringBuilder();
                    sb.Append("<div class=\"rf-wiki__table\"><table class=\"rf-wikiblock__table\"><thead><tr><th>Patreon tier</th><th>Free raids a day</th><th>Free dungeons a day</th><th>Off the rest</th></tr></thead><tbody>");
                    for (var t = 0; t < AutoJoinSpending.Perks.Length && t < tiers.Length; t++)
                    {
                        var p = AutoJoinSpending.Perks[t];
                        sb.Append("<tr><td>").Append(tiers[t]).Append("</td>");
                        if (p.AllFree) sb.Append("<td colspan=\"3\">Every auto join is free</td></tr>");
                        else sb.Append("<td>").Append(p.FreeRaids).Append("</td><td>").Append(p.FreeDungeons).Append("</td><td>").Append(p.DiscountPercent).Append("%</td></tr>");
                    }
                    sb.Append("</tbody></table></div>");
                    // what a character pays before the perks, by combat level
                    sb.Append("<div class=\"rf-wiki__table\"><table class=\"rf-wikiblock__table\"><thead><tr><th>Combat level</th><th>A raid</th><th>A dungeon</th></tr></thead><tbody>");
                    foreach (var level in new[] { 10, 50, 100, 200, 300, 400, 500 })
                        sb.Append("<tr><td>").Append(level == 500 ? "500 and up" : level.ToString()).Append("</td><td>").Append(AutoJoinPrices.Price(level, true).ToString("N0"))
                          .Append("</td><td>").Append(AutoJoinPrices.Price(level, false).ToString("N0")).Append("</td></tr>");
                    sb.Append("</tbody></table></div>");
                    return sb.ToString();
                default:
                    return Problem("No table called \"" + name + "\" (autojoin).");
            }
        }
    }
}
