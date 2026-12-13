using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using RavenNest.Combat;

namespace RavenNest.CombatSimulator
{
    /// <summary>An item from the public item list, with the stats combat reads today.</summary>
    public sealed class ItemData
    {
        public string Name { get; set; }
        public int Level { get; set; }
        public int Type { get; set; }
        public int WeaponAim { get; set; }
        public int WeaponPower { get; set; }
        public int MagicAim { get; set; }
        public int MagicPower { get; set; }
        public int RangedAim { get; set; }
        public int RangedPower { get; set; }
        public int ArmorPower { get; set; }
        public int RequiredAttackLevel { get; set; }
        public int RequiredDefenseLevel { get; set; }
        public int RequiredMagicLevel { get; set; }
        public int RequiredRangedLevel { get; set; }

        /// <summary>Combat v2's full stat list (RavenNest.Models.Item.Stats), null in lists from servers before it.</summary>
        public string Stats { get; set; }

        public GearStats GearStats() => string.IsNullOrEmpty(Stats)
            ? Combat.GearStats.FromLegacy(WeaponAim, WeaponPower, RangedAim, RangedPower, MagicAim, MagicPower, ArmorPower)
            : Combat.GearStats.Parse(Stats);
    }

    /// <summary>What a fighter wears, summed the way the game sums equipment (Core/EquipmentStats.cs).</summary>
    public sealed class Loadout
    {
        public readonly List<ItemData> Items = new List<ItemData>();
        public int WeaponAim => Items.Sum(x => x.WeaponAim);
        public int WeaponPower => Items.Sum(x => x.WeaponPower);
        public int MagicAim => Items.Sum(x => x.MagicAim);
        public int MagicPower => Items.Sum(x => x.MagicPower);
        public int RangedAim => Items.Sum(x => x.RangedAim);
        public int RangedPower => Items.Sum(x => x.RangedPower);
        public int ArmorPower => Items.Sum(x => x.ArmorPower);

        /// <summary>The health the armour pieces give a player (CombatMath.HealthPerArmor).</summary>
        public int ArmorHealth => Items.Where(x => CombatMath.IsArmorPiece(x.Type)).Sum(x => CombatMath.ArmorHealth(x.ArmorPower));

        /// <summary>
        ///     Combat v2's stats beyond power, accuracy and armour (element damage, resistances, evasion, health,
        ///     crits) on a sheet that already has those, the way the game does it: a weapon's element converts its own
        ///     style's hits, other gear's adds to every hit.
        /// </summary>
        public void ApplyExtras(CombatSheet sheet)
        {
            foreach (var item in Items)
            {
                var stats = item.GearStats();
                var style = MeleeWeaponTypes.Contains(item.Type) || item.Type == 5 || item.Type == 6 ? stats.WeaponStyle() : null;
                stats.ApplyExtras(sheet, style);
            }
        }

        private static readonly int[] MeleeWeaponTypes = { 1, 2, 3, 4, 7 };

        public ItemData Weapon => Items.FirstOrDefault(x => MeleeWeaponTypes.Contains(x.Type) || x.Type == 5 || x.Type == 6);

        public override string ToString() => string.Join(", ", Items.Select(x => x.Name));
    }

    /// <summary>Picks the best gear a character of a level can wear, from the public item list.</summary>
    public sealed class GearPicker
    {
        // RavenNest.Models.ItemType
        private static readonly int[] MeleeWeapons = { 1, 2, 3, 4, 7 };
        private const int Staff = 5, Bow = 6, Shield = 13;
        private static readonly int[] Armour = { 8, 9, 10, 11, 12, 16, 17 };

        private readonly List<ItemData> items;

        /// <summary>The metal sets every player climbs through; leaves out Black and the joke weapons (Bacon 2H Sword at level 1).</summary>
        private static readonly string[] StandardSets = { "Bronze", "Iron", "Steel", "Mithril", "Adamantite", "Rune", "Dragon", "Abraxas", "Phantom", "Lionsbane", "Ether", "Ancient", "Atlarus", "Elder Bronze", "Elder Iron", "Elder Steel", "Elder Mithril", "Elder Adamantite", "Elder Rune", "Elder Dragon", "Elder Abraxas", "Elder Phantom", "Elder Lionsbane", "Elder Ether", "Elder Ancient", "Elder Atlarus" };

