using System;
using System.Collections.Generic;
using System.Linq;
using RavenNest.BusinessLogic.Data;
using RavenNest.BusinessLogic.Game;
using RavenNest.Combat;

namespace RavenNest.Blazor.Services.Knowledge
{
    /// <summary>
    ///     The facts behind the website's guides: skill trees (/skill-trees), the tower (/tower),
    ///     battle pets (/pets) and the Patreon tiers (/tiers).
    /// </summary>
    /// <remarks>
    ///     Every number and every list is read from what those pages render (RavenNest.Combat's
    ///     SkillTrees, Tower and BattlePets, and PatreonTiers), so a number changed in the game
    ///     changes here at the next refresh and a list that gains an entry gains a fact. The
    ///     sentences that explain a rule are the pages' own, repeated here, since a page's prose
    ///     is markup with nothing behind it to read: a rule reworded on a page is reworded here
    ///     by hand.
    ///
    ///     <para>
    ///     Only what the pages show. The tower page hides every part no stream has reached, and
    ///     so does this: a part above the reveal gate does not become a fact at all, which is the
    ///     only way to be sure no assistant can be talked into describing it.
    ///     </para>
    /// </remarks>
    public static partial class DerivedFacts
    {
        // ---- skill trees -----------------------------------------------------------------------

        private static IEnumerable<Fact> SkillTreeFacts()
        {
            var combatTrees = SkillTrees.Trees(trade: false).ToList();
            var tradeTrees = SkillTrees.Trees(trade: true).ToList();
            var tiers = SkillTrees.TierLevels;

            yield return Make("How do skill trees and skill points work?",
                "Your levels earn skill points, and you spend them in skill trees. There are " + combatTrees.Count +
                " trees for fighting (" + string.Join(", ", combatTrees.Select(TreeWithSkill)) + ") and " + tradeTrees.Count +
                " for gathering and making things (" + string.Join(", ", tradeTrees.Select(TreeWithSkill)) + "). " +
                "All points come from one pool that pays for every tree.\n\n" +
                "A tree's skills open as the tree's own skill levels up: tier 1 at level " + tiers[0] + ", tier 2 at " + tiers[1] +
                ", tier 3 at " + tiers[2] + ", tier 4 at " + tiers[3] + ", and the endings at " + tiers[4] + ". " +
                "Passives always count. Active skills go in your loadout (" + SkillTrees.BaseLoadoutSlots +
                " slots) and your character uses them by itself in fights; there is nothing to type during a fight.\n\n" +
                "In chat: `!tree` shows your points and loadout, `!learn cleave` spends points on a skill, and `!respec` gives the points back for " +
                SkillTrees.RespecCostPerPoint.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " coins a point. " +
                "The skill tree planner on the website lets you try a build without spending anything.",
                "/skill-trees", "skill trees", "skill points", "build", "loadout", "tree", "learn", "respec");

            yield return Make("How many skill points do I get?",
                "Skill points come from your levels, into one pool:\n" +
                "- The eight combat skills (" + string.Join(", ", SkillTrees.CombatSkills.Select(SkillTrees.SkillName)) + "), all their levels added up. The first levels earn fastest: " +
                SkillTrees.EarnedPoints(500) + " points at 500 levels in total, " + SkillTrees.EarnedPoints(1000) + " at 1,000, " + SkillTrees.EarnedPoints(4000) + " at 4,000, and " +
                SkillTrees.EarnedPoints(8 * 999) + " with all eight at 999.\n" +
                "- Taming: " + SkillTrees.TamingPoints(100) + " points at level 100, " + SkillTrees.TamingPoints(500) + " at 500 and " + SkillTrees.TamingPoints(999) + " at 999.\n" +
                "- The nine trade skills (" + string.Join(", ", SkillTrees.TradeSkills.Select(SkillTrees.SkillName)) + "), added up: " +
                SkillTrees.TradePoints(400) + " points at 400 levels in total, " + SkillTrees.TradePoints(2000) + " at 2,000, and " + SkillTrees.TradePoints(9 * 999) + " with all nine at 999.\n\n" +
                "`!tree` shows how many you have and how many are spent.",
                "/skill-trees", "skill points", "skill trees", "points");

            yield return Make("What are skill tree endings (capstones) and mastery?",
                "Each combat tree ends in three endings, also called capstones. They open when the tree's skill reaches level " + tiers[4] +
                " and cost " + SkillTrees.CapstoneCost + " points. You pick one; the other two stay closed. " +
                "With the tree's skill at level " + SkillTrees.MasteryLevel + " you master the ending you chose, which makes it " +
                Percent(SkillTrees.MasteryBonus) + " stronger. The trade trees (Gathering and Artisan) have one ending each.",
                "/skill-trees", "skill trees", "endings", "capstone", "capstones", "mastery");

            yield return Make("How do I reset my skill tree (respec)?",
                "`!respec` gives all your spent skill points back. It costs " +
                SkillTrees.RespecCostPerPoint.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) +
                " coins for every point you had spent. When a balance update changes the trees, everyone who had spent points gets one respec for free.",
                "/skill-trees", "skill trees", "respec", "reset", "refund");

