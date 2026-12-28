using System;
using System.Collections.Generic;

namespace RavenNest.Combat
{
    /// <summary>
    ///     The tower (the game's docs/tower-design.md and docs/tower-worlds-proposal.md section 12): a climb that a
    ///     stream makes together. What players see: the tower has floors, each floor a world with its own town, biome
    ///     and element, and each floor has parts. Every part has objectives (defeat its monsters, gather, find hidden
    ///     things) and a guardian: a mini boss, or on the floor's last part the floor boss, which opens the next floor.
    ///     The names in this code are older than those words: a <see cref="TowerBand"/> is a floor, a
    ///     <see cref="TowerFloorDefinition"/> is one part, and its <see cref="TowerFloorDefinition.Number"/> is the
    ///     part's step, counted from 1 through every floor (what the server stores: StreamTower.Floor, TowerClear.Floor).
    ///     The mapping between steps and floors with parts is here (<see cref="FloorOf"/>, <see cref="PartOf"/>,
    ///     <see cref="StepOf"/>, <see cref="Label"/>), and nothing may assume a number of floors or parts in a floor.
    ///     Shared by the server (progress, rewards), the game (the part's enemies and boss, the objectives' text) and
    ///     the simulator (tuning the bosses and the scaling). Three floors of ten parts so far; more keep coming.
    /// </summary>
    public static class Tower
    {
        /// <summary>Seconds players have to join a boss attempt after it is called.</summary>
        public const int BossCountdownSeconds = 60;

        /// <summary>A boss attempt ends after this many seconds if the boss still stands.</summary>
        public const int BossTimeLimitSeconds = 600;

        /// <summary>Seconds after a lost attempt before the next can start: time to regroup.</summary>
        public const int BossRetrySeconds = 120;

        /// <summary>How far players see the floor's enemies come back after they fall, in seconds.</summary>
        public const int EnemyRespawnSeconds = 20;

        /// <summary>
        ///     A boss's Health levels per level, per player of the floor's group size, before its own
        ///     <see cref="TowerBoss.HealthPool"/> share; tuned with the simulator's "tower" (docs/tower-design.md).
        /// </summary>
        public static double BossPool = 15;

        public static IReadOnlyList<TowerBand> Bands => bands;
        public static IReadOnlyList<TowerTownDefinition> Towns => towns;

        public static TowerTownDefinition Town(string key)
        {
            foreach (var t in towns) if (string.Equals(t.Key, key, StringComparison.OrdinalIgnoreCase)) return t;
            return null;
        }

        /// <summary>The town a stream can visit: the one of the floor its current step is on.</summary>
        public static TowerTownDefinition TownFor(int floor)
        {
            var band = BandOf(Math.Max(1, Math.Min(floor, TopFloor)));
            foreach (var t in towns) if (band != null && t.Band == band.Number) return t;
            return towns.Count > 0 ? towns[0] : null;
        }

        /// <summary>
        ///     The highest floor the website may show (Zerratar 2026-11-07: no spoilers): the highest any stream has
        ///     reached, the floor after the highest cleared one. <paramref name="highestCleared"/> is the world's.
        /// </summary>
        public static int Revealed(int highestCleared) => Math.Max(1, Math.Min(TopFloor, highestCleared + 1));

        private static readonly List<TowerTownDefinition> towns = new List<TowerTownDefinition>
        {
            new TowerTownDefinition
            {
                Key = "mossgate", Name = "Mossgate", Band = 1, Layout = "Tower_Mossgate",
                Description = "A mossy hamlet at the tower's foot, where climbers rest, trade rumors and lose their bunnies.",
                People = new[]
                {
                    new TowerNpc { Key = "elm", Name = "Warden Elm", Role = "Keeper of the tower gate", Chain = "warden" },
                    new TowerNpc { Key = "bramble", Name = "Bramble", Role = "Herbalist", Chain = "bramble" },
                    new TowerNpc { Key = "pip", Name = "Pip", Role = "A boy who lost his bunny", Chain = "nibbles" },
                    new TowerNpc { Key = "mossbeard", Name = "Old Mossbeard", Role = "Innkeeper of the Sleepy Stump" },
                    // a tribute to Madgarou, who has helped the community for years (2026-12-03)
                    new TowerNpc { Key = "madgarou", Name = "Old Madgarou", Role = "Keeper of the lamps, here longer than the tower", Chain = "lamplight" },
                },
            },
            new TowerTownDefinition
            {
                Key = "rimeholt", Name = "Rimeholt", Band = 2, Layout = "Tower_Rimeholt",
                Description = "A snowed-in hamlet on a ledge of the tower, kept alive by one forge, one mead hall and a lot of stubbornness.",
                People = new[]
                {
                    new TowerNpc { Key = "hilda", Name = "Hilda Embersmith", Role = "The smith who keeps the forge lit", Chain = "embers" },
                    new TowerNpc { Key = "tove", Name = "Old Tove", Role = "An ice fisher with a frozen beard", Chain = "tove" },
                    new TowerNpc { Key = "ylva", Name = "Ylva", Role = "A girl whose duck flew up the tower", Chain = "duck" },
                    new TowerNpc { Key = "gunnhild", Name = "Big Gunnhild", Role = "Keeper of the Thawing Mead hall" },
                    // a tribute to Lenszel, who has done so much for the community (2026-12-03)
                    new TowerNpc { Key = "lenszel", Name = "Lenszel", Role = "Looks after every newcomer who makes it up the ledge", Chain = "welcome" },
                },
            },
            new TowerTownDefinition
            {
                Key = "galewharf", Name = "Galewharf", Band = 3, Layout = "Tower_Galewharf",
                Description = "A harbor on the clouds where sky sailors moor their ships, mend their sails and swear at the weather.",
                People = new[]
                {
                    new TowerNpc { Key = "brisa", Name = "Captain Brisa Windlass", Role = "Harbormaster of the cloud docks", Chain = "windlass" },
                    new TowerNpc { Key = "volt", Name = "Tinker Volt", Role = "An inventor who bottles lightning", Chain = "bottled" },
                    new TowerNpc { Key = "tessa", Name = "Tessa", Role = "A shepherd girl whose sheep floated away", Chain = "woolly" },
                    new TowerNpc { Key = "hob", Name = "Skipper Hob", Role = "Keeper of the Crow's Nest inn" },
                    // tributes to Trip (TripTheFirst), of the early team, and Menidalf, a long-time patron (2026-12-03)
                    new TowerNpc { Key = "trip", Name = "Trip the First", Role = "An explorer who has been everywhere and tripped over most of it", Chain = "voyage" },
                    new TowerNpc { Key = "menidalf", Name = "Menidalf the Wandering", Role = "A wizard who swears he was only passing through, again" },
                },
            },
            new TowerTownDefinition
            {
                Key = "lingerwick", Name = "Lingerwick", Band = 4, Layout = "Tower_Lingerwick",
                Description = "A quarter inside the citadel's walls whose shopkeepers died centuries ago and never closed. The prices have not changed either.",
                People = new[]
                {
                    new TowerNpc { Key = "morrow", Name = "Mayor Morrow", Role = "Mayor of the quarter, dead two hundred years and still in office", Chain = "mayor" },
                    new TowerNpc { Key = "wick", Name = "Wick", Role = "Lamplighter of the ghostfire lanterns", Chain = "lanterns" },
                    new TowerNpc { Key = "dot", Name = "Little Dot", Role = "A ghost girl whose cat is still alive", Chain = "mittens" },
                    new TowerNpc { Key = "barnaby", Name = "Barnaby Stillwater", Role = "Keeper of the Last Rest inn" },
                    // a tribute to DustyDave961 (DumbDave961), who kept the wiki going for years (2026-12-03)
                    new TowerNpc { Key = "dave", Name = "Dusty Dave", Role = "Archivist of everything, whether it happened or not", Chain = "archive" },
                },
            },
            new TowerTownDefinition
            {
                Key = "bellowsend", Name = "Bellowsend", Band = 5, Layout = "Tower_Bellowsend",
                Description = "A dwarven town in a cavern of the fire mountain, warm as a bread oven. The bellows never stop, and neither do the arguments about who left them on.",
                People = new[]
                {
                    new TowerNpc { Key = "borin", Name = "Forgemaster Borin", Role = "Master of the great forge, sixty years into one ring", Chain = "masterwork" },
                    new TowerNpc { Key = "dagny", Name = "Dagny Cogsworth", Role = "Tinker, maker of the clockwork sentries (all sales final)", Chain = "recall" },
                    new TowerNpc { Key = "nugget", Name = "Nugget", Role = "A young dwarf whose pet rock has run away", Chain = "pebble" },
                    new TowerNpc { Key = "magda", Name = "Magda Kettleblack", Role = "Keeper of the Molten Mug inn" },
                    // a tribute to cyberjoel, a long-time patron (2026-12-03)
                    new TowerNpc { Key = "cyberjoel", Name = "Cyber Joel", Role = "A clockwork tinkerer; half the gears in town are his" },
                },
            },
            new TowerTownDefinition
            {
                Key = "mistwillow", Name = "Mistwillow", Band = 6, Layout = "Tower_Mistwillow",
                Description = "A hot spring village at the castle's foot. The steam is free, the tea is not, and nobody has paid the shogun's taxes in a hundred years.",
                People = new[]
                {
                    new TowerNpc { Key = "daigo", Name = "Gatekeeper Daigo", Role = "Keeper of the castle gate for forty years, from the outside", Chain = "gatepass" },
                    new TowerNpc { Key = "oolong", Name = "Tea Master Oolong", Role = "Master of the tea house, at peace with everything but rabbits", Chain = "teatime" },
                    new TowerNpc { Key = "mochi", Name = "Mochi", Role = "A rice cake seller's granddaughter whose lucky cat has walked off", Chain = "luckycat" },
                    new TowerNpc { Key = "sumire", Name = "Madam Sumire", Role = "Keeper of the Sleeping Carp bathhouse" },
                    // RavenMMO, who has helped more than words can say, and is not a cow (2026-12-03)
                    new TowerNpc { Key = "judge", Name = "RavenMMO, the Retired Judge", Role = "A retired judge who would like everyone to know he is not a cow", Chain = "notacow" },
                },
            },
            new TowerTownDefinition
            {
                Key = "glimmerroot", Name = "Glimmerroot", Band = 7, Layout = "Tower_Glimmerroot",
                Description = "A village in the roots of the great trees, where the fallen stars come down. The villagers sweep them up every morning and sell them as night lights.",
                People = new[]
                {
                    new TowerNpc { Key = "lirael", Name = "Warden Lirael", Role = "The one warden of the court who stayed warm, locked out of her own city", Chain = "silvergate" },
                    new TowerNpc { Key = "tobias", Name = "Tobias Sweep", Role = "Sweeper of fallen stars, and of the wishes stuck to them", Chain = "wishes" },
                    new TowerNpc { Key = "wren", Name = "Wren", Role = "A girl who adopts every little star that falls, and has lost the smallest", Chain = "starling" },
                    new TowerNpc { Key = "hollyhock", Name = "Mother Hollyhock", Role = "Keeper of the Lantern Root inn" },
                },
            },
            new TowerTownDefinition
            {
                Key = "saltlantern", Name = "Saltlantern", Band = 8, Layout = "Tower_Saltlantern",
                Description = "A village round a lighthouse on the floor of a sea that went away. The houses are upturned boats, the lamp is lit every night, and nobody talks about the fish.",
                People = new[]
                {
                    new TowerNpc { Key = "maren", Name = "Keeper Maren", Role = "Keeper of the lighthouse, who has lit the lamp every night in case the sea comes back", Chain = "lastlight" },
                    new TowerNpc { Key = "haddock", Name = "Old Haddock", Role = "A fishmonger who has not had fresh fish since the tide went out, and will not talk about it", Chain = "freshfish" },
                    new TowerNpc { Key = "pearl", Name = "Little Pearl", Role = "A girl who writes to the sea, and the sea has started to answer", Chain = "bottlepost" },
                    new TowerNpc { Key = "bess", Name = "Bess Barnacle", Role = "Keeper of the Dry Anchor inn" },
                },
            },
            new TowerTownDefinition
            {
                Key = "longnoon", Name = "Longnoon", Band = 9, Layout = "Tower_Longnoon",
                Description = "A town of awnings and hammocks under a sun that has not moved in a thousand years. Nobody has slept since. Everybody is fine. Everybody says so, a little too quickly.",
                People = new[]
                {
                    new TowerNpc { Key = "titus", Name = "Titus Gnomon", Role = "Maker of sundials, all of them correct, all of them the same", Chain = "longshadow" },
                    new TowerNpc { Key = "nona", Name = "Nona Umbra", Role = "Keeper of the Drawn Curtain inn, which rents out darkness by the hour", Chain = "darkestroom" },
                    new TowerNpc { Key = "lucilla", Name = "Lucilla", Role = "A lamp seller who has never had a customer", Chain = "firstlamp" },
                    new TowerNpc { Key = "vesper", Name = "Vesper", Role = "The night watchman, off duty for a thousand years" },
                },
            },
        };
        public static IReadOnlyList<TowerFloorDefinition> Floors => floors;

        /// <summary>The highest floor that exists so far.</summary>
        public static int TopFloor => floors.Count;

        /// <summary>The floor's definition, or null when it does not exist (yet).</summary>
        public static TowerFloorDefinition Get(int floor) => floor >= 1 && floor <= floors.Count ? floors[floor - 1] : null;

        public static TowerBand BandOf(int floor)
        {
            foreach (var band in bands) if (floor >= band.FirstFloor && floor <= band.LastFloor) return band;
            return null;
        }

        // ---- Floors and parts: what players see (docs/tower-worlds-proposal.md section 12) -------------------------
        // A step is a part's number counted through the whole tower (1, 2, 3...); the server keeps steps. A floor is a
        // band; its parts are the band's steps. Every caller asks here, so floors may have any number of parts.

        /// <summary>How many floors exist so far.</summary>
        public static int FloorCount => bands.Count;

        /// <summary>The floor (a world with its town) by its number, or null.</summary>
        public static TowerBand FloorInfo(int floor)
        {
            foreach (var band in bands) if (band.Number == floor) return band;
            return null;
        }

        /// <summary>The floor a step is on, 0 when the step does not exist.</summary>
        public static int FloorOf(int step) => BandOf(step)?.Number ?? 0;

        /// <summary>The part of its floor a step is (1 is the floor's first), 0 when the step does not exist.</summary>
        public static int PartOf(int step)
        {
            var band = BandOf(step);
            return band != null ? step - band.FirstFloor + 1 : 0;
        }

        /// <summary>How many parts a floor has, 0 when the floor does not exist.</summary>
        public static int PartsIn(int floor) => FloorInfo(floor)?.Parts ?? 0;

        /// <summary>The step of a floor's part, 0 when there is no such part.</summary>
        public static int StepOf(int floor, int part)
        {
            var band = FloorInfo(floor);
            return band != null && part >= 1 && part <= band.Parts ? band.FirstFloor + part - 1 : 0;
        }

        /// <summary>The step of a floor's first and last part (the last is the floor boss's), 0 when the floor does not exist.</summary>
        public static int FirstStep(int floor) => FloorInfo(floor)?.FirstFloor ?? 0;
        public static int LastStep(int floor) => FloorInfo(floor)?.LastFloor ?? 0;

        /// <summary>The guardian of this step is its floor's boss (the last part); every other part's is a mini boss.</summary>
        public static bool IsFloorBoss(int step)
        {
            var band = BandOf(step);
            return band != null && step == band.LastFloor;
        }

        /// <summary>
        ///     The latest part of a floor a stream on <paramref name="streamStep"/> has reached, as a step: the stream's
        ///     own part on its own floor, the last part of a floor below it, 0 for a floor above it.
        /// </summary>
        public static int LatestStep(int floor, int streamStep)
        {
            var band = FloorInfo(floor);
            if (band == null || streamStep < band.FirstFloor) return 0;
            return Math.Min(streamStep, band.LastFloor);
        }

        /// <summary>Floors whose boss has fallen once every step up to <paramref name="clearedStep"/> is cleared.</summary>
        public static int FloorsCleared(int clearedStep)
        {
            var count = 0;
            foreach (var band in bands) if (clearedStep >= band.LastFloor) count++;
            return count;
        }

        /// <summary>"Floor 2, part 4": a step in the players' words (for a step past the top: the top's).</summary>
        public static string Label(int step)
        {
            var band = BandOf(Math.Max(1, Math.Min(step, TopFloor)));
            if (band == null) return "";
            var s = Math.Max(band.FirstFloor, Math.Min(step, band.LastFloor));
            return "Floor " + band.Number + ", part " + (s - band.FirstFloor + 1);
        }

        /// <summary>"2-4": a step the short way, as chat takes it (!tower 2-4).</summary>
        public static string Short(int step)
        {
            var band = BandOf(step);
            return band != null ? band.Number + "-" + (step - band.FirstFloor + 1) : "";
        }

        /// <summary>
        ///     What a player typed after !tower as a place: "2-4", "2 4", "floor 2 part 4", "floor 2" (part 0: the floor
        ///     as a whole), "part 4" or "4" alone (floor 0: the floor the group is on). False when it is none of these.
        /// </summary>
        public static bool TryParsePlace(string text, out int floor, out int part)
        {
            floor = 0; part = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;
            var words = text.Trim().ToLowerInvariant().Split(new[] { ' ', '-', ',', '.', ':', '/' }, StringSplitOptions.RemoveEmptyEntries);
            var numbers = new List<int>();
            var sawFloor = false; var sawPart = false; var partFirst = false;
            foreach (var w in words)
            {
                if (w == "floor" || w == "f") { sawFloor = true; continue; }
                if (w == "part" || w == "p") { if (!sawFloor && numbers.Count == 0) partFirst = true; sawPart = true; continue; }
                if (!int.TryParse(w, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var n)) return false;
                numbers.Add(n);
            }
            if (numbers.Count == 0 || numbers.Count > 2) return false;
            if (numbers.Count == 2)
            {
                // "part 4 floor 2" is the only order with the part first
                if (partFirst && sawFloor) { part = numbers[0]; floor = numbers[1]; }
                else { floor = numbers[0]; part = numbers[1]; }
                return floor > 0 && part > 0;
            }
            if (sawFloor && !sawPart) floor = numbers[0];
            else part = numbers[0];
            return numbers[0] > 0;
        }

        /// <summary>
        ///     Level sync (Zerratar 2026-11-08): on a floor nobody fights above the floor's level plus this share, so a
        ///     fixed boss stays a climb for a stream of any size and level. Gear, skill trees and gems still count.
        /// </summary>
        public static double SyncMargin = 1.1;

        /// <summary>The highest level a skill counts at on a floor.</summary>
        public static int SyncLevel(int floor) => (int)Math.Ceiling(Level(floor) * SyncMargin);

        // the best gear wearable at a level (the simulator's "gearcaps all", from its item list of 2026-11-07): level,
        // melee power, melee accuracy, ranged power, ranged accuracy, magic power, magic accuracy, armour. Every level
        // where the best gear changes (2026-11-27): the table had rows at 200, 300 and 500 only, so a player synced to
        // 280 to 299 counted as wearing level 200 gear and one synced to 340 to 499 as wearing level 280 gear, though
        // the Ancient (340) and Atlarus (400) sets are there. Floor 3 at its levels of 265 to 400 fell in that gap.
        // The 450 row (2026-12-01, with floor 4) is the Dreadforged pieces: the battleaxe, the staff and the shield over
        // Atlarus (no Dreadforged bow, so ranged stays). Floor 4's first three parts sync to 457 to 489, and without
        // the row their players counted as wearing level 400 gear against monsters of 415 to 445.
        private static readonly int[,] GearSteps =
        {
            { 1, 118, 113, 92, 77, 92, 77, 100 },
            { 10, 118, 113, 100, 85, 100, 85, 134 },
            { 20, 118, 113, 100, 91, 100, 91, 166 },
            { 30, 118, 113, 109, 94, 109, 94, 179 },
            { 40, 144, 139, 109, 94, 109, 94, 179 },
            { 50, 144, 139, 122, 107, 122, 107, 239 },
            { 60, 144, 139, 128, 123, 122, 107, 239 },
            { 70, 150, 129, 148, 133, 148, 133, 328 },
            { 80, 163, 158, 148, 133, 148, 133, 328 },
            { 90, 163, 158, 162, 147, 162, 147, 392 },
            { 120, 185, 180, 180, 165, 180, 165, 572 },
            { 150, 211, 186, 206, 191, 206, 191, 653 },
            { 200, 246, 216, 238, 223, 238, 223, 743 },
            { 280, 289, 253, 278, 263, 278, 263, 843 },
            { 340, 348, 288, 328, 313, 328, 313, 955 },
            { 400, 416, 342, 390, 375, 390, 375, 1080 },
            { 450, 502, 411, 390, 375, 468, 453, 1125 },
            { 500, 587, 479, 546, 531, 546, 531, 1600 },
            { 525, 613, 499, 569, 554, 569, 554, 1678 },
            { 550, 638, 520, 592, 577, 592, 577, 1755 },
            { 600, 651, 530, 604, 589, 604, 589, 1795 },
            { 650, 664, 540, 616, 601, 616, 601, 1833 },
            { 700, 690, 561, 639, 624, 639, 624, 1912 },
            { 750, 716, 581, 663, 648, 663, 648, 1991 },
            { 800, 741, 602, 686, 671, 686, 671, 2067 },
            { 825, 767, 622, 709, 694, 709, 694, 2146 },
            { 850, 793, 643, 733, 718, 733, 718, 2225 },
            { 875, 824, 668, 761, 746, 761, 746, 2319 },
            { 900, 855, 692, 789, 774, 789, 774, 2413 },
            { 950, 885, 717, 817, 802, 817, 802, 2505 },
            { 999, 927, 750, 854, 839, 854, 839, 2631 },
        };

        /// <summary>What the rest of the kit (not the weapon) gives of the melee columns, the same in every row of <see cref="GearSteps"/>.</summary>
        private const int OtherMeleePower = 73, OtherMeleeAim = 68;

