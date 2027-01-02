using System.Linq;
using RavenNest.BusinessLogic.Data;
using Skill = RavenNest.Models.Skill;

namespace RavenNest.BusinessLogic.Game
{
    /// <summary>
    /// The quest chains (phase 3 of docs/quests-design.md in the game repository): short stories of steps, each step
    /// unlocking the next. A step is a normal objective (counted by QuestTracker as the daily quests are), or one of the
    /// chain's own: deliver items (!quest deliver), visit an island (be there and say !quest), or answer a riddle
    /// (!quest answer 2). The game has the story lines, by the chain's key and the step's number; this has the numbers.
    /// A finished chain earns its title (the chain's key) and unlocks its decor piece for the village where it ended.
    /// </summary>
    public static class QuestChains
    {
        public sealed class Step
        {
            public string Objective;
            public int Skill = -1;
            public long Amount = 1;

            /// <summary>The item to deliver, or the island to visit.</summary>
            public string Target;

            /// <summary>An answer step: how many choices, and the right one (from 1), or 0 when any answer does.</summary>
            public int Options;
            public int Correct;

            /// <summary>
            ///     An answer step where a wrong answer ends the chain (the spirit of the pond takes a lie badly): the chain
            ///     is gone and can be begun again after <see cref="FailHours"/>. Other answer steps can be tried again.
            /// </summary>
            public bool Fails;

            /// <summary>
            ///     An experience step that fits every level: this share of the skill's next level, worked out when the
            ///     step begins (QuestManager.SetStep), in place of <see cref="Amount"/>. 0 for a fixed amount.
            /// </summary>
            public double Share;

            /// <summary>What the step asks in its place when it cannot be done: a skill at the highest level gains no experience.</summary>
            public Step Else;
        }

        public sealed class Chain
        {
            public string Key;

            /// <summary>The seasonal event it can be begun in (VillageDecorManager.Events), or null for any time.</summary>
            public string Event;

            /// <summary>
            ///     The first game version that has its texts ("0.9.8.5"), or null for every version. An older client is not
            ///     told of it and cannot begin it: it would show the bare key and empty steps.
            /// </summary>
            public string MinClient;

            /// <summary>The skill the finishing experience goes to.</summary>
            public Skill RewardSkill;

            /// <summary>
            ///     The tower town whose people give it (RavenNest.Combat.Tower.Towns, "mossgate"), or null. The game begins
            ///     a town's chain only for a player who is in the town.
            /// </summary>
            public string Town;

            /// <summary>An item given (soulbound) when the chain is finished, by its name; null for none.</summary>
            public string RewardItem;

            /// <summary>More than one item given when the chain is finished (each as <see cref="RewardItem"/> is); null for none.</summary>
            public string[] RewardItems;

            /// <summary>What a chain's reward reads as: its item, or its items ("Golden Axe and a Silver Axe").</summary>
            public string RewardText => RewardItems != null && RewardItems.Length > 0 ? string.Join(" and a ", RewardItems) : RewardItem;

            /// <summary>
            ///     The chain that must be finished first (its key), or null: a sequel is locked until then. Everyone who
            ///     finished the first chains before the sequels came has them open at once.
            /// </summary>
            public string Requires;

            /// <summary>A long chain whose later steps ask for high levels or big amounts: it pays twice a chain's coins and experience.</summary>
            public bool Grand;
            public Step[] Steps;
        }

        /// <summary>How long a chain that a wrong answer ended (<see cref="Step.Fails"/>) stays away.</summary>
        public const int FailHours = 20;

