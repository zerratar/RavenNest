using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace RavenNest.Combat
{
    /// <summary>One dagger: one for every weapon metal, made after the sword of that metal.</summary>
    public sealed class DaggerInfo
    {
        /// <summary>The metal as items name it: "Bronze", "Elder Dragon".</summary>
        public string Metal;
        /// <summary>"Bronze Dagger", "Elder Dragon Dagger".</summary>
        public string Name;
        /// <summary>The sword it follows ("Bronze Sword"): its required Attack, aim and power, its element.</summary>
        public string SwordName;
        public Guid ItemId;
        public bool Elder;

        /// <summary>The share of the sword's power the dagger has (<see cref="Daggers.PowerShare"/>, more for the Elder metals).</summary>
        public double PowerShare => Elder ? Daggers.ElderPowerShare : Daggers.PowerShare;

        /// <summary>The metal without "Elder ": the Elder metals use the model of their metal, as the swords do.</summary>
        public string ModelMetal => Elder ? Metal.Substring("Elder ".Length) : Metal;

        /// <summary>Its own model (Resources, made by the game's tools/items/dagger-prefabs.cs).</summary>
        public string Prefab => Daggers.PrefabFolder + ModelMetal + " Dagger";

        /// <summary>The sword's model: what the game shows while the dagger's own model is not there yet.</summary>
        public string SwordPrefab => "Character/Weapons/Swords/" + ModelMetal + " Sword";
    }

    /// <summary>
    ///     Daggers (the game's docs/daggers-design.md, the owner's calls of 2026-12-13): a one-handed sword
    ///     (RavenNest.Models.ItemType.OneHandedSword) told apart by its fixed item id, so slots, the off-hand, sockets,
    ///     outfits, the marketplace and the protocol work as they do for any sword. Lighter blows than the sword of its
    ///     metal (<see cref="PowerShare"/>), the sword's aim, and in its own stats <see cref="Speed"/> more attack speed
    ///     and <see cref="Threat"/> less threat. A one-handed sword draws 2.5 times the threat; a dagger does not.
    ///     <para>
    ///     The pair rule: an off-hand weapon's own stats count at the off-hand's share (DualWield.Share), so an off-hand
    ///     dagger's speed would be a tenth to a quarter of it. Beside a dagger in the main hand its speed and threat
    ///     count in full (<see cref="Pair"/>, <see cref="AddPairInFull"/>); beside a sword they stay at the share, or a
    ///     sword with an off-hand dagger would be ahead of everything.
    ///     </para>
    ///     <para>
    ///     Level sync (Tower.CapGear) caps power and keeps attack speed, so a veteran with daggers synced down would hit
    ///     as hard as with swords and keep the speed: the weapon part of the melee cap is scaled by
    ///     <see cref="SyncScale"/> while a dagger counts (CombatSheet.Daggers).
    ///     </para>
    ///     Shared by the game (it fights), the server (the items, equip best) and the website (the gear sheet).
    /// </summary>
    public static class Daggers
    {
        /// <summary>A dagger's power against the sword of its metal.</summary>
        public const double PowerShare = 0.85;

        /// <summary>The same for the Elder metals: their swords' power climbs slower than their two-handers', so a little more.</summary>
        public const double ElderPowerShare = 0.88;

        /// <summary>The attack speed in a dagger's own stats.</summary>
        public const double Speed = 0.075;

        /// <summary>The threat in a dagger's own stats (enemies mind it less).</summary>
        public const double Threat = -0.10;

        /// <summary>The word of "!equip daggers": the best dagger in the main hand, the next one in the off-hand with Twin Blades.</summary>
        public const string Word = "daggers";

        /// <summary>Where the dagger models are (Resources).</summary>
        public const string PrefabFolder = "Character/Weapons/Daggers/";

        /// <summary>The weapon metals, in the order of the ladder; each has an Elder one too.</summary>
        public static readonly string[] Metals =
        {
            "Bronze", "Iron", "Steel", "Black", "Mithril", "Adamantite", "Rune", "Dragon", "Abraxas", "Phantom",
            "Lionsbane", "Ether", "Ancient", "Atlarus",
        };

        /// <summary>All 28: the metals, then the Elder metals.</summary>
        public static readonly DaggerInfo[] All;

        private static readonly Dictionary<Guid, DaggerInfo> ById = new Dictionary<Guid, DaggerInfo>();

        static Daggers()
        {
            var all = new List<DaggerInfo>();
            foreach (var elder in new[] { false, true })
            {
                foreach (var m in Metals)
                {
                    var metal = elder ? "Elder " + m : m;
                    all.Add(new DaggerInfo { Metal = metal, Name = metal + " Dagger", SwordName = metal + " Sword", Elder = elder, ItemId = ItemId(metal) });
                }
            }
            All = all.ToArray();
            foreach (var d in All) ById[d.ItemId] = d;
        }

        /// <summary>The fixed item id of a metal's dagger: the same in every database ("Elder Dragon" and "elder dragon" alike).</summary>
        public static Guid ItemId(string metal)
        {
            var key = "ravenfall-dagger-" + (metal ?? "").Trim().ToLowerInvariant().Replace(' ', '-');
            byte[] hash;
            using (var md5 = MD5.Create()) hash = md5.ComputeHash(Encoding.UTF8.GetBytes(key));
            hash[6] = (byte)((hash[6] & 0x0F) | 0x30);
            hash[8] = (byte)((hash[8] & 0x3F) | 0x80);
            return new Guid(hash);
        }

        public static DaggerInfo Get(Guid itemId) => ById.TryGetValue(itemId, out var d) ? d : null;

        public static bool IsDagger(Guid itemId) => ById.ContainsKey(itemId);

        /// <summary>A dagger's power from its sword's (rounded, a half up; at least 1 when the sword has any).</summary>
        public static int Power(int swordPower, bool elder)
        {
            if (swordPower <= 0) return 0;
            return Math.Max(1, (int)Math.Floor(swordPower * (elder ? ElderPowerShare : PowerShare) + 0.5));
        }

        /// <summary>
        ///     A dagger's own stats beyond aim and power, from its sword's: the sword's element (Dragon's fire,
        ///     Abraxas's poison, Phantom's ice, Ether's lightning), the speed and the lower threat. In the text form
        ///     (GearStats).
        /// </summary>
        public static string ExtraStats(string swordStats)
        {
            var sword = GearStats.Parse(swordStats);
            var stats = new GearStats();
            foreach (var stat in new[] { GearStat.FireDamage, GearStat.IceDamage, GearStat.LightningDamage, GearStat.PoisonDamage })
                stats[stat] = sword[stat];
            stats[GearStat.AttackSpeed] = Speed;
            stats[GearStat.Threat] = Threat;
            return stats.ToString();
        }

        /// <summary>The one-line description of a metal's dagger.</summary>
        public static string Description(string metal) =>
            "A" + (StartsWithVowel(metal) ? "n " : " ") + metal + " dagger: lighter blows than a sword, but quicker, and enemies mind it less. Best in pairs.";

        private static bool StartsWithVowel(string s) => !string.IsNullOrEmpty(s) && "AEIOUaeiou".IndexOf(s[0]) >= 0;

        // ---- the pair rule ----------------------------------------------------------------------------------------

        /// <summary>
        ///     How many held daggers count in full: the main hand's, and the off-hand's only beside a dagger in the
        ///     main hand (2, 1 or 0). An off-hand dagger beside a sword or an axe counts at the off-hand's share and is
        ///     not counted here. What CombatSheet.Daggers holds.
        /// </summary>
        public static int Count(bool mainHandDagger, bool offHandDagger) => mainHandDagger ? (offHandDagger ? 2 : 1) : 0;

        /// <summary>A dagger in each hand: the off-hand one's speed and threat count in full.</summary>
        public static bool Pair(bool mainHandDagger, bool offHandDagger) => mainHandDagger && offHandDagger;

        /// <summary>
        ///     The pair rule for an off-hand weapon whose own stats were added at <paramref name="share"/>: beside a
        ///     dagger in the main hand an off-hand dagger's attack speed and threat count in full, so the rest of them is
        ///     added to <paramref name="into"/>. Nothing for anything else.
        /// </summary>
        public static void AddPairInFull(GearStats into, GearStats offHandStats, double share, bool pair)
        {
            if (!pair || into == null || offHandStats == null || share >= 1) return;
            var rest = 1 - Math.Max(0, share);
            into[GearStat.AttackSpeed] += offHandStats[GearStat.AttackSpeed] * rest;
            into[GearStat.Threat] += offHandStats[GearStat.Threat] * rest;
        }

        /// <summary>
        ///     The speed and threat the held daggers give, by the pair rule: the main hand's in full, the off-hand's in
        ///     full beside it and at <paramref name="offHandShare"/> beside a sword or an axe (for the gear sheet's words
        ///     and the simulator).
        /// </summary>
        public static (double Speed, double Threat) PairStats(bool mainHandDagger, bool offHandDagger, double offHandShare)
        {
            var main = mainHandDagger ? 1.0 : 0.0;
            var off = !offHandDagger ? 0.0 : mainHandDagger ? 1.0 : Math.Max(0, Math.Min(1, offHandShare));
            return ((main + off) * Speed, (main + off) * Threat);
        }

        /// <summary>
        ///     Level sync: the share of the weapon part of the melee cap that counts while <paramref name="daggers"/>
        ///     daggers count in full (CombatSheet.Daggers). The upper end of the shares, so nobody at a part's own level
        ///     is trimmed; with none, 1.
        /// </summary>
        public static double SyncScale(int daggers) => daggers > 0 ? ElderPowerShare : 1;

        // ---- equip best -------------------------------------------------------------------------------------------

        /// <summary>
        ///     A melee weapon's worth for "equip best": what the caller counts (the classic columns and enchantments) for
        ///     anything that is not a dagger. A dagger counts as the sword of its metal less <see cref="ScoreMargin"/>,
        ///     so the sword wins between the two, and that much more for those who prefer daggers (<see cref="Prefers"/>),
        ///     so they get the dagger. (The sword's power is worked back from the dagger's, which was rounded: within one,
        ///     so the margin is two and the order never flips.)
        /// </summary>
        public static int Score(Guid itemId, int classic, int weaponPower, bool prefersDaggers)
        {
            var info = Get(itemId);
            if (info == null || classic <= 0) return classic;
            var swordPower = (int)Math.Floor(weaponPower / info.PowerShare);
            return classic + Math.Max(0, swordPower - weaponPower) + (prefersDaggers ? ScoreMargin : -ScoreMargin);
        }

        /// <summary>What a dagger counts for under or over the sword of its metal in "equip best".</summary>
        public const int ScoreMargin = 2;

        /// <summary>The Rogue line's pieces worn at which daggers are preferred: three of the five.</summary>
        public const int RoguePiecesToPrefer = 3;

        /// <summary>Does a character prefer daggers: it wears enough of the Rogue line, or asked for the Rogue line.</summary>
        public static bool Prefers(int roguePiecesWorn, bool askedForRogue) => askedForRogue || roguePiecesWorn >= RoguePiecesToPrefer;

        /// <summary>A dagger the character owns and could wield, for <see cref="Pick"/>.</summary>
        public struct Owned
        {
            public Guid ItemId;
            public string Name;
            /// <summary>Its worth (<see cref="Score"/> with daggers preferred).</summary>
            public int Score;
            /// <summary>How many of it the character has, worn ones too.</summary>
            public long Amount;
        }

        /// <summary>
        ///     "!equip daggers": the best dagger for the main hand and, with Twin Blades, the next for the off-hand (the
        ///     same dagger when there are two of it). Ties go by name, then by id, so the game and the server pick
        ///     alike. Empty ids where there is none.
        /// </summary>
        public static void Pick(IEnumerable<Owned> owned, bool twinBlades, out Guid mainHand, out Guid offHand)
        {
            mainHand = Guid.Empty;
            offHand = Guid.Empty;
            if (owned == null) return;
            var byItem = new Dictionary<Guid, Owned>();
            foreach (var o in owned)
            {
                if (o.ItemId == Guid.Empty || o.Amount <= 0) continue;
                if (byItem.TryGetValue(o.ItemId, out var have))
                {
                    have.Amount += o.Amount;
                    if (o.Score > have.Score) have.Score = o.Score;
                    byItem[o.ItemId] = have;
                }
                else byItem[o.ItemId] = o;
            }
            var list = new List<Owned>(byItem.Values);
            list.Sort((a, b) =>
            {
                if (a.Score != b.Score) return b.Score.CompareTo(a.Score);
                var byName = string.CompareOrdinal(a.Name ?? "", b.Name ?? "");
                return byName != 0 ? byName : a.ItemId.CompareTo(b.ItemId);
            });
            if (list.Count == 0) return;
            mainHand = list[0].ItemId;
            if (!twinBlades) return;
            if (list[0].Amount >= 2) offHand = list[0].ItemId;
            else if (list.Count > 1) offHand = list[1].ItemId;
        }
    }
}