            foreach (var tree in combatTrees.Concat(tradeTrees))
            {
                var nodes = SkillTrees.Of(tree).ToList();
                if (nodes.Count == 0) continue;

                var name = SkillTrees.TreeName(tree);
                var trade = SkillTrees.IsTrade(tree);
                var lines = new List<string>();

                foreach (var tier in nodes.Where(x => !x.Capstone).GroupBy(x => x.Tier).OrderBy(x => x.Key))
                {
                    lines.Add("- Tier " + (tier.Key + 1) + " (level " + tiers[Math.Min(tier.Key, tiers.Length - 1)] + "): " +
                              string.Join(", ", tier.Select(x => x.Name + (x.IsActive ? " (active)" : ""))));
                }

                var endings = nodes.Where(x => x.Capstone).ToList();
                if (endings.Count > 0)
                {
                    lines.Add("- " + (endings.Count == 1 ? "Ending" : "Endings, pick one") + " (level " + tiers[tiers.Length - 1] + "): " +
                              string.Join(", ", endings.Select(x => x.Name)));
                }

                yield return Make("The " + name + " skill tree",
                    name + " is the skill tree of " + SkillTrees.GateName(tree) + (trade
                        ? ". It is a trade tree: passives only, and they work by themselves while you gather, cook, craft and brew. A skill can be learned once one of those skills is at the tier's level."
                        : ". Its skills open as that skill levels up.") + "\n\n" +
                    string.Join("\n", lines) + "\n\n" +
                    "`!tree " + name.ToLowerInvariant() + "` shows it in chat.",
                    trade ? "/skill-trees?tab=trade" : "/skill-trees",
                    "skill trees", name.ToLowerInvariant(), "tree");

                foreach (var node in nodes)
                {
                    yield return Make(node.Name + " (" + name + " skill)", NodeText(node, name),
                        trade ? "/skill-trees?tab=trade" : "/skill-trees",
                        "skill trees", name.ToLowerInvariant(), node.Name.ToLowerInvariant(), node.IsActive ? "active skill" : "passive");
                }
            }
        }

        private static string TreeWithSkill(SkillTree tree) =>
            SkillTrees.TreeName(tree) + " for " + SkillTrees.GateName(tree);

        private static string NodeText(SkillNode node, string treeName)
        {
            var kind = node.Capstone ? "an ending (capstone)" : node.IsActive ? "an active skill" : "a passive";
            var text = node.Name + " is " + kind + " in the " + treeName + " skill tree. " + (node.Description ?? "").Trim();

            var effect = node.EffectText();
            if (!string.IsNullOrWhiteSpace(effect)) text += "\n\nWhat it does: " + effect + ".";

            if (node.IsActive && node.Active.Cooldown > 0)
            {
                text += " Cooldown: " + node.Active.Cooldown.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " seconds.";
            }

            var total = node.TotalText(0);
            if (!string.IsNullOrWhiteSpace(total)) text += " In total: " + total + ".";

            text += "\n\nNeeds " + SkillTrees.GateText(node) + ". Costs " + node.Cost + (node.Cost == 1 ? " point" : " points") +
                    (node.MaxRank > 1 ? " a rank, up to " + node.MaxRank + " ranks" : "") + ".";

            var path = SkillTrees.PathText(node);
            if (!string.IsNullOrWhiteSpace(path)) text += " Comes after " + path + ".";

            if (node.Capstone && !SkillTrees.IsTrade(node.Tree))
            {
                text += " It is one of the tree's three endings: learning it closes the other two.";
            }

            return text;
        }