        // Written 2026-10-25. Items are ones gathering drops at low levels (Raw Sprat, Logs, Iron Ore, ...).
        public static readonly Chain[] All =
        {
            // The honest woodcutter (2026-11-30, the game's docs/bonds-design.md): an axe lost in the pond garden on Kyo,
            // and a spirit that offers a golden one, a silver one and the plain one. "No, no, yes" is the old fable's
            // answer; a lie ends the chain for a day. It gives the two Fabled axes, whose bond is the Honest Edge.
            new Chain
            {
                Key = "honest", RewardSkill = Skill.Woodcutting,
                RewardItems = new[] { "Golden Axe", "Silver Axe" },
                Steps = new[]
                {
                    Gather(Skill.Woodcutting, 80),
                    Visit("Kyo"),
                    new Step { Objective = QuestManager.Answer, Options = 2, Correct = 2, Fails = true },
                    new Step { Objective = QuestManager.Answer, Options = 2, Correct = 2, Fails = true },
                    new Step { Objective = QuestManager.Answer, Options = 2, Correct = 1, Fails = true },
                },
            },

            // The barkeep's cat, Sir Whiskers, has run off again.
            new Chain
            {
                Key = "cat", RewardSkill = Skill.Slayer,
                Steps = new[]
                {
                    Deliver("Raw Sprat", 10),
                    Gather(Skill.Woodcutting, 60),
                    Answer(3, 1),
                    Visit("Kyo"),
                    Kill(40),
                },
            },

            // Old Finn's giant fish keeps stealing his bait.
            new Chain
            {
                Key = "fish", RewardSkill = Skill.Fishing,
                Steps = new[]
                {
                    Gather(Skill.Fishing, 80),
                    Deliver("Raw Shrimp", 15),
                    Visit("Heim"),
                    Answer(3, 3),
                    Deliver("Hemp", 20),
                    Gather(Skill.Fishing, 150),
                },
            },

            // A statue for the hero who founded the village, whom nobody remembers.
            new Chain
            {
                Key = "founder", RewardSkill = Skill.Crafting,
                Steps = new[]
                {
                    Gather(Skill.Mining, 150),
                    Deliver("Iron Ore", 50),
                    Deliver("Logs", 100),
                    new Step { Objective = QuestManager.Dungeon, Amount = 1 },
                    new Step { Objective = QuestManager.Craft, Skill = (int)Skill.Crafting, Amount = 10 },
                    Answer(3, 0),
                    new Step { Objective = QuestManager.Cook, Skill = (int)Skill.Cooking, Amount = 30 },
                },
            },

            // A shipwright on Away wants to build something better than the old ferries.
            new Chain
            {
                Key = "shipwright", RewardSkill = Skill.Sailing,
                Steps = new[]
                {
                    Visit("Away"),
                    Gather(Skill.Woodcutting, 200),
                    Deliver("Logs", 150),
                    Deliver("Iron Ore", 60),
                    Deliver("Resin", 40),
                    new Step { Objective = QuestManager.Raid, Amount = 1 },
                    Deliver("Coal", 30),
                },
            },

            // ---- Mossgate, the tower's first town (2026-11-08) ------------------------------------------------
            // Its people give one chain each; the monsters are the first band's (RavenNest.Combat.Tower). A talk step is
            // done in the town (!tower talk elm); a tower kill counts kills on any floor, of one kind when it names one.

            // Warden Elm keeps the tower gate and wants to know what is up there before more climbers go.
            new Chain
            {
                Key = "warden", Town = "mossgate", RewardSkill = Skill.Defense, RewardItem = "Wardens Thornband",
                Steps = new[]
                {
                    TowerKill(null, 60),
                    TowerKill("hall-goblin", 40),
                    Deliver("Iron Ore", 40),
                    TowerClear(1),
                    Talk("elm"),
                },
            },

            // Bramble the herbalist is out of everything, and the good stuff grows on the floors.
            new Chain
            {
                Key = "bramble", Town = "mossgate", RewardSkill = Skill.Alchemy, RewardItem = "Bramble Charm",
                Steps = new[]
                {
                    Deliver("Mushroom", 15),
                    TowerKill("hall-metalon-green", 30),
                    Answer(3, 2),
                    new Step { Objective = QuestManager.Brew, Amount = 10 },
                    Talk("bramble"),
                },
            },

            // Pip's bunny Nibbles ran up the tower. Pip is sure Nibbles is fine. Nibbles is not fine.
            new Chain
            {
                Key = "nibbles", Town = "mossgate", RewardSkill = Skill.Slayer, RewardItem = "Holy Hand Grenade",
                Steps = new[]
                {
                    TowerKill("hall-bunny", 30),
                    Answer(3, 2),
                    Deliver("Cabbage", 20),
                    TowerClear(1),
                    Talk("pip"),
                },
            },

            // Rimeholt (the tower's second town, 2026-11-10): Hilda's forge keeps the whole town alive.
            new Chain
            {
                Key = "embers", Town = "rimeholt", RewardSkill = Skill.Crafting, RewardItem = "Embersmith Band",
                Steps = new[]
                {
                    TowerKill(null, 80),
                    TowerKill("frost-raider", 40),
                    Deliver("Coal", 50),
                    TowerClear(1),
                    Talk("hilda"),
                },
            },

            // Old Tove has fished the same hole for sixty winters, and nothing bites any more.
            new Chain
            {
                Key = "tove", Town = "rimeholt", RewardSkill = Skill.Fishing, RewardItem = "Frostbeard Amulet",
                Steps = new[]
                {
                    Gather(Skill.Fishing, 60),
                    Answer(3, 2),
                    TowerKill("snow-hare", 30),
                    Deliver("Raw Salmon", 25),
                    Talk("tove"),
                },
            },

            // Ylva's duck flew up the tower. Everybody knows where it really is. Nobody tells her.
            new Chain
            {
                Key = "duck", Town = "rimeholt", RewardSkill = Skill.Ranged, RewardItem = "Rubber Duck",
                Steps = new[]
                {
                    TowerKill("quackling", 30),
                    Answer(3, 1),
                    Deliver("Bread", 20),
                    TowerClear(1),
                    Talk("ylva"),
                },
            },

            // Galewharf (the tower's third town, 2026-11-19): Captain Brisa's ship lost its sails to the sky pirates.
            new Chain
            {
                Key = "windlass", Town = "galewharf", RewardSkill = Skill.Sailing, RewardItem = "Windlass Band",
                Steps = new[]
                {
                    TowerKill(null, 100),
                    TowerKill("sky-pirate", 45),
                    Deliver("Sailcloth", 30),
                    TowerClear(1),
                    Talk("brisa"),
                },
            },

            // Tinker Volt wants to bottle a storm. He needs copper, a sharp mind and a lot of nerve. Mostly yours.
            new Chain
            {
                Key = "bottled", Town = "galewharf", RewardSkill = Skill.Crafting, RewardItem = "Bottled Lightning",
                Steps = new[]
                {
                    Gather(Skill.Mining, 60),
                    Answer(3, 2),
                    TowerKill("storm-wisp", 35),
                    Deliver("Bronze Bar", 25),
                    Talk("volt"),
                },
            },

            // Tessa's sheep floated off on a cloud. She can still hear him. Everyone can still hear him.
            new Chain
            {
                Key = "woolly", Town = "galewharf", RewardSkill = Skill.Farming, RewardItem = "Woollys Bell",
                Steps = new[]
                {
                    TowerKill("squall-duckling", 30),
                    Answer(3, 3),
                    Deliver("Wheat", 30),
                    TowerClear(1),
                    Talk("tessa"),
                },
            },

            // Lingerwick (the tower's fourth town, 2026-12-01): Mayor Morrow has been dead two hundred years and has
            // never missed a council meeting. He wants the citadel's guard told that the war is over.
            new Chain
            {
                Key = "mayor", Town = "lingerwick", RewardSkill = Skill.Defense, RewardItem = "Morrows Signet",
                Steps = new[]
                {
                    TowerKill(null, 120),
                    TowerKill("citadel-guard", 50),
                    Deliver("Paper", 30),
                    TowerClear(1),
                    Talk("morrow"),
                },
            },

            // Wick lights the ghostfire lanterns of the quarter every dusk. The wraiths blow them out every night.
            new Chain
            {
                Key = "lanterns", Town = "lingerwick", RewardSkill = Skill.Woodcutting, RewardItem = "Wicks Ghostlight",
                Steps = new[]
                {
                    Gather(Skill.Woodcutting, 70),
                    Answer(3, 3),
                    TowerKill("ghostfire-wraith", 40),
                    Deliver("Steel Bar", 25),
                    Talk("wick"),
                },
            },

            // Little Dot is a ghost. Her cat Mittens is not. She is sure he is lost. He is asleep on her bed.
            new Chain
            {
                Key = "mittens", Town = "lingerwick", RewardSkill = Skill.Taming, RewardItem = "Lucky Whisker",
                Steps = new[]
                {
                    TowerKill("dust-bunny", 30),
                    Answer(3, 2),
                    Deliver("Milk", 30),
                    TowerClear(1),
                    Talk("dot"),
                },
            },

            // Bellowsend (the tower's fifth town, 2026-12-01): Forgemaster Borin has been making one ring for sixty
            // years, in a volcano. He says it is not that kind of ring.
            new Chain
            {
                Key = "masterwork", Town = "bellowsend", RewardSkill = Skill.Mining, RewardItem = "Borins Only Ring",
                Steps = new[]
                {
                    Gather(Skill.Mining, 80),
                    Deliver("Coal", 100),
                    TowerKill("slag-golem", 50),
                    TowerClear(1),
                    Talk("borin"),
                },
            },

            // Dagny Cogsworth built the clockwork sentries. They have one small fault. She is calling it a recall.
            new Chain
            {
                Key = "recall", Town = "bellowsend", RewardSkill = Skill.Crafting, RewardItem = "Dagnys Regulator",
                Steps = new[]
                {
                    TowerKill(null, 140),
                    TowerKill("clockwork-sentry", 60),
                    Answer(3, 3),
                    Deliver("Steel Bar", 30),
                    Talk("dagny"),
                },
            },

            // Nugget's pet rock, Pebble, has run away. It is grey. It answers to its name, in that it does not not answer.
            new Chain
            {
                Key = "pebble", Town = "bellowsend", RewardSkill = Skill.Taming, RewardItem = "Pebbles Pebble",
                Steps = new[]
                {
                    TowerKill("striking-miner", 40),
                    Answer(3, 2),
                    Deliver("Coal", 30),
                    TowerClear(1),
                    Talk("nugget"),
                },
            },

            // Mistwillow (the tower's sixth town, 2026-12-01): Gatekeeper Daigo has guarded the castle gate for forty
            // years, from the outside. He has never once been through it.
            new Chain
            {
                Key = "gatepass", Town = "mistwillow", RewardSkill = Skill.Defense, RewardItem = "Daigos Thumb Ring",
                Steps = new[]
                {
                    TowerKill(null, 160),
                    TowerKill("ashigaru", 60),
                    Deliver("Salmon", 20),
                    TowerClear(1),
                    Talk("daigo"),
                },
            },

            // Tea Master Oolong is at peace with everything. The moon rabbits pound his tea leaves into rice cakes.
            new Chain
            {
                Key = "teatime", Town = "mistwillow", RewardSkill = Skill.Gathering, RewardItem = "Oolongs Jade Charm",
                Steps = new[]
                {
                    Gather(Skill.Gathering, 90),
                    Answer(3, 1),
                    TowerKill("moon-rabbit", 45),
                    Deliver("Chamomile", 20),
                    Talk("oolong"),
                },
            },

            // The beckoning cat in the window of Mochi's grandmother's shop is gone. It sat there for thirty years.
            // Nobody ever checked that it was porcelain.
            new Chain
            {
                Key = "luckycat", Town = "mistwillow", RewardSkill = Skill.Fishing, RewardItem = "Beckoning Cat",
                Steps = new[]
                {
                    TowerKill("crow-tengu", 40),
                    Answer(3, 2),
                    Deliver("Raw Salmon", 25),
                    TowerClear(1),
                    Talk("mochi"),
                },
            },

            // The community's own in the tower towns (2026-12-03, the owner: thank the people who helped Ravenfall).
            // Old Madgarou (Mossgate) keeps the lamps lit and has done since before the tower; a tribute to Madgarou.
            new Chain
            {
                Key = "lamplight", Town = "mossgate", RewardSkill = Skill.Woodcutting, RewardItem = "Madgarous Lantern",
                Steps = new[]
                {
                    Gather(Skill.Woodcutting, 50),
                    Deliver("Coal", 20),
                    TowerKill(null, 60),
                    Talk("madgarou"),
                },
            },

            // Lenszel (Rimeholt) looks after everyone who makes it up the ledge, the newest climbers first; a tribute to Lenszel.
            new Chain
            {
                Key = "welcome", Town = "rimeholt", RewardSkill = Skill.Healing, RewardItem = "Lenszels Lens",
                Steps = new[]
                {
                    TowerKill(null, 40),
                    Gather(Skill.Gathering, 40),
                    Answer(3, 0),
                    Talk("lenszel"),
                },
            },

            // Trip the First (Galewharf) sends you on a trip; a tribute to Trip (TripTheFirst), of the early team.
            new Chain
            {
                Key = "voyage", Town = "galewharf", RewardSkill = Skill.Sailing, RewardItem = "Trips Compass",
                Steps = new[]
                {
                    Visit("Kyo"),
                    Visit("Heim"),
                    Visit("Away"),
                    Talk("trip"),
                },
            },

            // Admiral Ner of the Sky Navy keeps a ship's log of everything broken in Ravenfall, and wants a sailor to help fill
            // it; a tribute to Admiral_Ner, who has reported more bugs than anyone (2026-12-13). Begun anywhere (the owner,
            // 2026-12-14: out of the tower), ends with the report handed in at Home's harbor.
            new Chain
            {
                Key = "shipslog", RewardSkill = Skill.Sailing, RewardItem = "Admirals Spyglass", MinClient = "0.9.8.5",
                Steps = new[]
                {
                    Exp(Skill.Sailing, 0.25, Visit("Kyo")),
                    Visit("Ironhill"),
                    Visit("Away"),
                    Exp(Skill.Sailing, 0.5, Visit("Heim")),
                    Deliver("Raw Salmon", 20),
                    Answer(3, 1),
                    Visit("Home"),
                },
            },

            // Dusty Dave (Lingerwick) tests what you know of Ravenfall before he lends a book; a tribute to DustyDave961,
            // who kept the wiki going for years. Three questions about the game's own jokes; a wrong answer can be tried again.
            new Chain
            {
                Key = "archive", Town = "lingerwick", RewardSkill = Skill.Magic, RewardItem = "Dusty Tome",
                Steps = new[]
                {
                    Answer(3, 2),
                    Answer(3, 1),
                    Answer(3, 3),
                    Talk("dave"),
                },
            },

            // RavenMMO, the Retired Judge (Mistwillow), is not a cow. He would like some grass and wheat. For a friend.
            new Chain
            {
                Key = "notacow", Town = "mistwillow", RewardSkill = Skill.Farming, RewardItem = "Powdered Wig",
                Steps = new[]
                {
                    Answer(2, 0),
                    Gather(Skill.Farming, 40),
                    Deliver("Wheat", 25),
                    Talk("judge"),
                },
            },

            // Glimmerroot (the tower's seventh town, 2026-12-15): Warden Lirael kept her post at the court's silver gate
            // when the first star fell. The court locked it behind her, and she has been on the wrong side ever since.
            new Chain
            {
                Key = "silvergate", Town = "glimmerroot", RewardSkill = Skill.Attack, RewardItem = "Liraels Silver Band",
                Steps = new[]
                {
                    TowerKill(null, 180),
                    TowerKill("silverleaf-knight", 60),
                    Deliver("Bread", 25),
                    TowerClear(1),
                    Talk("lirael"),
                },
            },

            // Tobias Sweep sweeps up the fallen stars every morning. Every star has a wish stuck to it. He keeps them
            // in jars, and some of the jars have started to argue.
            new Chain
            {
                Key = "wishes", Town = "glimmerroot", RewardSkill = Skill.Woodcutting, RewardItem = "Tobias Star Locket",
                Steps = new[]
                {
                    Gather(Skill.Woodcutting, 90),
                    Answer(3, 2),
                    TowerKill("starlight-wisp", 45),
                    Deliver("Resin", 40),
                    Talk("tobias"),
                },
            },

            // Wren adopts every little star that falls in Glimmerroot. Her smallest, Pip, has gone, and she is sure a
            // bunny ate it. Bunnies do eat sparks.
            new Chain
            {
                Key = "starling", Town = "glimmerroot", RewardSkill = Skill.Taming, RewardItem = "Pocket Star",
                Steps = new[]
                {
                    TowerKill("stardust-bunny", 40),
                    Answer(3, 1),
                    Deliver("Lavender", 20),
                    TowerClear(1),
                    Talk("wren"),
                },
            },

            // Saltlantern (the tower's eighth town, 2026-12-26): Keeper Maren has lit the lighthouse every night for a hundred
            // years, in case the sea comes back. A light nobody sees is still a light.
            new Chain
            {
                Key = "lastlight", Town = "saltlantern", RewardSkill = Skill.Gathering, RewardItem = "Marens Lamp Ring", MinClient = "0.9.9",
                Steps = new[]
                {
                    Gather(Skill.Gathering, 90),
                    TowerKill("bone-deckhand", 60),
                    Deliver("Hemp", 30),
                    TowerClear(1),
                    Talk("maren"),
                },
            },

            // Old Haddock sells painted stones. He has not had a fresh fish since the tide went out, and he will not talk
            // about it. He will, a little.
            new Chain
            {
                Key = "freshfish", Town = "saltlantern", RewardSkill = Skill.Fishing, RewardItem = "Haddocks Silver Scale", MinClient = "0.9.9",
                Steps = new[]
                {
                    Gather(Skill.Fishing, 90),
                    Answer(3, 1),
                    TowerKill("snapclaw-crab", 45),
                    Deliver("Raw Salmon", 25),
                    Talk("haddock"),
                },
            },

            // Little Pearl writes to the sea, and something up there has started to write back, in very big letters.
            new Chain
            {
                Key = "bottlepost", Town = "saltlantern", RewardSkill = Skill.Sailing, RewardItem = "Letter from the Sea", MinClient = "0.9.9",
                Steps = new[]
                {
                    Deliver("Paper", 30),
                    TowerKill("lantern-jelly", 40),
                    Answer(3, 2),
                    TowerClear(1),
                    Talk("pearl"),
                },
            },

            // Longnoon (the tower's ninth town, 2026-12-28): Titus Gnomon makes sundials under a sun that has not moved in a
            // thousand years. Every one he ever made is right, and he would give anything for one that was wrong.
            new Chain
            {
                Key = "longshadow", Town = "longnoon", RewardSkill = Skill.Mining, RewardItem = "Titus Shadow Ring", MinClient = "0.9.9",
                Steps = new[]
                {
                    Gather(Skill.Mining, 90),
                    Answer(3, 0),
                    TowerKill("sun-legionary", 60),
                    TowerClear(1),
                    Talk("titus"),
                },
            },

            // Nona Umbra rents out darkness by the hour, and there is a crack in the cellar ceiling. She wants one room that
            // is really dark. Nobody in town remembers how that goes.
            new Chain
            {
                Key = "darkestroom", Town = "longnoon", RewardSkill = Skill.Crafting, RewardItem = "Nonas Night Locket", MinClient = "0.9.9",
                Steps = new[]
                {
                    Deliver("Hemp", 30),
                    TowerKill("bathhouse-gorgon", 45),
                    Answer(3, 2),
                    Deliver("Lavender", 20),
                    Talk("nona"),
                },
            },

            // Lucilla opened a lamp shop on the last evening there ever was. She has never sold one.
            new Chain
            {
                Key = "firstlamp", Town = "longnoon", RewardSkill = Skill.Gathering, RewardItem = "The First Lamp", MinClient = "0.9.9",
                Steps = new[]
                {
                    Gather(Skill.Gathering, 60),
                    TowerKill("sour-grapes", 40),
                    Deliver("Resin", 40),
                    TowerClear(1),
                    Talk("lucilla"),
                },
            },

            // The barkeep found a speckled egg in the pantry, warm as fresh bread. It is not a hen's. (2026-11-09)
            new Chain
            {
                Key = "speckled", RewardSkill = Skill.Taming, RewardItem = "Dragon Spark Egg",
                Steps = new[]
                {
                    Deliver("Eggs", 12),
                    Gather(Skill.Farming, 50),
                    Kill(40),
                    Answer(3, 0),
                    Deliver("Wheat", 30),
                    Visit("Ironhill"),
                },
            },

            // ---- More stories (v0.9.7, 2026-11-20) --------------------------------------------------------------
            // Everyone had finished the first chains. Twelve more, spread over what players do; the grand ones end in
            // steps for high levels (items that drop late, big amounts) and pay double. Sequels are locked until their
            // first chain is done. Delivery amounts mind the drops' cooldowns (GameData.EnsureResourceDropRates): a
            // step is an hour or two of gathering for a character who has nothing put by.

            // Sir Whiskers has run off again, and this time he has a ship. (After the barkeep's lost cat.)
            new Chain
            {
                Key = "whiskers", Requires = "cat", RewardSkill = Skill.Slayer,
                Steps = new[]
                {
                    Deliver("Raw Salmon", 12),
                    Visit("Away"),
                    Kill(150),
                    Answer(3, 2),
                    Raid(2),
                    Deliver("Milk", 10),
                },
            },

            // Old Finn's prize sprat is gone from its plinth, and whatever took it is much bigger. (After the one that got away.)
            new Chain
            {
                Key = "bigfish", Requires = "fish", RewardSkill = Skill.Fishing, Grand = true,
                Steps = new[]
                {
                    Gather(Skill.Fishing, 300),
                    Deliver("Raw Lobster", 6),
                    Visit("Heim"),
                    Answer(3, 1),
                    Deliver("Raw Swordfish", 4),
                    Gather(Skill.Fishing, 600),
                    Deliver("Raw Octopus", 2),
                },
            },

            // The dwarves of Ironhill dug a new shaft, and something down there knocks back. (After the village founder.)
            new Chain
            {
                Key = "knock", Requires = "founder", RewardSkill = Skill.Mining, Grand = true,
                Steps = new[]
                {
                    Visit("Ironhill"),
                    Gather(Skill.Mining, 300),
                    Deliver("Coal", 80),
                    Deliver("Mithril Ore", 15),
                    Answer(3, 3),
                    Dungeon(2),
                    Deliver("Rune Ore", 12),
                    Deliver("Dragon Ore", 6),
                },
            },

            // Big Bjorn hit the old oak and it said ow. Out loud. Now it has demands.
            new Chain
            {
                Key = "oak", RewardSkill = Skill.Woodcutting, Grand = true,
                Steps = new[]
                {
                    Gather(Skill.Woodcutting, 200),
                    Answer(3, 0),
                    Deliver("Glowbark Logs", 25),
                    Deliver("Resin", 40),
                    Deliver("Ironbark Logs", 12),
                    Gather(Skill.Woodcutting, 500),
                    Deliver("Dragonwood Logs", 6),
                },
            },

            // A food critic has come to the tavern, and the barkeep is sweating.
            new Chain
            {
                Key = "critic", RewardSkill = Skill.Cooking,
                Steps = new[]
                {
                    Cook(40),
                    Deliver("Bread", 25),
                    Answer(3, 3),
                    Deliver("Salmon", 10),
                    Cook(150),
                    Deliver("Roasted Chicken", 6),
                    Deliver("Apple Pie", 4),
                },
            },

            // The alchemist has had hiccups for nine days and can cure anything but that.
            new Chain
            {
                Key = "hiccup", RewardSkill = Skill.Alchemy,
                Steps = new[]
                {
                    Brew(15),
                    Deliver("Yarrow", 30),
                    Deliver("Lavender", 12),
                    Answer(3, 2),
                    Kill(120),
                    Brew(50),
                    Deliver("Chamomile", 8),
                },
            },

            // A very tall knight in a very long coat orders armor. He is three goblins. Nobody says so.
            new Chain
            {
                Key = "tallknight", RewardSkill = Skill.Crafting,
                Steps = new[]
                {
                    Craft(10),
                    Deliver("Iron Ore", 80),
                    Deliver("Bronze Bar", 30),
                    Answer(3, 0),
                    Kill(200),
                    Craft(40),
                    Deliver("Steel Bar", 25),
                },
            },

            // The kennel master teaches taming (battle pets); it ends with an egg that growls.
            new Chain
            {
                Key = "kennel", RewardSkill = Skill.Taming, RewardItem = "Wolf Pup Egg",
                Steps = new[]
                {
                    Tame(1),
                    Exp(Skill.Taming, 0.5, Kill(100)),
                    Deliver("Raw Shrimp", 30),
                    Answer(3, 3),
                    Tame(3),
                    Kill(200),
                    Exp(Skill.Taming, 1.0, Kill(300)),
                },
            },

            // A sack of mail washed up, forty years late, with a letter for every island. (After the shipwright.)
            new Chain
            {
                Key = "postman", Requires = "shipwright", RewardSkill = Skill.Sailing,
                Steps = new[]
                {
                    Visit("Away"),
                    Visit("Ironhill"),
                    Answer(3, 1),
                    Visit("Kyo"),
                    Kill(120),
                    Visit("Heim"),
                    Visit("Atria"),
                    Visit("Eldara"),
                },
            },

            // The three innkeepers of the tower's towns each pour the best drink in the tower. Someone has to judge.
            // No town gives it (it is begun anywhere); its talk steps are done in the towns, so it needs a stream that
            // has climbed to Galewharf.
            new Chain
            {
                Key = "taster", RewardSkill = Skill.Strength, Grand = true,
                Steps = new[]
                {
                    Talk("mossbeard"),
                    Deliver("Mushroom", 25),
                    TowerKill(null, 150),
                    Talk("gunnhild"),
                    TowerKill("frost-raider", 50),
                    Talk("hob"),
                    TowerKill("sky-pirate", 60),
                    Answer(3, 0),
                    Talk("mossbeard"),
                },
            },

            // A bard wants to write a ballad about you, and needs material. Lots of it.
            new Chain
            {
                Key = "ballad", RewardSkill = Skill.Attack, Grand = true,
                Steps = new[]
                {
                    Kill(100),
                    Raid(1),
                    Answer(3, 0),
                    Dungeon(2),
                    Kill(400),
                    Raid(5),
                    Dungeon(5),
                },
            },

            // A magpie stole the jeweler's ring and trades it back: shiny for shinier (the raw gems mining drops).
            new Chain
            {
                Key = "magpie", RewardSkill = Skill.Gathering,
                Steps = new[]
                {
                    Deliver("Sapphire", 5),
                    Deliver("Emerald", 5),
                    Answer(3, 2),
                    Deliver("Ruby", 5),
                    Gather(Skill.Gathering, 200),
                    Deliver("Topaz", 4),
                    Deliver("Diamond", 2),
                },
            },

            // Halloween: something stirs in the pumpkin patch.
            new Chain
            {
                Key = "pumpkin", Event = "halloween", RewardSkill = Skill.Farming,
                Steps = new[]
                {
                    Gather(Skill.Farming, 60),
                    Kill(66),
                    Answer(3, 1),
                    Deliver("Mushroom", 13),
                    Visit("Ironhill"),
                },
            },

            // The winter festival (the game's docs/winter-festival-design.md, 2026-12-05): a storm knocked a sleigh out of the
            // sky; mend it, find its reindeer calf (asleep in the tavern all along) and get the presents back from the
            // thieves in tiny hats. Gives the Reindeer Calf, and the mended sleigh to the village.
            new Chain
            {
                Key = "sleigh", Event = "christmas", RewardSkill = Skill.Woodcutting, RewardItem = "Reindeer Calf",
                Steps = new[]
                {
                    Gather(Skill.Woodcutting, 80),
                    Visit("Heim"),
                    Cook(25),
                    Answer(3, 2),
                    Kill(50),
                    Visit("Home"),
                },
            },

            // What is new in v0.9.8 (the owner, 2026-12-01: a few more quests): the barkeep sends a regular to close a
            // gate, put a break back and see a tower guardian fall, and asks about the fellow with a sword in each hand
            // (dual wielding has no step of its own). It gives a Tower Boss Scroll, which calls every beaten boss back.
            new Chain
            {
                Key = "whatsnew", RewardSkill = Skill.Slayer, RewardItem = RavenNest.Combat.TowerRepeat.ScrollName,
                Steps = new[]
                {
                    Dungeon(1),
                    Raid(1),
                    TowerClear(1),
                    Answer(3, 3),
                },
            },
        };

