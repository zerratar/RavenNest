using System;
using System.Security.Cryptography;
using System.Text;

namespace RavenNest.Combat
{
    /// <summary>One Fabled item.</summary>
    public sealed class FabledInfo
    {
        /// <summary>Stays when the name changes: the item's id is made from it.</summary>
        public string Key;
        public string Name;
        public Guid ItemId;
    }

    /// <summary>
    ///     The Fabled tier (the game's docs/bonds-design.md, 2026-11-30): named items out of old stories, a tier under
    ///     Legendary and within most players' reach. They are earned once, by a quest, and bound to the character. The
    ///     first two are the Golden Axe and the Silver Axe of the honest woodcutter (the quest chain "honest"), whose
    ///     bond is the Honest Edge (<see cref="Bonds"/>).
    /// </summary>
    public static class Fabled
    {
        /// <summary>The Attack level the axes ask for: the level Twin Blades opens at, so the pair can be held at once.</summary>
        public const int AxeLevel = 300;

        public const string GoldenAxe = "golden-axe";
        public const string SilverAxe = "silver-axe";

        public static readonly FabledInfo[] All =
        {
            new FabledInfo { Key = GoldenAxe, Name = "Golden Axe" },
            new FabledInfo { Key = SilverAxe, Name = "Silver Axe" },
        };

        static Fabled()
        {
            foreach (var f in All) f.ItemId = ItemId(f.Key);
        }

        /// <summary>The fixed item id of a Fabled item: the same in every database.</summary>
        public static Guid ItemId(string key)
        {
            byte[] hash;
            using (var md5 = MD5.Create()) hash = md5.ComputeHash(Encoding.UTF8.GetBytes("ravenfall-fabled-" + key));
            hash[6] = (byte)((hash[6] & 0x0F) | 0x30);
            hash[8] = (byte)((hash[8] & 0x3F) | 0x80);
            return new Guid(hash);
        }

        public static FabledInfo Get(Guid itemId)
        {
            foreach (var f in All) if (f.ItemId == itemId) return f;
            return null;
        }

        public static bool IsFabled(Guid itemId) => Get(itemId) != null;
    }
}
