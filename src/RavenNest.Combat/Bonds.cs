using System;
using System.Collections.Generic;
using System.Globalization;

namespace RavenNest.Combat
{
    /// <summary>A bond's power (the game's docs/bonds-design.md).</summary>
    public enum BondPower
    {
        /// <summary>The Hellhorn Mace and the Spiked Bulwark: thorns burn, and what strikes the wielder may freeze in fear.</summary>
        HellfireBastion,
        /// <summary>The Golden Axe and the Silver Axe (Fabled), one in each hand: more loot, and more Woodcutting experience.</summary>
        HonestEdge,
    }

    /// <summary>One bond: the two pieces that belong together and what wakes when both are worn.</summary>
    public sealed class BondInfo
    {
        public string Key;
        public string Name;
        /// <summary>The two pieces' item ids, and their names for texts.</summary>
        public Guid First, Second;
        public string FirstName, SecondName;
        public BondPower Power;
        /// <summary>The bond's color (its word, its thread of light), as #rrggbb.</summary>
        public string Color;

        public bool Has(Guid itemId) => itemId == First || itemId == Second;

        /// <summary>The other piece of the pair.</summary>
        public Guid Other(Guid itemId) => itemId == First ? Second : First;

        public string OtherName(Guid itemId) => itemId == First ? SecondName : FirstName;
    }

    /// <summary>A bond's numbers at a rank: only the ones its power uses are set.</summary>
    public struct BondValues
    {
        /// <summary>Hellfire Bastion: thorns also burn the attacker for this share of the thorns' damage, over <see cref="BurnSeconds"/>.</summary>
        public double BurnShare, BurnSeconds;
        /// <summary>Hellfire Bastion: the chance that an enemy whose blow lands on the wielder freezes in fear, and for how long.</summary>
        public double FearChance, FearSeconds;
        /// <summary>The Honest Edge: this share more loot (as loot luck: raids, gates, dungeons), and this share more Woodcutting experience.</summary>
        public double LootLuck, WoodcuttingExp;
    }

    /// <summary>
    ///     Bonds (the owner, 2026-11-30; the game's docs/bonds-design.md): two named pieces of gear that wake an extra
    ///     power when both are worn at once. Each piece is a full item alone. A bond of two Legendaries is as strong as
    ///     the less awakened of the two (<see cref="Rank"/>), so both get used. Shared by the game (it fights), the
    ///     server and the website (they show it), as <see cref="Legendary"/> is.
    /// </summary>
    public static class Bonds
    {
        public static readonly BondInfo[] All =
        {
            new BondInfo
            {
                Key = "hellfire-bastion", Name = "Hellfire Bastion", Power = BondPower.HellfireBastion, Color = "#ff7a2a",
                First = Legendary.ItemId("hellhorn-mace"), FirstName = "Hellhorn Mace",
                Second = Legendary.ItemId("spiked-bulwark"), SecondName = "Spiked Bulwark",
            },
            new BondInfo
            {
                Key = "honest-edge", Name = "The Honest Edge", Power = BondPower.HonestEdge, Color = "#ffd65a",
                First = Fabled.ItemId(Fabled.GoldenAxe), FirstName = "Golden Axe",
                Second = Fabled.ItemId(Fabled.SilverAxe), SecondName = "Silver Axe",
            },
        };

        /// <summary>The bond a piece belongs to, or null.</summary>
        public static BondInfo Of(Guid itemId)
        {
            foreach (var b in All) if (b.Has(itemId)) return b;
            return null;
        }

        public static BondInfo GetByKey(string key)
        {
            foreach (var b in All) if (string.Equals(b.Key, key, StringComparison.OrdinalIgnoreCase)) return b;
            return null;
        }

        /// <summary>Is a bond awake: both its pieces among what is worn.</summary>
        public static bool Awake(BondInfo bond, ICollection<Guid> worn) =>
            bond != null && worn != null && worn.Contains(bond.First) && worn.Contains(bond.Second);

        /// <summary>The bonds that are awake among what is worn (by item id).</summary>
        public static List<BondInfo> AwakeAmong(ICollection<Guid> worn)
        {
            var list = new List<BondInfo>();
            if (worn == null || worn.Count < 2) return list;
            foreach (var b in All) if (Awake(b, worn)) list.Add(b);
            return list;
        }

