using Microsoft.EntityFrameworkCore.ChangeTracking.Internal;
using Microsoft.Identity.Client;
using RavenNest.DataModels;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RavenNest.BusinessLogic.Data
{
    public partial class GameData
    {
        private void EnsureMagicAttributes()
        {

            var attributes = this.itemAttributes.Entities;

            for (var i = 0; i < DataModels.Skills.SkillNames.Length; ++i)
            {
                var sn = DataModels.Skills.SkillNames[i];
                // Taming has no enchantment attribute: index 17 is POWER's (AIM, POWER and ARMOR were made after the skills)
                if (sn == nameof(DataModels.Skills.Taming)) continue;
                var existing = attributes.FirstOrDefault(x => x.Name == sn.ToUpper());
                if (existing != null)
                {
                    continue;
                }

                Add(new ItemAttribute
                {
                    Id = Guid.NewGuid(),
                    Description = "Increases " + sn + " by 25%",
                    Name = sn.ToUpper(),
                    AttributeIndex = i,
                    DefaultValue = "5%",
                    MaxValue = "25%",
                    MinValue = "1%",
                    Type = 1
                });
            }

            EnsureMagicalGearAttributes(attributes);

            if (attributes.FirstOrDefault(x => x.Name == "AIM") == null)
            {
                Add(new ItemAttribute
                {
                    Id = Guid.NewGuid(),
                    Description = "Increases Aim by 20%",
                    Name = "AIM",
                    AttributeIndex = DataModels.Skills.SkillNames.Length + 1,
                    DefaultValue = "5%",
                    MaxValue = "20%",
                    MinValue = "1%",
                    Type = 1
                });
            }

            if (attributes.FirstOrDefault(x => x.Name == "POWER") == null)
            {
                Add(new ItemAttribute
                {
                    Id = Guid.NewGuid(),
                    Description = "Increases Power by 20%",
                    Name = "POWER",
                    AttributeIndex = DataModels.Skills.SkillNames.Length + 2,
                    DefaultValue = "5%",
                    MaxValue = "20%",
                    MinValue = "1%",
                    Type = 1
                });
            }

            if (attributes.FirstOrDefault(x => x.Name == "ARMOR") == null)
            {
                Add(new ItemAttribute
                {
                    Id = Guid.NewGuid(),
                    Description = "Increases Armor by 20%",
                    Name = "ARMOR",
                    AttributeIndex = DataModels.Skills.SkillNames.Length + 3,
                    DefaultValue = "5%",
                    MaxValue = "20%",
                    MinValue = "1%",
                    Type = 1
                });
            }
        }

        public TypedItems GetKnownItems()
        {
            if (typedItems == null)
            {
                var i = this.items.Entities;
                obsoleteItems = new ObsoleteItems
                {
                    IronNugget = GetOrCreateItem(i, "Iron Nugget", ItemCategory.Resource, ItemType.Mining),
                    SteelNugget = GetOrCreateItem(i, "Steel Nugget", ItemCategory.Resource, ItemType.Mining),
                    MithrilNugget = GetOrCreateItem(i, "Mithril Nugget", ItemCategory.Resource, ItemType.Mining),
                    AdamantiteNugget = GetOrCreateItem(i, "Adamantite Nugget", ItemCategory.Resource, ItemType.Mining),
                    RuneNugget = GetOrCreateItem(i, "Rune Nugget", ItemCategory.Resource, ItemType.Mining),
                    DragonScale = GetOrCreateItem(i, "Dragon Scale", ItemCategory.Resource, ItemType.Mining),
                    Lionite = GetOrCreateItem(i, "Lionite", ItemCategory.Resource, ItemType.Mining),
                    Ethereum = GetOrCreateItem(i, "Ethereum", ItemCategory.Resource, ItemType.Mining),
                    PhantomCore = GetOrCreateItem(i, "Phantom Core", ItemCategory.Resource, ItemType.Mining),
                    AbraxasSpirit = GetOrCreateItem(i, "Abraxas Spirit", ItemCategory.Resource, ItemType.Mining),
                    AncientHeart = GetOrCreateItem(i, "Ancient Heart", ItemCategory.Resource, ItemType.Mining),
                    AtlarusLight = GetOrCreateItem(i, "Atlarus Light", ItemCategory.Resource, ItemType.Mining),

                    OreIngot = GetOrCreateItem(i, "Ore ingot", ItemCategory.Resource, ItemType.Mining),
                    WoodPlank = GetOrCreateItem(i, "Wood Plank", "A plank. Some would say as thick as one.", ItemCategory.Resource, ItemType.Woodcutting),
                };

                ItemSet GetOrCreateItemSet(string typeName, int levelRequirement = 0, ItemMaterial material = ItemMaterial.None)
                {
                    // Copy prefab paths from the corresponding regular sets if needed
                    var prefabName = typeName.Replace("Elder ", "");

                    if (material == ItemMaterial.None)
                        material = GetMaterialByName(typeName);

                    return new ItemSet
                    {
                        Boots = GetOrCreateItem(i, typeName + " Boots", ItemCategory.Armor, ItemType.Boots)
                            .ItemMaterial(material)
                            .LevelRequirement(levelRequirement)
                            .GenericPrefab(null),

                        Gloves = GetOrCreateItem(i, typeName + " Gloves", ItemCategory.Armor, ItemType.Gloves)
                            .ItemMaterial(material)
                            .LevelRequirement(levelRequirement)
                            .GenericPrefab(null),

                        Helmet = GetOrCreateItem(i, typeName + " Helmet", ItemCategory.Armor, ItemType.Helmet)
                            .ItemMaterial(material)
                            .LevelRequirement(levelRequirement)
                            .GenericPrefab(null),

                        Leggings = GetOrCreateItem(i, typeName + " Leggings", ItemCategory.Armor, ItemType.Leggings)
                            .ItemMaterial(material)
                            .LevelRequirement(levelRequirement)
                            .GenericPrefab(null),

                        Chest = GetOrCreateItem(i, typeName + " Chest", ItemCategory.Armor, ItemType.Chest)
                            .ItemMaterial(material)
                            .LevelRequirement(levelRequirement)
                            .GenericPrefab(null),

                        Shield = GetOrCreateItem(i, typeName + " Shield", ItemCategory.Armor, ItemType.Shield)
                            .GenericPrefab("Character/Weapons/Shields/" + prefabName + " Shield")
                            .ItemMaterial(material)
                            .LevelRequirement(levelRequirement),

                        Sword = GetOrCreateItem(i, typeName + " Sword", ItemCategory.Weapon, ItemType.OneHandedSword)
                            .GenericPrefab("Character/Weapons/Swords/" + prefabName + " Sword")
                            .ItemMaterial(material)
                            .LevelRequirement(levelRequirement),

                        Axe = GetOrCreateItem(i, typeName + " Axe", ItemCategory.Weapon, ItemType.OneHandedAxe)
                            .GenericPrefab("Character/Weapons/Axes/" + prefabName + " Axe")
                            .ItemMaterial(material)
                            .LevelRequirement(levelRequirement),

                        Bow = GetOrCreateItem(i, typeName + " Bow", ItemCategory.Weapon, ItemType.TwoHandedBow)
                            .GenericPrefab("Character/Weapons/Bows/" + prefabName + " Bow")
                            .ItemMaterial(material)
                            .LevelRequirement(levelRequirement),

                        Spear = GetOrCreateItem(i, typeName + " Spear", ItemCategory.Weapon, ItemType.TwoHandedSpear, typeName + " 2H Spear")
                            .GenericPrefab("Character/Weapons/Spears/" + prefabName + " Spear")
                            .ItemMaterial(material)
                            .LevelRequirement(levelRequirement),

                        Staff = GetOrCreateItem(i, typeName + " Staff", ItemCategory.Weapon, ItemType.TwoHandedStaff, typeName + " 2H Staff")
                            .GenericPrefab("Character/Weapons/Staffs/" + prefabName + " Staff")
                            .ItemMaterial(material)
                            .LevelRequirement(levelRequirement),

                        TwoHandedAxe = GetOrCreateItem(i, typeName + " 2H Axe", ItemCategory.Weapon, ItemType.TwoHandedAxe)
                            .GenericPrefab("Character/Weapons/Axes/" + prefabName + " 2H Axe")
                            .ItemMaterial(material)
                            .LevelRequirement(levelRequirement),

                        TwoHandedSword = GetOrCreateItem(i, typeName + " 2H Sword", ItemCategory.Weapon, ItemType.TwoHandedSword)
                            .GenericPrefab("Character/Weapons/Swords/" + prefabName + " 2H Sword")
                            .ItemMaterial(material)
                            .LevelRequirement(levelRequirement),

                        Katana = GetOrCreateItem(i, typeName + " Katana", ItemCategory.Weapon, ItemType.TwoHandedSword)
                            .GenericPrefab("Character/Weapons/Swords/" + prefabName + " Katana")
                            .ItemMaterial(material)
                            .LevelRequirement(levelRequirement),
                    };
                }

                // ensure we have these items in the database
                typedItems = new TypedItems
                {
                    // Pets
                    Pets = GetOrCreatePets(i),

                    // Item Sets
                    Bronze = GetOrCreateItemSet("Bronze", 1, ItemMaterial.Bronze),
                    Iron = GetOrCreateItemSet("Iron", 1, ItemMaterial.Iron),
                    Steel = GetOrCreateItemSet("Steel", 10, ItemMaterial.Steel),
                    Black = GetOrCreateItemSet("Black", 20, ItemMaterial.Black),
                    Mithril = GetOrCreateItemSet("Mithril", 30, ItemMaterial.Mithril),
                    Adamantite = GetOrCreateItemSet("Adamantite", 50, ItemMaterial.Adamantite),
                    Rune = GetOrCreateItemSet("Rune", 70, ItemMaterial.Rune),
                    Dragon = GetOrCreateItemSet("Dragon", 90, ItemMaterial.Dragon),
                    Abraxas = GetOrCreateItemSet("Abraxas", 120, ItemMaterial.Abraxas),
                    Phantom = GetOrCreateItemSet("Phantom", 150, ItemMaterial.Phantom),
                    Lionsbane = GetOrCreateItemSet("Lionsbane", 200, ItemMaterial.Lionsbane),
                    Ether = GetOrCreateItemSet("Ether", 280, ItemMaterial.Ether),
                    Ancient = GetOrCreateItemSet("Ancient", 340, ItemMaterial.Ancient),
                    Atlarus = GetOrCreateItemSet("Atlarus", 400, ItemMaterial.Atlarus),

                    ElderBronze = GetOrCreateItemSet("Elder Bronze", 500, ItemMaterial.ElderBronze),
                    ElderIron = GetOrCreateItemSet("Elder Iron", 525, ItemMaterial.ElderIron),
                    ElderSteel = GetOrCreateItemSet("Elder Steel", 550, ItemMaterial.ElderSteel),
                    ElderBlack = GetOrCreateItemSet("Elder Black", 600, ItemMaterial.ElderBlack),
                    ElderMithril = GetOrCreateItemSet("Elder Mithril", 650, ItemMaterial.ElderMithril),
                    ElderAdamantite = GetOrCreateItemSet("Elder Adamantite", 700, ItemMaterial.ElderAdamantite),
                    ElderRune = GetOrCreateItemSet("Elder Rune", 750, ItemMaterial.ElderRune),
                    ElderDragon = GetOrCreateItemSet("Elder Dragon", 800, ItemMaterial.ElderDragon),
                    ElderAbraxas = GetOrCreateItemSet("Elder Abraxas", 825, ItemMaterial.ElderAbraxas),
                    ElderPhantom = GetOrCreateItemSet("Elder Phantom", 850, ItemMaterial.ElderPhantom),
                    ElderLionsbane = GetOrCreateItemSet("Elder Lionsbane", 875, ItemMaterial.ElderLionsbane),
                    ElderEther = GetOrCreateItemSet("Elder Ether", 900, ItemMaterial.ElderEther),
                    ElderAncient = GetOrCreateItemSet("Elder Ancient", 950, ItemMaterial.ElderAncient),
                    ElderAtlarus = GetOrCreateItemSet("Elder Atlarus", 999, ItemMaterial.ElderAtlarus),


                    GoldRing = GetOrCreateItem(i, "Gold Ring", ItemCategory.Ring, ItemType.Ring),
                    EmeraldRing = GetOrCreateItem(i, "Emerald Ring", ItemCategory.Ring, ItemType.Ring),
                    RubyRing = GetOrCreateItem(i, "Ruby Ring", ItemCategory.Ring, ItemType.Ring),
                    DragonRing = GetOrCreateItem(i, "Dragon Ring", ItemCategory.Ring, ItemType.Ring).SetStats(15, 15, 17),
                    PhantomRing = GetOrCreateItem(i, "Phantom Ring", ItemCategory.Ring, ItemType.Ring),
                    GoldAmulet = GetOrCreateItem(i, "Gold Amulet", ItemCategory.Amulet, ItemType.Amulet),
                    EmeraldAmulet = GetOrCreateItem(i, "Emerald Amulet", ItemCategory.Amulet, ItemType.Amulet).SetStats(5, 5, 7),
                    RubyAmulet = GetOrCreateItem(i, "Ruby Amulet", ItemCategory.Amulet, ItemType.Amulet),
                    DragonAmulet = GetOrCreateItem(i, "Dragon Amulet", ItemCategory.Amulet, ItemType.Amulet),
                    PhantomAmulet = GetOrCreateItem(i, "Phantom Amulet", ItemCategory.Amulet, ItemType.Amulet).SetStats(17, 22, 28),

                    // Item Drops
                    Hearthstone = GetOrCreateItem(i, "Hearthstone", "A magically infused stone.", ItemCategory.Resource, ItemType.Alchemy),
                    WanderersGem = GetOrCreateItem(i, "Wanderers Gem", "A gem that has the essence of distant lands.", ItemCategory.Resource, ItemType.Alchemy),
                    IronEmblem = GetOrCreateItem(i, "Iron Emblem", "A signet representing Ironhill", ItemCategory.Resource, ItemType.Alchemy),
                    KyoCrystal = GetOrCreateItem(i, "Kyo Crystal", "A radiant crystal resonating with Kyo's energy", ItemCategory.Resource, ItemType.Alchemy),
                    HeimRune = GetOrCreateItem(i, "Heim Rune", "A rune infused with Heim's magic", ItemCategory.Resource, ItemType.Alchemy),
                    AtriasFeather = GetOrCreateItem(i, "Atrias Feather", "A magical feather tied to Atria", ItemCategory.Resource, ItemType.Alchemy),
                    EldarasMark = GetOrCreateItem(i, "Eldaras Mark", "A seal bearing Eldara's mark", ItemCategory.Resource, ItemType.Alchemy),
                    Realmstone = GetOrCreateItem(i, "Realmstone", "A precious stone allowing teleportation across islands.", ItemCategory.Resource, ItemType.Alchemy),

                    SantaHat = GetOrCreateItem(i, "Santa Hat", "A festive hat worn by Santa.", ItemCategory.Cosmetic, ItemType.Hat),
                    SharkHat = GetOrCreateItem(i, "Shark Hat", "A hat that looks like a shark.", ItemCategory.Cosmetic, ItemType.Hat),
                    SamuraiHelmet = GetOrCreateItem(i, "Samurai Helmet", "A helmet worn by samurais.", ItemCategory.Cosmetic, ItemType.Hat),
                    LeprechaunHat = GetOrCreateItem(i, "Leprechaun Hat", "Leprechaun, these little creatures know where the gold is.", ItemCategory.Cosmetic, ItemType.Hat),
                    FBIHat = GetOrCreateItem(i, "FBI Hat", "Now you can pretend to be part of the FBI!", ItemCategory.Cosmetic, ItemType.Hat),
                    BlackSantaHat = GetOrCreateItem(i, "Black Santa Hat", "A festive hat that may or may not have been worn by Santa..", ItemCategory.Cosmetic, ItemType.Hat).GenericPrefab("Character/Appearance/Head/Black Santa Hat"),
                    Crown = GetOrCreateItem(i, "Crown", "A crown fit for a king.", ItemCategory.Cosmetic, ItemType.Hat),
                    DinosaurHat = GetOrCreateItem(i, "Dinosaur Hat", "A hat that looks like a dinosaur.", ItemCategory.Cosmetic, ItemType.Hat),
                    ChefHat = GetOrCreateItem(i, "Chef Hat", "A hat worn by chefs.", ItemCategory.Cosmetic, ItemType.Hat),
                    CactusHat = GetOrCreateItem(i, "Cactus Hat", "A very pointy hat, you better keep your fingers away.", ItemCategory.Cosmetic, ItemType.Hat),
                    BunnyEars = GetOrCreateItem(i, "Bunny Ears", "A pair of bunny ears.", ItemCategory.Cosmetic, ItemType.Hat),
                    BeachHat = GetOrCreateItem(i, "Beach Hat", "A hat for the beach, to keep the sun away from your eyes.", ItemCategory.Cosmetic, ItemType.Hat),
                    BachelorHat = GetOrCreateItem(i, "Bachelor Hat", "School is over, lets celebrate!", ItemCategory.Cosmetic, ItemType.Hat),
                    Antlers = GetOrCreateItem(i, "Antlers", "A pair of antlers.", ItemCategory.Cosmetic, ItemType.Hat),

                    // Halloween 2023 tiki masks
                    RedTikiMask = GetOrCreateItem(i, "Red Tiki Mask", "A red tiki mask.", ItemCategory.Cosmetic, ItemType.Mask).GenericPrefab("Character/Appearance/Head/Red Tiki Mask"),
                    BlueTikiMask = GetOrCreateItem(i, "Blue Tiki Mask", "A blue tiki mask.", ItemCategory.Cosmetic, ItemType.Mask).GenericPrefab("Character/Appearance/Head/Blue Tiki Mask"),
                    GreenTikiMask = GetOrCreateItem(i, "Green Tiki Mask", "A green tiki mask.", ItemCategory.Cosmetic, ItemType.Mask).GenericPrefab("Character/Appearance/Head/Green Tiki Mask"),
                    //BanditMask = GetOrCreateItem(i, "Bandit Mask", "A bandit mask.", ItemCategory.Cosmetic, ItemType.Helmet).GenericPrefab("Character/Appearance/Head/Bandit Mask"),

                    // neckwrap/scarf, uses Amulet as item type and category as it uses the same equipment slot
                    BrownScarf = GetOrCreateItem(i, "Brown Scarf", "A brown scarf.", ItemCategory.Cosmetic, ItemType.Amulet).GenericPrefab("Character/Appearance/Neck/Brown Neckwrap"),
                    GreenScarf = GetOrCreateItem(i, "Green Scarf", "A green scarf.", ItemCategory.Cosmetic, ItemType.Amulet).GenericPrefab("Character/Appearance/Neck/Green Neckwrap"),

                    // pirate treasure on the Mangrove island: a banana held and loosed like a bow; it comes back
                    Bananarang = GetOrCreateItem(i, "Bananarang", "It always comes back. Nobody knows how it shoots arrows.", ItemCategory.Weapon, ItemType.TwoHandedBow)
                        .GenericPrefab("Character/Weapons/Bows/Bananarang")
                        .LevelRequirement(60)
                        .SetStats(rangedAim: 60, rangedPower: 50),

                    FerryScroll = GetOrCreateItem(i, "Ferry Scroll", "A scroll that will temporarily increase the speed of the ferry for 15 minutes. Reading another while one runs adds most of its time, up to two hours.", ItemCategory.Scroll, ItemType.Scroll),
                    ExpMultiplierScroll = GetOrCreateItem(i, "Exp Multiplier Scroll", "A scroll that increases the global experience multiplier by 1 and extends the timer with 15 minutes.", ItemCategory.Scroll, ItemType.Scroll),
                    DungeonScroll = GetOrCreateItem(i, "Dungeon Scroll", "A scroll that allows you to instantanously start and enter a dungeon.", ItemCategory.Scroll, ItemType.Scroll),
                    // fighting tower bosses again (RavenNest.Combat.TowerRepeat): calls a beaten boss back at once
                    TowerBossScroll = GetOrCreateItem(i, RavenNest.Combat.TowerRepeat.ScrollName, "Calls every tower boss your stream has beaten back at once, so they can be fought again without waiting. Read it with !tower scroll.", ItemCategory.Scroll, ItemType.Scroll),
                    // own boats (docs/own-boats.md in the game): the rowboat is the shipwright chain's reward, the
                    // other two come from the shipwright later
                    // the shipwright's parts (phase 4): crafted, then built into a boat on Away with !boat build
                    Rope = GetOrCreateItem(i, "Rope", "Strong rope twisted from string. Ships need a lot of it.", ItemCategory.Resource, ItemType.Crafting),
                    Sailcloth = GetOrCreateItem(i, "Sailcloth", "Heavy cloth woven from hemp and string, made to catch the wind.", ItemCategory.Resource, ItemType.Crafting),
                    BoatHull = GetOrCreateItem(i, "Boat Hull", "A small wooden hull, sealed with resin. Bring it to the shipwright on Away.", ItemCategory.Resource, ItemType.Crafting),
                    Mast = GetOrCreateItem(i, "Mast", "A tall pine mast with iron fittings.", ItemCategory.Resource, ItemType.Crafting),
                    LargeHull = GetOrCreateItem(i, "Large Hull", "A big hull of ironbark, banded with steel, for a sloop.", ItemCategory.Resource, ItemType.Crafting),
                    // the bigger ships' parts (customizing phase 3): the Brigantine and the Galleon
                    Keel = GetOrCreateItem(i, "Keel", "The long spine of a ship, of ebonshade bound in steel. Everything else is built on it.", ItemCategory.Resource, ItemType.Crafting),
                    Canvas = GetOrCreateItem(i, "Canvas", "Sailcloth doubled and roped at the edges, big enough for a square sail.", ItemCategory.Resource, ItemType.Crafting),
                    IronFittings = GetOrCreateItem(i, "Iron Fittings", "Bolts, chains, hinges and cleats: all the iron a ship needs to hold together.", ItemCategory.Resource, ItemType.Crafting),

                    Rowboat = GetOrCreateItem(i, "Rowboat", "Your own little boat, from the shipwright on Away. Equip it and !sail takes it straight to the island you name.", ItemCategory.Vehicle, ItemType.Boat),
                    FishingBoat = GetOrCreateItem(i, "Fishing Boat", "A sturdy fishing boat with a sail. Faster than a rowboat, and made for fishing at sea.", ItemCategory.Vehicle, ItemType.Boat),
                    Sloop = GetOrCreateItem(i, "Sloop", "A swift single-masted ship, quick to turn.", ItemCategory.Vehicle, ItemType.Boat),
                    Brigantine = GetOrCreateItem(i, "Brigantine", "A two-masted ship with room for six. Fast on the open sea.", ItemCategory.Vehicle, ItemType.Boat),
                    Galleon = GetOrCreateItem(i, "Galleon", "Three masts, ten aboard and a captain's cabin. The fastest thing at sea after the ferry.", ItemCategory.Vehicle, ItemType.Boat),

                    // Mossgate, the tower's first town: one item from each of its people's quest chains, found nowhere else.
                    // Every tower ring and amulet is for all three styles alike since the balance review (2026-12-01): the
                    // rings were melee with a little ranged and the amulets magic, so every class had one slot the tower
                    // gave nothing for, and floor 3's ring was under the old Warriors Might Ring. 20, 32 and 44 by floor
                    // (floor 2's level with the old rings, floor 3's the best), with a share of power from floor 2
                    // (GameData.GearStats) so jewelry still counts at high levels.
                    WardensThornband = GetOrCreateItem(i, "Wardens Thornband", "A ring of braided thornwood from Warden Elm of Mossgate. It still smells of the forest.", ItemCategory.Ring, ItemType.Ring)
                        .SetStats(armor: 10, weaponAim: 20, weaponPower: 20, rangedAim: 20, rangedPower: 20, magicAim: 20, magicPower: 20).SetKeepsakeLevel(1),
                    BrambleCharm = GetOrCreateItem(i, "Bramble Charm", "Dried herbs, a snail shell and a lot of string. Bramble swears it keeps the poison off.", ItemCategory.Amulet, ItemType.Amulet)
                        .SetStats(armor: 14, weaponAim: 20, weaponPower: 20, rangedAim: 20, rangedPower: 20, magicAim: 20, magicPower: 20).SetKeepsakeLevel(1),
                    HolyHandGrenade = GetOrCreateItem(i, "Holy Hand Grenade", "Pip's thank you. Count to three, no more, no less. Five is right out.", ItemCategory.QuestItem, ItemType.None),

                    // Rimeholt, the tower's second town (the Frozen Vault): one item from each of its people's chains
                    EmbersmithBand = GetOrCreateItem(i, "Embersmith Band", "A ring Hilda Embersmith quenched in the snow of Rimeholt. It stays warm when nothing else does.", ItemCategory.Ring, ItemType.Ring)
                        .SetStats(armor: 18, weaponAim: 32, weaponPower: 32, rangedAim: 32, rangedPower: 32, magicAim: 32, magicPower: 32).SetKeepsakeLevel(2),
                    FrostbeardAmulet = GetOrCreateItem(i, "Frostbeard Amulet", "An icicle from Old Tove's beard on a string. It keeps the cold out. Do not lick it.", ItemCategory.Amulet, ItemType.Amulet)
                        .SetStats(armor: 22, weaponAim: 32, weaponPower: 32, rangedAim: 32, rangedPower: 32, magicAim: 32, magicPower: 32).SetKeepsakeLevel(2),
                    RubberDuck = GetOrCreateItem(i, "Rubber Duck", "Ylva's spare duck, for luck. It squeaks. It is braver than it looks.", ItemCategory.QuestItem, ItemType.None),

                    // Galewharf, the tower's third town (the Storm Spire): one item from each of its people's chains
                    WindlassBand = GetOrCreateItem(i, "Windlass Band", "A ring of braided sail rope and brass from Captain Brisa's own windlass. It hums when a storm is near.", ItemCategory.Ring, ItemType.Ring)
                        .SetStats(armor: 26, weaponAim: 44, weaponPower: 44, rangedAim: 44, rangedPower: 44, magicAim: 44, magicPower: 44).SetKeepsakeLevel(3),
                    BottledLightning = GetOrCreateItem(i, "Bottled Lightning", "A little storm in a glass jar on a chain, sealed by Tinker Volt. Do not shake it.", ItemCategory.Amulet, ItemType.Amulet)
                        .SetStats(armor: 30, weaponAim: 44, weaponPower: 44, rangedAim: 44, rangedPower: 44, magicAim: 44, magicPower: 44).SetKeepsakeLevel(3),
                    // no apostrophe in the name, like every item (EnsureItemNamesWithoutApostrophes): asked for with one,
                    // the lookup missed the renamed item and every start made one more bell (GameData.ItemDuplicates.cs)
                    WoollysBell = GetOrCreateItem(i, "Woollys Bell", "The little brass bell from Woolly's collar. Ring it and somewhere above the clouds a sheep goes baa.", ItemCategory.QuestItem, ItemType.None),

                    // Lingerwick, the tower's fourth town (the Dread Citadel): one item from each of its people's chains.
                    // The ring and the amulet go on as the towns below did (20, 32, 44, now 56); no apostrophes in the names.
                    MorrowsSignet = GetOrCreateItem(i, "Morrows Signet", "The signet of the mayor of Lingerwick, cold as a cellar. It has sealed a decree a week for two hundred years, most of them about noise.", ItemCategory.Ring, ItemType.Ring)
                        .SetStats(armor: 34, weaponAim: 56, weaponPower: 56, rangedAim: 56, rangedPower: 56, magicAim: 56, magicPower: 56).SetKeepsakeLevel(4),
                    WicksGhostlight = GetOrCreateItem(i, "Wicks Ghostlight", "A drop of ghostfire in a glass bead on a cord, lit by Wick the lamplighter. It never goes out and it never warms.", ItemCategory.Amulet, ItemType.Amulet)
                        .SetStats(armor: 38, weaponAim: 56, weaponPower: 56, rangedAim: 56, rangedPower: 56, magicAim: 56, magicPower: 56).SetKeepsakeLevel(4),
                    // Bellowsend, the tower's fifth town (the Emberforge Deeps): the ring and the amulet one step on (68)
                    BorinsOnlyRing = GetOrCreateItem(i, "Borins Only Ring", "The one ring Forgemaster Borin ever finished, after sixty years at it in a volcano. He would like it known that it does nothing sinister.", ItemCategory.Ring, ItemType.Ring)
                        .SetStats(armor: 42, weaponAim: 68, weaponPower: 68, rangedAim: 68, rangedPower: 68, magicAim: 68, magicPower: 68).SetKeepsakeLevel(5),
                    DagnysRegulator = GetOrCreateItem(i, "Dagnys Regulator", "A little brass governor on a chain from Dagny Cogsworth's bench. It spins faster the hotter it gets, and keeps exactly one thing from overheating: you.", ItemCategory.Amulet, ItemType.Amulet)
                        .SetStats(armor: 46, weaponAim: 68, weaponPower: 68, rangedAim: 68, rangedPower: 68, magicAim: 68, magicPower: 68).SetKeepsakeLevel(5),
                    PebblesPebble = GetOrCreateItem(i, "Pebbles Pebble", "Pebble the pet rock's own pet pebble, a gift from Nugget. It is very well behaved. Do not lose it. It will not come when called.", ItemCategory.QuestItem, ItemType.None),

                    // Mistwillow, the tower's sixth town (the Moonblossom Keep): the ring and the amulet one step on (80)
                    DaigosThumbRing = GetOrCreateItem(i, "Daigos Thumb Ring", "The archer's ring Gatekeeper Daigo wore for forty years at a gate nobody ever attacked. It is worn smooth by waiting.", ItemCategory.Ring, ItemType.Ring)
                        .SetStats(armor: 50, weaponAim: 80, weaponPower: 80, rangedAim: 80, rangedPower: 80, magicAim: 80, magicPower: 80).SetKeepsakeLevel(6),
                    OolongsJadeCharm = GetOrCreateItem(i, "Oolongs Jade Charm", "A tea leaf carved in jade on a silk cord, from Tea Master Oolong. Wear it and nothing can upset you. Rabbits excepted.", ItemCategory.Amulet, ItemType.Amulet)
                        .SetStats(armor: 54, weaponAim: 80, weaponPower: 80, rangedAim: 80, rangedPower: 80, magicAim: 80, magicPower: 80).SetKeepsakeLevel(6),
                    BeckoningCat = GetOrCreateItem(i, "Beckoning Cat", "A little cat with one paw raised, from Mochi's grandmother's shop. This one is porcelain. Almost certainly.", ItemCategory.QuestItem, ItemType.None),

                    // Glimmerroot, the tower's seventh town (the Starfall Court): the ring and the amulet one step on (92)
                    LiraelsSilverBand = GetOrCreateItem(i, "Liraels Silver Band", "Warden Lirael's ring of office, from the court she was locked out of. It is cold to the touch and warm to wear, like she is.", ItemCategory.Ring, ItemType.Ring)
                        .SetStats(armor: 58, weaponAim: 92, weaponPower: 92, rangedAim: 92, rangedPower: 92, magicAim: 92, magicPower: 92).SetKeepsakeLevel(7),
                    TobiasStarLocket = GetOrCreateItem(i, "Tobias Star Locket", "A locket with a splinter of fallen star inside, from Tobias Sweep. It still has a wish stuck to it. He says not to read it.", ItemCategory.Amulet, ItemType.Amulet)
                        .SetStats(armor: 62, weaponAim: 92, weaponPower: 92, rangedAim: 92, rangedPower: 92, magicAim: 92, magicPower: 92).SetKeepsakeLevel(7),
                    PocketStar = GetOrCreateItem(i, "Pocket Star", "A fallen star the size of a marble, from Wren. It hums at night and is warm on cold mornings. It will not come when called, but it will come when you are sad.", ItemCategory.QuestItem, ItemType.None),

                    // Saltlantern, the tower's eighth town (the Sunken Fleet): the ring and the amulet one step on (104)
                    MarensLampRing = GetOrCreateItem(i, "Marens Lamp Ring", "The brass ring off the handle of Keeper Maren's lamp. It has been warm for a hundred years. Something very large, a long way up, knows it by its shine.", ItemCategory.Ring, ItemType.Ring)
                        .SetStats(armor: 66, weaponAim: 104, weaponPower: 104, rangedAim: 104, rangedPower: 104, magicAim: 104, magicPower: 104).SetKeepsakeLevel(8),
                    HaddocksSilverScale = GetOrCreateItem(i, "Haddocks Silver Scale", "A scale from the last fresh fish Old Haddock ever sold, the day before the tide went out. He kept it because it was going to be lucky. It took its time.", ItemCategory.Amulet, ItemType.Amulet)
                        .SetStats(armor: 70, weaponAim: 104, weaponPower: 104, rangedAim: 104, rangedPower: 104, magicAim: 104, magicPower: 104).SetKeepsakeLevel(8),
                    LetterFromTheSea = GetOrCreateItem(i, "Letter from the Sea", "A damp letter in a bottle, in handwriting as long as your arm. It says your name in it. Little Pearl did not write that.", ItemCategory.QuestItem, ItemType.None),

                    // Longnoon, the tower's ninth town (the Everlasting Noon): the ring and the amulet one step on (116)
                    TitusShadowRing = GetOrCreateItem(i, "Titus Shadow Ring", "A sundial small enough to wear, by Titus Gnomon. For a thousand years it said noon, like all the others. Look closely. It has moved.", ItemCategory.Ring, ItemType.Ring)
                        .SetStats(armor: 74, weaponAim: 116, weaponPower: 116, rangedAim: 116, rangedPower: 116, magicAim: 116, magicPower: 116).SetKeepsakeLevel(9),
                    NonasNightLocket = GetOrCreateItem(i, "Nonas Night Locket", "A locket with a little real night in it, from the cellar of the Drawn Curtain. Nona Umbra says to open it only in an emergency, or for a nap.", ItemCategory.Amulet, ItemType.Amulet)
                        .SetStats(armor: 78, weaponAim: 116, weaponPower: 116, rangedAim: 116, rangedPower: 116, magicAim: 116, magicPower: 116).SetKeepsakeLevel(9),
                    TheFirstLamp = GetOrCreateItem(i, "The First Lamp", "The first lamp Lucilla ever sold. She has written SOLD on the bottom, and the date, and then the date again because she could not believe it.", ItemCategory.QuestItem, ItemType.None),

                    // the community's own in the tower towns (2026-12-03): one keepsake from each tribute chain
                    MadgarousLantern = GetOrCreateItem(i, "Madgarous Lantern", "A lantern from Old Madgarou's own hook. It has been lit for as long as anyone remembers, and it has never run out of oil. Nobody has ever seen him fill it.", ItemCategory.QuestItem, ItemType.None),
                    LenszelsLens = GetOrCreateItem(i, "Lenszels Lens", "A polished glass lens from Lenszel, who always notices the newcomer standing at the edge. Carry it in the tower and you notice the hidden things sooner too.", ItemCategory.QuestItem, ItemType.None),
                    AdmiralsSpyglass = GetOrCreateItem(i, "Admirals Spyglass", "Admiral Ner's brass spyglass. Look through it and you spot what is broken before anyone else does. He has filed a report about the scratch on the lens.", ItemCategory.QuestItem, ItemType.None),
                    TripsCompass = GetOrCreateItem(i, "Trips Compass", "Trip the First's old compass. It points to wherever Trip last tripped, which is everywhere.", ItemCategory.QuestItem, ItemType.None),
                    DustyTome = GetOrCreateItem(i, "Dusty Tome", "A book from Dusty Dave's archive, thick with dust and footnotes. If it is not in Dave's books, it did not happen.", ItemCategory.QuestItem, ItemType.None),
                    PowderedWig = GetOrCreateItem(i, "Powdered Wig", "The retired judge's own wig, slightly chewed. He insists he did not chew it. He is not a cow.", ItemCategory.QuestItem, ItemType.None),

                    LuckyWhisker = GetOrCreateItem(i, "Lucky Whisker", "One of Mittens' whiskers, shed at some point in the last two hundred years. Little Dot says it is lucky. Mittens says nothing.", ItemCategory.QuestItem, ItemType.None),

                    RaidScroll = GetOrCreateItem(i, "Raid Scroll", "A scroll that allows you to instantanously start and enter a raid.", ItemCategory.Scroll, ItemType.Scroll),

                    // accessories
                    ArchersRing = GetOrCreateItem(i, "Archers Ring", ItemCategory.Ring, ItemType.Ring),
                    ArchersRingII = GetOrCreateItem(i, "Archers Ring II", ItemCategory.Ring, ItemType.Ring),
                    ArchersRingIII = GetOrCreateItem(i, "Archers Ring III", ItemCategory.Ring, ItemType.Ring),
                    ArchersRingIV = GetOrCreateItem(i, "Archers Ring IV", ItemCategory.Ring, ItemType.Ring),
                    MagesRing = GetOrCreateItem(i, "Mages Ring", ItemCategory.Ring, ItemType.Ring),
                    MagesRingII = GetOrCreateItem(i, "Mages Ring II", ItemCategory.Ring, ItemType.Ring),
                    MagesRingIII = GetOrCreateItem(i, "Mages Ring III", ItemCategory.Ring, ItemType.Ring),
                    MagesRingIV = GetOrCreateItem(i, "Mages Ring IV", ItemCategory.Ring, ItemType.Ring).SetStats(armor: 19, magicAim: 25, magicPower: 30),
                    ArchmagesPendant = GetOrCreateItem(i, "Archmages Pendant", ItemCategory.Amulet, ItemType.Amulet),
                    KnightsEmblem = GetOrCreateItem(i, "Knights Emblem", ItemCategory.Amulet, ItemType.Amulet),
                    OwlsEyeRing = GetOrCreateItem(i, "Owls Eye Ring", ItemCategory.Ring, ItemType.Ring),
                    RingOfTheCelestial = GetOrCreateItem(i, "Ring Of The Celestial", ItemCategory.Ring, ItemType.Ring),
                    WarriorsMightRing = GetOrCreateItem(i, "Warriors Might Ring", ItemCategory.Ring, ItemType.Ring),
                    WindcallersAmulet = GetOrCreateItem(i, "Windcallers Amulet", ItemCategory.Amulet, ItemType.Amulet),

                    // Tokens
                    ChristmasToken = GetOrCreateItem(i, "Christmas Token", "Used for redeeming Christmas Themed items.", ItemCategory.Scroll, ItemType.Scroll),
                    // the winter festival (the game's docs/winter-festival-design.md): !snowball <name> throws one
                    Snowball = GetOrCreateItem(i, "Snowball", "Packed tight and very cold. Throw it at a friend with !snowball and their name.", ItemCategory.Scroll, ItemType.Scroll),
                    HalloweenToken = GetOrCreateItem(i, "Halloween Token", "Used for redeeming Halloween Themed items.", ItemCategory.Scroll, ItemType.Scroll),
                    AbraxasToken = GetOrCreateItem(i, "Abraxas Token", "An old token that no longer bears any value. Its sentimental value is not much better.", ItemCategory.Scroll, ItemType.Scroll),
                    RuneToken = GetOrCreateItem(i, "Rune Token", "An old token that no longer bears any value.", ItemCategory.Scroll, ItemType.Scroll),

                    // Gathering - Cooking
                    Water = GetOrCreateItem(i, "Water", "Wet. Essential for life and a key ingredient in many recipes. Do not let the fish see you take it.", ItemCategory.Resource, ItemType.Gathering),
                    Mushroom = GetOrCreateItem(i, "Mushroom", "A versatile fungus that adds flavor to dishes. A fun guy at parties.", ItemCategory.Resource, ItemType.Gathering),
                    Salt = GetOrCreateItem(i, "Salt", "A mineral that enhances the taste of food. Also of tears, after a burned dish.", ItemCategory.Resource, ItemType.Gathering),
                    Yeast = GetOrCreateItem(i, "Yeast", "A key ingredient for bread-making. It feeds on sugars and causes dough to rise, providing bread's fluffy texture.", ItemCategory.Resource, ItemType.Farming),
                    BlackPepper = GetOrCreateItem(i, "Black Pepper", "A spicy seasoning that adds kick to dishes.", ItemCategory.Resource, ItemType.Gathering),

                    // Gathering - Alchemy
                    Sand = GetOrCreateItem(i, "Sand", "Coarse, rough and it gets everywhere. Melted, it makes vials.", ItemCategory.Resource, ItemType.Gathering),
                    Hemp = GetOrCreateItem(i, "Hemp", "A fibrous plant material, used for creating strings.", ItemCategory.Resource, ItemType.Gathering),
                    Resin = GetOrCreateItem(i, "Resin", "A sticky substance, often combined with wood pulp to make paper.", ItemCategory.Resource, ItemType.Gathering),

                    Yarrow = GetOrCreateItem(i, "Yarrow", "A herb with healing properties", ItemCategory.Resource, ItemType.Gathering), // used for health potion
                    RedClover = GetOrCreateItem(i, "Red Clover", "The Red Clover is said to have great healing properties.", ItemCategory.Resource, ItemType.Gathering), // used for great health potion
                    Comfrey = GetOrCreateItem(i, "Comfrey", "A herb used for creating regenerative potions", ItemCategory.Resource, ItemType.Gathering), // used for regen potion (regenerate hp over time)
                    Sage = GetOrCreateItem(i, "Sage", "A herb that hardens the skin when properly consumed.", ItemCategory.Resource, ItemType.Gathering), // used for defense potion
                    Mugwort = GetOrCreateItem(i, "Mugwort", "A herb with great protective properties.", ItemCategory.Resource, ItemType.Gathering), // used for great defense potion
                    Lavender = GetOrCreateItem(i, "Lavender", "A herb that can increase the strength of the user", ItemCategory.Resource, ItemType.Gathering), // used for strength potion
                    Goldenrod = GetOrCreateItem(i, "Goldenrod", "A herb known to bolster the consumer's physical might.", ItemCategory.Resource, ItemType.Gathering),
                    Elderflower = GetOrCreateItem(i, "Elderflower", "A fragrant herb enhancing magical capabilities.", ItemCategory.Resource, ItemType.Gathering),
                    Wormwood = GetOrCreateItem(i, "Wormwood", "A bitter herb that amplifies magical energies.", ItemCategory.Resource, ItemType.Gathering),
                    Valerian = GetOrCreateItem(i, "Valerian", "A calming herb that steadies the archer's aim.", ItemCategory.Resource, ItemType.Gathering),
                    Skullcap = GetOrCreateItem(i, "Skullcap", "A herb that sharpens focus, benefiting ranged prowess.", ItemCategory.Resource, ItemType.Gathering),
                    Chamomile = GetOrCreateItem(i, "Chamomile", "A soothing herb that augments healing energies.", ItemCategory.Resource, ItemType.Gathering),
                    LemonBalm = GetOrCreateItem(i, "Lemon Balm", "A fragrant herb, known to enhance healing magics.", ItemCategory.Resource, ItemType.Gathering),

                    // Farming - Cooking
                    Cabbage = GetOrCreateItem(i, "Cabbage", "A green leafy vegetable, layer upon layer of leaves. Nibbles the bunny would like a word.", ItemCategory.Resource, ItemType.Farming),
                    Eggs = GetOrCreateItem(i, "Eggs", "An essential ingredient in many dishes. Sir Clucksworth does not wish to discuss it.", ItemCategory.Resource, ItemType.Farming),
                    Milk = GetOrCreateItem(i, "Milk", "A creamy liquid, used in cooking and baking.", ItemCategory.Resource, ItemType.Farming),
                    RawChicken = GetOrCreateItem(i, "Raw Chicken", "Uncooked poultry, ready for the frying pan. Please do not show it to Sir Clucksworth.", ItemCategory.Resource, ItemType.Farming),
                    RawChickenLeg = GetOrCreateItem(i, "Raw Chicken Leg", "Uncooked poultry leg, ready to be fried.", ItemCategory.Resource, ItemType.Cooking),
                    RawBeef = GetOrCreateItem(i, "Raw Meat", "Uncooked beef, a staple in many dishes.", ItemCategory.Resource, ItemType.Farming),
                    RawPork = GetOrCreateItem(i, "Raw Pork", "Uncooked pork, waiting to be seasoned and cooked.", ItemCategory.Resource, ItemType.Farming),
                    Wheat = GetOrCreateItem(i, "Wheat", "Golden grains, the base for many baked goods. Farmers count them to fall asleep.", ItemCategory.Resource, ItemType.Farming),
                    Tomato = GetOrCreateItem(i, "Tomato", "A juicy fruit, essential in salads and sauces. Yes, a fruit. No, it does not go in a fruit salad.", ItemCategory.Resource, ItemType.Farming),
                    Potato = GetOrCreateItem(i, "Potato", "A starchy vegetable, versatile in cooking. Some say one of them looks like someone famous.", ItemCategory.Resource, ItemType.Farming),
                    Apple = GetOrCreateItem(i, "Apple", "A sweet and crunchy fruit.", ItemCategory.Resource, ItemType.Farming),
                    Carrots = GetOrCreateItem(i, "Carrots", "A crunchy vegetable, rich in vitamins.", ItemCategory.Resource, ItemType.Farming),
                    Garlic = GetOrCreateItem(i, "Garlic", "A pungent ingredient, adding depth to dishes.", ItemCategory.Resource, ItemType.Farming),
                    Cumin = GetOrCreateItem(i, "Cumin", "A spicy seed, adding warmth to dishes.", ItemCategory.Resource, ItemType.Farming),
                    Coriander = GetOrCreateItem(i, "Coriander", "A fragrant herb, brightening up meals.", ItemCategory.Resource, ItemType.Farming),
                    Paprika = GetOrCreateItem(i, "Paprika", "A vibrant spice, adding color and flavor.", ItemCategory.Resource, ItemType.Farming),
                    Turmeric = GetOrCreateItem(i, "Turmeric", "A golden spice, known for its earthy flavor.", ItemCategory.Resource, ItemType.Farming),
                    Onion = GetOrCreateItem(i, "Onion", "A flavorful bulb, adding zest to meals.", ItemCategory.Resource, ItemType.Farming),
                    Grapes = GetOrCreateItem(i, "Grapes", "Sweet fruits, enjoyed fresh or as wine.", ItemCategory.Resource, ItemType.Farming),
                    Truffle = GetOrCreateItem(i, "Truffle", "A rare fungus, cherished in gourmet dishes.", ItemCategory.Resource, ItemType.Farming),

                    // Farming - Alchemy
                    //LunarBlossom = GetOrCreateItem(i, "Lunar Blossom", "A flower with gentle curative properties.", ItemCategory.Resource, ItemType.Farming),
                    //SolarBloom = GetOrCreateItem(i, "Solar Bloom", "A sun-loving flower that amplifies potion effects.", ItemCategory.Resource, ItemType.Farming),
                    //Thornleaf = GetOrCreateItem(i, "Thornleaf", "A prickly plant that enhances offensive capabilities.", ItemCategory.Resource, ItemType.Farming),
                    //GuardianFern = GetOrCreateItem(i, "Guardian Fern", "A sturdy plant that strengthens defenses.", ItemCategory.Resource, ItemType.Farming),
                    //Windroot = GetOrCreateItem(i, "Windroot", "A tuber that can enhance movement and reflexes.", ItemCategory.Resource, ItemType.Farming),
                    //Starflower = GetOrCreateItem(i, "Starflower", "A radiant flower that only blooms under starlit nights, rumored to hold cosmic power.", ItemCategory.Resource, ItemType.Farming), // lv 850

                    // Alchemy - Ingredients
                    String = GetOrCreateItem(i, "String", "A sturdy string, often used in crafting and alchemy.", ItemCategory.Resource, ItemType.Alchemy),
                    Paper = GetOrCreateItem(i, "Paper", "A thin sheet made from pressed plant fibers. Perfect for recording knowledge, or for putting in bottles.", ItemCategory.Resource, ItemType.Alchemy),
                    Vial = GetOrCreateItem(i, "Vial", "A small glass container for potions. Not to be confused with a bottle. zerratar has plenty of those.", ItemCategory.Resource, ItemType.Alchemy),
                    WoodPulp = GetOrCreateItem(i, "Wood Pulp", "Mashed wood fibers. Can be processed to make paper.", ItemCategory.Resource, ItemType.Alchemy), // used for creating paper

                    // Alchemy - Produced items                    
                    TomeOfHome = GetOrCreateItem(i, "Tome of Home", "A magical tome that allows the user to teleport to Home island.", ItemCategory.Potion, ItemType.Potion),
                    TomeOfAway = GetOrCreateItem(i, "Tome of Away", "A magical tome that allows the user to teleport to Away island.", ItemCategory.Potion, ItemType.Potion),
                    TomeOfIronhill = GetOrCreateItem(i, "Tome of Ironhill", "A magical tome that allows the user to teleport to Ironhill.", ItemCategory.Potion, ItemType.Potion),
                    TomeOfKyo = GetOrCreateItem(i, "Tome of Kyo", "A magical tome that allows the user to teleport to Kyo.", ItemCategory.Potion, ItemType.Potion),
                    TomeOfHeim = GetOrCreateItem(i, "Tome of Heim", "A magical tome that allows the user to teleport to Heim.", ItemCategory.Potion, ItemType.Potion),
                    TomeOfAtria = GetOrCreateItem(i, "Tome of Atria", "A magical tome that allows the user to teleport to Atria.", ItemCategory.Potion, ItemType.Potion),
                    TomeOfEldara = GetOrCreateItem(i, "Tome of Eldara", "A magical tome that allows the user to teleport to Eldara.", ItemCategory.Potion, ItemType.Potion),
                    TomeOfTeleportation = GetOrCreateItem(i, "Tome of Teleportation", "A magical tome that allows the user to teleport to a chosen island.", ItemCategory.Potion, ItemType.Potion),

                    HealthPotion = GetOrCreateItem(i, "Health Potion", "Restores a small portion of health instantly.", ItemCategory.Potion, ItemType.Potion),
                    GreatHealthPotion = GetOrCreateItem(i, "Great Health Potion", "Restores a large portion of health instantly.", ItemCategory.Potion, ItemType.Potion),
                    RegenPotion = GetOrCreateItem(i, "Regen Potion", "Gradually restores health over a short duration.", ItemCategory.Potion, ItemType.Potion),
                    DefensePotion = GetOrCreateItem(i, "Defense Potion", "Boosts defense, reducing damage taken for a limited time.", ItemCategory.Potion, ItemType.Potion),
                    GreatDefensePotion = GetOrCreateItem(i, "Great Defense Potion", "Significantly boosts defense, greatly reducing damage taken for an extended period.", ItemCategory.Potion, ItemType.Potion),
                    StrengthPotion = GetOrCreateItem(i, "Strength Potion", "Increases physical power for a limited duration.", ItemCategory.Potion, ItemType.Potion),
                    GreatStrengthPotion = GetOrCreateItem(i, "Great Strength Potion", "Greatly increases physical power for an extended period.", ItemCategory.Potion, ItemType.Potion),
                    MagicPotion = GetOrCreateItem(i, "Magic Potion", "Amplifies magical abilities for a short span.", ItemCategory.Potion, ItemType.Potion),
                    GreatMagicPotion = GetOrCreateItem(i, "Great Magic Potion", "Significantly amplifies magical abilities for a longer duration.", ItemCategory.Potion, ItemType.Potion),
                    RangedPotion = GetOrCreateItem(i, "Ranged Potion", "Enhances ranged accuracy and power for a short time.", ItemCategory.Potion, ItemType.Potion),
                    GreatRangedPotion = GetOrCreateItem(i, "Great Ranged Potion", "Significantly enhances ranged accuracy and power for an extended period.", ItemCategory.Potion, ItemType.Potion),
                    HealingPotion = GetOrCreateItem(i, "Healing Potion", "Boosts the effectiveness of healing spells and abilities for a limited time.", ItemCategory.Potion, ItemType.Potion),
                    GreatHealingPotion = GetOrCreateItem(i, "Great Healing Potion", "Significantly boosts the effectiveness of healing spells and abilities for an extended duration.", ItemCategory.Potion, ItemType.Potion),

                    // Woodcutting
                    Logs = GetOrCreateItem(i, "Logs", "Basic timber, perfect for simple crafting needs. The tree would like it back.", ItemCategory.Resource, ItemType.Woodcutting),
                    BristleLogs = GetOrCreateItem(i, "Bristle Logs", "Rough and rugged logs, ideal for durable crafts.", ItemCategory.Resource, ItemType.Woodcutting),
                    GlowbarkLogs = GetOrCreateItem(i, "Glowbark Logs", "Luminescent logs that emit a soft glow. Used in mystical crafts.", ItemCategory.Resource, ItemType.Woodcutting),
                    MystwoodLogs = GetOrCreateItem(i, "Mystwood Logs", "Enchanted timber known to be favored by wizards.", ItemCategory.Resource, ItemType.Woodcutting),
                    SandriftLogs = GetOrCreateItem(i, "Sandrift Logs", "Logs that carry the essence of deserts and dunes.", ItemCategory.Resource, ItemType.Woodcutting),
                    PineheartLogs = GetOrCreateItem(i, "Pineheart Logs", "Aromatic timber, it resonates with nature's spirit.", ItemCategory.Resource, ItemType.Woodcutting),
                    EbonshadeLogs = GetOrCreateItem(i, "Ebonshade Logs", "Dark and dense logs, sought after for their strength.", ItemCategory.Resource, ItemType.Woodcutting),
                    IronbarkLogs = GetOrCreateItem(i, "Ironbark Logs", "Sturdy logs with a metallic sheen. Nearly as hard as iron.", ItemCategory.Resource, ItemType.Woodcutting),
                    FrostbiteLogs = GetOrCreateItem(i, "Frostbite Logs", "Cold to the touch, these logs are found in the iciest regions.", ItemCategory.Resource, ItemType.Woodcutting),
                    DragonwoodLogs = GetOrCreateItem(i, "Dragonwood Logs", "Rare logs infused with the fiery essence of dragons.", ItemCategory.Resource, ItemType.Woodcutting),
                    GoldwillowLogs = GetOrCreateItem(i, "Goldwillow Logs", "Golden logs known to bring good fortune.", ItemCategory.Resource, ItemType.Woodcutting),
                    ShadowoakLogs = GetOrCreateItem(i, "Shadowoak Logs", "Ancient timber that holds the secrets of the shadows.", ItemCategory.Resource, ItemType.Woodcutting),
                    ElderwoodLogs = GetOrCreateItem(i, "Elderwood Logs", "Ancient timber infused with mystical energy. The wood seems alive to the touch, resonating with ancient power.", ItemCategory.Resource, ItemType.Woodcutting),
                    CelestialLogs = GetOrCreateItem(i, "Celestial Logs", "Wood that fell from the heavens, gleaming with starlight even in darkness. Incredibly rare and difficult to work with.", ItemCategory.Resource, ItemType.Woodcutting),
                    EtherealLogs = GetOrCreateItem(i, "Ethereal Logs", "Semi-transparent wood that seems to phase between realities. Hard to grasp even for master woodcutters.", ItemCategory.Resource, ItemType.Woodcutting),
                    ChronosLogs = GetOrCreateItem(i, "Chronos Logs", "Wood that exists outside normal time. When cut, echoes of different ages can be glimpsed within its rings.", ItemCategory.Resource, ItemType.Woodcutting),
                    VoidheartLogs = GetOrCreateItem(i, "Voidheart Logs", "The deepest black wood known to exist, harvested from trees that grow at the edge of reality. Said to contain knowledge from beyond.", ItemCategory.Resource, ItemType.Woodcutting),

                    // Fishing
                    RawSprat = GetOrCreateItem(i, "Raw Sprat", "A tiny, silver fish. Great for a quick snack. The seagulls think so too.", ItemCategory.Resource, ItemType.Fishing),
                    RawShrimp = GetOrCreateItem(i, "Raw Shrimp", "Small and pinkish, they're a popular catch.", ItemCategory.Resource, ItemType.Fishing),
                    RawRedSeaBass = GetOrCreateItem(i, "Raw Red Sea Bass", "A vibrant fish with a strong flavor.", ItemCategory.Resource, ItemType.Fishing),
                    RawBass = GetOrCreateItem(i, "Raw Bass", "A popular freshwater fish with a mild taste.", ItemCategory.Resource, ItemType.Fishing),
                    RawPerch = GetOrCreateItem(i, "Raw Perch", "Striped and feisty, a common catch in many lakes.", ItemCategory.Resource, ItemType.Fishing),
                    RawSalmon = GetOrCreateItem(i, "Raw Salmon", "A strong swimmer known for its rich, pink flesh.", ItemCategory.Resource, ItemType.Fishing),
                    RawCrab = GetOrCreateItem(i, "Raw Crab", "A crustacean with sharp pincers. Tasty when cooked.", ItemCategory.Resource, ItemType.Fishing),
                    RawLobster = GetOrCreateItem(i, "Raw Lobster", "A sea delicacy with a tough shell but tender meat.", ItemCategory.Resource, ItemType.Fishing),
                    RawBlueLobster = GetOrCreateItem(i, "Raw Blue Lobster", "A rare and vibrant variation of lobster.", ItemCategory.Resource, ItemType.Fishing),
                    RawSwordfish = GetOrCreateItem(i, "Raw Swordfish", "A powerful fish known for its elongated bill.", ItemCategory.Resource, ItemType.Fishing),
                    RawPufferFish = GetOrCreateItem(i, "Raw Puffer Fish", "Inflates when threatened. Handle with care, and do not tell it scary stories.", ItemCategory.Resource, ItemType.Fishing),
                    RawOctopus = GetOrCreateItem(i, "Raw Octopus", "Eight-armed creature of the deep. Slippery and smart.", ItemCategory.Resource, ItemType.Fishing),
                    RawMantaRay = GetOrCreateItem(i, "Raw Manta Ray", "Graceful glider of the ocean. Beware its tail.", ItemCategory.Resource, ItemType.Fishing),
                    RawKraken = GetOrCreateItem(i, "Raw Kraken", "Mythical sea monster known to pull ships under.", ItemCategory.Resource, ItemType.Fishing),
                    RawLeviathan = GetOrCreateItem(i, "Raw Leviathan", "A gargantuan sea creature spoken of in legends.", ItemCategory.Resource, ItemType.Fishing),
                    // fish only caught at sea, from an own boat (docs/own-boats.md in the game, phase 3)
                    RawMackerel = GetOrCreateItem(i, "Raw Mackerel", "A striped, restless fish of the open sea. Never found near the shore.", ItemCategory.Resource, ItemType.Fishing),
                    RawTuna = GetOrCreateItem(i, "Raw Tuna", "A fast fish that roams the deep water between the islands.", ItemCategory.Resource, ItemType.Fishing),
                    RawMarlin = GetOrCreateItem(i, "Raw Marlin", "A proud spear-nosed fish that fights the line for hours.", ItemCategory.Resource, ItemType.Fishing),
                    RawAnglerfish = GetOrCreateItem(i, "Raw Anglerfish", "It carries its own lantern down in the dark. Do not follow the light.", ItemCategory.Resource, ItemType.Fishing),
                    RawGiantSquid = GetOrCreateItem(i, "Raw Giant Squid", "Tentacles longer than the boat that caught it.", ItemCategory.Resource, ItemType.Fishing),
                    RawSeaSerpent = GetOrCreateItem(i, "Raw Sea Serpent", "The thing sailors swear they saw. Now you have seen it too.", ItemCategory.Resource, ItemType.Fishing),
                    MessageInABottle = GetOrCreateItem(i, "Message in a Bottle", "A rolled up note inside reads: \"If found, please return to zerratar. Or keep it, I have more bottles.\"", ItemCategory.Resource, ItemType.Fishing),
                    // sometimes the bottle holds a map instead (v0.9.7, BottleManager): the island it marks is in the stack's tag
                    TreasureMap = GetOrCreateItem(i, "Treasure Map", "A soggy map with a big red X. Someone drew a skull next to it, crossed the skull out and drew a smiley instead. Dig on the right island with !use treasure map.", ItemCategory.Scroll, ItemType.Scroll),

                    // odd finds (v0.9.7, OddFinds and the game's docs/easter-eggs.md): now and then one turns up while
                    // gathering instead of nothing in particular. A coin at the vendor; the game has a line for !use
                    OldBoot = GetOrCreateItem(i, RavenNest.BusinessLogic.Game.OddFinds.OldBoot, "A soggy left boot, fished out of the sea. A note inside reads: \"Wrong boot. - the Pirates of Away\"", ItemCategory.Resource, ItemType.None),
                    Quackers = GetOrCreateItem(i, RavenNest.BusinessLogic.Game.OddFinds.Quackers, "A rubber duck with QUACKERS written on the bottom. Someone out there sent a bottle looking for him. Squeak.", ItemCategory.Resource, ItemType.None),
                    PetRock = GetOrCreateItem(i, RavenNest.BusinessLogic.Game.OddFinds.PetRock, "A suspiciously round rock. It does not eat, it does not bark and it never runs away. The perfect pet.", ItemCategory.Resource, ItemType.None),
                    BirdsNest = GetOrCreateItem(i, RavenNest.BusinessLogic.Game.OddFinds.BirdsNest, "An empty bird's nest. The bird left a note: \"Gone south for the winter. Do not wait up.\"", ItemCategory.Resource, ItemType.None),
                    LookalikePotato = GetOrCreateItem(i, RavenNest.BusinessLogic.Game.OddFinds.LookalikePotato, "A potato that looks a bit like someone famous. You cannot quite place who. It is on the tip of your tongue.", ItemCategory.Resource, ItemType.None),
                    JudgesGavel = GetOrCreateItem(i, RavenNest.BusinessLogic.Game.OddFinds.JudgesGavel, "A judge's gavel, found in a field where the cows graze. Someone has scratched NOT A COW into the handle.", ItemCategory.Resource, ItemType.None),
                    TrippingPebble = GetOrCreateItem(i, RavenNest.BusinessLogic.Game.OddFinds.TrippingPebble, "Tripped over by Trip the First. Now everyone does.", ItemCategory.Resource, ItemType.None),
                    VeryGoodStick = GetOrCreateItem(i, RavenNest.BusinessLogic.Game.OddFinds.VeryGoodStick, "It is a stick. But it is a really, really good one. Every pet in the village wants it.", ItemCategory.Resource, ItemType.None),

                    // the Mangrove island (docs/banana-island.md in the game): bananas only grow there, the rest
                    // comes from its pirates' treasure
                    Banana = GetOrCreateItem(i, "Banana", "A wild banana from the Mangrove island. The monkeys are watching you hold it.", ItemCategory.Resource, ItemType.Gathering),
                    GoldenBanana = GetOrCreateItem(i, "Golden Banana", "Dug up with pirate treasure. The monkeys would give anything for it. So would the pirates.", ItemCategory.Resource, ItemType.Gathering),
                    // mangoes grow there too, for a chatter called the_juicy_mango who asked why there were none (2026-11-04)
                    Mango = GetOrCreateItem(i, "Mango", "A ripe mango from the Mangrove island. Juicy, but it knows it is not the juiciest.", ItemCategory.Resource, ItemType.Gathering),

                    RawPoseidonsGuardian = GetOrCreateItem(i, "Raw Poseidons Guardian", "Said to be the protector of Poseidon's realm. A rare and majestic catch.", ItemCategory.Resource, ItemType.Fishing),

                    // Cooking - Resource Creation
                    Flour = GetOrCreateItem(i, "Flour", "Ground wheat, essential for baking and cooking.", ItemCategory.Resource, ItemType.Cooking),
                    Sugar = GetOrCreateItem(i, "Sugar", "A sweet crystalline substance often used in baking and cooking to enhance flavors.", ItemCategory.Resource, ItemType.Gathering),
                    Cinnamon = GetOrCreateItem(i, "Cinnamon", "A fragrant spice obtained from the inner bark of certain trees. Adds a warm and aromatic flavor.", ItemCategory.Resource, ItemType.Gathering),
                    Butter = GetOrCreateItem(i, "Butter", "Creamy and rich, perfect for adding flavor.", ItemCategory.Resource, ItemType.Cooking),
                    Cheese = GetOrCreateItem(i, "Cheese", "Aged to perfection, adding depth to dishes.", ItemCategory.Resource, ItemType.Cooking),
                    SpiceMix = GetOrCreateItem(i, "Spice Mix", "A blend of spices, ready to kick up the heat.", ItemCategory.Resource, ItemType.Cooking),
                    Ham = GetOrCreateItem(i, "Ham", "Salty and savory, cured to perfection.", ItemCategory.Resource, ItemType.Cooking),

                    Cacao = GetOrCreateItem(i, "Cacao", "The base of all chocolate delights.", ItemCategory.Resource, ItemType.Farming),
                    Chocolate = GetOrCreateItem(i, "Chocolate", "Melted and molded bliss.", ItemCategory.Resource, ItemType.Cooking),
                    GoldenLeaf = GetOrCreateItem(i, "Golden Leaf", "An exquisite ingredient for elite dishes.", ItemCategory.Resource, ItemType.Cooking),

                    HotChocolate = GetOrCreateItem(i, "Hot Chocolate", "A warm and comforting drink.", ItemCategory.Food, ItemType.Potion),


                    // Cooking - Edibles and not so edible..
                    RedWine = GetOrCreateItem(i, "Red Wine", "Aged gracefully, pairs well with hearty dishes.", ItemCategory.Food, ItemType.Potion),
                    RoastedChicken = GetOrCreateItem(i, "Roasted Chicken", "Roasted to a golden brown. Juicy and flavorful.", ItemCategory.Food, ItemType.Food),
                    RoastedPork = GetOrCreateItem(i, "Roasted Pork", "Tender and savory, perfect with applesauce.", ItemCategory.Food, ItemType.Food),
                    RoastBeef = GetOrCreateItem(i, "Roast Beef", "Grilled with care, boasting a robust flavor.", ItemCategory.Food, ItemType.Food),
                    CookedChickenLeg = GetOrCreateItem(i, "Cooked Chicken Leg", "Crisp on the outside, tender within.", ItemCategory.Food, ItemType.Food),
                    // a tribute to GrandmazC00kies, a long-time patron (2026-12-03): Grandma's never burn
                    GrandmasCookies = GetOrCreateItem(i, "Grandmas Cookies", "Warm from the oven, with a little note: From Grandma, with love. GrandmazC00kies swears they never burn, and they never do.", ItemCategory.Food, ItemType.Food),
                    ChocolateChipCookies = GetOrCreateItem(i, "Chocolate Chip Cookies", "Sweet bites filled with gooey chocolate.", ItemCategory.Food, ItemType.Food),
                    ApplePie = GetOrCreateItem(i, "Apple Pie", "A warm slice of home. Flaky crust with sweet filling.", ItemCategory.Food, ItemType.Food),
                    Bread = GetOrCreateItem(i, "Bread", "Baked daily. Crunchy crust with soft center.", ItemCategory.Food, ItemType.Food),
                    HamSandwich = GetOrCreateItem(i, "Ham Sandwich", "Layered with ham and fresh vegetables. Keep it away from seagulls. Trust us.", ItemCategory.Food, ItemType.Food),
                    Skewers = GetOrCreateItem(i, "Skewers", "Grilled delights on a stick.", ItemCategory.Food, ItemType.Food),
                    Steak = GetOrCreateItem(i, "Steak", "Succulent and perfectly seared.", ItemCategory.Food, ItemType.Food),

                    Prings = GetOrCreateItem(i, "Prings", "A crunchy snack, perfect for munching.", ItemCategory.Food, ItemType.Food),

                    GrilledCheese = GetOrCreateItem(i, "Grilled Cheese", "A classic comfort dish, this grilled cheese sandwich oozes with melted cheese and is complemented by slices of savory ham. The bread, crisped to perfection with a buttery exterior, offers a delightful crunch with every bite.", ItemCategory.Food, ItemType.Food, "Grilled Ham and Cheese Sandwich"),

                    // Cooking - Fish
                    Sprat = GetOrCreateItem(i, "Sprat", "Lightly fried with a golden crust.", ItemCategory.Food, ItemType.Food),
                    Shrimp = GetOrCreateItem(i, "Shrimp", "Turned a delicate pink, succulent and flavorful.", ItemCategory.Food, ItemType.Food),
                    RedSeaBass = GetOrCreateItem(i, "Red Sea Bass", "Grilled to perfection, highlighting its natural flavors.", ItemCategory.Food, ItemType.Food),
                    Bass = GetOrCreateItem(i, "Bass", "Flaky and tender, with a slight hint of the sea.", ItemCategory.Food, ItemType.Food),
                    Perch = GetOrCreateItem(i, "Perch", "Seared lightly, maintaining its juicy core.", ItemCategory.Food, ItemType.Food),
                    Salmon = GetOrCreateItem(i, "Salmon", "Rich in omega-3, cooked to enhance its natural richness.", ItemCategory.Food, ItemType.Food),
                    Crab = GetOrCreateItem(i, "Crab", "Steamed to bring out the sweetness in its flesh.", ItemCategory.Food, ItemType.Food),
                    Lobster = GetOrCreateItem(i, "Lobster", "Red shell on the outside, tender meat on the inside.", ItemCategory.Food, ItemType.Food),
                    BlueLobster = GetOrCreateItem(i, "Blue Lobster", "A delicacy that combines visual appeal with taste.", ItemCategory.Food, ItemType.Food),
                    Swordfish = GetOrCreateItem(i, "Swordfish", "Thick steaks grilled to seal in the moisture.", ItemCategory.Food, ItemType.Food),
                    PufferFish = GetOrCreateItem(i, "Puffer Fish", "Skillfully prepared to ensure every bite is safe and delectable.", ItemCategory.Food, ItemType.Food),
                    Octopus = GetOrCreateItem(i, "Octopus", "Tenderized to perfection, a dish of exquisite taste.", ItemCategory.Food, ItemType.Food).GenericPrefab(null),
                    MantaRay = GetOrCreateItem(i, "Manta Ray", "Unique and flavorful, a treat from the deep.", ItemCategory.Food, ItemType.Food),
                    Kraken = GetOrCreateItem(i, "Kraken", "Legends speak of its taste, as vast as its tales.", ItemCategory.Food, ItemType.Food),
                    Mackerel = GetOrCreateItem(i, "Mackerel", "Oily, smoky and very good for you.", ItemCategory.Food, ItemType.Food),
                    Tuna = GetOrCreateItem(i, "Tuna", "Seared on the outside, pink in the middle. A sailor's favorite.", ItemCategory.Food, ItemType.Food),
                    Marlin = GetOrCreateItem(i, "Marlin", "Grilled steaks from a fish that did not give up easily.", ItemCategory.Food, ItemType.Food),
                    Anglerfish = GetOrCreateItem(i, "Anglerfish", "Ugly to look at, wonderful to eat.", ItemCategory.Food, ItemType.Food),
                    GiantSquid = GetOrCreateItem(i, "Giant Squid", "Rings of tender squid, enough for the whole crew.", ItemCategory.Food, ItemType.Food),
                    SeaSerpent = GetOrCreateItem(i, "Sea Serpent", "Proof, served on a plate, that the stories were true.", ItemCategory.Food, ItemType.Food),

                    LeviathansRoyalStew = GetOrCreateItem(i, "Leviathans Royal Stew", "This is a hearty stew that combines the tender meat of the Leviathan with a variety of other ingredients to create a flavorful dish worthy of its namesake.", ItemCategory.Food, ItemType.Food),
                    PoseidonsGuardianFeast = GetOrCreateItem(i, "Poseidons Guardian Feast", "A luxurious dish that showcases the divine nature of Poseidon's Guardian. It involves a series of preparations that results in a meal fit for a deity.", ItemCategory.Food, ItemType.Food),

                    // Failed attempts. The disgusting versions, should not be consumed

                    BurnedGrilledCheese = GetOrCreateItem(i, "Burned Grilled Cheese", "A blackened remnant of what was once a delicious sandwich. The cheese has hardened and the bread is charred beyond recognition, emitting a bitter, burnt aroma. A testament to culinary distractions.", ItemCategory.Food, ItemType.Food),

                    MuddledLeviathanBroth = GetOrCreateItem(i, "Muddled Leviathan Broth", "What was meant to be a rich broth is now a cloudy mess.", ItemCategory.Food, ItemType.Food),
                    RuinedGuardianDelight = GetOrCreateItem(i, "Ruined Guardian Delight", "An attempt at luxury, but now a dish of despair.", ItemCategory.Food, ItemType.Food),

                    BurnedChicken = GetOrCreateItem(i, "Burned Chicken", "Charred to a crisp, its original flavors lost in the blackened exterior.", ItemCategory.Food, ItemType.Food),
                    BurnedPork = GetOrCreateItem(i, "Burned Pork", "From succulence to ashes, a somber reminder of culinary misjudgment.", ItemCategory.Food, ItemType.Food),
                    BurnedBeef = GetOrCreateItem(i, "Burned Beef", "Overcooked to the point of losing its juiciness; a dry shadow of its former self.", ItemCategory.Food, ItemType.Food),
                    BurnedChickenLeg = GetOrCreateItem(i, "Burned Chicken Leg", "Its once tender meat now concealed under a layer of char.", ItemCategory.Food, ItemType.Food),
                    BurnedChocolateChipCookies = GetOrCreateItem(i, "Burned Chocolate Chip Cookies", "Bitter remnants of a once-sweet treat. A melancholic crunch awaits.", ItemCategory.Food, ItemType.Food),
                    BurnedApplePie = GetOrCreateItem(i, "Burned Apple Pie", "Its inviting filling cruelly trapped beneath a scorched crust.", ItemCategory.Food, ItemType.Food),
                    BurnedBread = GetOrCreateItem(i, "Burned Bread", "Once soft and airy, now hard and darkened. A poignant contrast.", ItemCategory.Food, ItemType.Food),
                    BurnedSkewers = GetOrCreateItem(i, "Burned Skewers", "Overexposed to the flames, leaving only the charred remains of a meal.", ItemCategory.Food, ItemType.Food),
                    BurnedSteak = GetOrCreateItem(i, "Burned Steak", "Far from medium-rare; a grim testament to overzealous grilling.", ItemCategory.Food, ItemType.Food),
                    BurnedSprat = GetOrCreateItem(i, "Burned Sprat", "Tiny fish reduced to brittle, overcooked morsels.", ItemCategory.Food, ItemType.Food),
                    BurnedShrimp = GetOrCreateItem(i, "Burned Shrimp", "Its delightful pink hue replaced by an ominous black.", ItemCategory.Food, ItemType.Food),
                    BurnedRedSeaBass = GetOrCreateItem(i, "Burned Red Sea Bass", "Its delicate flavors now overshadowed by the bitterness of overcooking.", ItemCategory.Food, ItemType.Food),
                    BurnedBass = GetOrCreateItem(i, "Burned Bass", "From the depths of the sea to the abyss of overcooking.", ItemCategory.Food, ItemType.Food),
                    BurnedPerch = GetOrCreateItem(i, "Burned Perch", "The searing went a step too far, robbing it of its natural taste.", ItemCategory.Food, ItemType.Food),
                    BurnedSalmon = GetOrCreateItem(i, "Burned Salmon", "Its rich, pink tones now hidden beneath a layer of char.", ItemCategory.Food, ItemType.Food),
                    BurnedCrab = GetOrCreateItem(i, "Burned Crab", "Its sweet meat now tainted by the bitterness of the flames.", ItemCategory.Food, ItemType.Food),
                    BurnedLobster = GetOrCreateItem(i, "Burned Lobster", "A gourmet's nightmare: From a vibrant red to a sorrowful black.", ItemCategory.Food, ItemType.Food),
                    BurnedBlueLobster = GetOrCreateItem(i, "Burned Blue Lobster", "Its striking hue tragically concealed by overcooking.", ItemCategory.Food, ItemType.Food),
                    BurnedSwordfish = GetOrCreateItem(i, "Burned Swordfish", "Its majestic nature tarnished by an unforgiving flame.", ItemCategory.Food, ItemType.Food),
                    BurnedPufferFish = GetOrCreateItem(i, "Burned Puffer Fish", "Not just dangerous, but now also distressingly overcooked.", ItemCategory.Food, ItemType.Food),
                    BurnedOctopus = GetOrCreateItem(i, "Burned Octopus", "Its tentacles crisped up, a far cry from its potential tenderness.", ItemCategory.Food, ItemType.Food),
                    BurnedMantaRay = GetOrCreateItem(i, "Burned Manta Ray", "From the grace of the oceans to the tragedy of the grill.", ItemCategory.Food, ItemType.Food),
                    BurnedKraken = GetOrCreateItem(i, "Burned Kraken", "Such a legendary creature deserved a better culinary fate.", ItemCategory.Food, ItemType.Food),
                    BurnedMackerel = GetOrCreateItem(i, "Burned Mackerel", "It was a mackerel once.", ItemCategory.Food, ItemType.Food),
                    BananaBread = GetOrCreateItem(i, "Banana Bread", "Moist, sweet and still warm. A monkey's idea of a perfect loaf.", ItemCategory.Food, ItemType.Food),
                    BurnedBananaBread = GetOrCreateItem(i, "Burned Banana Bread", "Even the monkeys will not touch it.", ItemCategory.Food, ItemType.Food),
                    BananaSplit = GetOrCreateItem(i, "Banana Split", "A banana, split, with chocolate on top. Eaten fast, before the monkeys notice.", ItemCategory.Food, ItemType.Food),
                    // the only one of its kind, it says; a rare find while gathering mangoes
                    SuuuuperJuicyMango = GetOrCreateItem(i, "Suuuuper Juicy Mango", "There is only one mango this juicy, and it knows it. Eat it over a bucket.", ItemCategory.Food, ItemType.Food),
                    MangoSmoothie = GetOrCreateItem(i, "Mango Smoothie", "Mango, milk and sugar, shaken until the monkeys start to dance.", ItemCategory.Food, ItemType.Food),
                    MangoSalsa = GetOrCreateItem(i, "Mango Salsa", "Sweet, sharp and green. Goes with everything, mostly fingers.", ItemCategory.Food, ItemType.Food),
                    MangoTart = GetOrCreateItem(i, "Mango Tart", "Golden pastry under a fan of mango slices. Too pretty to eat. Eaten anyway.", ItemCategory.Food, ItemType.Food),
                    BurnedMangoTart = GetOrCreateItem(i, "Burned Mango Tart", "The mango slices survived. The pastry did not.", ItemCategory.Food, ItemType.Food),
                    BurnedTuna = GetOrCreateItem(i, "Burned Tuna", "Tuna jerky, but not on purpose.", ItemCategory.Food, ItemType.Food),
                    BurnedMarlin = GetOrCreateItem(i, "Burned Marlin", "All that fighting, for this.", ItemCategory.Food, ItemType.Food),
                    BurnedAnglerfish = GetOrCreateItem(i, "Burned Anglerfish", "Now it is ugly and burned.", ItemCategory.Food, ItemType.Food),
                    BurnedGiantSquid = GetOrCreateItem(i, "Burned Giant Squid", "Rubbery rings of regret.", ItemCategory.Food, ItemType.Food),
                    BurnedSeaSerpent = GetOrCreateItem(i, "Burned Sea Serpent", "The stories never said it burns this easily.", ItemCategory.Food, ItemType.Food),

                    // Mining
                    Emerald = GetOrCreateItem(i, "Emerald", "A captivating green gemstone known for its vibrant hue and clarity.", ItemCategory.Resource, ItemType.Mining),
                    Ruby = GetOrCreateItem(i, "Ruby", "A deep red gem that glows passionately under light, often seen as a symbol of love.", ItemCategory.Resource, ItemType.Mining),
                    Sapphire = GetOrCreateItem(i, "Sapphire", "A mesmerizing blue gem, emblematic of the vastness and depth of the oceans.", ItemCategory.Resource, ItemType.Mining),
                    Topaz = GetOrCreateItem(i, "Topaz", "A translucent gem varying from yellow to blue, representing both the warmth of the sun and the coolness of the sky.", ItemCategory.Resource, ItemType.Mining),
                    PhilosophersStone = GetOrCreateItem(i, "Philosophers Stone", "An elusive stone surrounded by myths, said to have the power to turn any metal into gold.", ItemCategory.Resource, ItemType.Mining),

                    CopperOre = GetOrCreateItem(i, "Copper Ore", "A reddish-brown mineral used for creating bronze. Every great adventure starts with about four thousand of these.", ItemCategory.Resource, ItemType.Mining),
                    TinOre = GetOrCreateItem(i, "Tin Ore", "Soft and malleable; combined with copper ore it makes bronze. On its own it mostly feels left out.", ItemCategory.Resource, ItemType.Mining),
                    IronOre = GetOrCreateItem(i, "Iron Ore", "A commonly found metal ore.", ItemCategory.Resource, ItemType.Mining),
                    Coal = GetOrCreateItem(i, "Coal", "Dark and dusty, the forges run on it. Naughty adventurers find it in their stockings.", ItemCategory.Resource, ItemType.Mining),
                    Silver = GetOrCreateItem(i, "Silver", "A shiny and ductile metal, often associated with luxury and wealth.", ItemCategory.Resource, ItemType.Mining),
                    Gold = GetOrCreateItem(i, "Gold Nugget", "A small chunk of this precious metal known for its distinct shine and value.", ItemCategory.Resource, ItemType.Mining),
                    MithrilOre = GetOrCreateItem(i, "Mithril Ore", "A rare, silver-like metal known for its strength and lightweight properties. Found deep within mountain cores.", ItemCategory.Resource, ItemType.Mining),
                    AdamantiteOre = GetOrCreateItem(i, "Adamantite Ore", "A green-tinted metal, famed for its nearly impenetrable nature.", ItemCategory.Resource, ItemType.Mining),
                    RuneOre = GetOrCreateItem(i, "Rune Ore", "A mystical ore infused with ancient magics. Often seen glowing with a soft blue hue.", ItemCategory.Resource, ItemType.Mining),
                    DragonOre = GetOrCreateItem(i, "Dragon Ore", "An incredibly rare ore that is said to contain the power of dragons. Radiates a faint warmth.", ItemCategory.Resource, ItemType.Mining),
                    AbraxasOre = GetOrCreateItem(i, "Abraxas Ore", "A deep purple ore that seems to constantly shift and shimmer, as if holding a universe within.", ItemCategory.Resource, ItemType.Mining),
                    PhantomOre = GetOrCreateItem(i, "Phantom Ore", "Almost translucent, this ore appears and disappears with one's gaze. Elusive and otherworldly.", ItemCategory.Resource, ItemType.Mining),
                    LioniteOre = GetOrCreateItem(i, "Lionite Ore", "Golden and radiant, this ore roars with the strength and majesty of a lion.", ItemCategory.Resource, ItemType.Mining),
                    EthereumOre = GetOrCreateItem(i, "Ethereum Ore", "This dark purple ore exudes a mysterious energy, as if holding secrets from other realms.", ItemCategory.Resource, ItemType.Mining),
                    AncientOre = GetOrCreateItem(i, "Ancient Ore", "An ore from times long past, it holds memories of the world before.", ItemCategory.Resource, ItemType.Mining),
                    AtlarusOre = GetOrCreateItem(i, "Atlarus Ore", "A radiant gemstone-like ore, named after a legendary sky deity.", ItemCategory.Resource, ItemType.Mining),
                    Eldrium = GetOrCreateItem(i, "Eldrium", "A crystal that pulses with a deep and ancient power, like the heartbeat of the earth itself.", ItemCategory.Resource, ItemType.Mining),

                    // Crafting
                    BronzeBar = GetOrCreateItem(i, "Bronze Bar", "A solid bar of bronze, crafted by combining copper and tin. Often used for beginner crafts.", ItemCategory.Resource, ItemType.Crafting),
                    IronBar = GetOrCreateItem(i, "Iron Bar", "This hardy bar of iron is often used as the backbone of many strong tools and weapons.", ItemCategory.Resource, ItemType.Crafting),
                    SteelBar = GetOrCreateItem(i, "Steel Bar", "A bar of steel, known for its superior strength compared to iron. A common choice for advanced weaponry.", ItemCategory.Resource, ItemType.Crafting),
                    MithrilBar = GetOrCreateItem(i, "Mithril Bar", "A shimmering bar of mithril, lightweight and durable. Favored in the crafting of elven artifacts.", ItemCategory.Resource, ItemType.Crafting),
                    AdamantiteBar = GetOrCreateItem(i, "Adamantite Bar", "This vibrant green bar holds incredible resistance. Often sought after for the toughest of armors.", ItemCategory.Resource, ItemType.Crafting),
                    RuneBar = GetOrCreateItem(i, "Rune Bar", "Engraved with ancient symbols, this bar possesses magical properties that make it invaluable in enchanting.", ItemCategory.Resource, ItemType.Crafting),
                    DragonBar = GetOrCreateItem(i, "Dragon Bar", "Forged in dragonfire, this bar has a fiery red glow and is said to contain the spirit of dragons.", ItemCategory.Resource, ItemType.Crafting),
                    AbraxasBar = GetOrCreateItem(i, "Abraxas Bar", "Gleaming with a celestial shine, this bar is believed to be blessed by the gods.", ItemCategory.Resource, ItemType.Crafting),
                    PhantomBar = GetOrCreateItem(i, "Phantom Bar", "This ethereal bar seems to phase in and out of existence, perfect for crafting ghostly tools and armor.", ItemCategory.Resource, ItemType.Crafting),
                    LioniteBar = GetOrCreateItem(i, "Lionite Bar", "Golden and majestic, this bar is as fierce and noble as the creature it's named after.", ItemCategory.Resource, ItemType.Crafting),
                    EthereumBar = GetOrCreateItem(i, "Ethereum Bar", "Refined from its dark purple ore, this bar seems to hum with otherworldly energy.", ItemCategory.Resource, ItemType.Crafting),
                    AncientBar = GetOrCreateItem(i, "Ancient Bar", "A relic from a bygone age, this bar holds the wisdom and power of ancient civilizations.", ItemCategory.Resource, ItemType.Crafting),
                    AtlarusBar = GetOrCreateItem(i, "Atlarus Bar", "Radiating with a bright, golden shine, this bar is imbued with the essence of sunlit realms. Said to be the material of the gods.", ItemCategory.Resource, ItemType.Crafting),

                    ElderBronzeBar = GetOrCreateItem(i, "Elder Bronze Bar", ItemCategory.Resource, ItemType.Crafting),
                    ElderIronBar = GetOrCreateItem(i, "Elder Iron Bar", ItemCategory.Resource, ItemType.Crafting),
                    ElderSteelBar = GetOrCreateItem(i, "Elder Steel Bar", ItemCategory.Resource, ItemType.Crafting),
                    ElderMithrilBar = GetOrCreateItem(i, "Elder Mithril Bar", ItemCategory.Resource, ItemType.Crafting),
                    ElderAdamantiteBar = GetOrCreateItem(i, "Elder Adamantite Bar", ItemCategory.Resource, ItemType.Crafting),
                    ElderRuneBar = GetOrCreateItem(i, "Elder Rune Bar", ItemCategory.Resource, ItemType.Crafting),
                    ElderDragonBar = GetOrCreateItem(i, "Elder Dragon Bar", ItemCategory.Resource, ItemType.Crafting),
                    ElderAbraxasBar = GetOrCreateItem(i, "Elder Abraxas Bar", ItemCategory.Resource, ItemType.Crafting),
                    ElderPhantomBar = GetOrCreateItem(i, "Elder Phantom Bar", ItemCategory.Resource, ItemType.Crafting),
                    ElderLioniteBar = GetOrCreateItem(i, "Elder Lionite Bar", ItemCategory.Resource, ItemType.Crafting),
                    ElderEthereumBar = GetOrCreateItem(i, "Elder Ethereum Bar", ItemCategory.Resource, ItemType.Crafting),
                    ElderAncientBar = GetOrCreateItem(i, "Elder Ancient Bar", ItemCategory.Resource, ItemType.Crafting),
                    ElderAtlarusBar = GetOrCreateItem(i, "Elder Atlarus Bar", ItemCategory.Resource, ItemType.Crafting),

                    SilverBar = GetOrCreateItem(i, "Silver Bar", "A gleaming bar of refined silver, its lustrous shine catching the eye of any who behold it. Valued for its conductivity and malleability in various crafts.", ItemCategory.Resource, ItemType.Crafting),
                    GoldBar = GetOrCreateItem(i, "Gold Bar", "This opulent bar of pure gold exudes wealth and prestige. Prized by royalty and artisans alike, it has been a symbol of power and luxury for eons.", ItemCategory.Resource, ItemType.Crafting),
                };

                EnsureElderSetsItemModels(typedItems);

                EnsureSeasonalRedeems(typedItems);

                // Make sure new equipments have stats.
                EnsureEquipmentStatsOnSets(typedItems);
                EnsureItemRecipes(typedItems);
                EnsureItemEffects(typedItems);
                UpgradeItemsAndRemoveDrops(typedItems, obsoleteItems);
                EnsureDungeonAndRaidDrops(typedItems);
                EnsureResourceDropRates(typedItems);
                EnsureTreasureMap(typedItems);
                EnsureOddFinds(typedItems);
            }
            return typedItems;
        }

        private void EnsureElderSetsItemModels(TypedItems typedItems)
        {
            MatchArmorModels(typedItems.Bronze, typedItems.ElderBronze);
            MatchArmorModels(typedItems.Iron, typedItems.ElderIron);
            MatchArmorModels(typedItems.Steel, typedItems.ElderSteel);
            MatchArmorModels(typedItems.Black, typedItems.ElderBlack);
            MatchArmorModels(typedItems.Mithril, typedItems.ElderMithril);
            MatchArmorModels(typedItems.Adamantite, typedItems.ElderAdamantite);
            MatchArmorModels(typedItems.Rune, typedItems.ElderRune);
            MatchArmorModels(typedItems.Dragon, typedItems.ElderDragon);
            MatchArmorModels(typedItems.Abraxas, typedItems.ElderAbraxas);
            MatchArmorModels(typedItems.Phantom, typedItems.ElderPhantom);
            MatchArmorModels(typedItems.Lionsbane, typedItems.ElderLionsbane);
            MatchArmorModels(typedItems.Ether, typedItems.ElderEther);
            MatchArmorModels(typedItems.Ancient, typedItems.ElderAncient);
            MatchArmorModels(typedItems.Atlarus, typedItems.ElderAtlarus);
        }

        private void MatchArmorModels(ItemSet source, ItemSet target)
        {
            // only match if we have same material, since when we use the proper material we should make sure to use the new ones when possible.
            if (string.IsNullOrEmpty(target.Helmet.MaleModelId)
                || string.IsNullOrEmpty(target.Helmet.FemaleModelId)
                || target.Helmet.Material == source.Helmet.Material)
            {
                target.Helmet.MaleModelId = source.Helmet.MaleModelId;
                target.Helmet.FemaleModelId = source.Helmet.FemaleModelId;
            }

            if (string.IsNullOrEmpty(target.Chest.MaleModelId)
                || string.IsNullOrEmpty(target.Chest.FemaleModelId)
                || target.Chest.Material == source.Chest.Material)
            {
                target.Chest.MaleModelId = source.Chest.MaleModelId;
                target.Chest.FemaleModelId = source.Chest.FemaleModelId;
            }

            if (string.IsNullOrEmpty(target.Gloves.MaleModelId)
                || string.IsNullOrEmpty(target.Gloves.FemaleModelId)
                || target.Gloves.Material == source.Gloves.Material)
            {
                target.Gloves.MaleModelId = source.Gloves.MaleModelId;
                target.Gloves.FemaleModelId = source.Gloves.FemaleModelId;
            }

            if (string.IsNullOrEmpty(target.Leggings.MaleModelId)
                || string.IsNullOrEmpty(target.Leggings.FemaleModelId)
                || target.Leggings.Material == source.Leggings.Material)
            {
                target.Leggings.MaleModelId = source.Leggings.MaleModelId;
                target.Leggings.FemaleModelId = source.Leggings.FemaleModelId;
            }

            if (string.IsNullOrEmpty(target.Boots.MaleModelId)
                || string.IsNullOrEmpty(target.Boots.FemaleModelId)
                || target.Boots.Material == source.Boots.Material)
            {
                target.Boots.MaleModelId = source.Boots.MaleModelId;
                target.Boots.FemaleModelId = source.Boots.FemaleModelId;
            }
        }

        private ItemPets GetOrCreatePets(IReadOnlyList<Item> i)
        {
            return new ItemPets
            {
                BaconRavenPet = GetOrCreateItem(i, "Bacon Raven Pet", ItemCategory.Pet, ItemType.Pet),
                BatPet = GetOrCreateItem(i, "Bat Pet", ItemCategory.Pet, ItemType.Pet),
                BearPet = GetOrCreateItem(i, "Bear Pet", ItemCategory.Pet, ItemType.Pet),
                BlackSantaRaven = GetOrCreateItem(i, "Black Santa Raven", ItemCategory.Pet, ItemType.Pet),
                BlueOrbPet = GetOrCreateItem(i, "Blue Orb Pet", ItemCategory.Pet, ItemType.Pet),
                DeerPet = GetOrCreateItem(i, "Deer Pet", ItemCategory.Pet, ItemType.Pet),
                DiamondRavenPet = GetOrCreateItem(i, "Diamond Raven Pet", ItemCategory.Pet, ItemType.Pet),
                DiscoRavenPet = GetOrCreateItem(i, "Disco Raven Pet", ItemCategory.Pet, ItemType.Pet),
                FoxPet = GetOrCreateItem(i, "Fox Pet", ItemCategory.Pet, ItemType.Pet),
                GhostPet = GetOrCreateItem(i, "Ghost Pet", ItemCategory.Pet, ItemType.Pet),
                GreenOrbPet = GetOrCreateItem(i, "Green Orb Pet", ItemCategory.Pet, ItemType.Pet),
                GreenSantaMetalon = GetOrCreateItem(i, "Green Santa Metalon", ItemCategory.Pet, ItemType.Pet),
                MagicSantaRaven = GetOrCreateItem(i, "Magic Santa Raven", ItemCategory.Pet, ItemType.Pet),
                PolarBearPet = GetOrCreateItem(i, "Polar Bear Pet", ItemCategory.Pet, ItemType.Pet),
                PumpkinPet = GetOrCreateItem(i, "Pumpkin Pet", ItemCategory.Pet, ItemType.Pet),
                PurpleSantaMetalon = GetOrCreateItem(i, "Purple Santa Metalon", ItemCategory.Pet, ItemType.Pet),
                Rajah = GetOrCreateItem(i, "Rajah", ItemCategory.Pet, ItemType.Pet),
                RavenPet = GetOrCreateItem(i, "Raven Pet", ItemCategory.Pet, ItemType.Pet),
                RedOrbPet = GetOrCreateItem(i, "Red Orb Pet", ItemCategory.Pet, ItemType.Pet),
                RedPandaPet = GetOrCreateItem(i, "Red Panda Pet", ItemCategory.Pet, ItemType.Pet),
                // pirate treasure on the Mangrove island (docs/banana-island.md in the game)
                MonkeyPet = GetOrCreateItem(i, "Monkey Pet", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/MonkeyPet"),
                RedSantaMetalon = GetOrCreateItem(i, "Red Santa Metalon", ItemCategory.Pet, ItemType.Pet),
                SantaRaven = GetOrCreateItem(i, "Santa Raven", ItemCategory.Pet, ItemType.Pet),
                SpiderPet = GetOrCreateItem(i, "Spider Pet", ItemCategory.Pet, ItemType.Pet),
                TurdRavenPet = GetOrCreateItem(i, "Turd Raven Pet", ItemCategory.Pet, ItemType.Pet),
                BlackRavenPet = GetOrCreateItem(i, "Black Raven Pet", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/BlackRaven"),
                WerewolfPet = GetOrCreateItem(i, "Werewolf Pet", ItemCategory.Pet, ItemType.Pet),
                WolfPet = GetOrCreateItem(i, "Wolf Pet", ItemCategory.Pet, ItemType.Pet),
                YetiPet = GetOrCreateItem(i, "Yeti Pet", ItemCategory.Pet, ItemType.Pet),

                // new halloween pets for 2023-10 event
                Ghoul = GetOrCreateItem(i, "Ghoul", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Halloween/Ghoul"),
                Mummy = GetOrCreateItem(i, "Mummy", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Halloween/Mummy"),
                DarkMummy = GetOrCreateItem(i, "Dark Mummy", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Halloween/Dark Mummy"),
                Skeleton = GetOrCreateItem(i, "Skeleton", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Halloween/Skeleton"),
                Goatman = GetOrCreateItem(i, "Goatman", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Halloween/Goatman"),
                Reaper = GetOrCreateItem(i, "Reaper", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Halloween/Reaper"),
                DarkWitch = GetOrCreateItem(i, "Dark Witch", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Halloween/Dark Witch"),
                PurpleWitch = GetOrCreateItem(i, "Purple Witch", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Halloween/Purple Witch"),
                RedWitch = GetOrCreateItem(i, "Red Witch", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Halloween/Red Witch"),

                // new pets and christmas pets for 2023-12 event
                OctopusPet = GetOrCreateItem(i, "Octopus Pet", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Octopus"),
                SantaOctopus = GetOrCreateItem(i, "Santa Octopus", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Christmas/Santa Octopus"),
                SantaRaccoon = GetOrCreateItem(i, "Santa Raccoon", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Christmas/Santa Raccoon"),
                // the winter festival chain "sleigh" (2026-12-05, the game's docs/winter-festival-design.md)
                ReindeerCalf = GetOrCreateItem(i, "Reindeer Calf", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Christmas/Reindeer Calf"),

                // Raccoons
                Raccoon = GetOrCreateItem(i, "Raccoon", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Raccoon"),
                BabyRaccoon = GetOrCreateItem(i, "Baby Raccoon", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Raccoon Baby"),
                BrownRaccoon = GetOrCreateItem(i, "Brown Raccoon", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Raccoon Brown"),
                MagicRaccoon = GetOrCreateItem(i, "Magic Raccoon", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Raccoon Magic"),

                // All pspsps cats
                PspspsCat = GetOrCreateItem(i, "Cat", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Pspsps Cat"),
                PspspsCatBeige = GetOrCreateItem(i, "Beige Cat", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Pspsps Cat Beige"),
                PspspsCatBlack = GetOrCreateItem(i, "Black Cat", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Pspsps Cat Black"),
                PspspsCatCream = GetOrCreateItem(i, "Cream Cat", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Pspsps Cat Cream"),
                PspspsCatMiKe = GetOrCreateItem(i, "Mix Cat", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Pspsps Cat Mi Ke"),
                PspspsCatOrange = GetOrCreateItem(i, "Orange Cat", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Pspsps Cat Orange"),
                PspspsCatRaccoon = GetOrCreateItem(i, "Raccoon Cat", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Pspsps Cat Raccoon"),
                PspspsCatSiamese = GetOrCreateItem(i, "Siamese Cat", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Pspsps Cat Siamese"),
                PspspsCatWhite = GetOrCreateItem(i, "White Cat", ItemCategory.Pet, ItemType.Pet).GenericPrefab("Pets/Pspsps Cat White"),
            };
        }

        private void EnsureSeasonalRedeems(TypedItems typedItems)
        {
            var p = typedItems.Pets;

            EnsureRedeemable(p.Ghoul, typedItems.HalloweenToken, 15);
            EnsureRedeemable(p.Mummy, typedItems.HalloweenToken, 20);
            EnsureRedeemable(p.DarkMummy, typedItems.HalloweenToken, 20);
            EnsureRedeemable(p.Skeleton, typedItems.HalloweenToken, 25);
            EnsureRedeemable(p.Goatman, typedItems.HalloweenToken, 25);
            EnsureRedeemable(p.Reaper, typedItems.HalloweenToken, 30);
            EnsureRedeemable(p.DarkWitch, typedItems.HalloweenToken, 30);
            EnsureRedeemable(p.PurpleWitch, typedItems.HalloweenToken, 30);
            EnsureRedeemable(p.RedWitch, typedItems.HalloweenToken, 30);

            EnsureRedeemable(typedItems.RedTikiMask, typedItems.HalloweenToken, 30);
            EnsureRedeemable(typedItems.GreenTikiMask, typedItems.HalloweenToken, 30);
            EnsureRedeemable(typedItems.BlueTikiMask, typedItems.HalloweenToken, 30);

            EnsureRedeemable(p.PspspsCatWhite, typedItems.ChristmasToken, 20);
            EnsureRedeemable(p.SantaOctopus, typedItems.ChristmasToken, 20);
            EnsureRedeemable(p.SantaRaccoon, typedItems.ChristmasToken, 20);
            EnsureRedeemable(p.MagicRaccoon, typedItems.ChristmasToken, 30);

            // the old Christmas pets nobody could get any more, back in the shop (2026-12-13)
            EnsureRedeemable(p.SantaRaven, typedItems.ChristmasToken, 30);
            EnsureRedeemable(p.BlackSantaRaven, typedItems.ChristmasToken, 40);
            EnsureRedeemable(p.MagicSantaRaven, typedItems.ChristmasToken, 40);
            EnsureRedeemable(p.RedSantaMetalon, typedItems.ChristmasToken, 35);
            EnsureRedeemable(p.GreenSantaMetalon, typedItems.ChristmasToken, 35);
            EnsureRedeemable(p.PurpleSantaMetalon, typedItems.ChristmasToken, 35);

            EnsureRedeemable(typedItems.BlackSantaHat, typedItems.ChristmasToken, 50);
            EnsureRedeemable(typedItems.Snowball, typedItems.ChristmasToken, 1, amount: 10); // ten for a token

            // the winter festival's looks and event pets, and the Santa Hat: sold only while the festival runs
            // (GameData.EventCosmetics.cs; the game's docs/event-cosmetics-and-pets-design.md)
            EnsureChristmasShop(typedItems.ChristmasToken, typedItems.SantaHat);
        }

        /// <param name="window">
        ///     When it is sold (RedeemableItem.AvailableDateRange, RavenNest.Combat.Seasons.IsWindowOpen): null all year,
        ///     "season:christmas" while the event runs. The code is the record: a row's window is put right at the start.
        /// </param>
        private void EnsureRedeemable(Item item, Item token, int tokenCost, int amount = 1, string window = null)
        {
            var existing = GetRedeemableItemByItemId(item.Id);
            if (existing != null)
            {
                existing.CurrencyItemId = token.Id;
                existing.Cost = tokenCost;
                if (existing.Amount != amount) existing.Amount = amount;
                if (existing.AvailableDateRange != window) existing.AvailableDateRange = window;
                return;
            }

            Add(new RedeemableItem
            {
                Id = Guid.NewGuid(),
                ItemId = item.Id,
                CurrencyItemId = token.Id,
                Amount = amount,
                Cost = tokenCost,
                AvailableDateRange = window
            });
        }

        private void EnsureEquipmentStatsOnSets(TypedItems typedItems)
        {
            // Shield should have same stats as leggings
            EnsureEquipmentStats(typedItems.Bronze);
            EnsureEquipmentStats(typedItems.Iron);
            EnsureEquipmentStats(typedItems.Steel);
            EnsureEquipmentStats(typedItems.Black);
            EnsureEquipmentStats(typedItems.Mithril);
            EnsureEquipmentStats(typedItems.Adamantite);
            EnsureEquipmentStats(typedItems.Rune);
            EnsureEquipmentStats(typedItems.Dragon);
            EnsureEquipmentStats(typedItems.Abraxas);
            EnsureEquipmentStats(typedItems.Phantom);
            EnsureEquipmentStats(typedItems.Ether);
            EnsureEquipmentStats(typedItems.Lionsbane);
            EnsureEquipmentStats(typedItems.Ancient);
            EnsureEquipmentStats(typedItems.Atlarus);

            EnsureEquipmentStats(typedItems.ElderBronze);
            EnsureEquipmentStats(typedItems.ElderIron);
            EnsureEquipmentStats(typedItems.ElderSteel);
            EnsureEquipmentStats(typedItems.ElderBlack);
            EnsureEquipmentStats(typedItems.ElderMithril);
            EnsureEquipmentStats(typedItems.ElderAdamantite);
            EnsureEquipmentStats(typedItems.ElderRune);
            EnsureEquipmentStats(typedItems.ElderDragon);
            EnsureEquipmentStats(typedItems.ElderAbraxas);
            EnsureEquipmentStats(typedItems.ElderPhantom);
            EnsureEquipmentStats(typedItems.ElderEther);
            EnsureEquipmentStats(typedItems.ElderLionsbane);
            EnsureEquipmentStats(typedItems.ElderAncient);
            EnsureEquipmentStats(typedItems.ElderAtlarus);
        }

        private void EnsureEquipmentStats(ItemSet current)
        {
            // Original logic for regular sets remains unchanged
            const float katanaPowerFactor = 1.06f;
            const float katanaAimFactor = 0.94f;
            const float spearPowerFactor = 1.04f;
            const float spearAimFactor = 0.95f;
            const float axeOneHandedPowerFactor = 1.06f;
            const float axeOneHandedAimFactor = 0.94f;
            const float axePowerFactor = 1.1f;
            const float axeAimFactor = 0.88f;
            const float oneHandedSword = 0.7f;

            if (current.Sword.WeaponPower == 0) current.Sword.WeaponPower = (int)(current.TwoHandedSword.WeaponPower * oneHandedSword);
            if (current.Sword.WeaponAim == 0) current.Sword.WeaponAim = (int)(current.TwoHandedSword.WeaponAim * oneHandedSword);
            if (current.Shield.ArmorPower == 0) current.Shield.ArmorPower = current.Leggings.ArmorPower;
            if (current.Axe != null)
            {
                if (current.Axe.WeaponPower == 0) current.Axe.WeaponPower = (int)(current.Sword.WeaponPower * axeOneHandedPowerFactor);
                if (current.Axe.WeaponAim == 0) current.Axe.WeaponAim = (int)(current.Sword.WeaponAim * axeOneHandedAimFactor);
            }
            if (current.TwoHandedAxe != null)
            {
                if (current.TwoHandedAxe.WeaponPower == 0) current.TwoHandedAxe.WeaponPower = (int)(current.TwoHandedSword.WeaponPower * axePowerFactor);
                if (current.TwoHandedAxe.WeaponAim == 0) current.TwoHandedAxe.WeaponAim = (int)(current.TwoHandedSword.WeaponAim * axeAimFactor);
            }

            current.Spear.WeaponPower = (int)(current.TwoHandedSword.WeaponPower * spearPowerFactor);
            current.Spear.WeaponAim = (int)(current.TwoHandedSword.WeaponAim * spearAimFactor);
            if (current.Katana.WeaponPower == 0) current.Katana.WeaponPower = (int)(current.TwoHandedSword.WeaponPower * katanaPowerFactor);
            if (current.Katana.WeaponAim == 0) current.Katana.WeaponAim = (int)(current.TwoHandedSword.WeaponAim * katanaAimFactor);

            // Special handling for Elder sets
            if (current.Helmet.Name.StartsWith("Elder "))
            {
                // Find the base set name this Elder set is derived from
                string baseName = current.Helmet.Name.Replace("Elder ", "");

                // Get the Atlarus set as our base reference
                var atlarusSet = typedItems.Atlarus;

                // Calculate the stats multiplier based on progression tier
                float elderMultiplier = 1.5f;  // Base Elder multiplier

                // Additional multiplier based on which Elder set this is
                float tierMultiplier = 1.0f;
                if (baseName.Contains("Bronze", StringComparison.OrdinalIgnoreCase)) tierMultiplier = 1.0f;
                else if (baseName.Contains("Iron", StringComparison.OrdinalIgnoreCase)) tierMultiplier = 1.05f;
                else if (baseName.Contains("Steel", StringComparison.OrdinalIgnoreCase)) tierMultiplier = 1.1f;
                else if (baseName.Contains("Black", StringComparison.OrdinalIgnoreCase)) tierMultiplier = 1.125f;
                else if (baseName.Contains("Mithril", StringComparison.OrdinalIgnoreCase)) tierMultiplier = 1.15f;
                else if (baseName.Contains("Adamantite", StringComparison.OrdinalIgnoreCase)) tierMultiplier = 1.2f;
                else if (baseName.Contains("Rune", StringComparison.OrdinalIgnoreCase)) tierMultiplier = 1.25f;
                else if (baseName.Contains("Dragon", StringComparison.OrdinalIgnoreCase)) tierMultiplier = 1.3f;
                else if (baseName.Contains("Abraxas", StringComparison.OrdinalIgnoreCase)) tierMultiplier = 1.35f;
                else if (baseName.Contains("Phantom", StringComparison.OrdinalIgnoreCase)) tierMultiplier = 1.4f;
                else if (baseName.Contains("Lionsbane", StringComparison.OrdinalIgnoreCase)) tierMultiplier = 1.46f;
                else if (baseName.Contains("Ether", StringComparison.OrdinalIgnoreCase)) tierMultiplier = 1.52f;
                else if (baseName.Contains("Ancient", StringComparison.OrdinalIgnoreCase)) tierMultiplier = 1.58f;
                else if (baseName.Contains("Atlarus", StringComparison.OrdinalIgnoreCase)) tierMultiplier = 1.66f;

                // Calculate total multiplier
                float totalMultiplier = elderMultiplier * tierMultiplier;

                // Apply stats using Atlarus as the base reference
                // Armor
                current.Helmet.ArmorPower = (int)(atlarusSet.Helmet.ArmorPower * totalMultiplier);
                current.Chest.ArmorPower = (int)(atlarusSet.Chest.ArmorPower * totalMultiplier);
                current.Leggings.ArmorPower = (int)(atlarusSet.Leggings.ArmorPower * totalMultiplier);
                current.Boots.ArmorPower = (int)(atlarusSet.Boots.ArmorPower * totalMultiplier);
                current.Gloves.ArmorPower = (int)(atlarusSet.Gloves.ArmorPower * totalMultiplier);
                current.Shield.ArmorPower = (int)(atlarusSet.Shield.ArmorPower * totalMultiplier);

                // Weapons
                current.Sword.WeaponPower = (int)(atlarusSet.Sword.WeaponPower * totalMultiplier);
                current.Sword.WeaponAim = (int)(atlarusSet.Sword.WeaponAim * totalMultiplier);
                current.TwoHandedSword.WeaponPower = (int)(atlarusSet.TwoHandedSword.WeaponPower * totalMultiplier);
                current.TwoHandedSword.WeaponAim = (int)(atlarusSet.TwoHandedSword.WeaponAim * totalMultiplier);

                if (current.Axe != null && atlarusSet.Axe != null)
                {
                    current.Axe.WeaponPower = (int)(atlarusSet.Axe.WeaponPower * totalMultiplier);
                    current.Axe.WeaponAim = (int)(atlarusSet.Axe.WeaponAim * totalMultiplier);
                }

                if (current.TwoHandedAxe != null && atlarusSet.TwoHandedAxe != null)
                {
                    current.TwoHandedAxe.WeaponPower = (int)(atlarusSet.TwoHandedAxe.WeaponPower * totalMultiplier);
                    current.TwoHandedAxe.WeaponAim = (int)(atlarusSet.TwoHandedAxe.WeaponAim * totalMultiplier);
                }

                current.Spear.WeaponPower = (int)(atlarusSet.Spear.WeaponPower * totalMultiplier);
                current.Spear.WeaponAim = (int)(atlarusSet.Spear.WeaponAim * totalMultiplier);
                current.Katana.WeaponPower = (int)(atlarusSet.Katana.WeaponPower * totalMultiplier);
                current.Katana.WeaponAim = (int)(atlarusSet.Katana.WeaponAim * totalMultiplier);

                // Handle ranged and magic stats if they exist
                current.Bow.RangedPower = (int)(atlarusSet.Bow.RangedPower * totalMultiplier);
                current.Bow.RangedAim = (int)(atlarusSet.Bow.RangedAim * totalMultiplier);
                current.Staff.MagicPower = (int)(atlarusSet.Staff.MagicPower * totalMultiplier);
                current.Staff.MagicAim = (int)(atlarusSet.Staff.MagicAim * totalMultiplier);
            }
        }

        private void EnsureDungeonAndRaidDrops(TypedItems typedItems)
        {
            // remove all bad drops
            var drops = itemDrops.Entities.AsList();
            foreach (var d in drops)
            {
                if (GetItem(d.ItemId) == null)
                {
                    Remove(d);
                }
            }

            EnsureDrop(12, 1, typedItems.SantaHat, 0.05f, 0.02f); // Santa hat 
            EnsureDrop(12, 1, typedItems.ChristmasToken, 0.05f, 0.025f); // Christmas Token
            EnsureDrop(10, 1, typedItems.HalloweenToken, 0.05f, 0.025f); // Halloween Token

            // Pet drops, available in all types of dungeon or raids
            EnsureDrop(typedItems.Pets.FoxPet, 0.05);
            EnsureDrop(typedItems.Pets.DeerPet, 0.05);
            EnsureDrop(typedItems.Pets.BearPet, 0.05);
            EnsureDrop(typedItems.Pets.BlueOrbPet, 0.05);
            EnsureDrop(typedItems.Pets.WolfPet, 0.05);
            EnsureDrop(typedItems.Pets.GreenOrbPet, 0.05);
            EnsureDrop(typedItems.Pets.PolarBearPet, 0.05);
            EnsureDrop(typedItems.Pets.RedOrbPet, 0.05);

            EnsureDrop(typedItems.Pets.Rajah, 0.05);
            EnsureDrop(typedItems.Pets.RavenPet, 0.05);

            EnsureDrop(typedItems.Pets.RedPandaPet, 0.05);

            EnsureDrop(typedItems.Pets.Raccoon, 0.05);
            EnsureDrop(typedItems.Pets.BrownRaccoon, 0.05);
            EnsureDrop(typedItems.Pets.OctopusPet, 0.04);
            EnsureDrop(typedItems.Pets.BabyRaccoon, 0.02);

            EnsureDrop(typedItems.Pets.PspspsCat, 0.04);
            EnsureDrop(typedItems.Pets.PspspsCatBeige, 0.04);
            EnsureDrop(typedItems.Pets.PspspsCatCream, 0.04);
            EnsureDrop(typedItems.Pets.PspspsCatBlack, 0.04);
            EnsureDrop(typedItems.Pets.PspspsCatMiKe, 0.04);
            EnsureDrop(typedItems.Pets.PspspsCatOrange, 0.04);
            EnsureDrop(typedItems.Pets.PspspsCatRaccoon, 0.04);
            EnsureDrop(typedItems.Pets.PspspsCatSiamese, 0.04);

            EnsureDrop(typedItems.BronzeBar, 0.05);
            EnsureDrop(typedItems.IronBar, 0.05);
            EnsureDrop(typedItems.SteelBar, 0.05);
            EnsureDrop(typedItems.MithrilBar, 0.05);
            EnsureDrop(typedItems.AdamantiteBar, 0.05);

            // drop resources! this should be mid tier resources
            EnsureDrop(typedItems.Lavender, 0.05);
            EnsureDrop(typedItems.Elderflower, 0.05);
            EnsureDrop(typedItems.Valerian, 0.05);
            EnsureDrop(typedItems.Chamomile, 0.05);
            EnsureDrop(typedItems.Coriander, 0.05);
            EnsureDrop(typedItems.Paprika, 0.05);
            EnsureDrop(typedItems.Turmeric, 0.05);
            EnsureDrop(typedItems.Sugar, 0.05);
            EnsureDrop(typedItems.Cinnamon, 0.05);
            EnsureDrop(typedItems.Apple, 0.05);
            EnsureDrop(typedItems.Carrots, 0.05);
            EnsureDrop(typedItems.Garlic, 0.05);
            EnsureDrop(typedItems.Onion, 0.05);
            EnsureDrop(typedItems.Milk, 0.05);

            // make sure we drop black stuff
            EnsureDrop(typedItems.Black.Helmet, 0.05);
            EnsureDrop(typedItems.Black.Chest, 0.05);
            EnsureDrop(typedItems.Black.Gloves, 0.05);
            EnsureDrop(typedItems.Black.Leggings, 0.05);
            EnsureDrop(typedItems.Black.Boots, 0.05);
            EnsureDrop(typedItems.Black.Shield, 0.05);
            EnsureDrop(typedItems.Black.Staff, 0.05);
            EnsureDrop(typedItems.Black.Bow, 0.05);
            EnsureDrop(typedItems.Black.Katana, 0.05);
            EnsureDrop(typedItems.Black.Axe, 0.05);
            EnsureDrop(typedItems.Black.Sword, 0.05);
            EnsureDrop(typedItems.Black.TwoHandedAxe, 0.05);
            EnsureDrop(typedItems.Black.TwoHandedSword, 0.05);
            EnsureDrop(typedItems.Black.Spear, 0.05);

            // Dropping non-craftables
            EnsureDrop(typedItems.ArchersRing, 0.05);
            EnsureDrop(typedItems.ArchersRingII, 0.05);
            EnsureDrop(typedItems.ArchersRingIII, 0.05, slayerLevelRequirement: 30);
            EnsureDrop(typedItems.MagesRing, 0.05);
            EnsureDrop(typedItems.MagesRingII, 0.05);
            EnsureDrop(typedItems.MagesRingIII, 0.05, slayerLevelRequirement: 30);

            // Dropping tome resources
            EnsureDrop(typedItems.Hearthstone, 0.05);
            EnsureDrop(typedItems.WanderersGem, 0.05);
            EnsureDrop(typedItems.IronEmblem, 0.04);
            EnsureDrop(typedItems.KyoCrystal, 0.04);
            EnsureDrop(typedItems.HeimRune, 0.03);
            EnsureDrop(typedItems.AtriasFeather, 0.03);
            EnsureDrop(typedItems.EldarasMark, 0.03);

            // scrolls
            EnsureDrop(typedItems.FerryScroll, 0.02);
            EnsureDrop(typedItems.ExpMultiplierScroll, 0.02);
            EnsureDrop(typedItems.RaidScroll, 0.02);
            EnsureDrop(typedItems.DungeonScroll, 0.01);
            EnsureDrop(typedItems.TowerBossScroll, 0.01);

            // Exclusive to Heroic
            EnsureDrop(typedItems.MagesRingIV, 0.05, 4, slayerLevelRequirement: 60);
            EnsureDrop(typedItems.ArchersRingIV, 0.05, 4, slayerLevelRequirement: 60);
            EnsureDrop(typedItems.ArchmagesPendant, 0.05, 4, slayerLevelRequirement: 100);
            EnsureDrop(typedItems.KnightsEmblem, 0.05, 4, slayerLevelRequirement: 100);
            EnsureDrop(typedItems.OwlsEyeRing, 0.05, 4, slayerLevelRequirement: 100);
            EnsureDrop(typedItems.RingOfTheCelestial, 0.05, 4, slayerLevelRequirement: 100);
            EnsureDrop(typedItems.WarriorsMightRing, 0.05, 4, slayerLevelRequirement: 100);
            EnsureDrop(typedItems.WindcallersAmulet, 0.05, 4, slayerLevelRequirement: 100);

            EnsureDrop(typedItems.DragonBar, 0.05, 4);
            EnsureDrop(typedItems.AbraxasBar, 0.05, 4);
            EnsureDrop(typedItems.PhantomBar, 0.05, 4);
            EnsureDrop(typedItems.LioniteBar, 0.05, 4);
            EnsureDrop(typedItems.EthereumBar, 0.05, 4);
            EnsureDrop(typedItems.AncientBar, 0.05, 4);
            EnsureDrop(typedItems.AtlarusBar, 0.05, 4);
            EnsureDrop(typedItems.RawPufferFish, 0.05, 4);
            EnsureDrop(typedItems.RawOctopus, 0.05, 4);
            EnsureDrop(typedItems.RawMantaRay, 0.05, 4);
            EnsureDrop(typedItems.RawKraken, 0.05, 4);
            EnsureDrop(typedItems.Cacao, 0.05, 4);
            EnsureDrop(typedItems.Truffle, 0.05, 4);
            EnsureDrop(typedItems.Goldenrod, 0.05, 4);
            EnsureDrop(typedItems.Wormwood, 0.05, 4);
            EnsureDrop(typedItems.Skullcap, 0.05, 4);
            EnsureDrop(typedItems.LemonBalm, 0.05, 4);
            EnsureDrop(typedItems.Realmstone, 0.05, 4);

            EnsureDrop(typedItems.ElderBlack.Helmet, 0.05, 4, slayerLevelRequirement: 100);
            EnsureDrop(typedItems.ElderBlack.Chest, 0.05, 4, slayerLevelRequirement: 100);
            EnsureDrop(typedItems.ElderBlack.Gloves, 0.05, 4, slayerLevelRequirement: 100);
            EnsureDrop(typedItems.ElderBlack.Leggings, 0.05, 4, slayerLevelRequirement: 100);
            EnsureDrop(typedItems.ElderBlack.Boots, 0.05, 4, slayerLevelRequirement: 100);
            EnsureDrop(typedItems.ElderBlack.Shield, 0.05, 4, slayerLevelRequirement: 100);
            EnsureDrop(typedItems.ElderBlack.Staff, 0.05, 4, slayerLevelRequirement: 100);
            EnsureDrop(typedItems.ElderBlack.Bow, 0.05, 4, slayerLevelRequirement: 100);
            EnsureDrop(typedItems.ElderBlack.Katana, 0.05, 4, slayerLevelRequirement: 100);
            EnsureDrop(typedItems.ElderBlack.Axe, 0.05, 4, slayerLevelRequirement: 100);
            EnsureDrop(typedItems.ElderBlack.Sword, 0.05, 4, slayerLevelRequirement: 100);
            EnsureDrop(typedItems.ElderBlack.TwoHandedAxe, 0.05, 4, slayerLevelRequirement: 100);
            EnsureDrop(typedItems.ElderBlack.TwoHandedSword, 0.05, 4, slayerLevelRequirement: 100);
            EnsureDrop(typedItems.ElderBlack.Spear, 0.05, 4, slayerLevelRequirement: 100);


            //EnsureDrop(typedItems.Pets.MagicRaccoon, 0.03, 4);
        }

        private void EnsureResourceDropRates(TypedItems items)
        {
            var farming = RavenNest.Models.Skill.Farming;
            var gathering = RavenNest.Models.Skill.Gathering;
            var woodcutting = RavenNest.Models.Skill.Woodcutting;
            var mining = RavenNest.Models.Skill.Mining;
            var fishing = RavenNest.Models.Skill.Fishing;

            #region Mining
            EnsureDropRate(10, items.Sapphire, 120, 0.2, mining);
            EnsureDropRate(20, items.Silver, 120, 0.2, mining);
            EnsureDropRate(20, items.Emerald, 120, 0.2, mining);
            EnsureDropRate(30, items.Ruby, 120, 0.2, mining);
            EnsureDropRate(30, items.Gold, 120, 0.2, mining);

            EnsureDropRate(1, items.CopperOre, 10, 0.2, mining);
            EnsureDropRate(1, items.TinOre, 10, 0.2, mining);
            EnsureDropRate(15, items.IronOre, 15, 0.2, mining);
            EnsureDropRate(20, items.Silver, 20, 0.2, mining);
            EnsureDropRate(30, items.Coal, 30, 0.2, mining);
            EnsureDropRate(40, items.Gold, 60, 0.2, mining);
            EnsureDropRate(60, items.MithrilOre, 90, 0.2, mining);
            EnsureDropRate(80, items.AdamantiteOre, 150, 0.2, mining);
            EnsureDropRate(110, items.RuneOre, 250, 0.2, mining);
            EnsureDropRate(180, items.DragonOre, 400, 0.2, mining);
            EnsureDropRate(250, items.Eldrium, 500, 0.2, mining);
            EnsureDropRate(350, items.AbraxasOre, 700, 0.2, mining);
            EnsureDropRate(450, items.PhantomOre, 1100, 0.2, mining);
            EnsureDropRate(575, items.LioniteOre, 1600, 0.2, mining);
            EnsureDropRate(700, items.EthereumOre, 2500, 0.2, mining);
            EnsureDropRate(850, items.AncientOre, 10800, 0.2, mining);
            EnsureDropRate(999, items.AtlarusOre, 21600, 0.2, mining);

            #endregion

            #region Woodcutting, poor woodcutting have no resources.
            EnsureDropRate(001, items.Logs, 10, 0.2, woodcutting);
            EnsureDropRate(010, items.BristleLogs, 20, 0.15, woodcutting);
            EnsureDropRate(015, items.GlowbarkLogs, 45, 0.14, woodcutting);
            EnsureDropRate(030, items.MystwoodLogs, 60, 0.13, woodcutting);
            EnsureDropRate(050, items.SandriftLogs, 120, 0.12, woodcutting);
            EnsureDropRate(070, items.PineheartLogs, 180, 0.11, woodcutting);
            EnsureDropRate(100, items.EbonshadeLogs, 300, 0.10, woodcutting);
            EnsureDropRate(130, items.IronbarkLogs, 400, 0.10, woodcutting);
            EnsureDropRate(170, items.FrostbiteLogs, 500, 0.09, woodcutting);
            EnsureDropRate(200, items.DragonwoodLogs, 700, 0.09, woodcutting);
            EnsureDropRate(240, items.GoldwillowLogs, 800, 0.08, woodcutting);
            EnsureDropRate(300, items.ShadowoakLogs, 1000, 0.08, woodcutting);
            EnsureDropRate(400, items.ElderwoodLogs, 2500, 0.07, woodcutting);
            EnsureDropRate(500, items.CelestialLogs, 5000, 0.06, woodcutting);
            EnsureDropRate(650, items.EtherealLogs, 8000, 0.05, woodcutting);
            EnsureDropRate(800, items.ChronosLogs, 12000, 0.04, woodcutting);
            EnsureDropRate(950, items.VoidheartLogs, 20000, 0.03, woodcutting);
            #endregion

            #region For Cooking
            EnsureDropRate(1, items.Wheat, 10, 0.2, farming);
            EnsureDropRate(1, items.Water, 10, 0.2, gathering);
            EnsureDropRate(5, items.Potato, 15, 0.15, farming);
            EnsureDropRate(10, items.Tomato, 20, 0.15, farming);
            // Cabbage was made for Mossgate's Nibbles chain (20 to deliver) and the bunny's treats, but never given a drop
            EnsureDropRate(15, items.Cabbage, 30, 0.15, farming);
            EnsureDropRate(10, items.Yeast, 60, 0.09, farming);

            EnsureDropRate(15, items.Mushroom, 30, 0.12, gathering);
            EnsureDropRate(20, items.Salt, 40, 0.12, gathering);
            EnsureDropRate(25, items.BlackPepper, 50, 0.12, gathering);
            EnsureDropRate(30, items.Cumin, 60, 0.10, farming);
            EnsureDropRate(40, items.Coriander, 90, 0.10, farming);
            EnsureDropRate(50, items.Paprika, 120, 0.10, farming);
            EnsureDropRate(60, items.Turmeric, 150, 0.10, farming);
            EnsureDropRate(100, items.Sugar, 360, 0.09, gathering);
            EnsureDropRate(1, items.Banana, 30, 0.25, gathering); // the Mangrove island only
            EnsureDropRate(15, items.Mango, 40, 0.18, gathering); // the Mangrove island only
            EnsureDropRate(15, items.SuuuuperJuicyMango, 1800, 0.01, gathering); // the Mangrove island only, rare
            EnsureDropRate(120, items.Cinnamon, 360, 0.09, gathering);
            EnsureDropRate(70, items.Apple, 200, 0.10, farming);
            EnsureDropRate(80, items.Carrots, 250, 0.10, farming);
            EnsureDropRate(90, items.Garlic, 300, 0.10, farming);
            EnsureDropRate(100, items.Onion, 360, 0.10, farming);
            EnsureDropRate(120, items.Milk, 420, 0.09, farming);
            EnsureDropRate(140, items.Eggs, 500, 0.09, farming);
            EnsureDropRate(160, items.RawChicken, 600, 0.09, farming);
            EnsureDropRate(200, items.RawPork, 750, 0.08, farming);
            EnsureDropRate(240, items.RawBeef, 900, 0.08, farming);
            EnsureDropRate(320, items.Grapes, 1080, 0.07, farming);
            EnsureDropRate(400, items.Cacao, 1320, 0.06, farming);
            EnsureDropRate(800, items.Truffle, 7200, 0.05, farming);  // Added truffle as a rare ingredient at a higher level

            #endregion

            #region For Alchemy

            // gathering
            EnsureDropRate(5, items.Sand, 15, 0.2, gathering);
            EnsureDropRate(10, items.Yarrow, 15, 0.2, gathering);
            EnsureDropRate(20, items.Hemp, 30, 0.19, gathering);
            EnsureDropRate(30, items.Resin, 30, 0.19, gathering);
            EnsureDropRate(40, items.Comfrey, 60, 0.15, gathering);
            EnsureDropRate(60, items.Sage, 180, 0.15, gathering);
            EnsureDropRate(80, items.Lavender, 300, 0.12, gathering);
            EnsureDropRate(100, items.Elderflower, 420, 0.12, gathering);
            EnsureDropRate(120, items.Valerian, 600, 0.1, gathering);
            EnsureDropRate(140, items.Chamomile, 600, 0.1, gathering);
            EnsureDropRate(180, items.RedClover, 900, 0.1, gathering);
            EnsureDropRate(230, items.Mugwort, 1800, 0.09, gathering);
            EnsureDropRate(280, items.Goldenrod, 3600, 0.09, gathering);
            EnsureDropRate(330, items.Wormwood, 3600, 0.08, gathering);
            EnsureDropRate(400, items.Skullcap, 3600, 0.08, gathering);
            EnsureDropRate(500, items.LemonBalm, 7200, 0.07, gathering);
            //EnsureDropRate(740, items.GaleLeaf, 7200, 0.07, gathering);
            //EnsureDropRate(810, items.PhoenixFlower, 7200, 0.06, gathering);
            //EnsureDropRate(880, items.SteelFern, 14400, 0.06, gathering);
            //EnsureDropRate(950, items.DivineBud, 14400, 0.05, gathering);
            //EnsureDropRate(999, items.SageHerb, 21600, 0.05, gathering);
            #endregion

            #region Fishing
            EnsureDropRate(1, items.RawSprat, 10, 0.2, fishing);
            EnsureDropRate(5, items.RawShrimp, 20, 0.2, fishing);
            EnsureDropRate(20, items.RawRedSeaBass, 60, 0.19, fishing);
            EnsureDropRate(50, items.RawBass, 120, 0.19, fishing);
            EnsureDropRate(70, items.RawPerch, 200, 0.17, fishing);
            EnsureDropRate(100, items.RawSalmon, 300, 0.17, fishing);
            EnsureDropRate(130, items.RawCrab, 500, 0.15, fishing);
            EnsureDropRate(170, items.RawLobster, 800, 0.15, fishing);
            EnsureDropRate(220, items.RawBlueLobster, 1400, 0.13, fishing);
            EnsureDropRate(280, items.RawSwordfish, 1800, 0.13, fishing);
            EnsureDropRate(350, items.RawPufferFish, 3600, 0.1, fishing);
            EnsureDropRate(420, items.RawOctopus, 3600, 0.1, fishing);
            EnsureDropRate(500, items.RawMantaRay, 7200, 0.09, fishing);
            EnsureDropRate(700, items.RawKraken, 7200, 0.09, fishing);
            EnsureDropRate(900, items.RawLeviathan, 14400, 0.07, fishing);
            EnsureDropRate(999, items.RawPoseidonsGuardian, 21600, 0.02, fishing);
            // the sea's own, only from an own boat at anchor (FishingTaskProcessor.SeaOnly)
            EnsureDropRate(15, items.RawMackerel, 40, 0.19, fishing);
            EnsureDropRate(60, items.RawTuna, 150, 0.18, fishing);
            EnsureDropRate(150, items.RawMarlin, 650, 0.15, fishing);
            EnsureDropRate(260, items.RawAnglerfish, 1600, 0.13, fishing);
            EnsureDropRate(450, items.RawGiantSquid, 4000, 0.1, fishing);
            EnsureDropRate(800, items.RawSeaSerpent, 10000, 0.08, fishing);
            EnsureDropRate(1, items.MessageInABottle, 3600, 0.02, fishing);
            #endregion

            RemoveMissingItemDrops();
        }

        private void RemoveMissingItemDrops()
        {
            var l = GetResourceItemDrops().ToList();
            foreach (var drop in l)
            {
                if (GetItem(drop.ItemId) == null)
                {
                    Remove(drop);
                }
            }
        }

        private void EnsureItemRecipes(TypedItems items)
        {
            Ingredient Ingredient(Item item, int amount = 1)
            {
                return new Ingredient { Item = item, Amount = amount };
            }

            Ingredient[] Ingredients(params Item[] item)
            {
                return RavenNest.BusinessLogic.Data.Ingredient.FromArray(item);
            }

            #region Alchemy

            //// Alchemy - Processed Ingredients
            //EnsureAlchemyRecipe(200, items.DraconicEssence, items.DragonEye);
            //EnsureAlchemyRecipe(220, items.BatWingPowder, items.BatWing);
            //EnsureAlchemyRecipe(240, items.PhoenixEssence, items.PhoenixFeather);
            //EnsureAlchemyRecipe(260, items.GorgonDust, items.GorgonScale);
            //EnsureAlchemyRecipe(280, items.UnicornElixir, items.UnicornHorn);


            // Tome Base
            EnsureAlchemyRecipe(20, items.String, items.Hemp);
            EnsureAlchemyRecipe(30, items.WoodPulp, items.Logs);
            EnsureAlchemyRecipe(40, items.Paper, items.WoodPulp, items.Resin);

            // Potions
            EnsureAlchemyRecipe(10, items.HealthPotion, items.Vial, items.Yarrow);
            EnsureAlchemyRecipe(30, items.RegenPotion, items.Vial, items.Comfrey);
            EnsureAlchemyRecipe(50, items.DefensePotion, items.Vial, items.Sage);
            EnsureAlchemyRecipe(70, items.StrengthPotion, items.Vial, items.Lavender);
            EnsureAlchemyRecipe(80, items.MagicPotion, items.Vial, items.Elderflower);
            EnsureAlchemyRecipe(100, items.RangedPotion, items.Vial, items.Valerian);
            EnsureAlchemyRecipe(120, items.HealingPotion, items.Vial, items.Chamomile);
            EnsureAlchemyRecipe(160, items.GreatHealthPotion, items.Vial, items.RedClover);
            EnsureAlchemyRecipe(200, items.GreatDefensePotion, items.Vial, items.Mugwort);
            EnsureAlchemyRecipe(240, items.GreatStrengthPotion, items.Vial, items.Goldenrod);
            EnsureAlchemyRecipe(280, items.GreatMagicPotion, items.Vial, items.Wormwood);
            EnsureAlchemyRecipe(360, items.GreatRangedPotion, items.Vial, items.Skullcap);
            EnsureAlchemyRecipe(400, items.GreatHealingPotion, items.Vial, items.LemonBalm);

            // Tomes
            EnsureAlchemyRecipe(80, items.TomeOfHome, items.Paper, items.String, items.Hearthstone);
            EnsureAlchemyRecipe(150, items.TomeOfAway, items.Paper, items.String, items.WanderersGem);
            EnsureAlchemyRecipe(220, items.TomeOfIronhill, items.Paper, items.String, items.IronEmblem);
            EnsureAlchemyRecipe(290, items.TomeOfKyo, items.Paper, items.String, items.KyoCrystal);
            EnsureAlchemyRecipe(360, items.TomeOfHeim, items.Paper, items.String, items.HeimRune);
            EnsureAlchemyRecipe(430, items.TomeOfAtria, items.Paper, items.String, items.AtriasFeather);
            EnsureAlchemyRecipe(500, items.TomeOfEldara, items.Paper, items.String, items.EldarasMark);
            EnsureAlchemyRecipe(700, items.TomeOfTeleportation, items.Paper, items.String, items.Realmstone);

            #endregion

            #region Crafting

            // basic material crafting
            EnsureCraftingRecipe(20, items.SilverBar, items.Silver, items.Coal);

            // planks for the village story's bridge ("The road west" asks for 150): the item was left from the old
            // resources (obsoleteItems) with no way to make it (the user, 2026-11-04). Its old conversion into
            // woodcutting drops (ConvertUserResources) is switched off, so crafted planks stay.
            EnsureCraftingRecipe(1, obsoleteItems.WoodPlank, Ingredient(items.Logs, 2));

            // Potion Base
            EnsureCraftingRecipe(20, items.Vial, items.Sand, items.Coal);

            EnsureCraftingRecipe(30, items.GoldBar, items.Gold, items.Coal, items.Coal);
            EnsureCraftingRecipe(30, items.GoldRing, items.GoldBar, items.GoldBar);
            EnsureCraftingRecipe(30, items.GoldAmulet, items.GoldBar, items.GoldBar);
            EnsureCraftingRecipe(40, items.EmeraldRing, items.GoldRing, items.Emerald);
            EnsureCraftingRecipe(40, items.EmeraldAmulet, items.GoldAmulet, items.Emerald);
            EnsureCraftingRecipe(70, items.RubyRing, items.GoldRing, items.Ruby);
            EnsureCraftingRecipe(70, items.RubyAmulet, items.GoldAmulet, items.Ruby);
            EnsureCraftingRecipe(100, items.DragonRing, items.GoldRing, items.DragonOre);
            EnsureCraftingRecipe(100, items.DragonAmulet, items.GoldAmulet, items.DragonOre);

            // the shipwright's parts (own boats, phase 4); the boats themselves are built with !boat build on Away
            EnsureCraftingRecipe(20, items.Rope, Ingredient(items.String, 3));
            EnsureCraftingRecipe(30, items.Sailcloth, Ingredient(items.String, 4), Ingredient(items.Hemp, 6));
            EnsureCraftingRecipe(30, items.BoatHull, Ingredient(items.MystwoodLogs, 20), Ingredient(items.Resin, 6), Ingredient(items.IronBar, 2));
            EnsureCraftingRecipe(35, items.Mast, Ingredient(items.PineheartLogs, 8), Ingredient(items.Rope, 1), Ingredient(items.IronBar, 1));
            EnsureCraftingRecipe(60, items.LargeHull, Ingredient(items.IronbarkLogs, 25), Ingredient(items.Resin, 12), Ingredient(items.SteelBar, 4));
            EnsureCraftingRecipe(120, items.Keel, Ingredient(items.EbonshadeLogs, 40), Ingredient(items.Resin, 16), Ingredient(items.SteelBar, 8));
            EnsureCraftingRecipe(140, items.Canvas, Ingredient(items.Sailcloth, 3), Ingredient(items.Rope, 2));
            EnsureCraftingRecipe(160, items.IronFittings, Ingredient(items.IronBar, 6), Ingredient(items.SteelBar, 4), Ingredient(items.MithrilBar, 2));
            EnsureCraftingRecipe(130, items.PhantomRing, items.GoldRing, items.PhantomOre);
            EnsureCraftingRecipe(130, items.PhantomAmulet, items.GoldAmulet, items.PhantomOre);

            // Bars

            void EnsureCraftingRecipeSet(int barLevel, ItemSet set, Item primaryMetal, Item woodenIngredient)
            {
                EnsureCraftingRecipe((barLevel - 1) + 5, set.Boots, Ingredient(primaryMetal, 3));
                EnsureCraftingRecipe((barLevel - 1) + 6, set.Gloves, Ingredient(primaryMetal, 3));
                EnsureCraftingRecipe((barLevel - 1) + 6, set.Sword, Ingredient(primaryMetal, 3));
                EnsureCraftingRecipe((barLevel - 1) + 7, set.Helmet, Ingredient(primaryMetal, 3));
                EnsureCraftingRecipe((barLevel - 1) + 10, set.Axe, Ingredient(primaryMetal, 5));
                EnsureCraftingRecipe((barLevel - 1) + 14, set.Bow, Ingredient(primaryMetal, 4), Ingredient(woodenIngredient, 2));
                EnsureCraftingRecipe((barLevel - 1) + 14, set.Staff, Ingredient(primaryMetal, 4), Ingredient(woodenIngredient, 2));
                EnsureCraftingRecipe((barLevel - 1) + 14, set.Spear, Ingredient(primaryMetal, 4), Ingredient(woodenIngredient, 2));
                EnsureCraftingRecipe((barLevel - 1) + 14, set.TwoHandedSword, Ingredient(primaryMetal, 5));
                EnsureCraftingRecipe((barLevel - 1) + 14, set.TwoHandedAxe, Ingredient(primaryMetal, 5));
                EnsureCraftingRecipe((barLevel - 1) + 15, set.Katana, Ingredient(primaryMetal, 5));
                EnsureCraftingRecipe((barLevel - 1) + 15, set.Shield, Ingredient(primaryMetal, 4));
                EnsureCraftingRecipe((barLevel - 1) + 16, set.Leggings, Ingredient(primaryMetal, 4));
                EnsureCraftingRecipe((barLevel - 1) + 18, set.Chest, Ingredient(primaryMetal, 5));
            }

            EnsureCraftingRecipe(001, items.BronzeBar, items.CopperOre, items.TinOre);
            EnsureCraftingRecipe(010, items.IronBar, items.IronOre, items.IronOre);
            EnsureCraftingRecipe(015, items.SteelBar, items.IronOre, items.Coal);
            EnsureCraftingRecipe(050, items.MithrilBar, (Ingredient)items.MithrilOre, new Ingredient { Item = items.Coal, Amount = 4 });
            EnsureCraftingRecipe(070, items.AdamantiteBar, (Ingredient)items.AdamantiteOre, new Ingredient { Item = items.Coal, Amount = 6 });
            EnsureCraftingRecipe(090, items.RuneBar, (Ingredient)items.RuneOre, new Ingredient { Item = items.Coal, Amount = 8 });
            EnsureCraftingRecipe(120, items.DragonBar, (Ingredient)items.DragonOre, new Ingredient { Item = items.Coal, Amount = 10 });
            EnsureCraftingRecipe(150, items.AbraxasBar, (Ingredient)items.AbraxasOre, new Ingredient { Item = items.Coal, Amount = 15 });
            EnsureCraftingRecipe(180, items.PhantomBar, (Ingredient)items.PhantomOre, new Ingredient { Item = items.Coal, Amount = 20 });
            EnsureCraftingRecipe(220, items.LioniteBar, (Ingredient)items.LioniteOre, new Ingredient { Item = items.Coal, Amount = 25 });
            EnsureCraftingRecipe(260, items.EthereumBar, (Ingredient)items.EthereumOre, new Ingredient { Item = items.Coal, Amount = 30 });
            EnsureCraftingRecipe(300, items.AncientBar, (Ingredient)items.AncientOre, new Ingredient { Item = items.Coal, Amount = 40 });
            EnsureCraftingRecipe(350, items.AtlarusBar, (Ingredient)items.AtlarusOre, new Ingredient { Item = items.Coal, Amount = 50 });
            EnsureCraftingRecipe(400, items.ElderBronzeBar, (Ingredient)items.BronzeBar, Ingredient(items.Eldrium, 2), Ingredient(items.Coal, 60));
            EnsureCraftingRecipe(450, items.ElderIronBar, (Ingredient)items.IronBar, Ingredient(items.Eldrium, 4), Ingredient(items.Coal, 70));
            EnsureCraftingRecipe(500, items.ElderSteelBar, (Ingredient)items.SteelBar, Ingredient(items.Eldrium, 6), Ingredient(items.Coal, 80));
            EnsureCraftingRecipe(550, items.ElderMithrilBar, (Ingredient)items.MithrilBar, Ingredient(items.Eldrium, 8), Ingredient(items.Coal, 90));
            EnsureCraftingRecipe(600, items.ElderAdamantiteBar, (Ingredient)items.AdamantiteBar, Ingredient(items.Eldrium, 10), Ingredient(items.Coal, 100));
            EnsureCraftingRecipe(650, items.ElderRuneBar, (Ingredient)items.RuneBar, Ingredient(items.Eldrium, 15), Ingredient(items.Coal, 110));
            EnsureCraftingRecipe(700, items.ElderDragonBar, (Ingredient)items.DragonBar, Ingredient(items.Eldrium, 20), Ingredient(items.Coal, 120));
            EnsureCraftingRecipe(750, items.ElderAbraxasBar, (Ingredient)items.AbraxasBar, Ingredient(items.Eldrium, 25), Ingredient(items.Coal, 130));
            EnsureCraftingRecipe(800, items.ElderPhantomBar, (Ingredient)items.PhantomBar, Ingredient(items.Eldrium, 30), Ingredient(items.Coal, 140));
            EnsureCraftingRecipe(850, items.ElderLioniteBar, (Ingredient)items.LioniteBar, Ingredient(items.Eldrium, 35), Ingredient(items.Coal, 160));
            EnsureCraftingRecipe(900, items.ElderEthereumBar, (Ingredient)items.EthereumBar, Ingredient(items.Eldrium, 40), Ingredient(items.Coal, 180));
            EnsureCraftingRecipe(950, items.ElderAncientBar, (Ingredient)items.AncientBar, Ingredient(items.Eldrium, 50), Ingredient(items.Coal, 200));
            EnsureCraftingRecipe(990, items.ElderAtlarusBar, (Ingredient)items.AtlarusBar, Ingredient(items.Eldrium, 60), Ingredient(items.Coal, 300));

            EnsureCraftingRecipeSet(1, items.Bronze, items.BronzeBar, items.Logs);
            EnsureCraftingRecipeSet(10, items.Iron, items.IronBar, items.Logs);
            EnsureCraftingRecipeSet(15, items.Steel, items.SteelBar, items.BristleLogs);
            EnsureCraftingRecipeSet(50, items.Mithril, items.MithrilBar, items.GlowbarkLogs);
            EnsureCraftingRecipeSet(70, items.Adamantite, items.AdamantiteBar, items.MystwoodLogs);
            EnsureCraftingRecipeSet(90, items.Rune, items.RuneBar, items.SandriftLogs);
            EnsureCraftingRecipeSet(120, items.Dragon, items.DragonBar, items.PineheartLogs);
            EnsureCraftingRecipeSet(150, items.Abraxas, items.AbraxasBar, items.EbonshadeLogs);
            EnsureCraftingRecipeSet(180, items.Phantom, items.PhantomBar, items.IronbarkLogs);
            EnsureCraftingRecipeSet(220, items.Lionsbane, items.LioniteBar, items.FrostbiteLogs);
            EnsureCraftingRecipeSet(260, items.Ether, items.EthereumBar, items.DragonwoodLogs);
            EnsureCraftingRecipeSet(300, items.Ancient, items.AncientBar, items.GoldwillowLogs);
            EnsureCraftingRecipeSet(400, items.Atlarus, items.AtlarusBar, items.ShadowoakLogs);
            EnsureCraftingRecipeSet(500, items.ElderBronze, items.ElderBronzeBar, items.ElderwoodLogs);
            EnsureCraftingRecipeSet(525, items.ElderIron, items.ElderIronBar, items.ElderwoodLogs);
            EnsureCraftingRecipeSet(550, items.ElderSteel, items.ElderSteelBar, items.ElderwoodLogs);
            EnsureCraftingRecipeSet(600, items.ElderMithril, items.ElderMithrilBar, items.CelestialLogs);
            EnsureCraftingRecipeSet(650, items.ElderAdamantite, items.ElderAdamantiteBar, items.CelestialLogs);
            EnsureCraftingRecipeSet(700, items.ElderRune, items.ElderRuneBar, items.EtherealLogs);
            EnsureCraftingRecipeSet(750, items.ElderDragon, items.ElderDragonBar, items.EtherealLogs);
            EnsureCraftingRecipeSet(800, items.ElderAbraxas, items.ElderAbraxasBar, items.ChronosLogs);
            EnsureCraftingRecipeSet(850, items.ElderPhantom, items.ElderPhantomBar, items.ChronosLogs);
            EnsureCraftingRecipeSet(875, items.ElderLionsbane, items.ElderLioniteBar, items.ChronosLogs);
            EnsureCraftingRecipeSet(900, items.ElderEther, items.ElderEthereumBar, items.VoidheartLogs);
            EnsureCraftingRecipeSet(950, items.ElderAncient, items.ElderAncientBar, items.VoidheartLogs);
            EnsureCraftingRecipeSet(999, items.ElderAtlarus, items.ElderAtlarusBar, items.VoidheartLogs);

            #endregion

            #region Cooking
            // cooking fish
            EnsureCookingRecipe(1, items.Sprat, items.BurnedSprat, 0.2, 1, items.RawSprat);
            EnsureCookingRecipe(5, items.Shrimp, items.BurnedShrimp, 0.2, 1, items.RawShrimp);
            EnsureCookingRecipe(20, items.RedSeaBass, items.BurnedRedSeaBass, 0.2, 1, items.RawRedSeaBass);
            EnsureCookingRecipe(50, items.Bass, items.BurnedBass, 0.2, 1, items.RawBass);
            EnsureCookingRecipe(70, items.Perch, items.BurnedPerch, 0.2, 1, items.RawPerch);
            EnsureCookingRecipe(100, items.Salmon, items.BurnedSalmon, 0.2, 1, items.RawSalmon);
            EnsureCookingRecipe(130, items.Crab, items.BurnedCrab, 0.2, 1, items.RawCrab);
            EnsureCookingRecipe(170, items.Lobster, items.BurnedLobster, 0.2, 1, items.RawLobster);
            EnsureCookingRecipe(220, items.BlueLobster, items.BurnedBlueLobster, 0.2, 1, items.RawBlueLobster);
            EnsureCookingRecipe(280, items.Swordfish, items.BurnedSwordfish, 0.2, 1, items.RawSwordfish);
            EnsureCookingRecipe(350, items.PufferFish, items.BurnedPufferFish, 0.2, 1, items.RawPufferFish);
            EnsureCookingRecipe(420, items.Octopus, items.BurnedOctopus, 0.2, 1, items.RawOctopus);
            EnsureCookingRecipe(500, items.MantaRay, items.BurnedMantaRay, 0.2, 1, items.RawMantaRay);
            EnsureCookingRecipe(700, items.Kraken, items.BurnedKraken, 0.2, 1, items.RawKraken);
            EnsureCookingRecipe(15, items.Mackerel, items.BurnedMackerel, 0.2, 1, items.RawMackerel);
            EnsureCookingRecipe(60, items.Tuna, items.BurnedTuna, 0.2, 1, items.RawTuna);
            EnsureCookingRecipe(150, items.Marlin, items.BurnedMarlin, 0.2, 1, items.RawMarlin);
            EnsureCookingRecipe(260, items.Anglerfish, items.BurnedAnglerfish, 0.2, 1, items.RawAnglerfish);
            EnsureCookingRecipe(450, items.GiantSquid, items.BurnedGiantSquid, 0.2, 1, items.RawGiantSquid);
            EnsureCookingRecipe(800, items.SeaSerpent, items.BurnedSeaSerpent, 0.2, 1, items.RawSeaSerpent);

            // cooking various meats and stuff
            EnsureCookingRecipeGuaranteed(10, items.Flour, Ingredient(items.Wheat));
            EnsureCookingRecipe(60, items.BananaBread, items.BurnedBananaBread, 0.2, 1, items.Banana, items.Flour, items.Sugar, items.Eggs);
            EnsureCookingRecipeGuaranteed(320, items.BananaSplit, Ingredients(items.Banana, items.Milk, items.Chocolate, items.Sugar));
            EnsureCookingRecipeGuaranteed(40, items.MangoSmoothie, Ingredients(items.Mango, items.Milk, items.Sugar));
            EnsureCookingRecipeGuaranteed(110, items.MangoSalsa, Ingredients(items.Mango, items.Tomato, items.Onion, items.Coriander));
            EnsureCookingRecipe(200, items.MangoTart, items.BurnedMangoTart, 0.2, 1, items.Mango, items.Flour, items.Butter, items.Sugar, items.Eggs);
            EnsureCookingRecipe(30, items.Bread, items.BurnedBread, 0.2, 1, items.Flour, items.Water, items.Salt, items.Yeast);
            EnsureCookingRecipeGuaranteed(60, items.HamSandwich, Ingredients(items.Bread, items.Butter, items.Ham));
            EnsureCookingRecipeGuaranteed(70, items.Butter, Ingredients(items.Milk));
            EnsureCookingRecipe(80, items.RoastedPork, items.BurnedPork, 0.2, 1, items.RawPork);
            EnsureCookingRecipeGuaranteed(90, items.Ham, Ingredients(items.Salt, items.BlackPepper, items.RawPork));

            EnsureCookingRecipe(100, items.RoastedChicken, items.BurnedChicken, 0.2, 1, items.RawChicken);

            EnsureCookingRecipeGuaranteed(110, items.Cheese, Ingredients(items.Milk, items.Yeast, items.Salt));
            EnsureCookingRecipeGuaranteed(140, items.RawChickenLeg, 2, Ingredients(items.RawChicken));
            EnsureCookingRecipe(140, items.CookedChickenLeg, items.BurnedChickenLeg, 0.2, 1, items.RawChickenLeg);

            EnsureCookingRecipe(150, items.GrilledCheese, items.BurnedGrilledCheese, 0.2, 1, items.Bread, items.Butter, items.Cheese, items.Ham);
            EnsureCookingRecipe(180, items.RoastBeef, items.BurnedBeef, 0.2, 1, items.RawBeef);
            EnsureCookingRecipe(200, items.ApplePie, items.BurnedApplePie, 0.2, 1, items.Apple, items.Sugar, items.Butter, items.Flour, items.Cinnamon);
            EnsureCookingRecipe(250, items.Steak, items.BurnedSteak, 0.2, 1, items.RawBeef, items.Salt, items.BlackPepper);



            EnsureCookingRecipeGuaranteed(400, items.Chocolate, Ingredients(items.Cacao, items.Milk, items.Sugar));
            EnsureCookingRecipeGuaranteed(420, items.HotChocolate, Ingredients(items.Chocolate, items.Milk));

            EnsureCookingRecipe(300, items.Skewers, items.BurnedSkewers, 0.2, 1, items.RawBeef, items.SpiceMix);

            EnsureCookingRecipeGuaranteed(350, items.Prings, Ingredients(items.Potato, items.Salt, items.BlackPepper, items.Flour));

            EnsureCookingRecipeGuaranteed(150, items.GrandmasCookies, Ingredients(items.Flour, items.Sugar, items.Butter, items.Eggs, items.Milk));

            EnsureCookingRecipe(450, items.ChocolateChipCookies, items.BurnedChocolateChipCookies, 0.2, 1, items.Chocolate, items.Sugar, items.Butter, items.Flour);

            EnsureCookingRecipeGuaranteed(500, items.RedWine, Ingredient(items.Grapes, 10));


            EnsureCookingRecipeGuaranteed(30,
                "Spice Mix", "A masterful medley of choice spices, this mix is a culinary revelation. The robust warmth of cumin mingles with the golden glow of turmeric, while the citrusy zing of coriander dances with the deep richness of black pepper. A hint of paprika adds an extra layer of complexity. Together, these ingredients work in concert, seasoned by the foundational touch of salt. A must-have in every kitchen, ensuring every dish sings with flavor.",
                items.SpiceMix, items.Salt, items.BlackPepper, items.Cumin, items.Coriander, items.Paprika, items.Turmeric);

            EnsureCookingRecipeGuaranteed(850, 10,
                "Golden Leaf", "A pinnacle of culinary luxury, the Golden Leaf is meticulously crafted from the purest gold nuggets. Each leaf, thin and delicate, gleams with an unmatched opulence. Its creation is a testament to the art of gastronomy, allowing chefs to garnish their creations with a touch of the sublime. Beyond its shimmering beauty, the Golden Leaf symbolizes the zenith of culinary achievement, turning any dish into a masterpiece of elegance and prestige. For those who seek to dazzle and awe, no ingredient is more coveted.",
                items.GoldenLeaf,
                items.Gold);

            EnsureCookingRecipe(900,
                "Leviathans Royal Stew", "This is a hearty stew that combines the tender meat of the Leviathan with a variety of other ingredients to create a flavorful dish worthy of its namesake.",
                items.LeviathansRoyalStew,
                items.MuddledLeviathanBroth, 0.5, 1,
                items.RawLeviathan, items.Water, items.SpiceMix, items.Onion, items.Tomato, items.Flour, items.Mushroom, items.RoastBeef, items.Butter, items.RedWine);

            EnsureCookingRecipe(999,
                "Poseidons Guardian Feast", "A luxurious dish that showcases the divine nature of Poseidon's Guardian. It involves a series of preparations that results in a meal fit for a deity.",
                items.PoseidonsGuardianFeast,
                items.RuinedGuardianDelight, 0.5, 1,
                items.RawPoseidonsGuardian, items.SpiceMix, items.Milk, items.Eggs, items.RoastedChicken, items.Cheese, items.Tomato, items.Onion, items.Flour, items.GoldenLeaf);
            #endregion
        }

        private void EnsureItemEffects(TypedItems typedItems)
        {
            var effects = itemStatusEffects.Entities.ToList();
            int regularPotionDuration = 120;  // seconds
            int greatPotionDuration = 600;   // seconds

            // Regular Potions
            GetOrCreateItemStatusEffect(effects, typedItems.DefensePotion, StatusEffectType.IncreasedDefense, regularPotionDuration, 0.20f, 5);
            GetOrCreateItemStatusEffect(effects, typedItems.StrengthPotion, StatusEffectType.IncreasedStrength, regularPotionDuration, 0.20f, 5);
            GetOrCreateItemStatusEffect(effects, typedItems.MagicPotion, StatusEffectType.IncreasedMagicPower, regularPotionDuration, 0.20f, 5);
            GetOrCreateItemStatusEffect(effects, typedItems.RangedPotion, StatusEffectType.IncreasedRangedPower, regularPotionDuration, 0.20f, 5);
            GetOrCreateItemStatusEffect(effects, typedItems.HealingPotion, StatusEffectType.IncreasedHealingPower, regularPotionDuration, 0.20f, 5);

            // Great Potions
            GetOrCreateItemStatusEffect(effects, typedItems.GreatDefensePotion, StatusEffectType.IncreasedDefense, greatPotionDuration, 0.40f, 10);
            GetOrCreateItemStatusEffect(effects, typedItems.GreatStrengthPotion, StatusEffectType.IncreasedStrength, greatPotionDuration, 0.40f, 10);
            GetOrCreateItemStatusEffect(effects, typedItems.GreatMagicPotion, StatusEffectType.IncreasedMagicPower, greatPotionDuration, 0.40f, 10);
            GetOrCreateItemStatusEffect(effects, typedItems.GreatRangedPotion, StatusEffectType.IncreasedRangedPower, greatPotionDuration, 0.40f, 10);
            GetOrCreateItemStatusEffect(effects, typedItems.GreatHealingPotion, StatusEffectType.IncreasedHealingPower, greatPotionDuration, 0.40f, 10);
            GetOrCreateItemStatusEffect(effects, typedItems.HealthPotion, StatusEffectType.Heal, 0.15f, 10); // will heal 15% of max health or 10 hp minimum.
            GetOrCreateItemStatusEffect(effects, typedItems.GreatHealthPotion, StatusEffectType.Heal, 0.40f, 50); // will heal 40% of max health or 50 hp minimum.
            GetOrCreateItemStatusEffect(effects, typedItems.RegenPotion, StatusEffectType.HealOverTime, 15, 0.25f, 50); // will heal total of 25% of max health or minimum 25 hp over the duration of 15 seconds.

            // Fish dishes
            EnsureItemStatusEffects(typedItems.Sprat, Effect(StatusEffectType.Heal, 0.03f, 3));
            EnsureItemStatusEffects(typedItems.Shrimp, Effect(StatusEffectType.Heal, 0.04f, 4));
            EnsureItemStatusEffects(typedItems.RedSeaBass, Effect(StatusEffectType.Heal, 0.06f, 10));
            EnsureItemStatusEffects(typedItems.Bass, Effect(StatusEffectType.Heal, 0.08f, 12));
            EnsureItemStatusEffects(typedItems.Perch, Effect(StatusEffectType.Heal, 0.10f, 15));
            EnsureItemStatusEffects(typedItems.Salmon, Effect(StatusEffectType.Heal, 0.12f, 20), Effect(StatusEffectType.IncreasedStrength, 90, 0.05f, 2));
            EnsureItemStatusEffects(typedItems.Crab, Effect(StatusEffectType.Heal, 0.15f, 25), Effect(StatusEffectType.IncreasedDefense, 90, 0.05f, 2));
            EnsureItemStatusEffects(typedItems.Lobster, Effect(StatusEffectType.Heal, 0.20f, 25), Effect(StatusEffectType.IncreasedAttackPower, 120, 0.07f, 3));
            EnsureItemStatusEffects(typedItems.BlueLobster, Effect(StatusEffectType.Heal, 0.25f, 30), Effect(StatusEffectType.IncreasedMagicPower, 120, 0.08f, 3));
            EnsureItemStatusEffects(typedItems.Swordfish, Effect(StatusEffectType.Heal, 0.25f, 30), Effect(StatusEffectType.IncreasedAttackSpeed, 180, 0.10f, 3));
            EnsureItemStatusEffects(typedItems.PufferFish, Effect(StatusEffectType.Heal, 0.30f, 35), Effect(StatusEffectType.IncreasedDodge, 150, 0.10f, 0));
            EnsureItemStatusEffects(typedItems.Octopus, Effect(StatusEffectType.Heal, 0.35f, 40), Effect(StatusEffectType.IncreasedMagicPower, 240, 0.12f, 4));
            EnsureItemStatusEffects(typedItems.MantaRay, Effect(StatusEffectType.Heal, 0.40f, 50), Effect(StatusEffectType.IncreasedMovementSpeed, 240, 0.10f, 0));
            EnsureItemStatusEffects(typedItems.Kraken, Effect(StatusEffectType.Heal, 0.45f, 60), Effect(StatusEffectType.IncreasedExperienceGain, 300, 0.12f, 0));
            //EnsureItemStatusEffects(typedItems.Kraken, Effect(StatusEffectType.Heal, 0.45f, 60), Effect(StatusEffectType.IncreasedAttackPower, 150, 0.12f, 0), Effect(StatusEffectType.IncreasedMovementSpeed, 150, 0.12f, 0));
            // the sea's own fish
            EnsureItemStatusEffects(typedItems.Mackerel, Effect(StatusEffectType.Heal, 0.07f, 12), Effect(StatusEffectType.IncreasedMovementSpeed, 90, 0.05f, 0));
            EnsureItemStatusEffects(typedItems.Tuna, Effect(StatusEffectType.Heal, 0.11f, 18), Effect(StatusEffectType.IncreasedStrength, 120, 0.06f, 2));
            EnsureItemStatusEffects(typedItems.Marlin, Effect(StatusEffectType.Heal, 0.20f, 28), Effect(StatusEffectType.IncreasedAttackSpeed, 150, 0.08f, 3));
            EnsureItemStatusEffects(typedItems.Anglerfish, Effect(StatusEffectType.Heal, 0.28f, 34), Effect(StatusEffectType.IncreasedMagicPower, 200, 0.10f, 4));
            EnsureItemStatusEffects(typedItems.GiantSquid, Effect(StatusEffectType.Heal, 0.38f, 45), Effect(StatusEffectType.IncreasedDodge, 200, 0.12f, 0));
            EnsureItemStatusEffects(typedItems.SeaSerpent, Effect(StatusEffectType.Heal, 0.48f, 65), Effect(StatusEffectType.IncreasedExperienceGain, 300, 0.14f, 0));

            // other dishes
            EnsureItemStatusEffects(typedItems.RedWine, Effect(StatusEffectType.Heal, 0.05f, 5), Effect(StatusEffectType.ReducedHitChance, 180, 0.05f, 0), Effect(StatusEffectType.IncreasedStrength, 180, 0.05f, 2));
            EnsureItemStatusEffects(typedItems.HamSandwich, Effect(StatusEffectType.Heal, 0.08f, 10));
            EnsureItemStatusEffects(typedItems.RoastedChicken, Effect(StatusEffectType.Heal, 0.10f, 15));
            EnsureItemStatusEffects(typedItems.RoastBeef, Effect(StatusEffectType.Heal, 0.15f, 25), Effect(StatusEffectType.IncreasedStrength, 180, 0.07f, 3));
            EnsureItemStatusEffects(typedItems.RoastedPork, Effect(StatusEffectType.Heal, 0.12f, 20), Effect(StatusEffectType.IncreasedDefense, 150, 0.06f, 3));
            EnsureItemStatusEffects(typedItems.CookedChickenLeg, Effect(StatusEffectType.Heal, 0.10f, 15));
            EnsureItemStatusEffects(typedItems.Steak, Effect(StatusEffectType.Heal, 0.18f, 28), Effect(StatusEffectType.IncreasedStrength, 200, 0.08f, 3));

            EnsureItemStatusEffects(typedItems.Prings, Effect(StatusEffectType.Heal, 0.2f, 30), Effect(StatusEffectType.IncreaseCriticalHit, 60f, .1f, 5));

            EnsureItemStatusEffects(typedItems.GrilledCheese, Effect(StatusEffectType.Heal, 0.09f, 12), Effect(StatusEffectType.IncreasedDefense, 100, 0.05f, 2));
            EnsureItemStatusEffects(typedItems.ApplePie, Effect(StatusEffectType.Heal, 0.14f, 22), Effect(StatusEffectType.IncreasedMagicPower, 150, 0.05f, 3));
            EnsureItemStatusEffects(typedItems.Bread, Effect(StatusEffectType.Heal, 0.06f, 8));
            EnsureItemStatusEffects(typedItems.BananaBread, Effect(StatusEffectType.Heal, 0.09f, 12), Effect(StatusEffectType.IncreasedAttackSpeed, 120, 0.05f, 2));
            EnsureItemStatusEffects(typedItems.BananaSplit, Effect(StatusEffectType.Heal, 0.15f, 24), Effect(StatusEffectType.IncreasedAttackSpeed, 180, 0.08f, 3));
            EnsureItemStatusEffects(typedItems.MangoSmoothie, Effect(StatusEffectType.Heal, 0.07f, 10), Effect(StatusEffectType.IncreasedMovementSpeed, 120, 0.05f, 0));
            EnsureItemStatusEffects(typedItems.MangoSalsa, Effect(StatusEffectType.Heal, 0.10f, 15), Effect(StatusEffectType.IncreasedHitChance, 120, 0.05f, 0));
            EnsureItemStatusEffects(typedItems.MangoTart, Effect(StatusEffectType.Heal, 0.13f, 20), Effect(StatusEffectType.IncreasedDodge, 150, 0.06f, 0));
            EnsureItemStatusEffects(typedItems.SuuuuperJuicyMango, Effect(StatusEffectType.Heal, 0.25f, 40), Effect(StatusEffectType.IncreasedMovementSpeed, 300, 0.10f, 0), Effect(StatusEffectType.IncreasedAttackSpeed, 300, 0.10f, 0));
            EnsureItemStatusEffects(typedItems.Skewers, Effect(StatusEffectType.Heal, 0.11f, 18), Effect(StatusEffectType.IncreasedAttackSpeed, 140, 0.06f, 2));
            EnsureItemStatusEffects(typedItems.HotChocolate, Effect(StatusEffectType.Heal, 0.05f, 8), Effect(StatusEffectType.IncreasedHitChance, 120, 0.05f, 0));
            EnsureItemStatusEffects(typedItems.GrandmasCookies, Effect(StatusEffectType.Heal, 0.08f, 12));
            EnsureItemStatusEffects(typedItems.ChocolateChipCookies, Effect(StatusEffectType.Heal, 0.07f, 10), Effect(StatusEffectType.IncreaseCriticalHit, 120, 0.10f, 0));

            // Burnt :o
            EnsureItemStatusEffects(typedItems.BurnedGrilledCheese, Effect(StatusEffectType.Heal, 0.02f, 2));
            EnsureItemStatusEffects(typedItems.BurnedChicken, Effect(StatusEffectType.Heal, 0.02f, 2));
            EnsureItemStatusEffects(typedItems.BurnedBeef, Effect(StatusEffectType.Heal, 0.02f, 2));
            EnsureItemStatusEffects(typedItems.BurnedPork, Effect(StatusEffectType.Heal, 0.02f, 2));
            EnsureItemStatusEffects(typedItems.BurnedChickenLeg, Effect(StatusEffectType.Heal, 0.02f, 2));
            EnsureItemStatusEffects(typedItems.BurnedSteak, Effect(StatusEffectType.Heal, 0.02f, 2));
            EnsureItemStatusEffects(typedItems.BurnedApplePie, Effect(StatusEffectType.Heal, 0.02f, 2));
            EnsureItemStatusEffects(typedItems.BurnedBread, Effect(StatusEffectType.Heal, 0.02f, 2));
            EnsureItemStatusEffects(typedItems.BurnedBananaBread, Effect(StatusEffectType.Heal, 0.02f, 2));
            EnsureItemStatusEffects(typedItems.BurnedMangoTart, Effect(StatusEffectType.Heal, 0.02f, 2));
            EnsureItemStatusEffects(typedItems.BurnedSkewers, Effect(StatusEffectType.Heal, 0.02f, 2));
            EnsureItemStatusEffects(typedItems.BurnedChocolateChipCookies, Effect(StatusEffectType.Heal, 0.02f, 2));

            // Failed fish dishes based on 20% of original dish's healing values
            EnsureItemStatusEffects(typedItems.BurnedSprat, Effect(StatusEffectType.Heal, 0.006f, 1));
            EnsureItemStatusEffects(typedItems.BurnedShrimp, Effect(StatusEffectType.Heal, 0.008f, 1));
            EnsureItemStatusEffects(typedItems.BurnedRedSeaBass, Effect(StatusEffectType.Heal, 0.012f, 2));
            EnsureItemStatusEffects(typedItems.BurnedBass, Effect(StatusEffectType.Heal, 0.016f, 2));
            EnsureItemStatusEffects(typedItems.BurnedPerch, Effect(StatusEffectType.Heal, 0.020f, 3));
            EnsureItemStatusEffects(typedItems.BurnedSalmon, Effect(StatusEffectType.Heal, 0.024f, 4));
            EnsureItemStatusEffects(typedItems.BurnedCrab, Effect(StatusEffectType.Heal, 0.030f, 5));
            EnsureItemStatusEffects(typedItems.BurnedLobster, Effect(StatusEffectType.Heal, 0.040f, 5));
            EnsureItemStatusEffects(typedItems.BurnedBlueLobster, Effect(StatusEffectType.Heal, 0.050f, 6));
            EnsureItemStatusEffects(typedItems.BurnedSwordfish, Effect(StatusEffectType.Heal, 0.050f, 6));
            EnsureItemStatusEffects(typedItems.BurnedPufferFish, Effect(StatusEffectType.Heal, 0.060f, 7));
            EnsureItemStatusEffects(typedItems.BurnedOctopus, Effect(StatusEffectType.Heal, 0.070f, 8));
            EnsureItemStatusEffects(typedItems.BurnedMantaRay, Effect(StatusEffectType.Heal, 0.080f, 10));
            EnsureItemStatusEffects(typedItems.BurnedKraken, Effect(StatusEffectType.Heal, 0.090f, 12));
            EnsureItemStatusEffects(typedItems.BurnedMackerel, Effect(StatusEffectType.Heal, 0.014f, 2));
            EnsureItemStatusEffects(typedItems.BurnedTuna, Effect(StatusEffectType.Heal, 0.022f, 3));
            EnsureItemStatusEffects(typedItems.BurnedMarlin, Effect(StatusEffectType.Heal, 0.040f, 5));
            EnsureItemStatusEffects(typedItems.BurnedAnglerfish, Effect(StatusEffectType.Heal, 0.056f, 6));
            EnsureItemStatusEffects(typedItems.BurnedGiantSquid, Effect(StatusEffectType.Heal, 0.076f, 9));
            EnsureItemStatusEffects(typedItems.BurnedSeaSerpent, Effect(StatusEffectType.Heal, 0.096f, 13));

            // Failed special dishes
            // I'm basing these values on the CookedKraken for now, but these dishes may be considered special enough to have a bit more.
            EnsureItemStatusEffects(typedItems.MuddledLeviathanBroth, Effect(StatusEffectType.Heal, 0.09f, 12));
            EnsureItemStatusEffects(typedItems.RuinedGuardianDelight, Effect(StatusEffectType.Heal, 0.09f, 12));

            // Special dishes
            EnsureItemStatusEffects(typedItems.LeviathansRoyalStew, Effect(StatusEffectType.Heal, 0.50f, 80), Effect(StatusEffectType.IncreasedDefense, 360, 0.15f, 5), Effect(StatusEffectType.IncreasedStrength, 360, 0.15f, 5));
            EnsureItemStatusEffects(typedItems.PoseidonsGuardianFeast, Effect(StatusEffectType.Heal, 0.65f, 100), Effect(StatusEffectType.IncreasedMagicPower, 600, 0.20f, 8), Effect(StatusEffectType.IncreasedAttackPower, 600, 0.20f, 8), Effect(StatusEffectType.IncreasedHealingPower, 600, 0.20f, 8));

            // Ferry Scroll
            EnsureItemStatusEffects(typedItems.FerryScroll, Effect(StatusEffectType.IncreasedFerrySpeed, 900, 5f, 500));

            // Teleportation
            GetOrCreateItemStatusEffect(effects, typedItems.TomeOfHome, StatusEffectType.TeleportToIsland, Island.Home);
            GetOrCreateItemStatusEffect(effects, typedItems.TomeOfAway, StatusEffectType.TeleportToIsland, Island.Away);
            GetOrCreateItemStatusEffect(effects, typedItems.TomeOfIronhill, StatusEffectType.TeleportToIsland, Island.Ironhill);
            GetOrCreateItemStatusEffect(effects, typedItems.TomeOfKyo, StatusEffectType.TeleportToIsland, Island.Kyo);
            GetOrCreateItemStatusEffect(effects, typedItems.TomeOfHeim, StatusEffectType.TeleportToIsland, Island.Heim);
            GetOrCreateItemStatusEffect(effects, typedItems.TomeOfAtria, StatusEffectType.TeleportToIsland, Island.Atria);
            GetOrCreateItemStatusEffect(effects, typedItems.TomeOfEldara, StatusEffectType.TeleportToIsland, Island.Eldara);
            GetOrCreateItemStatusEffect(effects, typedItems.TomeOfTeleportation, StatusEffectType.TeleportToIsland, Island.Any);
        }

        public struct StatusEffect
        {
            public float Amount;
            public float MinAmount;
            public float Duration;
            public StatusEffectType Type;
        }
    }

    public static class ItemExtensions
    {

        /// <summary>
        ///     A tower town's ring or amulet gets the level of its town's floor (the floor's last part, RavenNest.Combat.Tower.Level):
        ///     with level 1 and no skill requirements they had no gem socket, while every older ring and amulet has one
        ///     (Gems.Sockets: from item level 25; a Discord report, 2026-12-05). Nothing else reads an item's level for
        ///     these: the wearer needs no level, and an enchantment scales with it as on any other item.
        /// </summary>
        public static Item SetKeepsakeLevel(this Item item, int floor)
        {
            var level = RavenNest.Combat.Tower.Level(RavenNest.Combat.Tower.LastStep(floor));
            if (item.Level != level)
            {
                item.Level = level;
                item.Modified = DateTime.UtcNow;
            }
            return item;
        }

        public static Item SetStats(this Item item, int armor = 0, int weaponAim = 0, int weaponPower = 0, int rangedAim = 0, int rangedPower = 0, int magicAim = 0, int magicPower = 0)
        {
            var now = DateTime.UtcNow;
            if (item.ArmorPower != armor)
            {
                item.ArmorPower = armor;
                item.Modified = now;
            }

            if (item.MagicAim != magicAim)
            {
                item.MagicAim = magicAim;
                item.Modified = now;
            }

            if (item.MagicPower != magicPower)
            {
                item.MagicPower = magicPower;
                item.Modified = now;
            }

            if (item.RangedAim != rangedAim)
            {
                item.RangedAim = rangedAim;
                item.Modified = now;
            }

            if (item.RangedPower != rangedPower)
            {
                item.RangedPower = rangedPower;
                item.Modified = now;
            }

            if (item.WeaponAim != weaponAim)
            {
                item.WeaponAim = weaponAim;
                item.Modified = now;
            }

            if (item.WeaponPower != weaponPower)
            {
                item.WeaponPower = weaponPower;
                item.Modified = now;
            }

            return item;
        }

        public static Item ItemMaterial(this Item item, DataModels.ItemMaterial material)
        {
            item.Material = (int)material;
            return item;
        }

        public static Item LevelRequirement(this Item item, int levelRequirement)
        {
            if (levelRequirement == 0) return item;

            var category = (ItemCategory)item.Category;
            var type = (ItemType)item.Type;

            if (type == ItemType.TwoHandedStaff)
                item.RequiredMagicLevel = levelRequirement;
            else if (type == ItemType.TwoHandedBow)
                item.RequiredRangedLevel = levelRequirement;
            else if (category == ItemCategory.Weapon)
                item.RequiredAttackLevel = levelRequirement;
            else if (category == ItemCategory.Armor)
                item.RequiredDefenseLevel = levelRequirement;

            return item;
        }
        public static Item GenericPrefab(this Item item, string path, bool overwrite = true)
        {
            if (item == null) return null;
            if (overwrite || string.IsNullOrEmpty(item.GenericPrefab))
            {
                item.GenericPrefab = path;
                item.IsGenericModel = !string.IsNullOrEmpty(item.GenericPrefab);
            }
            return item;
        }

        public static Item Hidden(this Item item)
        {
            if (item == null) return null;
            if (!item.Hidden)
            {
                item.Hidden = true;
            }
            return item;
        }

        public static Item Visible(this Item item)
        {
            if (item == null) return null;
            if (item.Hidden)
            {
                item.Hidden = false;
            }
            return item;
        }
    }
}