        public GearPicker(string path)
        {
            var json = File.ReadAllText(path);
            items = JsonSerializer.Deserialize<List<ItemData>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        private GearPicker(List<ItemData> items) => this.items = items;

        /// <summary>Only the standard metal sets (no rings, amulets, Black or joke items): what a typical player wears.</summary>
        public GearPicker Standard() => new GearPicker(items.Where(x => StandardSets.Any(s => x.Name.StartsWith(s + " "))
            && !x.Name.StartsWith("Elder Black")).ToList());

        public int Count => items.Count;

        /// <summary>The best normal item of a type, by its main numbers (what a Legendary is worked out from); the Legendaries themselves are left out.</summary>
        public ItemData BestOfType(int type) => items
            .Where(x => x.Type == type && !Legendary.All.Any(l => string.Equals(l.Name, x.Name, StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(x => x.WeaponAim + x.WeaponPower + x.MagicAim + x.MagicPower + x.RangedAim + x.RangedPower + x.ArmorPower * 2)
            .FirstOrDefault();

        /// <summary>The best melee kit (weapon, shield and armour) wearable at <paramref name="level"/> in every combat skill.</summary>
        public Loadout Melee(int level)
        {
            var loadout = new Loadout();
            Add(loadout, items.Where(x => MeleeWeapons.Contains(x.Type) && x.RequiredAttackLevel <= level), x => x.WeaponPower * 2 + x.WeaponAim);
            Add(loadout, items.Where(x => x.Type == Shield && x.RequiredDefenseLevel <= level), x => x.ArmorPower);
            foreach (var type in Armour)
                Add(loadout, items.Where(x => x.Type == type && x.RequiredDefenseLevel <= level), x => x.ArmorPower * 2 + x.WeaponPower + x.WeaponAim);
            return loadout;
        }

        /// <summary>
        ///     The melee kit of a dual wielder (the game's docs/dual-wield-design.md): the best one-handed weapon in the
        ///     main hand, no shield; the same weapon again is the off-hand's (<see cref="OneHanded"/>), counted at its
        ///     share by whoever builds the sheet.
        /// </summary>
        public Loadout TwinBlades(int level)
        {
            var loadout = new Loadout();
            var weapon = OneHanded(level);
            if (weapon != null) loadout.Items.Add(weapon);
            foreach (var type in Armour)
                Add(loadout, items.Where(x => x.Type == type && x.RequiredDefenseLevel <= level), x => x.ArmorPower * 2 + x.WeaponPower + x.WeaponAim);
            return loadout;
        }

        /// <summary>The best one-handed sword at a level (the daggers' tables: a dagger follows the sword of its metal).</summary>
        public ItemData Sword(int level) => items.Where(x => x.Type == 2 && x.Name.EndsWith(" Sword") && x.RequiredAttackLevel <= level)
            .OrderByDescending(x => x.WeaponPower * 2 + x.WeaponAim).ThenByDescending(x => x.Level).FirstOrDefault();

        /// <summary>The best weapon of both hands (a two-handed sword, axe or spear) at a level.</summary>
        public ItemData TwoHanded(int level) => items.Where(x => (x.Type == 1 || x.Type == 3 || x.Type == 7) && x.RequiredAttackLevel <= level)
            .OrderByDescending(x => x.WeaponPower * 2 + x.WeaponAim).ThenByDescending(x => x.Level).FirstOrDefault();

        /// <summary>The shield and the armor of the melee kit at a level, without its weapon.</summary>
        public List<ItemData> MeleeArmor(int level, bool shield) => Melee(level).Items
            .Where(x => !MeleeWeapons.Contains(x.Type) && (shield || x.Type != Shield)).ToList();

        /// <summary>
        ///     The dagger of a sword's metal, as the server makes it (GameData.Daggers, RavenNest.Combat.Daggers): the
        ///     sword's aim and required Attack, its power at the dagger's share, its element, more speed, less threat.
        /// </summary>
        public static ItemData Dagger(ItemData sword)
        {
            if (sword == null) return null;
            var metal = sword.Name.Substring(0, sword.Name.Length - " Sword".Length);
            var elder = metal.StartsWith("Elder ");
            var power = Daggers.Power(sword.WeaponPower, elder);
            var stats = sword.GearStats();
            if (stats[GearStat.MeleePower] != 0) stats[GearStat.MeleePower] = power;
            var extra = Combat.GearStats.Parse(Daggers.ExtraStats(sword.Stats));
            stats[GearStat.AttackSpeed] = extra[GearStat.AttackSpeed];
            stats[GearStat.Threat] = extra[GearStat.Threat];
            return new ItemData
            {
                Name = metal + " Dagger", Level = sword.Level, Type = 2, WeaponAim = sword.WeaponAim, WeaponPower = power,
                RequiredAttackLevel = sword.RequiredAttackLevel, Stats = stats.ToString(),
            };
        }

        /// <summary>The best one-handed melee weapon (a sword or an axe) at a level.</summary>
        public ItemData OneHanded(int level) => items.Where(x => (x.Type == 2 || x.Type == 4) && x.RequiredAttackLevel <= level)
            .OrderByDescending(x => x.WeaponPower * 2 + x.WeaponAim).ThenByDescending(x => x.Level).FirstOrDefault();

        public Loadout Ranged(int level)
        {
            var loadout = new Loadout();
            Add(loadout, items.Where(x => x.Type == Bow && x.RequiredRangedLevel <= level), x => x.RangedPower * 2 + x.RangedAim);
            foreach (var type in Armour)
                Add(loadout, items.Where(x => x.Type == type && x.RequiredDefenseLevel <= level), x => x.ArmorPower * 2 + x.RangedPower + x.RangedAim);
            return loadout;
        }

        public Loadout Magic(int level)
        {
            var loadout = new Loadout();
            Add(loadout, items.Where(x => x.Type == Staff && x.RequiredMagicLevel <= level), x => x.MagicPower * 2 + x.MagicAim);
            foreach (var type in Armour)
                Add(loadout, items.Where(x => x.Type == type && x.RequiredDefenseLevel <= level), x => x.ArmorPower * 2 + x.MagicPower + x.MagicAim);
            return loadout;
        }

        private static void Add(Loadout loadout, IEnumerable<ItemData> candidates, Func<ItemData, int> score)
        {
            var best = candidates.OrderByDescending(score).ThenByDescending(x => x.Level).FirstOrDefault();
            if (best != null) loadout.Items.Add(best);
        }
    }
}
