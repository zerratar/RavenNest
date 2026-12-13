using System;

namespace RavenNest.Models
{
    /// <summary>
    ///     What worn gear in a slot is, for the looks: a body slot of armor, the weapon in the hand, the off-hand.
    /// </summary>
    public enum LookSlot
    {
        None = 0,
        Head,
        Chest,
        Legs,
        Hands,
        Feet,
        Weapon,
        OffHand,
        Amulet,
    }

    /// <summary>
    ///     The rule of looks (skins, InventoryItem.TransmogrificationId), shared by the server, the website and the game
    ///     (the game's docs/event-cosmetics-and-pets-design.md, 2026-12-13): a piece keeps its stats and takes the look of
    ///     another item of the same kind. Any head piece can look like any other head piece; a weapon only like a weapon of
    ///     its own type, as the attacks are played by type. Event looks are <see cref="ItemCategory.Skin"/> items with no
    ///     stats: they are never worn alone, "!equip santa coat" puts the look on what is worn in its slot, and a look
    ///     follows its slot when the gear under it changes (<see cref="Follows"/>).
    /// </summary>
    public static class Transmog
    {
        /// <summary>An event look: no stats, only ever worn over real gear.</summary>
        public static bool IsLook(ItemCategory category) => category == ItemCategory.Skin;

        public static bool IsLook(Item item) => item != null && IsLook(item.Category);

        public static bool IsHeadPiece(ItemType type) =>
            type == ItemType.Helmet || type == ItemType.Hat || type == ItemType.Mask || type == ItemType.HeadCovering;

        /// <summary>The slot an item of this type is worn in, for the looks; None for what takes no look (rings, pets, tools).</summary>
        public static LookSlot SlotOf(ItemType type)
        {
            if (IsHeadPiece(type)) return LookSlot.Head;
            switch (type)
            {
                case ItemType.Chest: return LookSlot.Chest;
                case ItemType.Leggings: return LookSlot.Legs;
                case ItemType.Gloves: return LookSlot.Hands;
                case ItemType.Boots: return LookSlot.Feet;
                case ItemType.Shield: return LookSlot.OffHand;
                case ItemType.Amulet: return LookSlot.Amulet;
                case ItemType.OneHandedSword:
                case ItemType.TwoHandedSword:
                case ItemType.OneHandedAxe:
                case ItemType.TwoHandedAxe:
                case ItemType.TwoHandedStaff:
                case ItemType.TwoHandedBow:
                case ItemType.TwoHandedSpear:
                    return LookSlot.Weapon;
                default: return LookSlot.None;
            }
        }

        /// <summary>
        ///     Can a piece of this category and type take a look: armor, weapons and amulets (rings, pets, tokens and
        ///     tools cannot), and the cosmetic hats, which are worn on the head too.
        /// </summary>
        public static bool CanTakeLook(ItemCategory category, ItemType type)
        {
            if (SlotOf(type) == LookSlot.None) return false;
            switch (category)
            {
                case ItemCategory.Armor:
                case ItemCategory.Weapon:
                case ItemCategory.Amulet:
                    return true;
                case ItemCategory.Cosmetic:
                    return IsHeadPiece(type);
                default:
                    return false;
            }
        }

        /// <summary>Can an item of this category and type be a look (the look items, and plain gear of the same kind).</summary>
        public static bool CanBeLook(ItemCategory category, ItemType type)
        {
            if (SlotOf(type) == LookSlot.None) return false;
            switch (category)
            {
                case ItemCategory.Armor:
                case ItemCategory.Weapon:
                case ItemCategory.Amulet:
                case ItemCategory.Cosmetic:
                case ItemCategory.Skin:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        ///     Can a look of the first kind go on a piece of the second: the same type, or both worn on the head. A look
        ///     item can never take a look itself.
        /// </summary>
        public static bool CanSkin(ItemCategory lookCategory, ItemType lookType, ItemCategory targetCategory, ItemType targetType)
        {
            if (IsLook(targetCategory) || !CanTakeLook(targetCategory, targetType) || !CanBeLook(lookCategory, lookType)) return false;
            if (lookType == targetType) return true;
            return IsHeadPiece(lookType) && IsHeadPiece(targetType);
        }

        public static bool CanSkin(Item look, Item target) =>
            look != null && target != null && look.Id != target.Id && CanSkin(look.Category, look.Type, target.Category, target.Type);

        /// <summary>
        ///     Does a look move to the new piece that replaces the one it is on (the owner's call, 2026-12-13: always, no
        ///     setting): when the new piece has no look of its own and the look fits it. Otherwise it stays on the old
        ///     piece, in the bag.
        /// </summary>
        public static bool Follows(ItemCategory lookCategory, ItemType lookType, ItemCategory newCategory, ItemType newType, bool newHasLook) =>
            !newHasLook && CanSkin(lookCategory, lookType, newCategory, newType);

        public static bool Follows(Item look, Item newPiece, bool newHasLook) =>
            look != null && newPiece != null && Follows(look.Category, look.Type, newPiece.Category, newPiece.Type, newHasLook);

        /// <summary>A slot as players say it ("head", "chest", "boots"), for "!skin off chest".</summary>
        public static LookSlot ParseSlot(string word)
        {
            if (string.IsNullOrWhiteSpace(word)) return LookSlot.None;
            switch (word.Trim().ToLowerInvariant())
            {
                case "head": case "hat": case "helmet": case "helm": case "hood": case "mask":
                    return LookSlot.Head;
                case "chest": case "body": case "torso": case "coat": case "tunic": case "robe": case "shirt":
                    return LookSlot.Chest;
                case "legs": case "leggings": case "pants": case "trousers":
                    return LookSlot.Legs;
                case "hands": case "gloves": case "mittens": case "gauntlets":
                    return LookSlot.Hands;
                case "feet": case "boots": case "shoes":
                    return LookSlot.Feet;
                case "weapon": case "sword": case "axe": case "staff": case "bow": case "spear": case "mainhand": case "main hand":
                    return LookSlot.Weapon;
                case "shield": case "offhand": case "off-hand": case "off hand":
                    return LookSlot.OffHand;
                case "amulet": case "neck": case "necklace":
                    return LookSlot.Amulet;
                default:
                    return LookSlot.None;
            }
        }

        /// <summary>A slot in words for chat ("head", "chest", "legs").</summary>
        public static string SlotName(LookSlot slot)
        {
            switch (slot)
            {
                case LookSlot.OffHand: return "off-hand";
                case LookSlot.None: return "nothing";
                default: return slot.ToString().ToLowerInvariant();
            }
        }
    }
}