        // ---- the tower -------------------------------------------------------------------------

        private static IEnumerable<Fact> TowerFacts(int revealed, bool expOfHighest)
        {
            revealed = Math.Max(1, Math.Min(Tower.TopFloor, revealed));
            var hiddenFloors = Tower.Bands.Any(b => b.FirstFloor > revealed);

            yield return Make("What is the tower?",
                "The tower is a climb the whole stream makes together. It has floors, each a world of its own with a town, and every floor has parts. " +
                "Type `!tower` to go to the part your stream is on and fight its monsters; players who stay behind keep training as usual.\n\n" +
                "Every part has objectives for the whole stream, and all of them count by themselves while you play: its monsters defeated, materials the stream's players gather wherever they train, and hidden things found by whoever trains near them. " +
                "When they are done, the part's guardian can be challenged with `!tower boss`. Most guardians are mini bosses; the guardian of a floor's last part is the floor boss, and beating it opens the next floor and its town.\n\n" +
                "The tower stands in the sea south of Home; `!sail tower` takes you there to see your stream's best climbers." +
                (hiddenFloors ? " A floor, and each of its parts, stays a mystery until some stream reaches it." : ""),
                "/tower", "tower", "climb", "climbing", "floors", "parts", "guardian", "how to");

            yield return Make("How do tower boss fights and votes work?",
                "A part's guardian opens when the part's other objectives are done. `!tower boss` challenges it: the streamer or a moderator starts it, or any player in the tower votes for it. " +
                "It starts " + (Tower.BossCountdownSeconds / 60) + " minute later (at once when most of the players who are there vote too), and everyone has that minute to join. `!tower boss now` lets the streamer or a moderator skip the countdown.\n\n" +
                "A boss attempt lasts at most " + (Tower.BossTimeLimitSeconds / 60) + " minutes. Whoever falls is out of the attempt; if everyone falls, the stream regroups for " +
                (Tower.BossRetrySeconds / 60) + " minutes before the next try. Whoever lands the last blow on a floor boss earns a title.",
                "/tower", "tower", "boss", "guardian", "vote", "floor boss", "mini boss");

            yield return Make("How does level sync work in the tower?",
                "On a tower part everyone fights as if at most " + Percent(Tower.SyncMargin - 1) + " above the part's level: skill levels, health and gear count only up to that, while skill trees, gems, crits and elements count in full. " +
                "So a stream of veterans climbs the same tower as a new one.\n\n" +
                "The fights also follow the group. A part is made for " + Tower.SuggestedGroup + " players and a floor boss for " + Tower.FloorBossGroup +
                ". With more in the fight, or with players made stronger by their skill trees and gems, monsters and guardians have more health, a guardian calls more helpers and hits a little harder; a smaller group meets a smaller fight. " +
                "A monster defeated also counts for more toward a part's objectives when few players are on the part, so a small stream is not a slow one.",
                "/tower", "tower", "level sync", "sync", "scaling", "group");

            yield return Make("How much experience does the tower give?",
                "On a tower part your combat skills and Healing never earn less than they would on your island, and every floor gives " +
                Percent(Tower.ExpPerFloor) + " more on top: " + Percent(Tower.ExpBonus(1)) + " on the first floor, " + Percent(Tower.ExpBonus(3)) +
                " on the third. " + (expOfHighest ? "You get the bonus of the highest floor your stream has reached on every part, the lower floors' too. " : "") + "Every guardian you help defeat also gives Slayer experience. The towns pay what your island does.",
                "/tower", "tower", "experience", "exp", "bonus");

            yield return Make("What are the tower commands?",
                "- `!tower` goes in, to the part your stream is climbing\n" +
                "- `!tower info` says where the stream is\n" +
                "- `!tower boss` challenges the part's guardian (`!tower boss now` skips the countdown, for the streamer or a moderator)\n" +
                "- `!tower climb` goes on up from the town to the next part\n" +
                "- `!tower town` goes to the floor's town, and `!tower talk` hears what its people have to say (a town further down needs its name: `!tower town mossgate`)\n" +
                "- `!tower part 3` takes you to a part already cleared, to train there; `!tower 1-3` names the floor too, and `!tower floor 1` goes to a floor's latest part\n" +
                "- `!tower all part 3` takes the climbing group along, and `!tower all` brings it back (streamer or a vote)\n" +
                "- `!tower map` shows the floor's map in the game\n" +
                "- `!tower leave` takes only you out, and `!tower close` ends the climb for now\n" +
                "- `!sail tower` sails to the tower's foot in the main world",
                "/tower", "tower", "commands");

            yield return Make("Can I train on a tower part that is already cleared?",
                "Yes. Once your stream has cleared a part, any player can go back there to train, like sailing to an island, while the climb goes on elsewhere: `!tower part 3` takes only you (to a part of the floor you are on; `!tower 1-3` names the floor too), and `!tower` brings you back to the climb. " +
                "Up to three parts are open at once: the climb's, and two more that whoever asks first opens. A part nobody is on closes again after a while.",
                "/tower", "tower", "training", "cleared", "part");

            yield return Make("What are the tower's towns?",
                "Every tower floor has a town. `!tower town` takes you there and `!tower talk` lets you hear what its people have to say. " +
                "Most of them have a quest chain of their own for every player, with a reward found nowhere else, and some ask the whole stream for help with a part of the floor. " +
                "After every cleared part everyone goes down to the town to rest and train; `!tower climb` takes everyone up to the next part.",
                "/tower", "tower", "town", "towns", "quests", "npc");

            foreach (var band in Tower.Bands.Where(b => b.FirstFloor <= revealed))
            {
                var town = Tower.Towns.FirstOrDefault(t => t.Band == band.Number);
                var text = "Floor " + band.Number + " of the tower is " + band.Name + ". " + (band.Description ?? "").Trim() + "\n\n" +
                           "- " + band.Parts + " parts, made for combat levels " + Tower.Level(band.FirstFloor) + " to " + Tower.Level(band.LastFloor) + "\n" +
                           "- " + Percent(Tower.ExpBonus(band.Number)) + " more experience" + (expOfHighest ? " once your stream has reached it, on every floor" : "") + "\n" +
                           "- Its monsters strike with " + band.Element.ToString().ToLowerInvariant();

                var weak = Elements(band.Resistance, x => x < 0);
                var strong = Elements(band.Resistance, x => x > 0);
                if (weak.Count > 0) text += "\n- Weak to " + string.Join(" and ", weak);
                if (strong.Count > 0) text += "\n- Resists " + string.Join(" and ", strong);

                if (town != null)
                {
                    text += "\n\nIts town is " + town.Name + ". " + (town.Description ?? "").Trim();
                    if (town.People.Length > 0)
                    {
                        text += " The people there: " + string.Join(", ", town.People.Select(x => x.Name + " (" + x.Role + ")")) + ".";
                    }
                }

                // The page names a floor's boss only once its last part is reached.
                if (band.LastFloor <= revealed)
                {
                    var boss = Tower.Get(band.LastFloor)?.Boss;
                    if (boss != null && !string.IsNullOrEmpty(boss.Name)) text += "\n\nThe floor boss is " + boss.Name + ".";
                }
                else
                {
                    text += "\n\nNo stream has reached the end of this floor yet, so its last parts and its boss are still hidden.";
                }

                yield return Make("Tower floor " + band.Number + ": " + band.Name, text, "/tower/" + band.Number,
                    "tower", "floor " + band.Number, band.Name.ToLowerInvariant(), band.Element.ToString().ToLowerInvariant());

                foreach (var part in Tower.Floors.Where(f => f.Number >= band.FirstFloor && f.Number <= band.LastFloor && f.Number <= revealed))
                {
                    yield return Make(PartTitle(part), PartText(part, band), "/tower/" + band.Number,
                        "tower", "floor " + band.Number, "part " + part.Part, band.Name.ToLowerInvariant(), part.Name.ToLowerInvariant());
                }
            }
        }