        /// <summary>
        ///     Level sync for gear: on a floor, power, accuracy and armour count up to the best gear wearable at the floor's
        ///     sync level, so gear above it gives nothing more there; gear below it counts as it is, and every other gear stat
        ///     (crits, elements, attack speed, enchantments) counts in full. The melee row is a two-hander's: a dual
        ///     wielder (<see cref="CombatSheet.OffHandShare"/>) counts up to what two one-handed weapons of that level
        ///     give (<see cref="DualWield.SyncedPower"/>), so its blows stay lighter than a two-hander's when synced too.
        ///     Daggers (<see cref="CombatSheet.Daggers"/>) scale the weapon part of the power again
        ///     (<see cref="Daggers.SyncScale"/>): they keep their speed, so they may not keep a sword's power.
        /// </summary>
        public static void CapGear(CombatSheet sheet, int level)
        {
            if (sheet == null || level <= 0) return;
            var row = 0;
            for (var i = 0; i < GearSteps.GetLength(0); ++i) if (GearSteps[i, 0] <= level) row = i;
            var meleePower = GearSteps[row, 1];
            var meleeAim = GearSteps[row, 2];
            var weaponShare = sheet.OffHandShare > 0 ? DualWield.SyncedPower(sheet.OffHandShare) : 1.0;
            weaponShare *= Daggers.SyncScale(sheet.Daggers);
            if (weaponShare != 1.0) meleePower = OtherMeleePower + (int)Math.Round((meleePower - OtherMeleePower) * weaponShare);
            if (sheet.OffHandShare > 0) meleeAim = OtherMeleeAim + (int)Math.Round((meleeAim - OtherMeleeAim) * DualWield.SyncedAim(sheet.OffHandShare));
            sheet.Melee.Power = Math.Min(sheet.Melee.Power, meleePower);
            sheet.Melee.Accuracy = Math.Min(sheet.Melee.Accuracy, meleeAim);
            sheet.Ranged.Power = Math.Min(sheet.Ranged.Power, GearSteps[row, 3]);
            sheet.Ranged.Accuracy = Math.Min(sheet.Ranged.Accuracy, GearSteps[row, 4]);
            sheet.Magic.Power = Math.Min(sheet.Magic.Power, GearSteps[row, 5]);
            sheet.Magic.Accuracy = Math.Min(sheet.Magic.Accuracy, GearSteps[row, 6]);
            sheet.Healing.Power = Math.Min(sheet.Healing.Power, GearSteps[row, 5]);
            sheet.Armor = Math.Min(sheet.Armor, GearSteps[row, 7]);
        }

        /// <summary>The most armour gear counts for at a sync level (the best-gear table).</summary>
        public static int MaxArmor(int level)
        {
            var row = 0;
            for (var i = 0; i < GearSteps.GetLength(0); ++i) if (GearSteps[i, 0] <= level) row = i;
            return GearSteps[row, 7];
        }

        /// <summary>
        ///     The health gear gives on a synced floor: armour's share is capped with the armour (a level 999 set's
        ///     two thousand would dwarf a level 20 pool); flat health from gear and gems stays.
        /// </summary>
        public static int SyncGearHealth(int gearHealth, int armorHealth, int level) =>
            Math.Max(0, gearHealth - armorHealth + Math.Min(armorHealth, CombatMath.ArmorHealth(MaxArmor(level))));

        /// <summary>Level sync on a floor: skill levels, the health pool and gear capped at the floor's sync level.</summary>
        public static void Sync(CombatSheet sheet, int floor, int gearHealth = 0)
        {
            var level = SyncLevel(floor);
            sheet.CapLevels(level, gearHealth);
            CapGear(sheet, level);
        }

        /// <summary>
        ///     The combat level a part is made for, by its step (the owner, 2026-11-26, from where today's characters
        ///     are: 42% under level 100, 20% at 100 to 249, 8% at 250 to 399): floor 1's parts at levels 10 to 100 (ten a
        ///     part), floor 2's at 115 to 250 and floor 3's at 265 to 400 (fifteen a part), then a curve that flattens
        ///     toward 999 around floor 10 (steps 91 to 100 are 982 to 999), so floors added later follow it without
        ///     anyone changing numbers. A stream has to level up before the higher floors. 999 from step 100 on: going
        ///     past it is a later design.
        /// </summary>
        public static int Level(int floor)
        {
            if (floor <= FirstCurveStep) return Math.Max(1, floor * 10);
            if (floor <= SteepUntilStep) return LevelAtFirstCurve + 15 * (floor - FirstCurveStep);
            if (floor >= TopLevelStep) return MaxLevel;
            // from 400 at step 30 to 999 at step 100, rising fifteen a step at first (as floors 2 and 3) and flat at the top
            var left = (TopLevelStep - floor) / (double)(TopLevelStep - SteepUntilStep);
            return (int)Math.Round(MaxLevel - (MaxLevel - LevelAtSteepEnd) * Math.Pow(left, CurveBend));
        }

        /// <summary>The last step at ten levels a part (floor 1's last part, level 100).</summary>
        private const int FirstCurveStep = 10;
        private const int LevelAtFirstCurve = 100;
        /// <summary>The last step at fifteen levels a part (floor 3's last part, level 400).</summary>
        private const int SteepUntilStep = 30;
        private const int LevelAtSteepEnd = 400;
        /// <summary>The step the curve reaches the level cap (floor 10's last part).</summary>
        private const int TopLevelStep = 100;
        private const int MaxLevel = 999;
        /// <summary>How the curve bends: 1.75 makes it rise fifteen a step where it starts, as the steps before it.</summary>
        private const double CurveBend = 1.75;

        /// <summary>
        ///     More experience a floor gives on its parts (the owner, 2026-11-26): 5% a floor, with no cap ("they wont
        ///     reach +50% until floor 10"). For combat skills and Healing, on everything earned on a part of the floor (the
        ///     climb's or a cleared one: kills, heals and the island's top-up); never in a town. The game applies it.
        /// </summary>
        public const double ExpPerFloor = 0.05;

        /// <summary>The share more experience a floor's parts give: 0.05 on floor 1, 0.15 on floor 3, nothing below floor 1.</summary>
        public static double ExpBonus(int floor) => floor > 0 ? ExpPerFloor * floor : 0;

        // gear an enemy of a combat level has, fitted to today's island enemies (their definitions after the enemy gear
        // tuning: armour 70 + 2 per level, power 15 + 0.22, accuracy 12 + 0.18 per level)
        public static int ArmorAt(int level) => 70 + 2 * level;
        public static int PowerAt(int level) => 15 + (int)(0.22 * level);
        public static int AccuracyAt(int level) => 12 + (int)(0.18 * level);

        /// <summary>
        ///     One of the part's monsters under a fight's pressure (<see cref="TowerPressure"/>): its health by the
        ///     pressure, everything else as always. <paramref name="helper"/>: one a guardian called.
        /// </summary>
        public static EnemyDefinition Enemy(TowerFloorDefinition floor, TowerEnemy enemy, double pressure, bool helper = false)
        {
            var d = Enemy(floor, enemy);
            var scale = helper ? TowerPressure.HelperHealth(floor.Floor, pressure) : TowerPressure.MonsterHealth(floor.Floor, pressure);
            d.Health = TowerPressure.Scale(d.Health, scale);
            if (!helper) d.DamageScale *= MonsterBlows(floor.Floor);
            // a small group's mercy reaches the guardian's helpers too: they strike as softly as it does
            if (helper && pressure < 1) d.DamageScale = TowerPressure.BossBlows(floor.Floor, pressure);
            return d;
        }

        /// <summary>
        ///     The part's guardian under a fight's pressure: its health by the pressure and its blows a little; a full
        ///     group of fresh players (pressure 1) meets the fixed numbers, and never less.
        /// </summary>
        public static EnemyDefinition Boss(TowerFloorDefinition floor, double pressure)
        {
            var d = Boss(floor);
            d.Health = TowerPressure.Scale(d.Health, TowerPressure.BossHealth(floor.Floor, pressure));
            d.DamageScale = TowerPressure.BossBlows(floor.Floor, pressure);
            // since knocked out players come back (TowerRecovery): harder blows, and a floor boss that lasts; a
            // group smaller than the part's suggested one meets a share of both
            var share = TowerPressure.FuryShare(pressure * BossGroup(floor) / SuggestedGroup);
            d.DamageScale *= 1 + (TowerPressure.Fury(floor.Floor, floor.IsFloorBoss) * floor.Boss.Edge - 1) * share;
            if (floor.IsFloorBoss) d.Health = TowerPressure.Scale(d.Health, 1 + (TowerPressure.FloorBossPool - 1) * share);
            return d;
        }

        /// <summary>
        ///     How hard a part's monsters strike, as a share of an island enemy of their level (2026-11-30). Until then
        ///     half the tower's monster kinds never landed a blow (the game started each swing over before its blow when
        ///     the attack clip outlasted the attack interval: every humanoid on a 1.5 s clip), so the floors were played
        ///     and tuned with them harmless ("normal monsters barely touch a group", the v0.9.7 playtest). With every
        ///     monster striking, two level 1200+ players synced to floor 1, part 4 lost their whole pool a minute to one
        ///     Risen Soldier at a time and were knocked out three times in two minutes; at 40% they still averaged 40 to
        ///     50% health there. So every monster strikes now, softer: 30% on floor 1 (it stays relaxed), ten points
        ///     more a floor, 60% from floor 4. Guardians and their helpers keep theirs.
        /// </summary>
        public static double MonsterBlows(int floor) => floor <= 1 ? 0.3 : floor == 2 ? 0.4 : floor == 3 ? 0.5 : 0.6;

        /// <summary>One of the floor's monsters at the floor's level: its look and style from the game, its numbers from here.</summary>
        public static EnemyDefinition Enemy(TowerFloorDefinition floor, TowerEnemy enemy)
        {
            var band = BandOf(floor.Number);
            var level = Math.Max(1, floor.Level + enemy.LevelOffset);
            var d = new EnemyDefinition
            {
                Id = "tower-" + enemy.Id,
                Name = enemy.Name,
                Area = "Tower " + Short(floor.Number),
                Family = enemy.Family,
                Attack = level,
                Strength = level,
                Defense = level,
                Health = level,
                Ranged = enemy.Style == AttackStyle.Ranged ? level : 1,
                Magic = enemy.Style == AttackStyle.Magic ? level : 1,
                Power = PowerAt(level),
                Accuracy = AccuracyAt(level),
                Armor = ArmorAt(level),
                Style = enemy.Style,
                AttackInterval = enemy.AttackInterval,
            };
            if (band != null) band.Apply(d);
            return d;
        }

        /// <summary>
        ///     The part's guardian (a mini boss, or the floor boss on the floor's last part) for the suggested group:
        ///     fixed numbers for its part, so climbing is a real progression.
        /// </summary>
        public static EnemyDefinition Boss(TowerFloorDefinition floor)
        {
            var band = BandOf(floor.Number);
            var b = floor.Boss;
            var level = Math.Max(1, (int)Math.Round(floor.Level * b.LevelScale));
            var d = new EnemyDefinition
            {
                Id = "tower-boss-" + floor.Number,
                Name = b.Name,
                Area = "Tower " + Short(floor.Number),
                Family = b.Family,
                Attack = level,
                Strength = level,
                Defense = level,
                // the pool: its level times the floor's group size times the boss's share (Health is only a pool here)
                Health = Math.Max(10, (int)Math.Round(level * floor.GroupSize * b.HealthPool * BossPool)),
                Ranged = b.Style == AttackStyle.Ranged ? level : 1,
                Magic = b.Style == AttackStyle.Magic ? level : 1,
                Power = (int)Math.Round(PowerAt(level) * b.PowerScale),
                Accuracy = AccuracyAt(level),
                Armor = ArmorAt(level),
                Style = b.Style,
                AttackInterval = b.AttackInterval,
                IsBoss = true,
            };
            if (band != null) band.Apply(d);
            if (b.Element != Element.Physical)
            {
                d.Element = b.Element;
                d.ElementShare = b.ElementShare;
            }
            return d;
        }

        private static readonly List<TowerBand> bands = new List<TowerBand>
        {
            new TowerBand
            {
                Number = 1, FirstFloor = 1, LastFloor = 10,
                Name = "The Overgrown Halls",
                Biome = "forest",
                Description = "Roots have broken through the old stone. Beasts and goblins nest in the green, and everything bites with poison.",
                Element = Element.Poison, ElementShare = 0.3,
                Resistance = new ElementValues { Poison = 0.5, Fire = -0.25 },
                Town = "Mossgate",
                Sigil = "Verdant Sigil", Sigils = "Verdant Sigils", SigilAsker = "elm",
                SigilStory = "Warden Elm keeps the way up shut until the gates' rifts give back what they took: the sigils of the halls.",
            },
            new TowerBand
            {
                Number = 2, FirstFloor = 11, LastFloor = 20,
                Name = "The Frozen Vault",
                Biome = "ice",
                Description = "Above the halls the stone turns to ice. Raiders, wraiths and worse sleep in the cold, and every blow bites with frost.",
                Element = Element.Ice, ElementShare = 0.3,
                Resistance = new ElementValues { Ice = 0.5, Fire = -0.25, Lightning = -0.1 },
                Town = "Rimeholt",
                Sigil = "Rime Sigil", Sigils = "Rime Sigils", SigilAsker = "hilda",
                SigilStory = "Hilda Embersmith can only forge the key to the next door with sigils of cold iron, and the gates are full of them.",
            },
            new TowerBand
            {
                Number = 3, FirstFloor = 21, LastFloor = 30,
                Name = "The Storm Spire",
                Biome = "storm",
                Description = "Above the ice the tower breaks through the clouds. Sky pirates moor on the wind, drakes ride the storm, and every blow crackles with lightning.",
                Element = Element.Lightning, ElementShare = 0.3,
                Resistance = new ElementValues { Lightning = 0.5, Poison = -0.25, Ice = -0.1 },
                Town = "Galewharf",
                Sigil = "Storm Sigil", Sigils = "Storm Sigils", SigilAsker = "volt",
                SigilStory = "Tinker Volt bottles the storm to open the sky locks, and the gates leak storm sigils.",
            },
            new TowerBand
            {
                Number = 4, FirstFloor = 31, LastFloor = 40,
                Name = "The Dread Citadel",
                Biome = "citadel",
                Description = "Above the storm stands a fortress nobody has left in three hundred years. Its guards, its court and its king are all still at their posts, and every blow burns with green ghostfire.",
                Element = Element.Fire, ElementShare = 0.3,
                Resistance = new ElementValues { Fire = 0.5, Ice = -0.25, Lightning = -0.1 },
                Town = "Lingerwick",
                Sigil = "Hollow Sigil", Sigils = "Hollow Sigils", SigilAsker = "morrow",
                SigilStory = "Mayor Morrow cannot open the inner gates without the citadel's seals, and the king's court took them to their graves. The gates' rifts cough them up as hollow sigils.",
            },
            new TowerBand
            {
                Number = 5, FirstFloor = 41, LastFloor = 50,
                Name = "The Emberforge Deeps",
                Biome = "forge",
                Description = "Above the citadel the tower's stone turns black and warm. The dwarves built their greatest forge in the heart of a fire mountain, and then the forge woke up. Everything here burns.",
                // real fire, hotter than the citadel's ghostfire (0.3): resistance is worth wearing here, and nobody needs it
                Element = Element.Fire, ElementShare = 0.4,
                Resistance = new ElementValues { Fire = 0.6, Ice = -0.3 },
                Town = "Bellowsend",
                Sigil = "Ember Sigil", Sigils = "Ember Sigils", SigilAsker = "borin",
                SigilStory = "Forgemaster Borin cannot light the great furnace without the forge's old seals, and nobody remembers where they went. The gates' rifts spit them out red hot as ember sigils.",
            },
            new TowerBand
            {
                Number = 6, FirstFloor = 51, LastFloor = 60,
                Name = "The Moonblossom Keep",
                Biome = "castle",
                Description = "Above the forge the tower opens onto a castle under a moon that never sets. The cherry trees bloom all year, the shogun has not been seen in a century, and every blade in the place is poisoned.",
                // poison again, fifty parts after floor 1's: the shinobi's blades. Wood and paper: weak to fire, so the
                // forge's fire gear goes on working one floor up.
                Element = Element.Poison, ElementShare = 0.35,
                Resistance = new ElementValues { Poison = 0.5, Fire = -0.25, Lightning = -0.1 },
                Town = "Mistwillow",
                Sigil = "Moon Sigil", Sigils = "Moon Sigils", SigilAsker = "daigo",
                SigilStory = "Gatekeeper Daigo has the castle's gate and none of its seals: the shogun's court keeps them inside. The gates' rifts wash them up in the hot springs as moon sigils.",
            },
            new TowerBand
            {
                Number = 7, FirstFloor = 61, LastFloor = 70,
                Name = "The Starfall Court",
                Biome = "elven",
                Description = "Above the castle the tower climbs into trees as tall as mountains, where an elven court of white stone watches its stars fall one by one. The elves went cold when the first one fell, and every blow they strike bites with starlight.",
                // ice again, fifty parts after floor 2's: cold starlight. Elves of silver and glass are weak to
                // lightning, so floor 3's storm gear pays again, and a little to fire.
                Element = Element.Ice, ElementShare = 0.35,
                Resistance = new ElementValues { Ice = 0.5, Lightning = -0.25, Fire = -0.1 },
                Town = "Glimmerroot",
                Sigil = "Star Sigil", Sigils = "Star Sigils", SigilAsker = "lirael",
                SigilStory = "Warden Lirael cannot open the court's silver gate without its star seals, and the court threw them at the sky. The gates' rifts bring them back down as star sigils.",
            },
            new TowerBand
            {
                Number = 8, FirstFloor = 71, LastFloor = 80,
                Name = "The Sunken Fleet",
                Biome = "sea",
                Description = "Above the court lies the floor of a sea. The tide went out one night and forgot to come back, and now the whole sea hangs overhead like a ceiling. The crews never left their ships, and every blow they strike snaps like an eel.",
                // lightning again, fifty parts after floor 3's: eels, jellyfish and Saint Elmo's fire. Weak to poison, so
                // floor 6's gear pays again (barnacles hate it), and a little to ice.
                Element = Element.Lightning, ElementShare = 0.35,
                Resistance = new ElementValues { Lightning = 0.5, Poison = -0.25, Ice = -0.1 },
                Town = "Saltlantern",
                Sigil = "Tide Sigil", Sigils = "Tide Sigils", SigilAsker = "maren",
                SigilStory = "Keeper Maren's charts show the way through the maelstrom, but the tide took its marks with it when it left. The gates' rifts wash them back in as tide sigils.",
            },
            new TowerBand
            {
                Number = 9, FirstFloor = 81, LastFloor = 90,
                Name = "The Everlasting Noon",
                Biome = "noon",
                Description = "Above the sea there are only clouds, and on the clouds stands an empire of white marble. Its emperor stopped the sun a thousand years ago so his party would never end. The wine is warm, nobody has slept since, and everyone is very polite and very close to losing it.",
                // fire again, forty parts after floor 5's: a noon that has been burning for a thousand years. Weak to ice,
                // so floor 7's gear pays again, and a little to poison.
                Element = Element.Fire, ElementShare = 0.4,
                Resistance = new ElementValues { Fire = 0.5, Ice = -0.25, Poison = -0.1 },
                Town = "Longnoon",
                Sigil = "Sun Sigil", Sigils = "Sun Sigils", SigilAsker = "titus",
                SigilStory = "The emperor's gate only opens at the right hour, and there has been no hour but noon for a thousand years. Titus Gnomon can fool it with a dial of sun sigils, and the gates' rifts let them fall.",
            },
        };

        private static readonly List<TowerFloorDefinition> floors = BuildFloors();