        /// <summary>Whether a chain gives this item: those are given soulbound, one per character that finished it.</summary>
        public static bool IsReward(string itemName) =>
            !string.IsNullOrEmpty(itemName) && All.Any(c => GameData.IsItemName(c.RewardItem ?? "", itemName)
                || (c.RewardItems != null && c.RewardItems.Any(r => GameData.IsItemName(r, itemName))));

        public static Chain Get(string key) => All.FirstOrDefault(c => c.Key == key);

        private static Step Deliver(string item, long amount) => new Step { Objective = QuestManager.Deliver, Target = item, Amount = amount };
        private static Step Visit(string island) => new Step { Objective = QuestManager.Visit, Target = island };
        private static Step Answer(int options, int correct) => new Step { Objective = QuestManager.Answer, Options = options, Correct = correct };
        private static Step Gather(Skill skill, long amount) => new Step { Objective = QuestManager.Gather, Skill = (int)skill, Amount = amount };
        private static Step TowerKill(string kind, long amount) => new Step { Objective = QuestManager.TowerKill, Target = kind, Amount = amount };
        private static Step TowerClear(long amount) => new Step { Objective = QuestManager.TowerClear, Amount = amount };
        private static Step Talk(string npc) => new Step { Objective = QuestManager.Talk, Target = npc };
        private static Step Kill(long amount) => new Step { Objective = QuestManager.Kill, Amount = amount };
        private static Step Raid(long amount) => new Step { Objective = QuestManager.Raid, Amount = amount };
        private static Step Dungeon(long amount) => new Step { Objective = QuestManager.Dungeon, Amount = amount };
        private static Step Craft(long amount) => new Step { Objective = QuestManager.Craft, Skill = (int)Skill.Crafting, Amount = amount };
        private static Step Cook(long amount) => new Step { Objective = QuestManager.Cook, Skill = (int)Skill.Cooking, Amount = amount };
        private static Step Brew(long amount) => new Step { Objective = QuestManager.Brew, Amount = amount };
        private static Step Tame(long amount) => new Step { Objective = QuestManager.Tame, Amount = amount };

        /// <summary>Experience in a skill, as a share of its next level; <paramref name="orElse"/> when the skill is at the highest level.</summary>
        private static Step Exp(Skill skill, double shareOfLevel, Step orElse) =>
            new Step { Objective = QuestManager.Exp, Skill = (int)skill, Share = shareOfLevel, Else = orElse };
    }
}