        /// <summary>"Tower floor 1, part 3: The Nest".</summary>
        public static string PartTitle(TowerFloorDefinition part) =>
            "Tower floor " + part.Floor + ", part " + part.Part + ": " + part.Name;

        private static string PartText(TowerFloorDefinition part, TowerBand band)
        {
            var bossGroup = Tower.BossGroup(part);
            var text = part.Name + " is part " + part.Part + " of floor " + part.Floor + " of the tower (" + band.Name + "). " + (part.Description ?? "").Trim() + "\n\n" +
                       "Made for combat level " + part.Level + " and " + part.GroupSize + " players" +
                       (bossGroup != part.GroupSize ? ", its boss for " + bossGroup : "") +
                       " (everyone is synced to level " + Tower.SyncLevel(part.Number) + ").\n\nObjectives:";

            foreach (var objective in part.Objectives)
            {
                var kind = objective.Kind switch
                {
                    TowerObjectiveKind.Kill => "Monsters",
                    TowerObjectiveKind.Gather => "Materials",
                    TowerObjectiveKind.Find => "Hidden",
                    TowerObjectiveKind.GateItem => "Gate sigils",
                    TowerObjectiveKind.Guardian => part.IsFloorBoss ? "Floor boss" : "Mini boss",
                    _ => ""
                };

                text += "\n- " + (kind.Length > 0 ? kind + ": " : "") + objective.Text;

                if (objective.Kind == TowerObjectiveKind.Gather && objective.Skills.Length > 0)
                {
                    text += " (counts what the stream's players gather with " + SkillTrees.OrList(objective.Skills) + ", wherever they train, and every monster defeated on this part)";
                }
                else if (objective.Kind == TowerObjectiveKind.Find)
                {
                    text += " (hidden on this part; whoever trains near one finds it after a while)";
                }
                else if (objective.Kind == TowerObjectiveKind.GateItem)
                {
                    text += " (brought back by the stream's cleared gates, the dungeons)";
                }
                else if (objective.Kind == TowerObjectiveKind.Guardian)
                {
                    text += part.IsFloorBoss
                        ? " (opens when the other objectives are done; beating it clears the floor)"
                        : " (opens when the other objectives are done)";
                }
            }

            return text;
        }