        private static List<TowerFloorDefinition> BuildFloors()
        {
            // the first band's monsters (their looks are the game's enemies with the same model id)
            var bunny = new TowerEnemy { Id = "hall-bunny", Name = "Feral Bunny", Model = "home-bunny", Family = EnemyFamily.Beast, LevelOffset = -2, AttackInterval = 1.2 };
            var goblin = new TowerEnemy { Id = "hall-goblin", Name = "Moss Goblin", Model = "ravebridge-goblin", Family = EnemyFamily.Humanoid };
            var greenMetalon = new TowerEnemy { Id = "hall-metalon-green", Name = "Vine Metalon", Model = "home-metalon-green", Family = EnemyFamily.Insect, AttackInterval = 1.2 };
            var purpleMetalon = new TowerEnemy { Id = "hall-metalon-purple", Name = "Thorn Metalon", Model = "home-metalon-purple", Family = EnemyFamily.Insect, LevelOffset = 2, AttackInterval = 1.2 };
            var redMetalon = new TowerEnemy { Id = "hall-metalon-red", Name = "Blight Metalon", Model = "home-metalon-red", Family = EnemyFamily.Insect, LevelOffset = 4, AttackInterval = 1.3 };
            var skeleton = new TowerEnemy { Id = "hall-skeleton", Name = "Rootbound Skeleton", Model = "ravebridge-skeleton", Family = EnemyFamily.Undead };
            var cow = new TowerEnemy { Id = "hall-cow", Name = "Suspicious Cow", Model = "home-cow", Family = EnemyFamily.Beast, LevelOffset = -1, AttackInterval = 1.5 };
            // the undead of the Dark Fortress (2026-11-23, the game's docs/dark-fortress-design.md): Synty's POLYGON Dark
            // Fortress characters on the humanoid enemy animations, in the crypt and the marsh
            var risen = new TowerEnemy { Id = "crypt-risen", Name = "Risen Dead", Model = "df-undead", Family = EnemyFamily.Undead };
            var risenSoldier = new TowerEnemy { Id = "crypt-risen-soldier", Name = "Risen Soldier", Model = "df-undead-soldier", Family = EnemyFamily.Undead, LevelOffset = 1, AttackInterval = 1.1 };
            var corpse = new TowerEnemy { Id = "crypt-corpse", Name = "Shambling Corpse", Model = "df-corpse", Family = EnemyFamily.Undead, LevelOffset = -1, AttackInterval = 1.3 };
            var plague = new TowerEnemy { Id = "marsh-plague", Name = "Plague Walker", Model = "df-plague", Family = EnemyFamily.Undead, LevelOffset = 1, AttackInterval = 1.1 };
            var cryptWraith = new TowerEnemy { Id = "crypt-wraith", Name = "Crypt Wraith", Model = "df-wraith", Family = EnemyFamily.Spirit, Style = AttackStyle.Magic, LevelOffset = 1, AttackInterval = 1.4 };
            var graveKnight = new TowerEnemy { Id = "crypt-grave-knight", Name = "Grave Knight", Model = "df-grave-knight", Family = EnemyFamily.Undead, LevelOffset = 3, AttackInterval = 1.2 };
            // the fortress's living servants (round 2): elites a few levels above the floor
            var bogApothecary = new TowerEnemy { Id = "marsh-apothecary", Name = "Bog Apothecary", Model = "df-apothecary", Family = EnemyFamily.Humanoid, Style = AttackStyle.Magic, LevelOffset = 1, AttackInterval = 1.3 };
            var antlerReaver = new TowerEnemy { Id = "hall-antler-reaver", Name = "Antlered Reaver", Model = "df-barbarian", Family = EnemyFamily.Humanoid, LevelOffset = 2, AttackInterval = 1.1 };
            var fallenInquisitor = new TowerEnemy { Id = "crypt-fallen-inquisitor", Name = "Fallen Inquisitor", Model = "df-inquisitor", Family = EnemyFamily.Humanoid, Style = AttackStyle.Magic, LevelOffset = 3, AttackInterval = 1.3 };

            // The parts' objectives (docs/tower-worlds-proposal.md section 12): two kill objectives each, the simplest
            // case, and on a few parts of every floor a gather or a find that one of the floor's townspeople asks for
            // (after the boss in the call). The amounts set the pace (section 15, the owner 2026-11-26): five players
            // need about 20 minutes for a floor's first part and 30 for its last, 25 on average, at the kills a minute
            // bots made with packs on every spot (21 on floors 1 and 2, 23.5 on floor 3); on a gather part the kill
            // objectives take 80% of that and the gather amount is 120% of the kills made meanwhile.
            var list = new List<TowerFloorDefinition>
            {
                Part(1, "The Burrows", "Something has been digging under the first hall. A lot of somethings.",
                    new[] { bunny, goblin }, Defeat(bunny, 220), Defeat(goblin, 175),
                    new TowerBoss { Name = "Nibbles the Vicious", Model = "home-bunny", Scale = 4f, Family = EnemyFamily.Beast, Edge = 1.05, Line = "Run away! Run away!" }),
                Part(2, "Goblin Market", "The goblins trade in stolen boots and very old cheese.",
                    new[] { goblin, bunny }, Defeat(goblin, 235), Defeat(bunny, 185),
                    new TowerBoss { Name = "Warchief Grubnose", Model = "ravebridge-goblin", Scale = 2.2f, Family = EnemyFamily.Humanoid, Edge = 1.05, PowerScale = 1.15 },
                    Find("boots", "Stolen Boot", "Stolen Boots", 3, "mossbeard", "The goblins trade in boots, and half of them came off the feet of Old Mossbeard's guests. He wants them back before anyone goes home barefoot.")),
                Part(3, "The Nest", "Eggs the size of barrels, and the mothers who laid them.",
                    new[] { greenMetalon, goblin, bogApothecary }, Defeat(greenMetalon, 180), Defeat(goblin, 145),
                    new TowerBoss { Name = "The Brood Mother", Model = "home-metalon-green", Scale = 2.6f, Family = EnemyFamily.Insect, Edge = 0.95, SpitShare = 1.0, Element = Element.Poison, ElementShare = 0.5, SpitEvery = 4, AddsCount = 3 },
                    Gather("herbs", "herbs", 445, "bramble", "Bramble brews antivenom for everyone the Brood Mother's children bite. She takes any herbs and greens the stream brings in.", "Gathering", "Farming")),
                Part(4, "Hall of Bones", "The roots grew through the old graves, and the graves did not like it.",
                    new[] { risen, skeleton, risenSoldier }, Defeat(skeleton, 235), Defeat(risen, 190),
                    // the Dark Fortress's Necromancer (2026-11-23, was the Rootbound King): a caster who raises the dead,
                    // three Risen Dead at three quarters, half and a quarter of its health
                    new TowerBoss { Name = "Mortimer Bonewhistle", Model = "df-necromancer", Scale = 2.2f, Family = EnemyFamily.Humanoid, Edge = 1.05, Style = AttackStyle.Magic, PowerScale = 0.6, HealthPool = 0.9, AddsAt = new[] { 0.75, 0.5, 0.25 }, AddsCount = 3, SlamEvery = 0, SpitEvery = 5, Line = "Rise, my darlings. Supper has arrived.",
                        Trophies = new[] { "Bonewhistle Staff", "Grinning Skull" } }),
                Part(5, "Thornwood", "The trees here have thorns as long as swords, and so do the Metalons.",
                    new[] { purpleMetalon, goblin, antlerReaver }, Defeat(purpleMetalon, 195), Defeat(goblin, 160),
                    new TowerBoss { Name = "Old Thornback", Model = "home-metalon-purple", Scale = 2.8f, Family = EnemyFamily.Insect, Edge = 1.2, HealthPool = 1.1 },
                    Gather("timber", "timber", 490, "elm", "The thorns have eaten the stair to the pasture. Warden Elm wants timber to lay a new one over them.", "Woodcutting")),
                Part(6, "The Pasture", "A peaceful meadow with cows. The cows are watching you.",
                    new[] { cow, bunny }, Defeat(cow, 285), Defeat(bunny, 220),
                    new TowerBoss { Name = "The Moo-tant", Model = "home-cow", Scale = 3.2f, Family = EnemyFamily.Beast, Edge = 0.95, Element = Element.Poison, ElementShare = 0.6, SpitEvery = 4, Line = "Moooo." },
                    Find("carrots", "Lost Carrot", "Lost Carrots", 4, "pip", "Pip left carrots all over the meadow in case Nibbles came back. The cows have not found them all yet.")),
                Part(7, "Goblin Keep", "Every goblin you met so far had a cousin. They all live here.",
                    new[] { goblin, skeleton, graveKnight }, Defeat(goblin, 215), Defeat(skeleton, 170),
                    // the Dark Fortress's Colossus (2026-11-23, was King Grubnose the Second): slow, heavy swings and a
                    // ground slam every third one; the keep's goblins come running at half its health
                    new TowerBoss { Name = "Big Gorp, the Keep Colossus", Model = "df-colossus", Scale = 2.4f, Family = EnemyFamily.Humanoid, Edge = 1.25, PowerScale = 1.15, HealthPool = 1.0, AttackInterval = 3, SlamEvery = 3, SlamShare = 0.6, AddsAt = new[] { 0.5 }, AddsCount = 4, Line = "King Grubnose says: no visitors.",
                        Trophies = new[] { "Colossus Cleaver", "Keepward Shield" } },
                    Gather("iron", "iron ore", 535, "elm", "The keep's gate is goblin work and will not hold. Warden Elm wants iron to bar it behind the climbers.", "Mining")),
                Part(8, "Blighted Grove", "The rot starts here. The red Metalons carry it, and the dead walk in it.",
                    new[] { plague, redMetalon, purpleMetalon }, Defeat(redMetalon, 280), Defeat(plague, 225),
                    // the Dark Fortress's Plague Lord (2026-11-23, was Redshell the Blighted): poison clouds every third
                    // swing (the spit's marked circle), and its Plague Walkers at half its health
                    new TowerBoss { Name = "Lord Pestilus", Model = "df-plague-lord", Scale = 2.3f, Family = EnemyFamily.Undead, Edge = 0.95, Style = AttackStyle.Magic, PowerScale = 0.9, Element = Element.Poison, ElementShare = 0.6, HealthPool = 1.1, SpitEvery = 3, SpitShare = 1.3, AddsAt = new[] { 0.5 }, Line = "Breathe deep, little ones. It is good for you.",
                        Trophies = new[] { "Plague Mitre", "Blightbone Staff" } },
                    Find("samples", "Blight Sample", "Blight Samples", 3, "bramble", "Bramble wants to know what the rot is before it reaches her garden. Somebody has to bring her a few jars of it.")),
                // the Behemoth since 2026-11-23 (was the Gardener, a big skeleton): the same fight and numbers, a body
                // that fits the rot, a name and a line of its own, and trophies
                Part(9, "The Deep Roots", "Everything that lives in the halls comes down here to hide, and something down here tends to it.",
                    new[] { corpse, cryptWraith, redMetalon }, Defeat(corpse, 235), Defeat(cryptWraith, 185),
                    new TowerBoss { Name = "Old Rotbelly", Model = "df-behemoth", Scale = 2.3f, Family = EnemyFamily.Undead, Edge = 1.2, Style = AttackStyle.Magic, PowerScale = 0.6, HealthPool = 0.9, Element = Element.Poison, ElementShare = 0.5, SpitEvery = 4, AddsAt = new[] { 0.66, 0.33 }, Line = "Fresh compost! Come closer. Closer.",
                        Trophies = new[] { "Rotbelly Bonesaw", "Rotreaper" } },
                    Gather("provisions", "provisions", 580, "mossbeard", "Nobody faces what sleeps above on an empty stomach. Old Mossbeard is cooking for the whole climb and needs fish and crops.", "Fishing", "Farming")),
                Part(10, "The Verdant Throne", "At the top of the halls, on a throne of moss, sleeps the one who made it all grow.",
                    new[] { redMetalon, purpleMetalon, fallenInquisitor }, Defeat(redMetalon, 305), Defeat(purpleMetalon, 240),
                    new TowerBoss { Name = "Viridia, the Verdant Wyrm", Group = FloorBossGroup, Model = "ironhill-dragon-green", Scale = 1.6f, Family = EnemyFamily.Dragon, Element = Element.Poison, ElementShare = 0.7, HealthPool = 1.25, PowerScale = 1.2, AttackInterval = 3, SpitEvery = 3, AddsAt = new[] { 0.75, 0.5, 0.25 }, AddsCount = 4, EnrageSeconds = 420, Line = "You climbed all this way to become compost." }),
            };

            // the second band, the Frozen Vault (2026-11-10): ice, weak to fire
            var raider = new TowerEnemy { Id = "frost-raider", Name = "Frost Raider", Model = "iceheim-viking", Family = EnemyFamily.Humanoid };
            var hare = new TowerEnemy { Id = "snow-hare", Name = "Snow Hare", Model = "home-bunny", Family = EnemyFamily.Beast, LevelOffset = -2, AttackInterval = 1.1 };
            var frozenSkeleton = new TowerEnemy { Id = "frozen-skeleton", Name = "Frozen Skeleton", Model = "ravebridge-skeleton", Family = EnemyFamily.Undead };
            var wraith = new TowerEnemy { Id = "frost-wraith", Name = "Frost Wraith", Model = "ravebridge-tormented-soul", Family = EnemyFamily.Spirit, Style = AttackStyle.Magic, LevelOffset = 1, AttackInterval = 1.4 };
            var quackling = new TowerEnemy { Id = "quackling", Name = "Quackling", Model = "ironhill-lord-quackers", Family = EnemyFamily.Beast, LevelOffset = -1, AttackInterval = 1.2, Scale = 0.4f };
            var thane = new TowerEnemy { Id = "raider-thane", Name = "Raider Thane", Model = "iceheim-viking-chief", Family = EnemyFamily.Humanoid, LevelOffset = 3, AttackInterval = 1.2 };
            var drake = new TowerEnemy { Id = "frost-drake", Name = "Frost Drake", Model = "ironhill-dragon-white", Family = EnemyFamily.Dragon, LevelOffset = 3, AttackInterval = 1.3 };
            var ronin = new TowerEnemy { Id = "frozen-ronin", Name = "Frozen Ronin", Model = "kyojin-samurai", Family = EnemyFamily.Humanoid, LevelOffset = 2 };
            var frostCow = new TowerEnemy { Id = "frostbitten-cow", Name = "Frostbitten Cow", Model = "home-cow", Family = EnemyFamily.Beast, LevelOffset = -1, AttackInterval = 1.5 };

            list.AddRange(new[]
            {
                Part(11, "The Frostgate", "The stairs come out into the cold. Somebody has built a gate here, and somebody else is raiding it.",
                    new[] { raider, hare }, Defeat(raider, 215), Defeat(hare, 175),
                    new TowerBoss { Name = "Jarl Rimebeard", Model = "iceheim-viking-chief", Scale = 2.2f, Family = EnemyFamily.Humanoid, Edge = 1.2, PowerScale = 1.1, Line = "Shut the door! You are letting the warm in." }),
                Part(12, "Hare Hollow", "Burrows in the snow, and the hares have heard what happened on the first floor.",
                    new[] { hare, raider }, Defeat(hare, 225), Defeat(raider, 185),
                    new TowerBoss { Name = "Snowball, Nibbles' Big Sister", Model = "home-bunny", Scale = 4.6f, Family = EnemyFamily.Beast, Edge = 1.1, PowerScale = 1.1, Line = "You defeated my little brother. Prepare to be nibbled." },
                    Find("feathers", "Duck Feather", "Duck Feathers", 3, "ylva", "Ylva's duck flew up the tower and left feathers behind. Each one found tells her he came this way.")),
                Part(13, "The Bone Glacier", "The ice is full of bones. Some of them are still moving.",
                    new[] { frozenSkeleton, wraith }, Defeat(frozenSkeleton, 190), Defeat(wraith, 155),
                    new TowerBoss { Name = "The Frozen Warden", Model = "ravebridge-skeleton", Scale = 2.6f, Family = EnemyFamily.Undead, Edge = 1.2, Style = AttackStyle.Magic, PowerScale = 0.7, Element = Element.Ice, ElementShare = 0.5, SpitEvery = 4 },
                    Gather("coal", "coal and ore", 435, "hilda", "The cold up here cracks steel. Hilda needs coal and ore to keep the forge lit and the climbers' blades whole.", "Mining")),
                Part(14, "Hall of Whispers", "Every sound comes back colder than it left.",
                    new[] { wraith, frozenSkeleton }, Defeat(wraith, 255), Defeat(frozenSkeleton, 200),
                    new TowerBoss { Name = "The Wailing Matron", Model = "ravebridge-tormented-soul", Scale = 2.6f, Family = EnemyFamily.Spirit, Edge = 1.2, Style = AttackStyle.Magic, PowerScale = 0.7, HealthPool = 0.95, AddsAt = new[] { 0.66, 0.33 }, Line = "Shhhhh." }),
                Part(15, "The Frozen Pond", "A pond frozen solid, and on it a lot of very small ducks with very sharp beaks.",
                    new[] { quackling, hare }, Defeat(quackling, 215), Defeat(hare, 170),
                    new TowerBoss { Name = "Emperor Quackers", Model = "ironhill-lord-quackers", Scale = 1.5f, Family = EnemyFamily.Beast, Edge = 0.9, HealthPool = 1.1, SpitEvery = 4, Line = "QUACK." },
                    Gather("fish", "fish", 480, "tove", "Old Tove says the ducks have scared every fish out of the pond. He needs fish from anywhere to stock Rimeholt for the winter.", "Fishing")),
                Part(16, "Raiders' Mead Hall", "The raiders' long hall. The mead is warm, the welcome is not.",
                    new[] { raider, thane }, Defeat(raider, 275), Defeat(thane, 225),
                    new TowerBoss { Name = "Sigrid the Unthawed", Model = "iceheim-viking-chief", Scale = 2.5f, Family = EnemyFamily.Humanoid, Edge = 1, PowerScale = 1.2, Line = "Mead first. Then I break you." },
                    Find("barrels", "Mead Barrel", "Mead Barrels", 4, "gunnhild", "The raiders drink Big Gunnhild's mead, and they did not pay for it. She wants her barrels back, full or not.")),
                Part(17, "The Drake Roost", "Nests of ice on every ledge. The drakes do not share.",
                    new[] { drake, quackling }, Defeat(drake, 230), Defeat(quackling, 185),
                    new TowerBoss { Name = "Hoarfang", Model = "ironhill-dragon-white", Scale = 1.3f, Family = EnemyFamily.Dragon, Edge = 0.9, Element = Element.Ice, ElementShare = 0.6, HealthPool = 1.1, AttackInterval = 3, SpitEvery = 3 },
                    Gather("firewood", "firewood", 525, "gunnhild", "Drake breath has frozen every hearth below the roost. Big Gunnhild needs firewood to thaw the mead hall out.", "Woodcutting")),
                Part(18, "The Shiver Mines", "Old mines cut into the ice, and something frozen in the deepest shaft is waking up.",
                    new[] { ronin, frozenSkeleton }, Defeat(ronin, 300), Defeat(frozenSkeleton, 240),
                    new TowerBoss { Name = "The Thawed Ronin", Model = "kyojin-samurai", Scale = 2.3f, Family = EnemyFamily.Humanoid, Edge = 0.9, PowerScale = 1.1, Line = "A thousand winters I waited for a worthy duel. You will have to do." },
                    Find("lanterns", "Miner's Lantern", "Miner's Lanterns", 4, "hilda", "Hilda's grandfather dug these mines and never came out. His crew's lanterns are still down there somewhere.")),
                Part(19, "Cold Storage", "Somebody keeps their cows up here. To keep them fresh. They did not stay fresh.",
                    new[] { frostCow, drake }, Defeat(frostCow, 250), Defeat(drake, 200),
                    new TowerBoss { Name = "The Moo-tant, Refrozen", Model = "home-cow", Scale = 3.4f, Family = EnemyFamily.Beast, Edge = 0.8, SpitShare = 1.0, Element = Element.Ice, ElementShare = 0.4, SpitEvery = 4, Line = "Mooooo. Brrrr." },
                    Gather("stew", "food for the stew", 570, "tove", "Before the last climb of the vault, Old Tove makes his stew. It takes a lot of crops, and anything that grows wild.", "Farming", "Gathering")),
                Part(20, "The Rime Throne", "At the top of the vault, on a throne of ice, the cold itself has a name.",
                    new[] { drake, thane }, Defeat(drake, 325), Defeat(thane, 260),
                    new TowerBoss { Name = "Glacius, the Winter Wyrm", Group = FloorBossGroup, Model = "ironhill-dragon-white", Scale = 1.7f, Family = EnemyFamily.Dragon, Edge = 0.8, Element = Element.Ice, ElementShare = 0.7, HealthPool = 1.25, PowerScale = 1.2, AttackInterval = 3, SpitEvery = 3, AddsAt = new[] { 0.75, 0.5, 0.25 }, AddsCount = 4, EnrageSeconds = 420, Line = "Climb all you like. Up here, everything stops." }),
            });

            // the third band, the Storm Spire (2026-11-19): lightning, weak to poison; sky pirates, storm ninjas, the arena
            // of winds and the drakes that ride the storm
            var skyPirate = new TowerEnemy { Id = "sky-pirate", Name = "Sky Pirate", Model = "away-pirate", Family = EnemyFamily.Humanoid };
            var staticHare = new TowerEnemy { Id = "static-hare", Name = "Static Hare", Model = "home-bunny", Family = EnemyFamily.Beast, LevelOffset = -2, AttackInterval = 1.1 };
            var stormNinja = new TowerEnemy { Id = "storm-ninja", Name = "Storm Ninja", Model = "kyojin-ninja", Family = EnemyFamily.Humanoid, LevelOffset = 1, AttackInterval = 0.9 };
            var wisp = new TowerEnemy { Id = "storm-wisp", Name = "Storm Wisp", Model = "ravebridge-tormented-soul", Family = EnemyFamily.Spirit, Style = AttackStyle.Magic, LevelOffset = 1, AttackInterval = 1.4 };
            var duckling = new TowerEnemy { Id = "squall-duckling", Name = "Squall Duckling", Model = "ironhill-lord-quackers", Family = EnemyFamily.Beast, LevelOffset = -1, AttackInterval = 1.2, Scale = 0.4f };
            var corsair = new TowerEnemy { Id = "storm-corsair", Name = "Storm Corsair", Model = "mangrove-pirate-captain", Family = EnemyFamily.Humanoid, LevelOffset = 3, AttackInterval = 1.2 };
            var gladiator = new TowerEnemy { Id = "thunder-gladiator", Name = "Thunder Gladiator", Model = "atria-gladiator", Family = EnemyFamily.Humanoid, LevelOffset = 2, AttackInterval = 1.2 };
            var sentinel = new TowerEnemy { Id = "gale-sentinel", Name = "Gale Sentinel", Model = "eldara-elven-soldier", Family = EnemyFamily.Humanoid, LevelOffset = 2 };
            var stormDrake = new TowerEnemy { Id = "storm-drake", Name = "Storm Drake", Model = "ironhill-dragon-blue", Family = EnemyFamily.Dragon, LevelOffset = 3, AttackInterval = 1.3 };
            var chargedCow = new TowerEnemy { Id = "charged-cow", Name = "Charged Cow", Model = "home-cow", Family = EnemyFamily.Beast, LevelOffset = -1, AttackInterval = 1.5 };

            list.AddRange(new[]
            {
                Part(21, "The Cloud Docks", "The stairs come out above the clouds, onto a harbor of planks and rope. The ships moored here are not friendly.",
                    new[] { skyPirate, staticHare }, Defeat(skyPirate, 250), Defeat(staticHare, 195),
                    new TowerBoss { Name = "Captain Gale Blackwind", Model = "away-pirate-captain", Scale = 2.2f, Family = EnemyFamily.Humanoid, Edge = 1.25, PowerScale = 1.1, Line = "Welcome aboard. Mind the drop." }),
                Part(22, "The Static Burrows", "Hares up here have fur that crackles. The family resemblance is shocking.",
                    new[] { staticHare, skyPirate }, Defeat(staticHare, 260), Defeat(skyPirate, 210),
                    new TowerBoss { Name = "Zap, Nibbles' Shocking Cousin", Model = "home-bunny", Scale = 4.8f, Family = EnemyFamily.Beast, Edge = 1.15, PowerScale = 1.1, Element = Element.Lightning, ElementShare = 0.5, Line = "The family sends its regards. All of it." },
                    Find("wool", "Tuft of Wool", "Tufts of Wool", 4, "tessa", "Woolly floated through here on his cloud and the hares kept what he shed. Tessa wants every tuft.")),
                Part(23, "The Wind Bridges", "Stone bridges between drifting rocks, and on every one of them someone who wants you off it.",
                    new[] { stormNinja, skyPirate }, Defeat(stormNinja, 220), Defeat(skyPirate, 180),
                    new TowerBoss { Name = "Master Kaze", Model = "kyojin-ninja", Scale = 2.3f, Family = EnemyFamily.Humanoid, Edge = 1.05, AddsCount = 2, SlamEvery = 6, PowerScale = 0.95, AttackInterval = 2, Line = "You cannot hit the wind." },
                    Gather("planks", "planks", 500, "brisa", "Half the bridges end in mid-air. Captain Brisa wants timber to plank them before somebody walks off one.", "Woodcutting")),
                Part(24, "The Wisp Gallery", "A long hall inside the spire where the lightning lives. It hums. It hums back.",
                    new[] { wisp, stormNinja }, Defeat(wisp, 295), Defeat(stormNinja, 230),
                    new TowerBoss { Name = "Mother Squall", Model = "ravebridge-tormented-soul", Scale = 2.6f, Family = EnemyFamily.Spirit, Edge = 1.15, SpitShare = 1.0, Style = AttackStyle.Magic, PowerScale = 0.7, HealthPool = 0.95, Element = Element.Lightning, ElementShare = 0.5, SpitEvery = 4, AddsAt = new[] { 0.66, 0.33 }, Line = "Listen. The storm is singing." },
                    Find("bottles", "Lightning Bottle", "Lightning Bottles", 4, "volt", "Tinker Volt left bottles in the gallery to catch the wisps' sparks. He would like them back, carefully.")),
                Part(25, "The Duck Deck", "A ship's deck moored on a cloud, crewed entirely by ducks. They have a captain.",
                    new[] { duckling, corsair }, Defeat(duckling, 245), Defeat(corsair, 195),
                    new TowerBoss { Name = "Captain Quackbeard", Model = "ironhill-lord-quackers", Scale = 1.5f, Family = EnemyFamily.Beast, Edge = 1.1, SpitShare = 0.9, SpitEvery = 4, Line = "Arr. QUACK." },
                    Gather("rations", "rations", 550, "hob", "A crew of ducks eats a ship's stores in a day. Skipper Hob needs fish and crops to feed the climbers instead.", "Fishing", "Farming")),
                Part(26, "The Arena of Winds", "A ring of stone open to the storm, and a crowd that came to see you lose.",
                    new[] { gladiator, sentinel }, Defeat(gladiator, 315), Defeat(sentinel, 255),
                    new TowerBoss { Name = "Champion Voltus", Model = "atria-gladiator", Scale = 2.4f, Family = EnemyFamily.Humanoid, Edge = 1, PowerScale = 1.2, Line = "The crowd wants a show. Try not to disappoint them." }),
                Part(27, "The Drake Eyrie", "Nests on the floating rocks, and drakes that dive out of the thunderclouds.",
                    new[] { stormDrake, duckling }, Defeat(stormDrake, 265), Defeat(duckling, 215),
                    new TowerBoss { Name = "Skyfang", Model = "ironhill-dragon-purple", Scale = 1.3f, Family = EnemyFamily.Dragon, Edge = 0.95, Element = Element.Lightning, ElementShare = 0.6, HealthPool = 1.1, AttackInterval = 3, SpitEvery = 3 },
                    Gather("copper", "copper ore", 600, "volt", "Tinker Volt wants lightning rods on every rock of the eyrie, so the drakes get the storm and you do not. Rods take copper.", "Mining")),
                Part(28, "The Sentinel Spire", "The last stair inside the spire, held by elves who swore the storm an oath.",
                    new[] { sentinel, gladiator }, Defeat(sentinel, 345), Defeat(gladiator, 280),
                    new TowerBoss { Name = "High Warden Aerin", Model = "eldara-elven-soldier", Scale = 2.3f, Family = EnemyFamily.Humanoid, Edge = 1.05, Style = AttackStyle.Magic, PowerScale = 0.7, Element = Element.Lightning, ElementShare = 0.5, SpitEvery = 4, AddsAt = new[] { 0.66, 0.33 }, Line = "None pass the spire without the storm's leave." },
                    Find("stones", "Oath Stone", "Oath Stones", 5, "brisa", "The sentinels swore their oath on five stones. Captain Brisa thinks the storm will let you pass if you carry them up.")),
                Part(29, "The Lightning Pasture", "Somebody grazes cows on a cloud. The lightning found them first.",
                    new[] { chargedCow, stormDrake }, Defeat(chargedCow, 290), Defeat(stormDrake, 230),
                    new TowerBoss { Name = "The Moo-tant, Supercharged", Model = "home-cow", Scale = 3.5f, Family = EnemyFamily.Beast, Edge = 0.9, Element = Element.Lightning, ElementShare = 0.6, SpitEvery = 4, Line = "MOOOOO. Zzzt." },
                    Gather("fodder", "fodder", 650, "tessa", "Charged cows calm down when they eat. Tessa needs hay and herbs, a lot of both.", "Farming", "Gathering")),
                Part(30, "The Eye of the Storm", "At the very top of the spire the storm turns around one point, and something lives in it.",
                    new[] { stormDrake, gladiator }, Defeat(stormDrake, 370), Defeat(gladiator, 305),
                    new TowerBoss { Name = "Fulmina, the Thunder Wyrm", Group = FloorBossGroup, Model = "ironhill-dragon-blue", Scale = 1.8f, Family = EnemyFamily.Dragon, Edge = 0.8, Element = Element.Lightning, ElementShare = 0.7, HealthPool = 1.25, PowerScale = 1.2, AttackInterval = 3, SpitEvery = 3, AddsAt = new[] { 0.75, 0.5, 0.25 }, AddsCount = 4, EnrageSeconds = 420, Line = "You wanted to touch the sky. The sky touches back." }),
            });
            // the fourth band, the Dread Citadel (2026-12-01, v0.9.8): ghostfire (fire), weak to ice. The Dark Fortress's
            // characters under names of their own (floor 1's kinds keep theirs), and the families that follow the climb
            // up every floor: the bunnies, the cows and the ducks. Six layouts for ten parts (LayoutOf).
            // Amounts: floor 3's, a fifth more. From the fourth part the sync level passes 500 and the players wear the
            // Elder sets, so the simulator's five make about 25 kills a minute here where they make 20 to 21 on floor 3
            // ("tower": parts of 19 to 31 minutes, 24 on average). Not measured with bots yet.
            // Guardians: each one's edge from the simulator's "tower tune" (five fresh players win 70 to 82%, floor 3's
            // 62 to 79%); the Elder sets are why they are higher than floor 3's.
            var citadelGuard = new TowerEnemy { Id = "citadel-guard", Name = "Citadel Guard", Model = "df-undead-soldier", Family = EnemyFamily.Undead, AttackInterval = 1.1 };
            var siegeReaver = new TowerEnemy { Id = "siege-reaver", Name = "Siege Reaver", Model = "df-barbarian", Family = EnemyFamily.Humanoid, LevelOffset = 2, AttackInterval = 1.1 };
            var chainedCorpse = new TowerEnemy { Id = "chained-corpse", Name = "Chained Corpse", Model = "df-corpse", Family = EnemyFamily.Undead, LevelOffset = -1, AttackInterval = 1.3 };
            var rattlingSentry = new TowerEnemy { Id = "rattling-sentry", Name = "Rattling Sentry", Model = "ravebridge-skeleton", Family = EnemyFamily.Undead };
            var hollowServant = new TowerEnemy { Id = "hollow-servant", Name = "Hollow Servant", Model = "df-undead", Family = EnemyFamily.Undead, LevelOffset = -1 };
            var oathboundKnight = new TowerEnemy { Id = "oathbound-knight", Name = "Oathbound Knight", Model = "df-grave-knight", Family = EnemyFamily.Undead, LevelOffset = 3, AttackInterval = 1.2 };
            var ghostfireWraith = new TowerEnemy { Id = "ghostfire-wraith", Name = "Ghostfire Wraith", Model = "df-wraith", Family = EnemyFamily.Spirit, Style = AttackStyle.Magic, LevelOffset = 1, AttackInterval = 1.4 };
            var vampireDuckling = new TowerEnemy { Id = "vampire-duckling", Name = "Vampire Duckling", Model = "ironhill-lord-quackers", Family = EnemyFamily.Beast, LevelOffset = -1, AttackInterval = 1.2, Scale = 0.4f };
            var bonePicker = new TowerEnemy { Id = "bone-picker", Name = "Bone Picker", Model = "df-plague", Family = EnemyFamily.Undead, LevelOffset = 1, AttackInterval = 1.1 };
            var spectralCow = new TowerEnemy { Id = "spectral-cow", Name = "Spectral Cow", Model = "home-cow", Family = EnemyFamily.Beast, LevelOffset = -1, AttackInterval = 1.5 };
            var dustBunny = new TowerEnemy { Id = "dust-bunny", Name = "Dust Bunny", Model = "home-bunny", Family = EnemyFamily.Beast, LevelOffset = -2, AttackInterval = 1.1 };
            var ashInquisitor = new TowerEnemy { Id = "ash-inquisitor", Name = "Ash Inquisitor", Model = "df-inquisitor", Family = EnemyFamily.Humanoid, Style = AttackStyle.Magic, LevelOffset = 2, AttackInterval = 1.3 };
            var courtApothecary = new TowerEnemy { Id = "court-apothecary", Name = "Court Apothecary", Model = "df-apothecary", Family = EnemyFamily.Humanoid, Style = AttackStyle.Magic, LevelOffset = 1, AttackInterval = 1.3 };

            list.AddRange(new[]
            {
                Part(31, "The Outer Bailey", "The citadel's gate stands open. Nobody has shut it in three hundred years, and the guards have not noticed they are dead. Neither have the people besieging them.",
                    new[] { citadelGuard, siegeReaver }, Defeat(citadelGuard, 300), Defeat(siegeReaver, 235),
                    new TowerBoss { Name = "Sergeant Ironjaw, Still on Duty", Model = "df-undead-soldier", Scale = 2.3f, Family = EnemyFamily.Undead, Edge = 1.1, PowerScale = 1.1, Line = "Halt. State your business. Wrong answer." }),
                Part(32, "The Dungeons", "Rows of cells, every one of them locked from the inside.",
                    new[] { chainedCorpse, rattlingSentry }, Defeat(chainedCorpse, 310), Defeat(rattlingSentry, 250),
                    new TowerBoss { Name = "The Turnkey", Model = "df-behemoth", Scale = 2.3f, Family = EnemyFamily.Undead, Edge = 1.05, PowerScale = 1.15, HealthPool = 1.05, AttackInterval = 3, SlamEvery = 3, Line = "Visiting hours are over." },
                    Find("keys", "Rusty Key", "Rusty Keys", 4, "barnaby", "Barnaby Stillwater locked the cellar of the Last Rest two hundred years ago, and the Turnkey collects keys. The inn has been out of the good cider ever since.")),
                Part(33, "The Long Feast", "The feast was laid for a king who never came down. The guests are still waiting, and they are well past hungry.",
                    new[] { hollowServant, oathboundKnight }, Defeat(hollowServant, 265), Defeat(oathboundKnight, 215),
                    new TowerBoss { Name = "The Toastmaster", Model = "df-necromancer", Scale = 2.2f, Family = EnemyFamily.Humanoid, Edge = 1.4, Style = AttackStyle.Magic, PowerScale = 0.8, HealthPool = 0.95, AddsAt = new[] { 0.66, 0.33 }, AddsCount = 2, SlamEvery = 0, SpitEvery = 5, Line = "A toast! To our guests. May they stay forever." },
                    Gather("banquet", "food for the banquet", 600, "morrow", "Mayor Morrow is giving a banquet for the climbers. The dead cannot taste any of it, so it has to look magnificent. Fish and crops, as much as the stream can carry.", "Fishing", "Farming")),
                Part(34, "The Wall Walk", "Bridges of stone between the towers, over a drop nobody has found the bottom of. The wind up here has voices in it.",
                    new[] { ghostfireWraith, citadelGuard }, Defeat(ghostfireWraith, 355), Defeat(citadelGuard, 275),
                    new TowerBoss { Name = "Lady Mournwell", Model = "ravebridge-tormented-soul", Scale = 2.6f, Family = EnemyFamily.Spirit, Edge = 1.4, SpitShare = 1.0, Style = AttackStyle.Magic, PowerScale = 0.9, HealthPool = 0.95, SpitEvery = 4, AddsAt = new[] { 0.66, 0.33 }, Line = "Do you hear it too? They never stopped screaming." },
                    Find("lamps", "Ghostfire Lamp", "Ghostfire Lamps", 4, "wick", "Wick hung lamps along the wall so the dead could find their way home. The wraiths blew every one of them out. He would like the lamps back, and an apology.")),
                Part(35, "The Bone Chapel", "A chapel built out of the people who built it. Something small and feathered has moved into the bell tower.",
                    new[] { vampireDuckling, bonePicker }, Defeat(vampireDuckling, 295), Defeat(bonePicker, 235),
                    new TowerBoss { Name = "Count Quackula", Model = "ironhill-lord-quackers", Scale = 1.5f, Family = EnemyFamily.Beast, Edge = 1.35, SpitShare = 0.9, SpitEvery = 4, Line = "I vant to QUACK your blood." },
                    Gather("garlic", "garlic and herbs", 660, "barnaby", "Barnaby hangs garlic over every door of the Last Rest. With the Count in the bell tower he has run out, and the guests are getting nervous. The living ones.", "Farming", "Gathering")),
                Part(36, "The Siege Pasture", "Somebody kept cows inside the walls to last out the siege. The siege ended. The cows did not.",
                    new[] { spectralCow, dustBunny }, Defeat(spectralCow, 380), Defeat(dustBunny, 305),
                    new TowerBoss { Name = "The Boo-tant", Model = "home-cow", Scale = 3.5f, Family = EnemyFamily.Beast, Edge = 1.05, Element = Element.Fire, ElementShare = 0.6, SpitEvery = 4, Line = "BOOOOO. Moo." },
                    Find("saucers", "Milk Saucer", "Milk Saucers", 4, "dot", "Little Dot puts out a saucer of milk for Mittens every night. Ghost cows cannot drink, yet every saucer in the pasture is empty by morning. She wants them back to fill again.")),
                Part(37, "The Question Rooms", "Below the cells the Inquisition kept its offices. It is still taking appointments.",
                    new[] { ashInquisitor, chainedCorpse }, Defeat(ashInquisitor, 320), Defeat(chainedCorpse, 260),
                    new TowerBoss { Name = "Grand Inquisitor Vane", Model = "df-inquisitor", Scale = 2.3f, Family = EnemyFamily.Humanoid, Edge = 1.3, Style = AttackStyle.Magic, PowerScale = 0.7, ElementShare = 0.5, Element = Element.Fire, SpitEvery = 4, AddsAt = new[] { 0.66, 0.33 }, Line = "Confess. It does not matter to what." },
                    Gather("iron", "iron ore", 720, "morrow", "The cells under the quarter have no doors left, and the things in them have noticed. Mayor Morrow wants iron for new ones before the next council meeting.", "Mining")),
                Part(38, "The Warrens in the Wall", "The wall is hollow in places. Something has lived in the hollows for a very long time, and it has heard what happened on the first floor.",
                    new[] { dustBunny, oathboundKnight }, Defeat(dustBunny, 415), Defeat(oathboundKnight, 335),
                    new TowerBoss { Name = "Dusty, Nibbles' Late Grandmother", Model = "home-bunny", Scale = 4.9f, Family = EnemyFamily.Beast, Edge = 1.35, PowerScale = 1.1, Line = "I knitted that boy his first scarf. Hold still." },
                    Find("decrees", "Lost Decree", "Lost Decrees", 5, "morrow", "Mayor Morrow has issued a decree a week for two hundred years, and the rabbits line their warrens with them. He wants five back, for the record.")),
                Part(39, "The Royal Crypt", "Under the chapel lie the kings before the last one, buried with their guards, their physicians and their grudges.",
                    new[] { oathboundKnight, courtApothecary }, Defeat(oathboundKnight, 350), Defeat(courtApothecary, 275),
                    new TowerBoss { Name = "Doctor Mortis, Physician to the Late King", Model = "df-apothecary", Scale = 2.3f, Family = EnemyFamily.Humanoid, Edge = 1.25, Style = AttackStyle.Magic, PowerScale = 0.75, Element = Element.Poison, ElementShare = 0.5, SpitEvery = 3, SpitShare = 1.2, Line = "The king is dead. My fee stands. Next patient." },
                    Gather("timber", "timber", 780, "wick", "The coffins in the crypt are three hundred years old and coming apart, and what is in them keeps getting out. Wick wants timber for new lids, and nails, but mostly timber.", "Woodcutting")),
                Part(40, "The Hollow Throne", "At the top of the citadel the king still sits. Nobody told him the kingdom ended, and nobody is going to.",
                    new[] { oathboundKnight, ghostfireWraith }, Defeat(oathboundKnight, 445), Defeat(ghostfireWraith, 365),
                    new TowerBoss { Name = "Osric, the Hollow King", Group = FloorBossGroup, Model = "df-grave-knight", Scale = 2.8f, Family = EnemyFamily.Undead, Edge = 0.9, Element = Element.Fire, ElementShare = 0.7, HealthPool = 1.25, PowerScale = 1.2, AttackInterval = 3, SpitEvery = 3, AddsAt = new[] { 0.75, 0.5, 0.25 }, AddsCount = 4, EnrageSeconds = 420, Line = "Kneel. Everyone does, in the end." }),
            });
            // the fifth band, the Emberforge Deeps (2026-12-01, v0.9.8): a dwarven forge in a fire mountain. Fire (0.4,
            // the first band over 0.3), weak to ice. Four looks of its own (forge-imp, forge-golem, forge-automaton,
            // forge-rock: the game makes their templates), the red dragon, the red metalon and the goblins from below,
            // and the bunnies, cows and ducks that follow the climb up. Six layouts for ten parts, three of them rooms.
            // Amounts and guardian edges from the simulator ("tower", "tower tune"), as floor 4's; not measured with bots.
            var magmaBeetle = new TowerEnemy { Id = "magma-beetle", Name = "Magma Beetle", Model = "home-metalon-red", Family = EnemyFamily.Insect, AttackInterval = 1.1 };
            var cinderImp = new TowerEnemy { Id = "cinder-imp", Name = "Cinder Imp", Model = "forge-imp", Family = EnemyFamily.Spirit, Style = AttackStyle.Magic, LevelOffset = 1, AttackInterval = 1.2, Scale = 0.7f };
            var strikingMiner = new TowerEnemy { Id = "striking-miner", Name = "Striking Miner", Model = "ravebridge-goblin", Family = EnemyFamily.Humanoid, LevelOffset = -1 };
            var livingOre = new TowerEnemy { Id = "living-ore", Name = "Living Ore", Model = "forge-rock", Family = EnemyFamily.Construct, LevelOffset = 2, AttackInterval = 1.5 };
            var clockworkSentry = new TowerEnemy { Id = "clockwork-sentry", Name = "Clockwork Sentry", Model = "forge-automaton", Family = EnemyFamily.Construct, LevelOffset = 1, AttackInterval = 1.2 };
            var slagGolem = new TowerEnemy { Id = "slag-golem", Name = "Slag Golem", Model = "forge-golem", Family = EnemyFamily.Construct, LevelOffset = 3, AttackInterval = 1.4 };
            var cinderWraith = new TowerEnemy { Id = "cinder-wraith", Name = "Cinder Wraith", Model = "df-wraith", Family = EnemyFamily.Spirit, Style = AttackStyle.Magic, LevelOffset = 1, AttackInterval = 1.4 };
            var runeboundArmor = new TowerEnemy { Id = "runebound-armor", Name = "Runebound Armor", Model = "df-grave-knight", Family = EnemyFamily.Construct, LevelOffset = 3, AttackInterval = 1.2 };
            var gildedDuckling = new TowerEnemy { Id = "gilded-duckling", Name = "Gilded Duckling", Model = "ironhill-lord-quackers", Family = EnemyFamily.Beast, LevelOffset = -1, AttackInterval = 1.2, Scale = 0.4f };
            var smokedCow = new TowerEnemy { Id = "smoked-cow", Name = "Smoked Cow", Model = "home-cow", Family = EnemyFamily.Beast, LevelOffset = -1, AttackInterval = 1.5 };
            var hotCrossBunny = new TowerEnemy { Id = "hot-cross-bunny", Name = "Hot Cross Bunny", Model = "home-bunny", Family = EnemyFamily.Beast, LevelOffset = -2, AttackInterval = 1.1 };
            var emberWhelp = new TowerEnemy { Id = "ember-whelp", Name = "Ember Whelp", Model = "ironhill-dragon-red", Family = EnemyFamily.Dragon, LevelOffset = 2, AttackInterval = 1.3, Scale = 0.45f };

            list.AddRange(new[]
            {
                Part(41, "The Ash Road", "A road of black glass climbs the lava field to the forge's gate. The beetles like it warm. The imps like it when visitors scream.",
                    new[] { magmaBeetle, cinderImp }, Defeat(magmaBeetle, 310), Defeat(cinderImp, 245),
                    new TowerBoss { Name = "Big Bertha, the Road Roller", Model = "home-metalon-red", Scale = 3.2f, Family = EnemyFamily.Insect, Edge = 0.95, PowerScale = 1.1, SlamEvery = 4, Line = "Click. Click. CRUNCH." }),
                Part(42, "The Deep Mines", "The goblin miners went on strike eighty years ago. They are still striking. Mostly visitors.",
                    new[] { strikingMiner, livingOre }, Defeat(strikingMiner, 300), Defeat(livingOre, 235),
                    new TowerBoss { Name = "Foreman Grubb, Union Rep", Model = "ravebridge-goblin", Scale = 2.4f, Family = EnemyFamily.Humanoid, Edge = 0.9, PowerScale = 1.1, AddsAt = new[] { 0.66, 0.33 }, Line = "The strike continues! So does the striking." },
                    Find("cages", "Canary Cage", "Canary Cages", 4, "magda", "Magda Kettleblack lent the miners her canaries to test the air. The canaries are fine. They joined the union. She only wants the cages back.")),
                Part(43, "The Foundry", "Dagny's clockwork sentries were built to guard the smelters. They do. From everyone.",
                    new[] { clockworkSentry, slagGolem }, Defeat(clockworkSentry, 275), Defeat(slagGolem, 225),
                    new TowerBoss { Name = "The Quality Inspector", Model = "forge-automaton", Scale = 2.2f, Family = EnemyFamily.Construct, Edge = 0.95, PowerScale = 1.15, HealthPool = 1.05, AttackInterval = 3, SlamEvery = 3, Line = "DEFECT DETECTED. DEFECT IS: YOU." },
                    Gather("coal", "coal for the furnaces", 620, "borin", "The furnaces have burned low since the sentries locked the smelters. Forgemaster Borin wants them roaring again before anyone tells his mother. Coal, and a lot of it.", "Mining")),
                Part(44, "The Slag Pits", "Everything the forge does not want is poured down here. Some of it did not want to be poured.",
                    new[] { cinderWraith, magmaBeetle }, Defeat(cinderWraith, 330), Defeat(magmaBeetle, 260),
                    new TowerBoss { Name = "Slagmaw", Model = "df-behemoth", Scale = 2.4f, Family = EnemyFamily.Construct, Edge = 0.95, Element = Element.Fire, ElementShare = 0.5, PowerScale = 1.1, AttackInterval = 3, SlamEvery = 3, Line = "Glorp. GLORP." },
                    Find("hammers", "Dropped Hammer", "Dropped Hammers", 4, "borin", "Every apprentice drops a hammer in the pits once. Borin dropped four. He would like that kept quiet, and the hammers back.")),
                Part(45, "The Rune Vault", "The dwarves locked their gold behind runes nobody alive can read. Something small has been sleeping on the pile ever since, and it does not share.",
                    new[] { gildedDuckling, runeboundArmor }, Defeat(gildedDuckling, 280), Defeat(runeboundArmor, 225),
                    new TowerBoss { Name = "Goldbill, Who Swims in It", Model = "ironhill-lord-quackers", Scale = 1.5f, Family = EnemyFamily.Beast, Edge = 1.0, SpitShare = 0.9, SpitEvery = 4, Line = "MINE. Quack. ALL MINE." },
                    Gather("bread", "flour and eggs", 640, "magda", "The Molten Mug bakes its bread on the lava, forty loaves at a time. With climbers in town Magda is out of everything but heat.", "Farming", "Gathering")),
                Part(46, "The Smokehouse Road", "The dwarves hang their hams over the lava field to smoke. The cows have seen the hams.",
                    new[] { smokedCow, hotCrossBunny }, Defeat(smokedCow, 335), Defeat(hotCrossBunny, 270),
                    new TowerBoss { Name = "Sir Loin, Well Done", Model = "home-cow", Scale = 3.5f, Family = EnemyFamily.Beast, Edge = 0.75, Element = Element.Fire, ElementShare = 0.6, SpitEvery = 4, Line = "MOOO. Sizzle." },
                    Find("irons", "Branding Iron", "Branding Irons", 4, "magda", "Somebody tried to brand the herd with the Molten Mug's mark. The herd took the irons. Magda wants them back before the cows work out how to use them.")),
                Part(47, "The Glittering Galleries", "The deepest galleries are walls of ore and gems, and the ore has started to get up. The wyrm's young come here to teethe.",
                    new[] { livingOre, emberWhelp }, Defeat(livingOre, 290), Defeat(emberWhelp, 235),
                    new TowerBoss { Name = "The Motherlode", Model = "forge-rock", Scale = 3f, Family = EnemyFamily.Construct, Edge = 0.85, PowerScale = 1.2, HealthPool = 1.1, AttackInterval = 3, SlamEvery = 3, Line = "Grrrrnd." },
                    Gather("gems", "uncut gems", 660, "dagny", "Dagny Cogsworth needs jewels for bearings. Every sentry has forty-one, and she is building a better one. It will not attack anyone. Probably.", "Mining")),
                Part(48, "The Casting Hall", "The dwarves were casting a giant to carry the mountain's ore. They stopped at the waist. It did not.",
                    new[] { clockworkSentry, cinderWraith }, Defeat(clockworkSentry, 390), Defeat(cinderWraith, 315),
                    new TowerBoss { Name = "The Unfinished Colossus", Model = "df-colossus", Scale = 2.4f, Family = EnemyFamily.Construct, Edge = 1.0, PowerScale = 1.2, AttackInterval = 3.2, SlamEvery = 3, AddsAt = new[] { 0.5 }, Line = "ASSEMBLY. IN. COMPLETE." },
                    Find("plans", "Scorched Blueprint", "Scorched Blueprints", 5, "dagny", "Dagny drew the sentries' plans on paper. In a foundry. She would like whatever is left of them, to find out what she did wrong.")),
                Part(49, "The Wyrm's Larder", "Where the forge's fire comes from, there is a ledge of bones and half-melted armor. Something keeps its leftovers here, and its children.",
                    new[] { emberWhelp, slagGolem }, Defeat(emberWhelp, 320), Defeat(slagGolem, 255),
                    new TowerBoss { Name = "Emberclaw, the Firstborn", Model = "ironhill-dragon-red", Scale = 1.1f, Family = EnemyFamily.Dragon, Edge = 0.8, Element = Element.Fire, ElementShare = 0.6, PowerScale = 0.9, SpitEvery = 3, SpitShare = 1.1, Line = "Mother says not to play with food. Mother is asleep." },
                    Gather("charcoal", "timber for charcoal", 720, "borin", "A masterwork wants a clean fire, and a clean fire wants charcoal. Borin has burned the furniture. He would rather not start on the beams.", "Woodcutting")),
                Part(50, "The Crucible", "The dwarves never built a furnace. They found one asleep, and for a thousand years they have been very, very quiet.",
                    new[] { emberWhelp, cinderWraith }, Defeat(emberWhelp, 395), Defeat(cinderWraith, 320),
                    new TowerBoss { Name = "Cinderax, the Forge Wyrm", Group = FloorBossGroup, Model = "ironhill-dragon-red", Scale = 1.8f, Family = EnemyFamily.Dragon, Edge = 0.7, Element = Element.Fire, ElementShare = 0.7, HealthPool = 1.25, PowerScale = 1.05, AttackInterval = 3, SpitEvery = 3, AddsAt = new[] { 0.75, 0.5, 0.25 }, AddsCount = 3, EnrageSeconds = 420, Line = "A thousand years you warmed your hands on me. Now I am awake." }),
            });
            // the sixth band, the Moonblossom Keep (2026-12-01, v0.9.8): a castle of the Samurai Empire pack under a
            // moon that never sets. Poison (0.35), weak to fire. Four looks of its own (sam-ashigaru, sam-kunoichi,
            // sam-tengu, sam-oni: the game makes their templates), Kyo's samurai, and the bunnies, cows and ducks that
            // follow the climb up. Six layouts for ten parts, two of them rooms.
            // Amounts and guardian edges from the simulator ("tower", "tower tune"); not measured with bots.
            var ashigaru = new TowerEnemy { Id = "ashigaru", Name = "Ashigaru Spearman", Model = "sam-ashigaru", Family = EnemyFamily.Humanoid, AttackInterval = 1.1 };
            var moonblade = new TowerEnemy { Id = "moonblade-samurai", Name = "Moonblade Samurai", Model = "kyojin-samurai", Family = EnemyFamily.Humanoid, LevelOffset = 3, AttackInterval = 1.2 };
            var kunoichi = new TowerEnemy { Id = "night-kunoichi", Name = "Night Kunoichi", Model = "sam-kunoichi", Family = EnemyFamily.Humanoid, LevelOffset = 1 };
            var tengu = new TowerEnemy { Id = "crow-tengu", Name = "Crow Tengu", Model = "sam-tengu", Family = EnemyFamily.Spirit, Style = AttackStyle.Magic, LevelOffset = 2, AttackInterval = 1.3 };
            var oni = new TowerEnemy { Id = "oni-brute", Name = "Oni Brute", Model = "sam-oni", Family = EnemyFamily.Spirit, LevelOffset = 3, AttackInterval = 1.5 };
            var moonRabbit = new TowerEnemy { Id = "moon-rabbit", Name = "Moon Rabbit", Model = "home-bunny", Family = EnemyFamily.Beast, LevelOffset = -2, AttackInterval = 1.1 };
            var mandarinDuckling = new TowerEnemy { Id = "mandarin-duckling", Name = "Mandarin Duckling", Model = "ironhill-lord-quackers", Family = EnemyFamily.Beast, LevelOffset = -1, AttackInterval = 1.2, Scale = 0.4f };
            var wagyu = new TowerEnemy { Id = "pampered-wagyu", Name = "Pampered Wagyu", Model = "home-cow", Family = EnemyFamily.Beast, LevelOffset = -1, AttackInterval = 1.5 };
            var yurei = new TowerEnemy { Id = "weeping-yurei", Name = "Weeping Yurei", Model = "ravebridge-tormented-soul", Family = EnemyFamily.Spirit, Style = AttackStyle.Magic, LevelOffset = 1, AttackInterval = 1.4 };
            var lanternGhost = new TowerEnemy { Id = "lantern-ghost", Name = "Lantern Ghost", Model = "df-wraith", Family = EnemyFamily.Spirit, Style = AttackStyle.Magic, AttackInterval = 1.3 };

            list.AddRange(new[]
            {
                Part(51, "The Castle Town", "The streets under the keep are swept every morning, by soldiers nobody has paid in a century. The paper lanterns light themselves, and follow you.",
                    new[] { ashigaru, lanternGhost }, Defeat(ashigaru, 310), Defeat(lanternGhost, 245),
                    new TowerBoss { Name = "Tax Collector Goro", Model = "sam-ashigaru", Scale = 2.3f, Family = EnemyFamily.Humanoid, Edge = 0.85, PowerScale = 1.1, Line = "You owe a hundred years of rice. With interest." }),
                Part(52, "The Moon Gardens", "Ponds, red bridges and little islands, all in bloom. The rabbits here pound rice cakes by moonlight. They have big mallets and no patience.",
                    new[] { moonRabbit, mandarinDuckling }, Defeat(moonRabbit, 300), Defeat(mandarinDuckling, 235),
                    new TowerBoss { Name = "Tsuki, the Rabbit in the Moon", Model = "home-bunny", Scale = 4.9f, Family = EnemyFamily.Beast, Edge = 0.85, PowerScale = 1.1, SlamEvery = 4, Line = "Hold still. The mochi must be pounded." },
                    Find("mallets", "Mochi Mallet", "Mochi Mallets", 4, "mochi", "Mochi's grandmother pounds four hundred rice cakes a day, and the moon rabbits keep borrowing her mallets. They do not bring them back. They do not bring back the rice cakes either.")),
                Part(53, "The Dojo", "A hundred students train here every night. None of them has gone home since the shogun fell asleep, and the lesson is always the same one.",
                    new[] { kunoichi, moonblade }, Defeat(kunoichi, 275), Defeat(moonblade, 225),
                    new TowerBoss { Name = "Sensei Iwao", Model = "kyojin-samurai", Scale = 2.3f, Family = EnemyFamily.Humanoid, Edge = 0.7, PowerScale = 1.1, AttackInterval = 2.2, SlamEvery = 4, Line = "Wax on. Wax off. Lights out." },
                    Gather("rice", "rice", 620, "mochi", "Four hundred rice cakes a day is a lot of rice, and the climbers eat the other half. Mochi's grandmother will take all the rice the stream can grow. She will also take help pounding it.", "Farming")),
                Part(54, "The Castle Walls", "White walls and blue roofs, one behind the other, and a gate yard between each. The crows on the tiles are too big, and they have hands.",
                    new[] { tengu, ashigaru }, Defeat(tengu, 320), Defeat(ashigaru, 255),
                    new TowerBoss { Name = "Karasu, King of the Roof Tiles", Model = "sam-tengu", Scale = 2.4f, Family = EnemyFamily.Spirit, Edge = 0.85, Style = AttackStyle.Magic, PowerScale = 0.9, HealthPool = 0.95, SpitEvery = 4, AddsAt = new[] { 0.66, 0.33 }, Line = "Caw. I mean: kneel." },
                    Find("tiles", "Roof Tile", "Roof Tiles", 4, "daigo", "The tengu pull tiles off the gatehouse roof and drop them on Gatekeeper Daigo. He has kept count. He wants four back, as evidence.")),
                Part(55, "The Pagoda", "Five floors, each a little colder than the one below. Somebody has been crying at the top for a very long time.",
                    new[] { yurei, kunoichi }, Defeat(yurei, 280), Defeat(kunoichi, 225),
                    new TowerBoss { Name = "The Lady of the Fifth Floor", Model = "ravebridge-tormented-soul", Scale = 2.6f, Family = EnemyFamily.Spirit, Edge = 0.85, SpitShare = 1.0, Style = AttackStyle.Magic, PowerScale = 0.9, HealthPool = 0.95, SpitEvery = 4, AddsAt = new[] { 0.66, 0.33 }, Line = "You climbed all this way. Stay." },
                    Gather("tea", "tea leaves and herbs", 640, "oolong", "Tea Master Oolong serves the weeping lady a cup every evening, at the pagoda's door, from a safe distance. It is the only thing that quiets her. He is out of tea.", "Gathering", "Farming")),
                Part(56, "The Pampered Paddock", "The shogun's cattle are brushed twice a day, sung to at night, and have never once been hurried. They do not like visitors.",
                    new[] { wagyu, ashigaru }, Defeat(wagyu, 450), Defeat(ashigaru, 355),
                    new TowerBoss { Name = "Grand Champion Marble", Model = "home-cow", Scale = 3.5f, Family = EnemyFamily.Beast, Edge = 1.0, Element = Element.Poison, ElementShare = 0.6, SpitEvery = 4, Line = "Mooo. Ptooey." },
                    Find("brushes", "Grooming Brush", "Grooming Brushes", 4, "sumire", "Madam Sumire lent the paddock her four best bath brushes for the Grand Champion's coat. The Grand Champion sat on them. She would like them back, and she would like not to know where they have been.")),
                Part(57, "The Lantern Bridge", "The long red bridge over the koi pond is lit by lanterns nobody hung there. Something small and very important rules the water under it.",
                    new[] { lanternGhost, mandarinDuckling }, Defeat(lanternGhost, 365), Defeat(mandarinDuckling, 295),
                    new TowerBoss { Name = "Lord Quackamoto of the Koi Pond", Model = "ironhill-lord-quackers", Scale = 1.5f, Family = EnemyFamily.Beast, Edge = 1.25, SpitShare = 0.9, SpitEvery = 4, Line = "Quack. Bow when you say that." },
                    Gather("fish", "fish for the bathhouse", 820, "sumire", "A guest of the Sleeping Carp is promised a hot bath and a fish supper. Lord Quackamoto has declared every fish in the castle his subject. Sumire needs fish from anywhere else.", "Fishing")),
                Part(58, "The Hall of a Thousand Mats", "The great training hall. You take your sandals off at the door. Something at the door takes them.",
                    new[] { oni, kunoichi }, Defeat(oni, 375), Defeat(kunoichi, 305),
                    new TowerBoss { Name = "Akaoni, the Doorman", Model = "sam-oni", Scale = 2.4f, Family = EnemyFamily.Spirit, Edge = 0.9, PowerScale = 1.2, AttackInterval = 3, SlamEvery = 3, Line = "NO SHOES ON THE MATS." },
                    Find("sandals", "Lost Sandal", "Lost Sandals", 5, "daigo", "Everyone leaves their sandals at the dojo door, and the oni eats them. Gatekeeper Daigo has stood his watch barefoot since spring. Five would do. They need not match.")),
                Part(59, "The Inner Gate", "The last gate before the keep, and the last of the shogun's guard. There were seven of them once.",
                    new[] { moonblade, tengu }, Defeat(moonblade, 320), Defeat(tengu, 255),
                    new TowerBoss { Name = "The Seventh Samurai", Model = "kyojin-samurai", Scale = 2.4f, Family = EnemyFamily.Humanoid, Edge = 0.75, PowerScale = 1.15, AttackInterval = 2.2, SlamEvery = 4, Line = "The other six retired. Nobody told me." },
                    Gather("cedar", "cedar timber", 720, "oolong", "The tea house has leaned a little further every year since the oni sat on it. Tea Master Oolong wants cedar for a new one, somewhere the oni cannot find.", "Woodcutting")),
                Part(60, "The Sleeping Shogun", "At the top of the keep the shogun sits in full armor with one hand on his sword. He has not moved in a hundred years. His guard changes every hour, on the hour.",
                    new[] { moonblade, kunoichi }, Defeat(moonblade, 480), Defeat(kunoichi, 390),
                    new TowerBoss { Name = "Shogun Kagemori, the Sleeping Blade", Group = FloorBossGroup, Model = "kyojin-samurai", Scale = 2.8f, Family = EnemyFamily.Humanoid, Edge = 0.8, Element = Element.Poison, ElementShare = 0.7, HealthPool = 1.25, PowerScale = 1.15, AttackInterval = 3, SpitEvery = 3, AddsAt = new[] { 0.75, 0.5, 0.25 }, AddsCount = 4, EnrageSeconds = 420, Line = "A hundred years with one hand on the hilt. You are very loud." }),
            });
            // the seventh band, the Starfall Court (2026-12-15, v0.9.8.5): an elven city of white stone in trees as tall as
            // mountains, under a sky whose stars keep falling. Ice (0.35, cold starlight), weak to lightning. Four looks
            // of its own (elf-knight, elf-rogue, elf-oracle, elf-queen: the game makes their templates), Eldara's elves,
            // and the bunnies, cows and ducks that follow the climb up. Six layouts for ten parts, two of them rooms.
            // Amounts and guardian edges from the simulator ("tower", "tower tune"); not measured with bots.
            var starwatch = new TowerEnemy { Id = "starwatch-sentinel", Name = "Starwatch Sentinel", Model = "eldara-elven-soldier", Family = EnemyFamily.Humanoid, AttackInterval = 1.1 };
            var silverleaf = new TowerEnemy { Id = "silverleaf-knight", Name = "Silverleaf Knight", Model = "elf-knight", Family = EnemyFamily.Humanoid, LevelOffset = 3, AttackInterval = 1.3 };
            var moonshade = new TowerEnemy { Id = "moonshade-rogue", Name = "Moonshade Rogue", Model = "elf-rogue", Family = EnemyFamily.Humanoid, LevelOffset = 1, AttackInterval = 0.9 };
            var oracle = new TowerEnemy { Id = "starfall-oracle", Name = "Starfall Oracle", Model = "elf-oracle", Family = EnemyFamily.Humanoid, Style = AttackStyle.Magic, LevelOffset = 2, AttackInterval = 1.3 };
            var starlightWisp = new TowerEnemy { Id = "starlight-wisp", Name = "Starlight Wisp", Model = "ravebridge-tormented-soul", Family = EnemyFamily.Spirit, Style = AttackStyle.Magic, AttackInterval = 1.3 };
            var hatchling = new TowerEnemy { Id = "starwyrm-hatchling", Name = "Starwyrm Hatchling", Model = "ironhill-dragon-white", Family = EnemyFamily.Dragon, LevelOffset = 2, AttackInterval = 1.3, Scale = 0.45f };
            var stardustBunny = new TowerEnemy { Id = "stardust-bunny", Name = "Stardust Bunny", Model = "home-bunny", Family = EnemyFamily.Beast, LevelOffset = -2, AttackInterval = 1.1 };
            var lunarHeifer = new TowerEnemy { Id = "lunar-heifer", Name = "Lunar Heifer", Model = "home-cow", Family = EnemyFamily.Beast, LevelOffset = -1, AttackInterval = 1.5 };
            var uglyDuckling = new TowerEnemy { Id = "ugly-duckling", Name = "Ugly Duckling", Model = "ironhill-lord-quackers", Family = EnemyFamily.Beast, LevelOffset = -1, AttackInterval = 1.2, Scale = 0.4f };

            list.AddRange(new[]
            {
                Part(61, "The Silver Stair", "White steps wind up the trunk of the first great tree, past gatehouses nobody has opened in four hundred years. The sentinels still check every name, against a list nobody has.",
                    new[] { starwatch, starlightWisp }, Defeat(starwatch, 320), Defeat(starlightWisp, 255),
                    new TowerBoss { Name = "Gatewarden Thessaly", Model = "eldara-elven-soldier", Scale = 2.3f, Family = EnemyFamily.Humanoid, Edge = 1.15, PowerScale = 1.1, Line = "The court is closed to visitors. It has been closed for four hundred years. Try again in spring." }),
                Part(62, "The Moonlit Glade", "Pools and waterfalls under a hollow of silver leaves. The stars that fall here go out with a hiss, and the bunnies eat the sparks.",
                    new[] { stardustBunny, uglyDuckling }, Defeat(stardustBunny, 310), Defeat(uglyDuckling, 245),
                    new TowerBoss { Name = "The Ugly Duckling, Finally a Swan", Model = "ironhill-lord-quackers", Scale = 1.5f, Family = EnemyFamily.Beast, Edge = 1.2, SpitShare = 0.9, SpitEvery = 4, Line = "HONK. I am a swan now. Everybody says so. I say so." },
                    Find("lanterns", "Star Lantern", "Star Lanterns", 4, "hollyhock", "Mother Hollyhock hangs a lantern in every window of the Lantern Root so the climbers can find their way down in the dark. The bunnies keep taking them to light their burrows. She would like four back.")),
                Part(63, "The Star Library", "Every star that ever fell is written down here, with the wish that went with it. The oracles are still reading. Nobody is allowed to talk, and nobody has.",
                    new[] { oracle, moonshade }, Defeat(oracle, 285), Defeat(moonshade, 235),
                    new TowerBoss { Name = "Archivist Quillon", Model = "elf-oracle", Scale = 2.3f, Family = EnemyFamily.Humanoid, Edge = 0.8, Style = AttackStyle.Magic, PowerScale = 0.9, HealthPool = 0.95, SpitEvery = 4, AddsAt = new[] { 0.66, 0.33 }, Line = "Shh. SHHH. Your book is overdue. It has been overdue for four hundred years." },
                    Gather("starmoss", "starmoss and silverleaf", 640, "tobias", "Tobias brews starmoss tea for anyone a falling star lands on. With climbers about that is a lot of people, and he is out.", "Gathering", "Farming")),
                Part(64, "The Bough Bridges", "Bridges of white stone hang between the great trees, a long way up. The starwyrm's young nest under them and come up to see who is walking on their roof.",
                    new[] { hatchling, starwatch }, Defeat(hatchling, 330), Defeat(starwatch, 265),
                    new TowerBoss { Name = "Glimmerwing", Model = "ironhill-dragon-white", Scale = 1.2f, Family = EnemyFamily.Dragon, Edge = 0.75, Element = Element.Ice, ElementShare = 0.6, AttackInterval = 3, SpitEvery = 3, Line = "Mother says the stars are mine. All of them. Also your snacks." },
                    Find("starlings", "Lost Starling", "Lost Starlings", 4, "wren", "Wren adopts every little star that lands in Glimmerroot. Four of them have rolled off along the bridges and she is very worried. They are probably fine. They are stars.")),
                Part(65, "The Observatory", "The court's astronomers watched the sky every night for a thousand years. Then it started falling on them, and they took it personally.",
                    new[] { starlightWisp, oracle }, Defeat(starlightWisp, 305), Defeat(oracle, 245),
                    new TowerBoss { Name = "Astronomer Vesper, Who Saw It Coming", Model = "eldara-elven-soldier", Scale = 2.3f, Family = EnemyFamily.Humanoid, Edge = 1.25, Style = AttackStyle.Magic, PowerScale = 0.9, HealthPool = 0.95, SpitEvery = 4, AddsAt = new[] { 0.66, 0.33 }, Line = "I predicted you. I did not predict the part where it hurts." },
                    Gather("silverwood", "silverwood timber", 640, "tobias", "Tobias wears out a broom a week sweeping up stars. Silverwood is the only wood they do not burn through, and the elves will not sell him any.", "Woodcutting")),
                Part(66, "The Moo-n Meadow", "A meadow high on the Silver Stair where the court kept its cattle. One of them jumped over the moon once, and none of them have let it go.",
                    new[] { lunarHeifer, starwatch }, Defeat(lunarHeifer, 335), Defeat(starwatch, 265),
                    new TowerBoss { Name = "The Cow That Jumped Over the Moon", Model = "home-cow", Scale = 3.5f, Family = EnemyFamily.Beast, Edge = 1.0, Element = Element.Ice, ElementShare = 0.6, SpitEvery = 4, Line = "Moo. It was a SMALL moon." },
                    Find("spoons", "Runaway Spoon", "Runaway Spoons", 4, "hollyhock", "The dish ran away with the spoon, and the other spoons went after them. Mother Hollyhock wants four back before supper, and she does not want to hear about the dish.")),
                Part(67, "The Wishing Falls", "Every coin ever wished on lies at the bottom of the falls, and every wish lies on top, still waiting. Some of them have gone strange.",
                    new[] { starlightWisp, uglyDuckling }, Defeat(starlightWisp, 320), Defeat(uglyDuckling, 260),
                    new TowerBoss { Name = "Comet, the Bunny Who Wished Too Hard", Model = "home-bunny", Scale = 4.9f, Family = EnemyFamily.Beast, Edge = 1.15, PowerScale = 1.1, SlamEvery = 4, Line = "I wished to be big. Nobody said how big." },
                    Gather("fish", "fish for the Lantern Root", 720, "hollyhock", "Mother Hollyhock feeds every climber who comes down the tree, and the fish in the glade are too pretty to eat. She needs plain ones, from anywhere else.", "Fishing")),
                Part(68, "The Hall of Whispers", "The library's back rooms, where the court kept the books nobody should read. The rogues of the moonshade keep them now, and they read all of them.",
                    new[] { moonshade, silverleaf }, Defeat(moonshade, 290), Defeat(silverleaf, 235),
                    new TowerBoss { Name = "Nightblade Sylvara", Model = "elf-rogue", Scale = 2.3f, Family = EnemyFamily.Humanoid, Edge = 0.9, PowerScale = 1.15, AttackInterval = 2.2, SlamEvery = 4, Line = "You did not see me. You still do not. No, the other way." },
                    Find("books", "Overdue Book", "Overdue Books", 5, "lirael", "Warden Lirael borrowed five books from the court's library the week the first star fell. They are four hundred years overdue. She would like them back on the shelf before the fine gets any bigger.")),
                Part(69, "The Highest Bough", "The last bridge before the throne, held by the last of the court's knights. He has held it a long time.",
                    new[] { silverleaf, hatchling }, Defeat(silverleaf, 315), Defeat(hatchling, 250),
                    new TowerBoss { Name = "Ser Aldaris, the Last Knight of Autumn", Model = "elf-knight", Scale = 2.4f, Family = EnemyFamily.Humanoid, Edge = 0.95, PowerScale = 1.15, AttackInterval = 2.2, SlamEvery = 4, Line = "I swore to hold this bridge until the last leaf fell. It is an evergreen." },
                    Gather("silver", "silver ore", 700, "lirael", "Warden Lirael is having a new key made for the silver gate. The old one is inside, with everyone who went in to fetch it.", "Mining")),
                Part(70, "The Starfall Throne", "At the top of the highest tree the queen sits under the open sky and watches the last of her stars. When it falls, she has said, so will everyone.",
                    new[] { silverleaf, oracle }, Defeat(silverleaf, 370), Defeat(oracle, 300),
                    new TowerBoss { Name = "Queen Ilyvaine, the Last Star", Group = FloorBossGroup, Model = "elf-queen", Scale = 2.8f, Family = EnemyFamily.Humanoid, Edge = 0.7, Style = AttackStyle.Magic, Element = Element.Ice, ElementShare = 0.7, HealthPool = 1.25, PowerScale = 0.8, AttackInterval = 3, SpitEvery = 3, AddsAt = new[] { 0.75, 0.5, 0.25 }, AddsCount = 4, EnrageSeconds = 420, Line = "I wished on every star in the sky, and every one of them fell. I will not fall alone." }),
            });

            // the eighth band, the Sunken Fleet (2026-12-26): the floor of a sea that hangs overhead. Lightning (0.35, eels
            // and jellyfish), weak to poison. Eight looks of its own (sea-sailor, sea-siren, sea-brute, sea-crab, sea-jelly,
            // sea-figurehead, sea-commodore, sea-captain: the game makes their templates), the skeletons from Ravebridge,
            // and the bunny and the cow that follow the climb up. Six layouts for ten parts, two of them rooms. Amounts and
            // guardian edges from the simulator ("tower", "tower tune"); not measured with bots.
            var drowned = new TowerEnemy { Id = "drowned-sailor", Name = "Drowned Sailor", Model = "sea-sailor", Family = EnemyFamily.Undead, AttackInterval = 1.1 };
            var deckhand = new TowerEnemy { Id = "bone-deckhand", Name = "Bone Deckhand", Model = "ravebridge-skeleton", Family = EnemyFamily.Undead, LevelOffset = -1, AttackInterval = 1.0 };
            var snapclaw = new TowerEnemy { Id = "snapclaw-crab", Name = "Snapclaw Crab", Model = "sea-crab", Family = EnemyFamily.Beast, LevelOffset = 1, AttackInterval = 1.2 };
            var jelly = new TowerEnemy { Id = "lantern-jelly", Name = "Lantern Jelly", Model = "sea-jelly", Family = EnemyFamily.Beast, Style = AttackStyle.Magic, AttackInterval = 1.3 };
            var siren = new TowerEnemy { Id = "tideless-siren", Name = "Tideless Siren", Model = "sea-siren", Family = EnemyFamily.Humanoid, Style = AttackStyle.Magic, LevelOffset = 2, AttackInterval = 1.3 };
            var barnacleBrute = new TowerEnemy { Id = "barnacle-brute", Name = "Barnacle Brute", Model = "sea-brute", Family = EnemyFamily.Humanoid, LevelOffset = 3, AttackInterval = 1.4 };
            var seaBunny = new TowerEnemy { Id = "sea-bunny", Name = "Sea Bunny", Model = "sea-bunny", Family = EnemyFamily.Beast, LevelOffset = -2, AttackInterval = 1.1 };
            var saltCow = new TowerEnemy { Id = "salt-cow", Name = "Salt Cow", Model = "sea-cow", Family = EnemyFamily.Beast, LevelOffset = -1, AttackInterval = 1.5 };

            list.AddRange(new[]
            {
                Part(71, "The Ship Graveyard", "A hundred ships lie on their sides in the sand, right where the water let go of them. Nobody told the crews they could get off.",
                    new[] { drowned, deckhand }, Defeat(drowned, 310), Defeat(deckhand, 250),
                    new TowerBoss { Name = "First Mate Soggs", Model = "sea-sailor", Scale = 2.3f, Family = EnemyFamily.Undead, Edge = 0.8, Line = "All hands on deck! ...Where did everybody put the deck?" }),
                Part(72, "The Kelp Forest", "The kelp still sways as if there were a current. The jellies still drift. Everyone down here is pretending very hard.",
                    new[] { snapclaw, jelly }, Defeat(snapclaw, 315), Defeat(jelly, 250),
                    new TowerBoss { Name = "Old Pinchy", Model = "sea-crab", Scale = 3.2f, Family = EnemyFamily.Beast, Edge = 0.8, SlamEvery = 4, Line = "I have walked sideways since before you were born, and I have NEVER bumped into anyone. Move." },
                    Find("bottles", "Sealed Bottle", "Sealed Bottles", 4, "pearl", "Little Pearl posts her letters by bottle, and with no sea to carry them they roll into the kelp and stay there. She would like four of them back so she can send them again.")),
                Part(73, "The Skull Cave", "Smugglers hid here because no ship could reach it. Now anybody can walk in, and they are furious about it.",
                    new[] { siren, deckhand }, Defeat(siren, 275), Defeat(deckhand, 245),
                    new TowerBoss { Name = "Melusara, the Siren Who Knows One Song", Model = "sea-siren", Scale = 2.3f, Family = EnemyFamily.Humanoid, Edge = 0.75, HealthPool = 0.95, PowerScale = 0.9, Style = AttackStyle.Magic, SpitEvery = 4, AddsAt = new[] { 0.66, 0.33 }, Line = "You have heard it before? Everybody has heard it before. You will hear it AGAIN." },
                    Gather("oil", "lamp oil herbs", 640, "maren", "Keeper Maren's lamp has burned every night for a hundred years, and whale oil is out of the question: she knows the whale. She presses her oil from herbs and seeds now, and it takes a lot of them.", "Gathering", "Farming")),
                Part(74, "The Sunken Port", "The harbor town went down with its flags up. It stands dry again, a little crooked, and the harbor office is open for fines.",
                    new[] { barnacleBrute, drowned }, Defeat(barnacleBrute, 300), Defeat(drowned, 245),
                    new TowerBoss { Name = "Harbormaster Brine", Model = "sea-brute", Scale = 2.2f, Family = EnemyFamily.Humanoid, Edge = 0.75, AttackInterval = 2.5, SlamEvery = 4, Line = "You cannot park that here. You cannot park YOU here." },
                    Find("fishsigns", "Fresh Fish Sign", "Fresh Fish Signs", 4, "haddock", "Old Haddock had four signs in the port that said FRESH FISH DAILY. He would like them taken down and brought to him. No, he does not want to talk about it.")),
                Part(75, "The Flagship", "Four decks of the proudest ship that ever sank. The dining hall is laid for two hundred, and the soup has been cold for a century.",
                    new[] { siren, deckhand }, Defeat(siren, 285), Defeat(deckhand, 250),
                    new TowerBoss { Name = "Quartermaster Grudge", Model = "ravebridge-skeleton", Scale = 2.6f, Family = EnemyFamily.Undead, Edge = 0.7, PowerScale = 0.93, AddsAt = new[] { 0.66, 0.33 }, Line = "One biscuit is missing from the stores. ONE. I have waited a hundred years for someone to blame." },
                    Gather("planks", "ship timber", 640, "bess", "The Dry Anchor is the back half of a ship, and the front half keeps trying to follow it. Bess Barnacle needs timber to prop up the bar before somebody spills something.", "Woodcutting")),
                Part(76, "The Low Tide Meadow", "Seagrass grows between the wrecks, and where there is grass there is a cow. Nobody knows how. Nobody has dared to ask.",
                    new[] { saltCow, drowned }, Defeat(saltCow, 330), Defeat(drowned, 260),
                    new TowerBoss { Name = "The Sea Cow", Model = "sea-cow", Scale = 3.5f, Family = EnemyFamily.Beast, Edge = 0.7, PowerScale = 0.8, Element = Element.Lightning, ElementShare = 0.6, SpitEvery = 4, Line = "Moo. Blub. Moo." },
                    Find("teaspoons", "Silver Teaspoon", "Silver Teaspoons", 4, "bess", "Bess Barnacle's good teaspoons went down with the ship, and then so did the sea. Four of them are lying out there in the seagrass, probably being licked.")),
                Part(77, "The Bubbling Deep", "The deepest hollow in the kelp still has air bubbles coming up through the sand. Something underneath is holding its breath.",
                    new[] { jelly, seaBunny }, Defeat(jelly, 315), Defeat(seaBunny, 260),
                    new TowerBoss { Name = "Bubbles, the Bunny Who Held His Breath", Model = "sea-bunny", Scale = 4.9f, Family = EnemyFamily.Beast, Edge = 0.8, SlamEvery = 4, Line = "Mmmf. MMMF. Mmmmf mmf MMMF!" },
                    Gather("catch", "fish for Old Haddock", 700, "haddock", "Old Haddock's stall has been empty since the tide went out. Put some fish on it, any fish, before he starts painting rocks again.", "Fishing")),
                Part(78, "The Smugglers' Vault", "The back of the cave, where they kept the good loot. The statues from the bows of the ships have moved in, and they are tired of being pointed at things.",
                    new[] { siren, barnacleBrute }, Defeat(siren, 285), Defeat(barnacleBrute, 230),
                    new TowerBoss { Name = "The Figurehead, Who Got Tired of Pointing", Model = "sea-figurehead", Scale = 2.5f, Family = EnemyFamily.Construct, Edge = 0.8, AttackInterval = 2.5, SlamEvery = 4, Line = "Forty years. Forty years I pointed the way, in the rain, and nobody once asked where I wanted to go." },
                    Find("charts", "Water-stained Chart", "Water-stained Charts", 5, "maren", "The smugglers knew every way through the maelstrom, and they drew them all down. Keeper Maren wants the five charts they hid, before somebody uses them to wrap fish. If there were any fish.")),
                Part(79, "The Drowned Fort", "The fort at the top of the port fired on everything that came near for thirty years. It has run out of ships. It has not run out of cannonballs.",
                    new[] { barnacleBrute, snapclaw }, Defeat(barnacleBrute, 310), Defeat(snapclaw, 245),
                    new TowerBoss { Name = "Commodore Eelbeard", Model = "sea-commodore", Scale = 2.4f, Family = EnemyFamily.Humanoid, Edge = 0.7, PowerScale = 0.96, AttackInterval = 2.4, SlamEvery = 4, Line = "Do not touch the beard. It is not a beard. It is several eels, and we have an understanding." },
                    Gather("iron", "iron ore", 700, "maren", "The lighthouse stair has rusted through on every step but one. Keeper Maren jumps. She is a hundred and four, and she would like the other steps back.", "Mining")),
                Part(80, "The Maelstrom", "The last whirlpool stopped in the middle of its turn when the sea let go. Its eye is as quiet as a church, and the captain who sailed into it is still there.",
                    new[] { drowned, siren }, Defeat(drowned, 370), Defeat(siren, 300),
                    new TowerBoss { Name = "Captain Fathom, Who Never Came Up", Group = FloorBossGroup, Model = "sea-captain", Scale = 2.8f, Family = EnemyFamily.Undead, Edge = 0.7, HealthPool = 1.25, PowerScale = 0.75, AttackInterval = 3, Element = Element.Lightning, ElementShare = 0.7, SlamEvery = 5, SpitEvery = 3, SpitShare = 0.65, Arms = 3, AddsAt = new[] { 0.75, 0.5, 0.25 }, AddsCount = 4, EnrageSeconds = 420, Line = "A captain goes down with his ship. Then the sea left, and nobody has told me what a captain does after that." }),
            });

            // the ninth band, the Everlasting Noon (2026-12-28): an empire of marble on the clouds where the emperor stopped
            // the sun. Fire (0.4), weak to ice. Looks of its own (noon-legionary, noon-centurion, noon-senator, noon-statue,
            // noon-gorgon, noon-grape, noon-calf, noon-bunny, and the guardians'; the game makes their templates) and
            // Atria's gladiators. Six layouts for ten parts, two of them rooms. Amounts and guardian edges from the
            // simulator ("tower", "tower tune"); not measured with bots.
            var legionary = new TowerEnemy { Id = "sun-legionary", Name = "Sun Legionary", Model = "noon-legionary", Family = EnemyFamily.Humanoid, AttackInterval = 1.1 };
            var centurion = new TowerEnemy { Id = "overtime-centurion", Name = "Overtime Centurion", Model = "noon-centurion", Family = EnemyFamily.Humanoid, LevelOffset = 3, AttackInterval = 1.3 };
            var senator = new TowerEnemy { Id = "sleepless-senator", Name = "Sleepless Senator", Model = "noon-senator", Family = EnemyFamily.Humanoid, Style = AttackStyle.Magic, LevelOffset = 1, AttackInterval = 1.4 };
            var statue = new TowerEnemy { Id = "restless-statue", Name = "Restless Statue", Model = "noon-statue", Family = EnemyFamily.Construct, LevelOffset = 2, AttackInterval = 1.4 };
            var gorgon = new TowerEnemy { Id = "bathhouse-gorgon", Name = "Bathhouse Gorgon", Model = "noon-gorgon", Family = EnemyFamily.Humanoid, Style = AttackStyle.Magic, LevelOffset = 2, AttackInterval = 1.3 };
            var sunburnt = new TowerEnemy { Id = "sunburnt-gladiator", Name = "Sunburnt Gladiator", Model = "atria-gladiator", Family = EnemyFamily.Humanoid, LevelOffset = 1, AttackInterval = 1.1 };
            var sourGrape = new TowerEnemy { Id = "sour-grapes", Name = "Sour Grapes", Model = "noon-grape", Family = EnemyFamily.Beast, LevelOffset = -1, AttackInterval = 1.0 };
            var goldenCalf = new TowerEnemy { Id = "golden-calf", Name = "Golden Calf", Model = "noon-calf", Family = EnemyFamily.Beast, LevelOffset = -1, AttackInterval = 1.5 };
            var sandalBunny = new TowerEnemy { Id = "sandaled-bunny", Name = "Sandaled Bunny", Model = "noon-bunny", Family = EnemyFamily.Beast, LevelOffset = -2, AttackInterval = 1.0 };

            list.AddRange(new[]
            {
                Part(81, "The Sun Steps", "A thousand white steps climb out of the clouds, and there is a guard on every landing. Their shift ends at sundown.",
                    new[] { legionary, sandalBunny }, Defeat(legionary, 310), Defeat(sandalBunny, 250),
                    new TowerBoss { Name = "Centurion Maximus Minor", Model = "noon-centurion", Scale = 2.2f, Family = EnemyFamily.Humanoid, Edge = 0.7, PowerScale = 0.94, SlamEvery = 4, Line = "I was promised a lunch break. A thousand years ago. It has been lunchtime EVER SINCE." }),
                Part(82, "The Golden Fields", "The wheat has been ripe for a thousand years. Nobody will cut it before evening. That is when you cut wheat.",
                    new[] { goldenCalf, legionary }, Defeat(goldenCalf, 315), Defeat(legionary, 250),
                    new TowerBoss { Name = "The Golden Calf, All Grown Up", Model = "noon-calf", Scale = 3.5f, Family = EnemyFamily.Beast, Edge = 0.7, PowerScale = 0.97, SlamEvery = 4, Line = "Moo. You may kneel. Moo." },
                    Find("sickles", "Rusty Sickle", "Rusty Sickles", 4, "vesper", "The reapers put their sickles down at noon to wait for the cool of the evening. Vesper would like four of them picked up before somebody sits on one.")),
                Part(83, "The Baths", "Hot rooms, hotter rooms, and one cold pool that everybody is fighting over. The ladies with the snakes got there first.",
                    new[] { gorgon, sunburnt }, Defeat(gorgon, 275), Defeat(sunburnt, 245),
                    new TowerBoss { Name = "Stheno, Who Just Wants a Quiet Bath", Model = "noon-gorgon", Scale = 2.3f, Family = EnemyFamily.Humanoid, Edge = 0.7, HealthPool = 0.95, PowerScale = 0.81, Style = AttackStyle.Magic, SpitEvery = 4, AddsAt = new[] { 0.66, 0.33 }, Line = "One hour. One. Without anybody running in, screaming, and turning to stone." },
                    Gather("herbs", "sleeping herbs", 640, "nona", "Nona Umbra stuffs her pillows with herbs that are supposed to make you drowsy. After a thousand years it takes a very large pillow.", "Gathering", "Farming")),
                Part(84, "The Forum", "Everything is for sale, everything is taxed, and the tax is due at the end of the day. The interest is remarkable.",
                    new[] { centurion, senator }, Defeat(centurion, 300), Defeat(senator, 245),
                    new TowerBoss { Name = "Avaritius, Collector of Taxes", Model = "noon-taxman", Scale = 2.2f, Family = EnemyFamily.Humanoid, Edge = 0.7, PowerScale = 0.89, AttackInterval = 2.5, AddsAt = new[] { 0.66, 0.33 }, Line = "Entry tax. Standing tax. Looking at me tax. And a thousand years of sunlight, per window." },
                    Find("dials", "Honest Sundial", "Honest Sundials", 4, "titus", "Titus Gnomon sold four sundials to the forum, and the collector took every one as tax. They all say noon. Titus wants them back anyway. He is attached to them.")),
                Part(85, "The Senate", "The session was to end at sundown. It is still in session. There are eleven speakers left on the list, and the first one is not done.",
                    new[] { senator, centurion }, Defeat(senator, 285), Defeat(centurion, 250),
                    new TowerBoss { Name = "Senator Verbosus, Still Speaking", Model = "noon-senator", Scale = 2.4f, Family = EnemyFamily.Humanoid, Edge = 0.72, PowerScale = 0.85, Style = AttackStyle.Magic, SpitEvery = 4, Line = "...and furthermore, to come to my FIRST point, which I shall divide into forty parts..." },
                    Gather("benches", "wood for benches", 640, "vesper", "Half the senate has stood up for a thousand years because the benches gave out. Vesper thinks they would stop shouting if they could sit down.", "Woodcutting")),
                Part(86, "The Aqueduct", "The water runs along the top of the arches, and so does the emperor's post. The post is faster.",
                    new[] { sandalBunny, legionary }, Defeat(sandalBunny, 330), Defeat(legionary, 260),
                    new TowerBoss { Name = "Hopulus the Swift", Model = "noon-bunny", Scale = 4.6f, Family = EnemyFamily.Beast, Edge = 0.7, PowerScale = 0.86, AttackInterval = 2.2, SlamEvery = 5, Line = "Message for you! It says OW." },
                    Find("letters", "Undelivered Letter", "Undelivered Letters", 4, "lucilla", "Lucilla posted four letters to the emperor asking when it might get dark. Hopulus delivers everything within the day. There is only the one day, so he is in no hurry.")),
                Part(87, "The Vineyards", "Grapes that hang in the sun for a thousand years get strong. Then they get opinions.",
                    new[] { sourGrape, goldenCalf }, Defeat(sourGrape, 330), Defeat(goldenCalf, 260),
                    new TowerBoss { Name = "The Vintner, Nine Cups In", Model = "noon-vintner", Scale = 2.4f, Family = EnemyFamily.Humanoid, Edge = 0.7, PowerScale = 0.93, SlamEvery = 4, Line = "Happy hour! It is ALWAYS happy hour. Help. Please. Cheers!" },
                    Gather("supper", "food for a supper", 700, "nona", "Nobody in Longnoon has had supper since the sun stopped. Lunch, yes. Nona Umbra means to cook one real supper, for everybody, and to call it that.", "Farming", "Fishing")),
                Part(88, "The Sculpture Hall", "Every statue in the hall was made from life. Some of them were made rather quickly, by a lady with snakes. They would like a word.",
                    new[] { statue, gorgon }, Defeat(statue, 285), Defeat(gorgon, 230),
                    new TowerBoss { Name = "The Statue That Moved", Model = "noon-statue", Scale = 2.5f, Family = EnemyFamily.Construct, Edge = 0.7, PowerScale = 0.91, AttackInterval = 2.6, SlamEvery = 3, Line = "You blinked." },
                    Find("noses", "Marble Nose", "Marble Noses", 5, "lucilla", "The statues have lost their noses, as statues do. Lucilla has promised to glue five of them back on if they stop standing outside her window.")),
                Part(89, "The Triumphal Way", "Every hero of the empire gets one walk down this road, with flowers. The champion has been walking it for a thousand years, and the flowers have not wilted either.",
                    new[] { sunburnt, centurion }, Defeat(sunburnt, 310), Defeat(centurion, 245),
                    new TowerBoss { Name = "Aurelia, Champion of a Thousand Years", Model = "noon-champion", Scale = 2.3f, Family = EnemyFamily.Humanoid, Edge = 0.7, PowerScale = 0.83, AttackInterval = 2.3, SlamEvery = 4, Line = "Undefeated. Eleven thousand fights. Do you know how badly I want to lose one and go HOME?" },
                    Gather("brass", "ore for a great dial", 700, "titus", "Titus Gnomon is building a dial so large that the emperor will have to look at it. It needs more brass than he has ever seen in one place.", "Mining")),
                Part(90, "The Colosseum", "The stands are full, and nobody in them has moved for a very long time. The sun hangs over the sand on golden chains, and the emperor holds the other end.",
                    new[] { legionary, statue }, Defeat(legionary, 370), Defeat(statue, 300),
                    new TowerBoss { Name = "Emperor Solarius, Who Stopped the Sun", Group = FloorBossGroup, Model = "noon-emperor", Scale = 2.8f, Family = EnemyFamily.Humanoid, Edge = 0.7, HealthPool = 1.25, PowerScale = 0.6, AttackInterval = 3, Element = Element.Fire, ElementShare = 0.7, SlamEvery = 6, SpitEvery = 5, SpitShare = 0.6, Shades = 6, AddsAt = new[] { 0.75, 0.5, 0.25 }, AddsCount = 4, EnrageSeconds = 420, Line = "It is noon. It is MY noon. The games are not over until I say so, and I will never, ever say so." }),
            });
            AddGateItems(list);
            return list;
        }