        /// <summary>
        ///     A bond's rank from its two pieces' (a Legendary's awakening rank; 0 or less for a piece that has no ranks,
        ///     which then does not hold the bond back): the lower of the two, 1 to 5.
        /// </summary>
        public static int Rank(int firstRank, int secondRank)
        {
            if (firstRank <= 0 && secondRank <= 0) return Legendary.MaxRank;
            if (firstRank <= 0) return Clamp(secondRank);
            if (secondRank <= 0) return Clamp(firstRank);
            return Clamp(Math.Min(firstRank, secondRank));
        }

        private static int Clamp(int rank) => rank < 1 ? 1 : rank > Legendary.MaxRank ? Legendary.MaxRank : rank;

        private static double Lerp(double rankOne, double rankFive, int rank) => rankOne + (rankFive - rankOne) * (Clamp(rank) - 1) / (Legendary.MaxRank - 1);

        public static BondValues Values(BondPower power, int rank)
        {
            var v = new BondValues();
            switch (power)
            {
                case BondPower.HellfireBastion:
                    v.BurnShare = Lerp(0.5, 1.0, rank);
                    v.BurnSeconds = 4;
                    v.FearChance = Lerp(0.06, 0.10, rank);
                    v.FearSeconds = 2;
                    break;
                case BondPower.HonestEdge:
                    // its pieces have no ranks: the same for everyone
                    v.LootLuck = 0.10;
                    v.WoodcuttingExp = 0.10;
                    break;
            }
            return v;
        }

        /// <summary>The loot luck of the bonds that are awake among what is worn (the Honest Edge), added to the skill tree's.</summary>
        public static double LootLuck(ICollection<Guid> worn)
        {
            var luck = 0.0;
            foreach (var bond in AwakeAmong(worn)) luck += Values(bond.Power, Legendary.MaxRank).LootLuck;
            return luck;
        }

        /// <summary>Hellfire Bastion: the burn (in all, over <see cref="BondValues.BurnSeconds"/>) on an attacker that thorns hurt for <paramref name="reflected"/>.</summary>
        public static int Burn(BondValues v, int reflected) => reflected <= 0 || v.BurnShare <= 0 ? 0 : Math.Max(1, (int)Math.Round(reflected * v.BurnShare));

        /// <summary>Hellfire Bastion: does a roll in [0, 1) freeze an enemy whose blow landed on the wielder (never a boss).</summary>
        public static bool Feared(BondValues v, bool boss, double roll) => !boss && v.FearChance > 0 && roll < v.FearChance;

        private static string Pct(double share) => Math.Round(share * 100, 1).ToString("0.#", CultureInfo.InvariantCulture) + "%";
        private static string Sec(double s) => Math.Round(s, 1).ToString("0.#", CultureInfo.InvariantCulture) + " s";

        /// <summary>The bond's text at a rank, for tooltips (English; the game words its own from the same numbers).</summary>
        public static string Describe(BondPower power, int rank)
        {
            var v = Values(power, rank);
            switch (power)
            {
                case BondPower.HellfireBastion:
                    return "Your thorns set the attacker on fire for " + Pct(v.BurnShare) + " of their damage over " + Sec(v.BurnSeconds) +
                           ", and an enemy that strikes you has a " + Pct(v.FearChance) + " chance to freeze in fear for " + Sec(v.FearSeconds) + ". Bosses shrug the fear off.";
                case BondPower.HonestEdge:
                    return "Held one in each hand: fortune favors the honest. " + Pct(v.LootLuck) + " more loot from raids, gates and dungeons, and " +
                           Pct(v.WoodcuttingExp) + " more Woodcutting experience (the axes remember the woods).";
            }
            return "";
        }

        /// <summary>What a piece says about its bond: "Bond with the Spiked Bulwark: Hellfire Bastion".</summary>
        public static string Title(BondInfo bond, Guid pieceItemId) =>
            bond == null ? "" : "Bond with the " + bond.OtherName(pieceItemId) + ": " + bond.Name;
    }
}