        private static List<string> Elements(ElementValues values, Func<double, bool> which)
        {
            var names = new List<string>();
            if (which(values.Fire)) names.Add("fire");
            if (which(values.Ice)) names.Add("ice");
            if (which(values.Lightning)) names.Add("lightning");
            if (which(values.Poison)) names.Add("poison");
            return names;
        }

        // ---- battle pets -----------------------------------------------------------------------

        private static IEnumerable<Fact> PetFacts(GameData gameData)
        {
            var starters = BattlePets.Starters.ToList();

            yield return Make("How do I get a battle pet?",
                "There are four ways:\n" +
                "- Pick a starter, for an empty stable: " + string.Join(", ", starters.Select(x => "the " + x.NameAt(0).ToLowerInvariant() + " (" + RoleWord(x.Role) + ")")) + ". For example `!pets starter fox`.\n" +
                "- Tame a creature: fight it on the island where it lives. Each one you defeat is a try at taming it. `!tame bunny`\n" +
                "- Wake a pet item: every pet item can fight. It keeps its look and grows a little at each stage. `!pets wake diamond raven`\n" +
                "- Hatch an egg: eggs turn up now and then in dungeons, raids, tower chests, quests, play streaks and island events. `!pets hatch wolf pup egg`\n\n" +
                "`!pets` shows the pet you have out.",
                "/pets", "pets", "battle pets", "starter", "tame", "egg", "hatch", "wake");

            yield return Make("What does a battle pet do?",
                "A battle pet follows you, joins your fights on your target and uses its skills by itself. Its role says how it helps:\n" +
                "- Tank: takes blows for you\n" +
                "- Healer: keeps you standing\n" +
                "- Damage: hits hard\n" +
                "- Support: makes everyone around better\n" +
                "- Gatherer: helps you find more while you gather\n\n" +
                "One pet is out at a time. Knocked out, a pet gets up again after " + BattlePets.KnockoutSeconds.ToString("0") + " seconds.",
                "/pets", "pets", "battle pets", "roles", "tank", "healer", "damage", "support", "gatherer");

            var slotLevels = new List<int>();
            for (var level = 2; level <= 999; ++level)
            {
                if (BattlePets.SkillSlots(level, 0) > BattlePets.SkillSlots(level - 1, 0)) slotLevels.Add(level);
            }

            yield return Make("How do battle pets level up and evolve?",
                "While a pet is out, it and your Taming skill share in all the experience you earn, whatever you do, so both grow while you idle. " +
                "Taming gets " + Percent(BattlePets.ExperienceShare) + " of the experience of whatever you train (" + Percent(BattlePets.CaughtUpTamingShare) +
                " once it has caught up with that skill). A pet's level can never pass your Taming level.\n\n" +
                "A pet evolves twice: at pet level " + BattlePets.EvolveLevels[0] + " (needs Taming " + BattlePets.EvolveSkillLevels[0] + " and " + PetEvolution.GemsPerStage[0] +
                " raw gems) and at pet level " + BattlePets.EvolveLevels[1] + " (Taming " + BattlePets.EvolveSkillLevels[1] + " and " + PetEvolution.GemsPerStage[1] +
                " raw gems). Each time it gets a new look, becomes stronger (its numbers go up by " + Percent(BattlePets.StageMultipliers[1] - 1) + ", then by " +
                Percent(BattlePets.StageMultipliers[2] - 1) + ") and gets one more skill slot. Type `!pets evolve`.\n\n" +
                "A pet has " + BattlePets.SkillSlots(1, 0) + " skill slots to begin with" +
                string.Concat(slotLevels.Select(l => ", " + BattlePets.SkillSlots(l, 0) + " at Taming " + l)) +
                ", and learns new skills as it levels. `!pets slot` picks which it uses.",
                "/pets", "pets", "battle pets", "evolve", "evolution", "taming", "level");

            yield return Make("Which gems does a pet need to evolve?",
                "Evolving takes raw gems of the pet's kind: " + PetEvolution.GemsPerStage[0] + " for the first evolution and " + PetEvolution.GemsPerStage[1] + " for the second.\n" +
                "- Fire pets: " + Gems.RawName(GemKind.Ruby) + "\n" +
                "- Ice pets: " + Gems.RawName(GemKind.Sapphire) + "\n" +
                "- Lightning pets: " + Gems.RawName(GemKind.Topaz) + "\n" +
                "- Poison pets: " + Gems.RawName(GemKind.Emerald) + "\n\n" +
                "Pets with no element take their role's gem: " + Gems.RawName(GemKind.Diamond) + " for damage pets, " + Gems.RawName(GemKind.Onyx) +
                " for tanks and gatherers, " + Gems.RawName(GemKind.Amethyst) + " for healers and support. " +
                "A clan's " + Rookery.Name + " skill lowers the number of gems by up to " + Percent(Rookery.EvolutionDiscount(999)) + ".",
                "/pets", "pets", "battle pets", "evolve", "gems");

            yield return Make("How does taming work?",
                "`!tame bunny` starts it. You have to be on an island where the creature lives. Each one you defeat while you fight is a try, and every try trains Taming. " +
                "Taming stops when you tame one: type it again for another.\n\n" +
                "A try works " + Percent(Taming.BaseChance) + " of the time at the creature's Taming level, a little more with every level above it, and " + Percent(Taming.MaxChance) +
                " at most. Carry a treat the creature loves and a tame is half as likely again (x" + Taming.TreatMultiplier.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) +
                "); one treat is eaten when it works. Each creature needs a Taming level of its own.",
                "/pets", "pets", "taming", "tame", "treats", "chance");