        /// <summary>
        ///     The first band's layouts (Zerratar 2026-11-07: floors should look different, and some should be real
        ///     dungeons): the overgrown courtyard, a drowned marsh, and the crypt under the halls.
        /// </summary>
        public const string Overgrown = "Tower_Overgrown";
        public const string Marsh = "Tower_Marsh";
        public const string Crypt = "Tower_Crypt";

        /// <summary>The second band's layouts: a glacier valley under the open sky and the ice vault inside the tower.</summary>
        public const string Glacier = "Tower_Glacier";
        public const string FrostVault = "Tower_FrostVault";

        /// <summary>The third band's layouts: the cloud docks on a rock above the clouds, and the storm hall inside the spire.</summary>
        public const string SkyDocks = "Tower_SkyDocks";
        public const string StormSpire = "Tower_StormSpire";

        /// <summary>
        ///     The fourth band's layouts (the owner, 2026-12-01: more layouts a floor, so the climb does not repeat itself):
        ///     the outer bailey under the open sky, the dungeons, the great hall, the wall walk between the towers, the
        ///     bone chapel with the crypt under it, and the throne room, which only the floor boss's part uses.
        /// </summary>
        public const string Bailey = "Tower_Bailey";
        public const string Dungeons = "Tower_Dungeons";
        public const string GreatHall = "Tower_GreatHall";
        public const string Ramparts = "Tower_Ramparts";
        public const string Ossuary = "Tower_Ossuary";
        public const string ThroneRoom = "Tower_ThroneRoom";