            yield return Make("How many pets can my stable hold?",
                "Your stable holds " + BattlePets.StableSize(1) + " pets to begin with and up to " + BattlePets.StableLevels.Length + " as Taming grows: one more at Taming " +
                string.Join(", ", BattlePets.StableLevels.Where(l => l > 1)) + ". One pet is out at a time. An egg takes a place too, and hatches after some minutes of play. " +
                "A clan's " + Rookery.Name + " skill adds places as well.",
                "/pets", "pets", "stable", "taming");

            // the pet home (docs/pet-home-design.md in the game repo), once players have a game with it
            var home = gameData != null && gameData.GetClientVersion() > RavenNest.BusinessLogic.Game.BattlePetManager.HomeAfterVersion;
            if (home)
            {
                yield return Make("What is the pet home?",
                    "A place for pets you want to keep but not have in your stable. It holds " + BattlePets.HomePlaces + " pets, and they take no place in the stable there. " +
                    "They keep their level, stage, skills and name, but do not go out or earn anything until they are back.\n\n" +
                    "- `!pets home` lists who lives there\n" +
                    "- `!pets home (name)` sends a pet home\n" +
                    "- `!pets fetch (name)` brings one back to the stable, and `!pets use (name)` brings it back and sends it out",
                    "/pets", "pets", "pet home", "stable", "storage", "release");
            }