        /// <summary>
        ///     The fifth band's layouts (the Emberforge Deeps): the ash road up the lava field and the slag pits are open
        ///     places, the mines, the foundry and the rune vault are places of rooms, and the crucible is the floor boss's.
        /// </summary>
        public const string AshRoad = "Tower_AshRoad";
        public const string Mines = "Tower_Mines";
        public const string Foundry = "Tower_Foundry";
        public const string SlagPits = "Tower_SlagPits";
        public const string RuneVault = "Tower_RuneVault";
        public const string Crucible = "Tower_Crucible";

        /// <summary>
        ///     The sixth band's layouts (the Moonblossom Keep): the castle town, the moon gardens and the castle walls
        ///     (long and narrow) are open places, the dojo and the pagoda are places of rooms, and the keep's hall is the
        ///     floor boss's.
        /// </summary>
        public const string CastleTown = "Tower_CastleTown";
        public const string Gardens = "Tower_Gardens";
        public const string Dojo = "Tower_Dojo";
        public const string CastleWalls = "Tower_CastleWalls";
        public const string Pagoda = "Tower_Pagoda";
        public const string Tenshu = "Tower_Tenshu";

        /// <summary>
        ///     The seventh band's layouts (the Starfall Court): the silver stair up the first tree, the moonlit glade and
        ///     the bough bridges (long and narrow, between the trees) are open places, the star library and the
        ///     observatory are places of rooms, and the starfall throne is the floor boss's.
        /// </summary>
        public const string SilverStair = "Tower_SilverStair";
        public const string Glade = "Tower_Glade";
        public const string StarLibrary = "Tower_StarLibrary";
        public const string BoughBridges = "Tower_BoughBridges";
        public const string Observatory = "Tower_Observatory";
        public const string StarThrone = "Tower_StarThrone";

        /// <summary>
        ///     The eighth band's layouts (the Sunken Fleet): the ship graveyard, the kelp forest and the drowned port's
        ///     street up to its fort are open places, the smugglers' cave and the flagship's decks are places of rooms, and
        ///     the eye of the maelstrom is the floor boss's.
        /// </summary>
        public const string ShipGraveyard = "Tower_ShipGraveyard";
        public const string KelpForest = "Tower_KelpForest";
        public const string SmugglersCave = "Tower_SmugglersCave";
        public const string SunkenPort = "Tower_SunkenPort";
        public const string Flagship = "Tower_Flagship";
        public const string Maelstrom = "Tower_Maelstrom";

        /// <summary>
        ///     The ninth band's layouts (the Everlasting Noon): the sun steps under the aqueduct, the vineyards and the forum
        ///     are open places, the baths and the senate are places of rooms, and the colosseum is the floor boss's.
        /// </summary>
        public const string SunSteps = "Tower_SunSteps";
        public const string Vineyards = "Tower_Vineyards";
        public const string Baths = "Tower_Baths";
        public const string Forum = "Tower_Forum";
        public const string Senate = "Tower_Senate";
        public const string Colosseum = "Tower_Colosseum";

        // ---- A floor's areas: the places round its town (docs/tower-worlds-proposal.md section 13) ------------------
        // A floor is a town with areas around it. An area is one layout (the courtyard, the marsh, the crypt) and the
        // parts fought there; the floor map in the game and on the website is drawn from this. Any number of layouts
        // and parts works: nothing here counts on three areas or ten parts.