            yield return Make("What are the battle pet commands?",
                "- `!pets` shows your pet, `!pets stable` all your pets\n" +
                "- `!pets use (name)` sends one out, `!pets away` rests it\n" +
                "- `!pets rename (name)` names it\n" +
                "- `!pets skills` shows its skills and slots, `!pets slot (number) (skill)` changes a slot\n" +
                "- `!pets evolve` evolves it\n" +
                "- `!pets starter fox` picks a starter, `!tame bunny` tames a creature, `!pets wake (pet item)` wakes a pet item, `!pets hatch (egg)` hatches an egg\n" +
                (home ? "- `!pets home (name)` sends one to the pet home, `!pets fetch (name)` brings it back\n" : "") +
                "- `!pets release (name)` lets one go for good\n" +
                "- `!pets about (kind)` tells you about a kind of pet\n\n" +
                "`!pet` (no s) still picks your cosmetic pet, which shows when no battle pet is out.",
                "/pets", "pets", "battle pets", "commands");

            yield return Make("What is the " + Rookery.Name + " clan skill?",
                "Clans from level " + Rookery.RequiredClanLevel + " train " + Rookery.Name + " while their members have battle pets out. Nobody has to do anything for it, so it is slow: each level takes longer than the last, and many members out at once count for a little more than a few. " +
                "It gives the clan's pets up to " + Percent(Rookery.ExperienceBonus(999)) + " more pet experience, bigger stables, up to " +
                Percent(Rookery.EvolutionDiscount(999)) + " fewer gems to evolve and eggs that hatch up to " + Percent(Rookery.HatchSpeedup(999)) + " quicker.",
                "/pets", "pets", "clan", "rookery", "clan skill");

            // the pet items each companion wakes from, by name, as on the pets page
            var petItems = new Dictionary<string, List<string>>();
            try
            {
                foreach (var item in gameData?.GetItems() ?? Enumerable.Empty<RavenNest.DataModels.Item>())
                {
                    if (item == null || item.Category != (int)RavenNest.Models.ItemCategory.Pet || string.IsNullOrEmpty(item.Name)) continue;
                    var species = BattlePets.SpeciesForItem(item.GenericPrefab) ?? BattlePets.SpeciesForItem(item.Name);
                    if (species == null) continue;
                    if (!petItems.TryGetValue(species.Id, out var names)) petItems[species.Id] = names = new List<string>();
                    if (!names.Contains(item.Name)) names.Add(item.Name);
                }
            }
            catch
            {
                // the facts then say "one of its pet items"
                petItems.Clear();
            }