        /// <summary>What players call a layout as a place on the floor map: "The Crypt".</summary>
        public static string AreaName(string layout)
        {
            switch (layout)
            {
                case Overgrown: return "The Courtyard";
                case Marsh: return "The Drowned Marsh";
                case Crypt: return "The Crypt";
                case Glacier: return "The Glacier";
                case FrostVault: return "The Ice Vault";
                case SkyDocks: return "The Sky Docks";
                case StormSpire: return "The Spire's Crown";
                case Bailey: return "The Outer Bailey";
                case Dungeons: return "The Dungeons";
                case GreatHall: return "The Great Hall";
                case Ramparts: return "The Ramparts";
                case Ossuary: return "The Bone Chapel";
                case ThroneRoom: return "The Throne Room";
                case AshRoad: return "The Ash Road";
                case Mines: return "The Deep Mines";
                case Foundry: return "The Foundry";
                case SlagPits: return "The Slag Pits";
                case RuneVault: return "The Rune Vault";
                case Crucible: return "The Crucible";
                case CastleTown: return "The Castle Town";
                case Gardens: return "The Moon Gardens";
                case Dojo: return "The Dojo";
                case CastleWalls: return "The Castle Walls";
                case Pagoda: return "The Pagoda";
                case Tenshu: return "The Keep's Hall";
                case SilverStair: return "The Silver Stair";
                case Glade: return "The Moonlit Glade";
                case StarLibrary: return "The Star Library";
                case BoughBridges: return "The Bough Bridges";
                case Observatory: return "The Observatory";
                case StarThrone: return "The Starfall Throne";
                case ShipGraveyard: return "The Ship Graveyard";
                case KelpForest: return "The Kelp Forest";
                case SmugglersCave: return "The Skull Cave";
                case SunkenPort: return "The Sunken Port";
                case Flagship: return "The Flagship";
                case Maelstrom: return "The Maelstrom";
                case SunSteps: return "The Sun Steps";
                case Vineyards: return "The Vineyards";
                case Baths: return "The Baths";
                case Forum: return "The Forum";
                case Senate: return "The Senate";
                case Colosseum: return "The Colosseum";
            }
            if (string.IsNullOrEmpty(layout)) return "";
            return layout.StartsWith("Tower_") ? layout.Substring(6) : layout;
        }

        private static readonly Dictionary<int, TowerArea[]> areasByFloor = new Dictionary<int, TowerArea[]>();

        /// <summary>
        ///     The areas of a floor, in the order the climb first reaches them, each with its parts in climbing order.
        ///     Empty for a floor that does not exist.
        /// </summary>
        public static IReadOnlyList<TowerArea> AreasOf(int floor)
        {
            lock (areasByFloor)
            {
                if (areasByFloor.TryGetValue(floor, out var known)) return known;
                var band = FloorInfo(floor);
                var list = new List<TowerArea>();
                if (band != null)
                {
                    var steps = new Dictionary<string, List<int>>();
                    for (var step = band.FirstFloor; step <= band.LastFloor; step++)
                    {
                        var part = Get(step);
                        if (part == null) continue;
                        var layout = part.Layout ?? "";
                        if (!steps.TryGetValue(layout, out var of))
                        {
                            steps[layout] = of = new List<int>();
                            list.Add(new TowerArea { Floor = floor, Layout = layout, Name = AreaName(layout) });
                        }
                        of.Add(step);
                    }
                    foreach (var area in list) area.Steps = steps[area.Layout].ToArray();
                }
                return areasByFloor[floor] = list.ToArray();
            }
        }

        /// <summary>The area a step is fought in, or null when the step does not exist.</summary>
        public static TowerArea AreaOf(int step)
        {
            var part = Get(step);
            if (part == null) return null;
            foreach (var area in AreasOf(part.Floor)) if (area.Layout == (part.Layout ?? "")) return area;
            return null;
        }

        private static string LayoutOf(int number)
        {
            switch (number)
            {
                case 3: case 8: return Marsh;
                case 4: case 7: case 9: case 10: return Crypt;
                case 11: case 12: case 15: case 16: case 19: return Glacier;
                case 13: case 14: case 17: case 18: case 20: return FrostVault;
                case 21: case 22: case 23: case 25: case 27: case 29: return SkyDocks;
                case 24: case 26: case 28: case 30: return StormSpire;
                case 31: case 36: return Bailey;
                case 32: case 37: return Dungeons;
                case 33: return GreatHall;
                case 34: case 38: return Ramparts;
                case 35: case 39: return Ossuary;
                case 40: return ThroneRoom;
                case 41: case 46: return AshRoad;
                case 42: case 47: return Mines;
                case 43: case 48: return Foundry;
                case 44: case 49: return SlagPits;
                case 45: return RuneVault;
                case 50: return Crucible;
                case 51: case 56: return CastleTown;
                case 52: case 57: return Gardens;
                case 53: case 58: return Dojo;
                case 54: case 59: return CastleWalls;
                case 55: return Pagoda;
                case 60: return Tenshu;
                case 61: case 66: return SilverStair;
                case 62: case 67: return Glade;
                case 63: case 68: return StarLibrary;
                case 64: case 69: return BoughBridges;
                case 65: return Observatory;
                case 70: return StarThrone;
                case 71: case 76: return ShipGraveyard;
                case 72: case 77: return KelpForest;
                case 73: case 78: return SmugglersCave;
                case 74: case 79: return SunkenPort;
                case 75: return Flagship;
                case 80: return Maelstrom;
                case 81: case 86: return SunSteps;
                case 82: case 87: return Vineyards;
                case 83: case 88: return Baths;
                case 84: case 89: return Forum;
                case 85: return Senate;
                case 90: return Colosseum;
                default: return Overgrown;
            }
        }

        /// <summary>
        ///     One part: its monsters, its guardian and its objectives. The two kill objectives come first (the simplest
        ///     case), then whatever else the part asks for (<see cref="Gather"/>, <see cref="Find"/>), and last, added
        ///     here, the guardian itself, which opens when the others are done.
        /// </summary>
        private static TowerFloorDefinition Part(int number, string name, string description, TowerEnemy[] enemies, TowerObjective q1, TowerObjective q2, TowerBoss boss, params TowerObjective[] more)
        {
            if (boss.Id == null) boss.Id = "boss-" + number;
            var objectives = new List<TowerObjective> { q1, q2 };
            if (more != null) objectives.AddRange(more);
            objectives.Add(new TowerObjective
            {
                Id = GuardianId,
                Kind = TowerObjectiveKind.Guardian,
                Target = boss.Id,
                Amount = 1,
                Text = "Defeat " + boss.Name,
            });
            return new TowerFloorDefinition
            {
                Number = number,
                Name = name,
                Description = description,
                Level = Level(number),
                GroupSize = SuggestedGroup,
                Layout = LayoutOf(number),
                Enemies = enemies,
                Objectives = objectives.ToArray(),
                Boss = boss,
            };
        }

        /// <summary>The group a part and its guardian are made for; scaling by pressure measures a group against it.</summary>
        public const int SuggestedGroup = 5;

        /// <summary>
        ///     The group a floor boss is made for. Its fixed numbers were set (2026-11-08) so that five players at its
        ///     level lose and eight win, so its fight is measured against eight: eight or more meet at least the fixed
        ///     numbers, and a group under eight gets the floor's mercy, which is what lets a small stream past the end
        ///     of a floor at all. (Measured against five, nine mixed bots met 30% more health and lost on floor 1, and
        ///     in the simulator neither two nor five fresh players could ever win.)
        /// </summary>
        public const int FloorBossGroup = 8;

        /// <summary>
        ///     The group a part's guardian is made for: the boss's own (<see cref="TowerBoss.Group"/>: a floor boss's
        ///     <see cref="FloorBossGroup"/>) or the part's. Pressure measures the guardian's fight against it.
        /// </summary>
        public static int BossGroup(TowerFloorDefinition floor) =>
            floor == null ? SuggestedGroup : floor.Boss != null && floor.Boss.Group > 0 ? floor.Boss.Group : Math.Max(1, floor.GroupSize);

        /// <summary>Items in a part's chest for each player: two from a floor boss and from every fifth part of a floor, one otherwise.</summary>
        public static int ChestItems(int step) => IsFloorBoss(step) || (PartOf(step) > 0 && PartOf(step) % 5 == 0) ? 2 : 1;

        /// <summary>How many characters can share a floor boss's last hit when their blows landed together.</summary>
        public const int MaxLastHits = 3;

        /// <summary>
        ///     Who gets the last hit on a floor boss (a title, nothing else), from what the game reports: the characters
        ///     whose blows landed as it fell, the one that took its last health first. Only characters who were in the
        ///     attempt count, each once, and at most <paramref name="max"/> share it: blows that land in the same moment
        ///     are a tie, and a tie is shared rather than decided by which blow the game happened to work out first.
        ///     Nobody valid means nobody gets it (it fell to thorns or a pet, or the report names no one).
        /// </summary>
        public static Guid[] LastHits(IReadOnlyList<Guid> reported, IReadOnlyCollection<Guid> participants, int max = MaxLastHits)
        {
            var result = new List<Guid>();
            if (reported == null || participants == null) return result.ToArray();
            foreach (var id in reported)
            {
                if (result.Count >= max) break;
                if (id == Guid.Empty || result.Contains(id)) continue;
                var took = false;
                foreach (var p in participants) if (p == id) { took = true; break; }
                if (took) result.Add(id);
            }
            return result.ToArray();
        }

        /// <summary>The id of every part's guardian objective.</summary>
        public const string GuardianId = "guardian";

        /// <summary>In a game's report: every kill on the part, whatever the kind (gather objectives count them too).</summary>
        public const string AllKills = "kills";

        /// <summary>
        ///     In a game's report: the heads on the part as its kills fell (<see cref="TowerPace.Heads"/>), in hundredths
        ///     ("heads:500" is five players). What each kill is worth follows from it (<see cref="TowerPace.KillWeight"/>).
        /// </summary>
        public const string Heads = "heads";

        /// <summary>Kill: defeat a number of one kind of the part's monsters, by whoever trains there.</summary>
        private static TowerObjective Defeat(TowerEnemy enemy, int amount) => new TowerObjective
        {
            Id = "defeat-" + enemy.Id,
            Kind = TowerObjectiveKind.Kill,
            Target = enemy.Id,
            Amount = amount,
            Text = "Defeat " + amount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " " + Plural(enemy.Name),
        };

        /// <summary>
        ///     Gather: materials the stream's players gather anyway, wherever they train: every gathering round of one of
        ///     <paramref name="skills"/> by a player of the stream counts one (counted by the server, never taken from
        ///     anyone's bag). So that a stream with nobody training those skills is never stuck, every monster defeated
        ///     on the part counts one too (what it carried).
        /// </summary>
        private static TowerObjective Gather(string id, string what, int amount, string npc, string story, params string[] skills) => new TowerObjective
        {
            Id = "gather-" + id,
            Kind = TowerObjectiveKind.Gather,
            Target = what,
            Amount = amount,
            Skills = skills,
            Npc = npc,
            Story = story,
            Text = "Gather " + amount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " " + what,
        };

        /// <summary>
        ///     The parts that ask for the floor's sigils from the gates (docs/tower-worlds-proposal.md section 16, step
        ///     4): every fifth part, the floor boss's too, <see cref="GateItemAmount"/> of them. Added to the parts as
        ///     built, before their guardian, so the hand-written parts stay as they are.
        /// </summary>
        public static bool AsksForGateItems(int step) => PartOf(step) > 0 && PartOf(step) % 5 == 0;

        /// <summary>Sigils a part asks for: two on a fifth part, three on the floor boss's.</summary>
        public static int GateItemAmount(int step) => IsFloorBoss(step) ? 3 : 2;

        private static void AddGateItems(List<TowerFloorDefinition> list)
        {
            foreach (var part in list)
            {
                if (!AsksForGateItems(part.Number)) continue;
                var band = BandOf(part.Number);
                if (band == null || string.IsNullOrEmpty(band.Sigil)) continue;
                var objectives = new List<TowerObjective>(part.Objectives);
                var at = objectives.FindIndex(o => o.Kind == TowerObjectiveKind.Guardian);
                objectives.Insert(at < 0 ? objectives.Count : at, GateItem(band, GateItemAmount(part.Number)));
                part.Objectives = objectives.ToArray();
            }
        }

        /// <summary>The objective id of a floor's sigils.</summary>
        public static string GateItemId(TowerBand band) => "gate-" + (band?.Sigil ?? "").ToLowerInvariant().Replace(' ', '-');

        /// <summary>
        ///     GateItem: the floor's sigils, brought back by the stream's cleared gates (<see cref="GateSigils"/> a
        ///     clear). Passive like the others: a gate cleared while the climb's part asks for them counts by itself,
        ///     nobody hands anything in.
        /// </summary>
        private static TowerObjective GateItem(TowerBand band, int amount) => new TowerObjective
        {
            Id = GateItemId(band),
            Kind = TowerObjectiveKind.GateItem,
            Target = band.Sigil,
            Amount = amount,
            Npc = band.SigilAsker,
            Story = band.SigilStory,
            Text = "Bring " + amount + " " + (amount == 1 ? band.Sigil : band.Sigils) + " from the gates",
        };

        /// <summary>
        ///     Sigils one cleared gate brings back for the climb: one, one more with three players or more, one more with
        ///     eight or more, and one more from a red gate.
        /// </summary>
        public static int GateSigils(int players, bool red) => 1 + (players >= 3 ? 1 : 0) + (players >= 8 ? 1 : 0) + (red ? 1 : 0);

        /// <summary>The part's sigil objective, or null when it asks for none.</summary>
        public static TowerObjective GateItemOf(TowerFloorDefinition part)
        {
            if (part == null) return null;
            foreach (var q in part.Objectives) if (q.Kind == TowerObjectiveKind.GateItem) return q;
            return null;
        }

        /// <summary>
        ///     A cleared gate's sigils counted on the climb's part: as many as it asks for at most. The number counted
        ///     (0 when the part asks for none, or has them all).
        /// </summary>
        public static int AddGateItems(TowerFloorDefinition part, Dictionary<string, int> progress, int sigils)
        {
            var q = GateItemOf(part);
            if (q == null || progress == null || sigils <= 0) return 0;
            progress.TryGetValue(q.Id, out var had);
            var now = Math.Min(q.Amount, had + sigils);
            progress[q.Id] = now;
            return now - had;
        }

        /// <summary>
        ///     Find: hidden things on the part, one at a time. They lie among the part's monsters, and players who
        ///     train there find them by themselves after a while (<see cref="FindSeconds"/>); nobody has to look for
        ///     one or click anything.
        /// </summary>
        private static TowerObjective Find(string id, string thing, string things, int amount, string npc, string story) => new TowerObjective
        {
            Id = "find-" + id,
            Kind = TowerObjectiveKind.Find,
            Target = thing,
            Amount = amount,
            Npc = npc,
            Story = story,
            Text = "Find " + amount + " " + things,
        };

        /// <summary>
        ///     Seconds of searching one hidden thing takes: a second counts in full while a player on the part stands
        ///     where its monsters are (within <see cref="FindNearMeters"/> of one of the part's monster spots), and
        ///     <see cref="FindFarShare"/> of one while the players on the part are away from them (at the arrival,
        ///     waiting, getting back up). So a group that fights finds a thing in about this time, wherever on the
        ///     part it fights. About three minutes (the owner, 2026-11-26, with parts of about 25 minutes: it was four
        ///     on floor 1, five on floor 2 and six on floor 3), a little longer higher up: 2.75 minutes on floor 1, 3
        ///     on floor 2, 3.25 on floor 3, at most 4.
        /// </summary>
        public static int FindSeconds(int step) => Math.Min(240, 165 + 15 * Math.Max(0, FloorOf(step) - 1));
        public const double FindNearMeters = 9;
        public const double FindFarShare = 0.25;

        /// <summary>A monster's name for many of it, as the objectives say it ("Defeat 300 Ashigaru Spearmen").</summary>
        public static string Plural(string name)
        {
            if (name.EndsWith("y") && !name.EndsWith("ey")) return name.Substring(0, name.Length - 1) + "ies";
            // "Ashigaru Spearman": spearmen
            if (name.EndsWith("man")) return name.Substring(0, name.Length - 2) + "en";
            // "Risen Dead", "Frozen Ronin", "Moonblade Samurai", "Night Kunoichi", "Crow Tengu", "Weeping Yurei",
            // "Pampered Wagyu", "Runebound Armor": the same for one and many
            // (the endings are named here, not in a static list: the floors are built while this type starts, before
            // a list declared below them would exist)
            if (name.EndsWith("Ronin") || name.EndsWith("Dead") || name.EndsWith("Samurai") || name.EndsWith("Kunoichi")
                || name.EndsWith("Tengu") || name.EndsWith("Yurei") || name.EndsWith("Wagyu") || name.EndsWith("Armor")) return name;
            if (name.EndsWith("s")) return name;
            return name + "s";
        }

        /// <summary>
        ///     A part's objective progress in its text form: "defeat-hall-goblin:12;gather-timber:30;find-boots:1". Every
        ///     counted objective of the part is in the result (the guardian is not: it is done when the part is
        ///     cleared); unknown ids are kept out, each count is capped at its objective's amount.
        /// </summary>
        public static Dictionary<string, int> ParseProgress(TowerFloorDefinition floor, string text)
        {
            var result = new Dictionary<string, int>();
            if (floor == null) return result;
            foreach (var q in floor.Objectives) if (q.Counted) result[q.Id] = 0;
            foreach (var kv in ParseCounts(text))
            {
                if (!result.ContainsKey(kv.Key)) continue;
                var objective = Array.Find(floor.Objectives, q => q.Id == kv.Key);
                result[kv.Key] = Math.Max(0, Math.Min(objective.Amount, kv.Value));
            }
            return result;
        }

        /// <summary>
        ///     "a:3;b:5" as counts; what is not a count is left out. A stream's saved progress can carry the part of a
        ///     kill that is not a whole one yet ("a:3.25", <see cref="ParseFractions"/>): its whole number is the count.
        /// </summary>
        public static Dictionary<string, int> ParseCounts(string text)
        {
            var result = new Dictionary<string, int>();
            foreach (var kv in ParseAmounts(text)) result[kv.Key] = (int)Math.Floor(kv.Value + 1e-9);
            return result;
        }

        /// <summary>
        ///     What a stream's saved progress carries beyond the whole numbers: "a:3.25;b:5" gives a: 0.25. A kill by a
        ///     small group counts for more than one and a big group's for less (<see cref="TowerPace"/>); the part that
        ///     is not a whole kill yet is kept here and never shown.
        /// </summary>
        public static Dictionary<string, double> ParseFractions(string text)
        {
            var result = new Dictionary<string, double>();
            foreach (var kv in ParseAmounts(text))
            {
                var fraction = kv.Value - Math.Floor(kv.Value + 1e-9);
                if (fraction >= 0.005) result[kv.Key] = fraction;
            }
            return result;
        }

        private static Dictionary<string, double> ParseAmounts(string text)
        {
            var result = new Dictionary<string, double>();
            if (string.IsNullOrWhiteSpace(text)) return result;
            foreach (var part in text.Split(';'))
            {
                var colon = part.IndexOf(':');
                if (colon <= 0) continue;
                var id = part.Substring(0, colon).Trim();
                if (id.Length == 0) continue;
                if (!double.TryParse(part.Substring(colon + 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var amount)) continue;
                if (double.IsNaN(amount) || double.IsInfinity(amount) || amount < 0 || amount > int.MaxValue) continue;
                result[id] = amount;
            }
            return result;
        }

        /// <summary>
        ///     Progress in its text form. With <paramref name="fractions"/>, the part of a kill an objective carries
        ///     beyond its whole count is written with it ("a:3.25").
        /// </summary>
        public static string FormatProgress(Dictionary<string, int> progress, Dictionary<string, double> fractions = null)
        {
            var parts = new List<string>();
            foreach (var kv in progress)
            {
                var fraction = 0.0;
                if (fractions != null) fractions.TryGetValue(kv.Key, out fraction);
                parts.Add(kv.Key + ":" + (fraction >= 0.005 && fraction < 1
                    ? (kv.Value + fraction).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
                    : kv.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            }
            return string.Join(";", parts);
        }

        /// <summary>Every counted objective of the part is done: its guardian can be challenged.</summary>
        public static bool ObjectivesDone(TowerFloorDefinition floor, Dictionary<string, int> progress)
        {
            if (floor == null) return false;
            foreach (var q in floor.Objectives)
                if (q.Counted && (!progress.TryGetValue(q.Id, out var count) || count < q.Amount)) return false;
            return true;
        }

        // An amount (kills or rounds times what each is worth) added to an objective: whole numbers go to its count,
        // the rest is carried in the fractions for the next time. True when the count or what is carried changed.
        private static bool Credit(TowerObjective q, Dictionary<string, int> progress, Dictionary<string, double> fractions, double amount)
        {
            progress.TryGetValue(q.Id, out var before);
            if (amount <= 0 || before >= q.Amount) return false;
            var carried = 0.0;
            if (fractions != null) fractions.TryGetValue(q.Id, out carried);
            var total = carried + amount;
            var whole = (int)Math.Floor(total + 1e-9);
            var after = Math.Min(q.Amount, before + whole);
            var left = after >= q.Amount ? 0 : Math.Max(0, total - whole);
            if (fractions != null)
            {
                if (left >= 0.005) fractions[q.Id] = left;
                else fractions.Remove(q.Id);
            }
            progress[q.Id] = after;
            return after != before || (fractions != null && Math.Abs(left - carried) >= 0.005);
        }

        /// <summary>
        ///     What a game reports from the stream's part since its last report (<see cref="ParseCounts"/>: kills per
        ///     kill objective, <see cref="AllKills"/> for every kill, a find per find objective) added to the part's
        ///     progress. A kill objective takes its own kills, a gather objective every kill (see <see cref="Gather"/>),
        ///     a find objective one thing a report at most (they are found one at a time). No count takes more than
        ///     <paramref name="maxPerReport"/> kills a report or goes past its objective's amount. Each kill counts
        ///     <paramref name="weight"/> (<see cref="TowerPace.KillWeight"/>: more for a small group, less for a big
        ///     one); what is not a whole kill yet is carried in <paramref name="fractions"/> (without them it is
        ///     dropped). Finds are whole and unweighted. True when anything changed.
        /// </summary>
        public static bool AddReport(TowerFloorDefinition floor, Dictionary<string, int> progress, Dictionary<string, int> report, int maxPerReport,
            Dictionary<string, double> fractions = null, double weight = 1)
        {
            if (floor == null || progress == null || report == null) return false;
            var changed = false;
            foreach (var q in floor.Objectives)
            {
                if (!q.Counted) continue;
                var add = 0;
                var each = weight;
                switch (q.Kind)
                {
                    case TowerObjectiveKind.Kill: report.TryGetValue(q.Id, out add); break;
                    case TowerObjectiveKind.Gather: report.TryGetValue(AllKills, out add); break;
                    case TowerObjectiveKind.Find: report.TryGetValue(q.Id, out add); add = Math.Min(1, add); each = 1; break;
                }
                if (add <= 0) continue;
                changed |= Credit(q, progress, fractions, Math.Min(maxPerReport, add) * Math.Max(0, each));
            }
            return changed;
        }

        /// <summary>Does a gathering round of <paramref name="skill"/> (its name: "Woodcutting") count for any objective of the part.</summary>
        public static bool Gathers(TowerFloorDefinition floor, string skill)
        {
            if (floor == null || string.IsNullOrEmpty(skill)) return false;
            foreach (var q in floor.Objectives)
                if (q.Kind == TowerObjectiveKind.Gather && Array.IndexOf(q.Skills, skill) >= 0) return true;
            return false;
        }

        /// <summary>
        ///     Gathering rounds of a skill by the stream's players, anywhere, added to the part's gather objectives that
        ///     name the skill: <paramref name="rounds"/> is the rounds times what each was worth
        ///     (<see cref="TowerPace.GatherWeight"/>); what is not a whole one yet is carried in
        ///     <paramref name="fractions"/>. True when anything changed.
        /// </summary>
        public static bool AddGathered(TowerFloorDefinition floor, Dictionary<string, int> progress, string skill, double rounds, Dictionary<string, double> fractions = null)
        {
            if (floor == null || progress == null || rounds <= 0 || string.IsNullOrEmpty(skill)) return false;
            var changed = false;
            foreach (var q in floor.Objectives)
            {
                if (q.Kind != TowerObjectiveKind.Gather || Array.IndexOf(q.Skills, skill) < 0) continue;
                changed |= Credit(q, progress, fractions, rounds);
            }
            return changed;
        }
    }

    /// <summary>
    ///     A floor of the tower as players see it: a world with one biome, element and town (the town opens it), and
    ///     its parts, the steps <see cref="FirstFloor"/> to <see cref="LastFloor"/>. (The name is from when these were
    ///     called bands of ten floors.)
    /// </summary>
    public sealed class TowerBand
    {
        /// <summary>The floor's number, as shown: 1, 2, 3.</summary>
        public int Number;
        /// <summary>The step of the floor's first part.</summary>
        public int FirstFloor;
        /// <summary>The step of the floor's last part, whose guardian is the floor boss.</summary>
        public int LastFloor;
        /// <summary>How many parts the floor has.</summary>
        public int Parts => LastFloor - FirstFloor + 1;
        public string Name = "";
        /// <summary>The biome's kit in the game: "forest", later "ice", "forge", "storm", "crypt".</summary>
        public string Biome = "";
        public string Description = "";
        /// <summary>The element the band's monsters fight with, and their share of each hit.</summary>
        public Element Element;
        public double ElementShare;
        /// <summary>What the band's monsters resist (positive) and are weak to (negative).</summary>
        public ElementValues Resistance;

        /// <summary>
        ///     The element the band's monsters are weakest to (the lowest resistance below none), or Physical when they
        ///     have no weakness: with <see cref="Element"/> it is what players are told about a floor before they climb
        ///     it (the owner, 2026-12-01: floor 6's poison is hard on players without resistance, and nothing said so).
        /// </summary>
        public Element WeakTo
        {
            get
            {
                var weakest = Element.Physical;
                var lowest = 0.0;
                for (var e = Element.Fire; e <= Element.Poison; e++)
                {
                    if (Resistance[e] >= lowest) continue;
                    lowest = Resistance[e];
                    weakest = e;
                }
                return weakest;
            }
        }
        /// <summary>The town that opens the band (a calm floor, later).</summary>
        public string Town = "";

        /// <summary>
        ///     The floor's key item (docs/tower-worlds-proposal.md section 16, step 4): what its gates bring back for the
        ///     climb, which some of its parts ask for (<see cref="TowerObjectiveKind.GateItem"/>). One and many.
        /// </summary>
        public string Sigil = "";
        public string Sigils = "";
        /// <summary>The town's person who asks for them (<see cref="TowerNpc.Key"/>), and why.</summary>
        public string SigilAsker;
        public string SigilStory = "";

        public void Apply(EnemyDefinition d)
        {
            d.Element = Element;
            d.ElementShare = ElementShare;
            d.Resistance = Resistance;
        }
    }

    /// <summary>
    ///     One part of a floor (the name is from when parts were called floors): its place, monsters, objectives and
    ///     guardian.
    /// </summary>
    /// <summary>
    ///     One of the places round a floor's town (<see cref="Tower.AreasOf"/>): a layout and the parts fought there.
    /// </summary>
    public sealed class TowerArea
    {
        /// <summary>The floor it belongs to.</summary>
        public int Floor;
        /// <summary>Its layout scene ("Tower_Crypt").</summary>
        public string Layout = "";
        /// <summary>What players call it: "The Crypt".</summary>
        public string Name = "";
        /// <summary>The steps of its parts, in climbing order.</summary>
        public int[] Steps = Array.Empty<int>();

        /// <summary>Its first part's step: the area is reached once the stream is on it.</summary>
        public int FirstStep => Steps.Length > 0 ? Steps[0] : 0;
    }

    public sealed class TowerFloorDefinition
    {
        /// <summary>The part's step: its number counted through the whole tower, what the server stores.</summary>
        public int Number;
        /// <summary>The floor it is on and which part of it, as shown ("Floor 2, part 4").</summary>
        public int Floor => Tower.FloorOf(Number);
        public int Part => Tower.PartOf(Number);
        /// <summary>Its guardian is the floor boss: the floor's last part.</summary>
        public bool IsFloorBoss => Tower.IsFloorBoss(Number);
        public string Label => Tower.Label(Number);
        public string Name = "";
        public string Description = "";
        /// <summary>The combat level the floor is made for.</summary>
        public int Level;
        /// <summary>How many players of <see cref="Level"/> the boss is made for.</summary>
        public int GroupSize;
        /// <summary>The floor's scene in the game; floors of a band share a few layouts.</summary>
        public string Layout = "";
        public TowerEnemy[] Enemies = Array.Empty<TowerEnemy>();
        /// <summary>What the stream does to open the guardian, and last the guardian itself; all of it counts by itself from normal play.</summary>
        public TowerObjective[] Objectives = Array.Empty<TowerObjective>();
        public TowerBoss Boss;
    }

    /// <summary>A kind of monster on a floor.</summary>
    public sealed class TowerEnemy
    {
        public string Id = "";
        public string Name = "";
        /// <summary>The game enemy whose look it takes (an enemy definition id, such as "home-bunny").</summary>
        public string Model = "";
        public EnemyFamily Family;
        public AttackStyle Style = AttackStyle.Melee;
        /// <summary>Levels above (or below) the floor's level.</summary>
        public int LevelOffset;
        public double AttackInterval = 1;
        /// <summary>Its size as a share of the look's (quacklings are a small Lord Quackers).</summary>
        public float Scale = 1f;
    }

    /// <summary>
    ///     The kinds of objective a part can have (docs/tower-worlds-proposal.md section 12). All of them are passive:
    ///     they count from what the stream's players do anyway, and nothing asks anyone to click or hand something in.
    /// </summary>
    public enum TowerObjectiveKind
    {
        /// <summary>Defeat a number of one kind of the part's monsters.</summary>
        Kill = 0,
        /// <summary>Materials the stream's players gather while training anywhere (counted, never taken).</summary>
        Gather = 1,
        /// <summary>Hidden things on the part that players near them find by themselves.</summary>
        Find = 2,
        /// <summary>The part's guardian: a mini boss, or the floor boss on the floor's last part.</summary>
        Guardian = 3,
        /// <summary>The floor's sigils, brought back by the stream's cleared gates (v0.9.8): every fifth part asks for some.</summary>
        GateItem = 4,
    }

    /// <summary>One objective of a part, for the whole stream.</summary>
    public sealed class TowerObjective
    {
        public string Id = "";
        public TowerObjectiveKind Kind;
        /// <summary>What the tower panel shows: "Defeat 300 Feral Bunnies", "Gather 250 timber", "Find 3 Stolen Boots".</summary>
        public string Text = "";
        /// <summary>
        ///     Kill: the <see cref="TowerEnemy.Id"/> to defeat. Gather: what is gathered, in words ("timber"). Find: one
        ///     of the hidden things ("Stolen Boot"). Guardian: the boss's id.
        /// </summary>
        public string Target = "";
        public int Amount;
        /// <summary>Gather: the skills whose gathering rounds count, by name ("Woodcutting", "Mining").</summary>
        public string[] Skills = Array.Empty<string>();
        /// <summary>The person of the floor's town who asks for it (<see cref="TowerNpc.Key"/>), or null.</summary>
        public string Npc;
        /// <summary>Who wants it and why, in a line (the website shows it).</summary>
        public string Story = "";
        /// <summary>Counts toward opening the guardian: everything but the guardian itself.</summary>
        public bool Counted => Kind != TowerObjectiveKind.Guardian;
    }

    public sealed class TowerBoss
    {
        public string Id;
        public string Name = "";
        /// <summary>The game enemy whose look it takes, made <see cref="Scale"/> times bigger.</summary>
        public string Model = "";
        public float Scale = 2.5f;
        public EnemyFamily Family;
        public AttackStyle Style = AttackStyle.Melee;
        /// <summary>
        ///     The group its fight is made for when that is not the part's (<see cref="Tower.BossGroup"/>): a floor
        ///     boss's is <see cref="Tower.FloorBossGroup"/>; 0: the part's. Its health pool does not follow this, only
        ///     what pressure measures a group against.
        /// </summary>
        public int Group;
        /// <summary>Its level as a share of the floor's.</summary>
        public double LevelScale = 1.0;
        /// <summary>Its share of the standard boss pool (<see cref="Tower.BossPool"/>): 1.25 for a tougher one.</summary>
        public double HealthPool = 1;
        /// <summary>Its power as a share of an enemy of its level.</summary>
        public double PowerScale = 1;
        public double AttackInterval = 2.5;
        /// <summary>Its own element, instead of the band's, when not Physical.</summary>
        public Element Element;
        public double ElementShare;
        /// <summary>
        ///     Its own edge on the floor's fury (<see cref="TowerPressure.Fury"/>): 1 is the floor's, 0.8 a guardian
        ///     whose blows are softer than its floor's, 1.2 one that strikes harder. The floor's one number left single
        ///     guardians far from the floor's aim (the simulator's "tower tune"); this brings each to its part's, the
        ///     later parts of a floor a little harder than the earlier ones.
        /// </summary>
        public double Edge = 1;
        /// <summary>Every this many swings it slams the ground and hits everyone near it (0: never).</summary>
        public int SlamEvery = 5;
        /// <summary>A slam's damage as a share of a normal hit, against each player it reaches.</summary>
        public double SlamShare = 0.6;
        /// <summary>What it says when the attempt starts, for chat; empty for nothing.</summary>
        public string Line = "";

        /// <summary>
        ///     Every this many swings it spits at one player who is not holding it (the farthest, healers first): a
        ///     marked circle under them, then a hit of <see cref="SpitShare"/> to everyone in it (0: never).
        /// </summary>
        public int SpitEvery = 0;
        public double SpitShare = 1.2;

        /// <summary>
        ///     Above 0 it does not spit: this many arms of something bigger rise round the ring instead and come down across
        ///     it, each on a line shown on the ground first. The first goes for the one a spit would go for, the others for
        ///     anyone; whoever stands on a line takes <see cref="SpitShare"/>, once.
        /// </summary>
        public int Arms = 0;
        /// <summary>The share of the others standing that the arms catch besides the one they go for (measured by the simulator only).</summary>
        public const double ArmsCatch = 0.15;

        /// <summary>
        ///     Above 0 it does not spit: it pulls the sun down over the ring instead (Emperor Solarius, floor 9). This many
        ///     patches of shade are shown on the ground first, everybody who can runs for the nearest one, and whoever still
        ///     stands in the light when the sun is at its lowest takes <see cref="SpitShare"/>. The one holding it stays.
        /// </summary>
        public int Shades = 0;
        /// <summary>The share of those running who are still in the light when it burns (measured by the simulator only).</summary>
        public const double ShadeMissed = 0.3;

        /// <summary>
        ///     At these shares of its health it calls help: <see cref="AddsCount"/> of the floor's first monster join the
        ///     fight, and the players have to deal with them before the boss.
        /// </summary>
        public double[] AddsAt = { 0.5 };
        public int AddsCount = 3;

        /// <summary>After this many seconds of an attempt it enrages: it swings faster and harder (0: never).</summary>
        public int EnrageSeconds = 360;
        /// <summary>Its swing time and its power once enraged, as shares of what they were.</summary>
        public double EnrageInterval = 0.6;
        public double EnragePower = 1.5;

        /// <summary>
        ///     Items only this boss gives (by name; the server knows them): on the stream's first clear of its floor each
        ///     player who fought has <see cref="TowerLoot.TrophyChance"/> of one of them. Empty for none.
        /// </summary>
        public string[] Trophies = Array.Empty<string>();
    }

    /// <summary>
    ///     A town between the bands (docs/tower-design.md, section 4): a calm place with no fighting, the first one at the
    ///     tower's foot. Its people talk, give each player their own quest chain (the server's QuestChains, by key) and
    ///     tell rumours of the floors above.
    /// </summary>
    public sealed class TowerTownDefinition
    {
        public string Key = "";
        public string Name = "";
        /// <summary>The band it opens: its town is reachable once the floor before the band is cleared (band 1: always).</summary>
        public int Band;
        public string Layout = "";
        public string Description = "";
        public TowerNpc[] People = Array.Empty<TowerNpc>();
    }

    public sealed class TowerNpc
    {
        /// <summary>Who they are in the game's scene and texts: "elm".</summary>
        public string Key = "";
        public string Name = "";
        public string Role = "";
        /// <summary>The quest chain they give (QuestChains on the server), or null for none.</summary>
        public string Chain;
    }
}