            foreach (var species in BattlePets.Species)
            {
                var name = species.NameAt(0);
                if (string.IsNullOrWhiteSpace(name)) continue;

                var text = name + " is a battle pet: " + RoleWord(species.Role) +
                           (species.Element != Element.Physical ? ", " + species.Element.ToString().ToLowerInvariant() : ", no element") + ". " +
                           (species.Blurb ?? "").Trim();

                var later = Enumerable.Range(1, BattlePets.MaxStage).Select(species.NameAt).Where(x => !string.IsNullOrWhiteSpace(x) && x != name).Distinct().ToList();
                if (later.Count > 0) text += "\n\nIt evolves into " + string.Join(", then ", later) + ".";

                var skills = species.Skills.Select(BattlePets.GetSkill).Where(x => x != null).ToList();
                if (skills.Count > 0)
                {
                    text += "\n\nSkills: " + string.Join("; ", skills.Select(x =>
                        x.Name + (x.LearnLevel > 1 ? " (level " + x.LearnLevel + (x.Stage > 0 ? ", learned when it evolves into " + species.NameAt(x.Stage) : "") + ")" : "") + ": " + (x.Description ?? "").Trim().TrimEnd('.'))) + ".";
                }

                text += "\n\nHow to get it: " + HowToGet(species, petItems);

                yield return Make("Battle pet: " + name, text, "/pets",
                    new[] { "pets", "battle pets", name.ToLowerInvariant(), RoleWord(species.Role), species.Element.ToString().ToLowerInvariant() }
                        .Concat(later.Select(x => x.ToLowerInvariant())).ToArray());
            }
        }

        private static string RoleWord(PetRole role) => role.ToString().ToLowerInvariant();

        private static string HowToGet(PetSpecies species, Dictionary<string, List<string>> petItems)
        {
            if (species.Id.StartsWith("starter-"))
            {
                return "a starter, for an empty stable: `!pets starter " + species.NameAt(0).ToLowerInvariant() + "`.";
            }

            if (species.Source == PetSource.Tamed)
            {
                return "tame a " + species.CreatureName + " at Taming " + species.TameLevel + (species.TameRarity < 1 ? " (very rare)" : "") + "." +
                       (species.Treats.Length > 0 ? " It loves " + string.Join(" or ", species.Treats) + "." : "") +
                       " `!tame " + species.CreatureName.ToLowerInvariant() + "`";
            }

            if (species.Hatches)
            {
                return "it hatches from the " + species.EggName + " (" +
                       (species.EggFrom.Length > 0 ? char.ToLowerInvariant(species.EggFrom[0]) + species.EggFrom.Substring(1).TrimEnd('.') : "found now and then") +
                       "), after " + (int)species.HatchMinutes + " minutes of play, at Taming " + species.TameLevel + ". `!pets hatch " + species.EggName.ToLowerInvariant() + "`";
            }

            if (petItems.TryGetValue(species.Id, out var items) && items.Count > 0)
            {
                return "it wakes from " + (items.Count == 1 ? "the pet item " : "a pet item: ") + string.Join(", ", items.Take(3)) +
                       (items.Count > 3 ? " and " + (items.Count - 3) + " more" : "") + ". `!pets wake " + items[0].ToLowerInvariant() + "`";
            }

            return "it wakes from one of its pet items: `!pets wake (pet item)`.";
        }

        // ---- Patreon tiers ---------------------------------------------------------------------

        private static IEnumerable<Fact> PatronFacts()
        {
            var lines = PatreonTiers.All.Select(TierLine).ToList();

            yield return Make("What do the Patreon tiers give?",
                "Ravenfall is free to play. Supporting it on Patreon keeps the servers running, and each tier gives you and the viewers on your stream:\n" +
                string.Join("\n", lines.Select(x => "- " + x)) + "\n\n" +
                "Every tier also includes: " + string.Join("; ", PatreonTiers.SharedPerks.Select(x => x.TrimEnd('.'))) + ".",
                "/tiers", new[] { "patreon", "patron", "tiers", "perks", "support" }
                    .Concat(PatreonTiers.All.Select(x => x.Name.ToLowerInvariant())).ToArray());

            yield return Make("How does the patron experience multiplier work?",
                "The multiplier applies to your own characters, and you get the higher of your Patreon tier and your Twitch subscription tier rather than both added together. " +
                "By tier: " + string.Join(", ", PatreonTiers.All.Select(x => x.Name + " " + x.ExpMultiplier.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "x")) + ".",
                "/tiers", "patreon", "patron", "experience", "multiplier", "twitch", "subscription");

            yield return Make("How many town plots does a Patreon tier give?",
                "A town plot is a plot in your town that a viewer lives on, boosting one skill for everyone playing on your stream. A town earns one per ten town levels, up to " +
                PatreonTiers.MaxVillageHouses + ". A tier is a floor rather than an addition: it guarantees you that many however low your town level is, and a town that has leveled past them keeps what it earned. " +
                "By tier: " + string.Join(", ", PatreonTiers.All.Select(x => x.Name + " " + (x.VillageHouses > 0 ? "at least " + x.VillageHouses : "none guaranteed"))) + ".",
                "/tiers", "patreon", "patron", "town", "village", "plots", "houses");
        }

        private static string TierLine(PatreonTierInfo tier)
        {
            var perk = AutoJoinSpending.PerkFor(tier.Tier);
            return tier.Name + ": " + tier.ExpMultiplier.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "x experience for your characters; " +
                   (perk.AllFree ? "every raid and dungeon auto joined free; " : perk.FreeRaids + " raids and " + perk.FreeDungeons + " dungeons auto joined free every day and " + perk.DiscountPercent + "% off the rest; ") +
                   (tier.VillageHouses > 0 ? "at least " + tier.VillageHouses + " town plots whatever your town level" : "town plots from your town level only") + "; " +
                   (tier.Chatbot ? "chatbot features (the bot translates what it says and phrases replies to each player)" : "no chatbot features (those need Dragon or above)");
        }
    }
}
