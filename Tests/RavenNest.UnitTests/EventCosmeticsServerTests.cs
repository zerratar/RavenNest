using System;
using System.Collections;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RavenNest.BusinessLogic.Game;
using RavenNest.Models;

namespace RavenNest.UnitTests
{
    /// <summary>Event looks and pets on the server (the game's docs/event-cosmetics-and-pets-design.md, 2026-12-13).</summary>
    [TestClass]
    public class EventCosmeticsServerTests
    {
        private static DateTime At(int y, int m, int d) => new DateTime(y, m, d, 12, 0, 0, DateTimeKind.Utc);

        [TestMethod]
        public void ShopWindows_CrossNewYear_AndFollowTheSeason()
        {
            Assert.IsTrue(PlayerManager.ValidateDateRange(null, At(2026, 7, 1)));
            Assert.IsTrue(PlayerManager.ValidateDateRange("season:christmas", At(2026, 12, 31)));
            Assert.IsTrue(PlayerManager.ValidateDateRange("season:christmas", At(2027, 1, 2)));
            Assert.IsFalse(PlayerManager.ValidateDateRange("season:christmas", At(2027, 1, 10)));
            // the old check compared the year with the month: a December to January window was never open
            Assert.IsTrue(PlayerManager.ValidateDateRange("0-12-01=>0-01-06", At(2027, 1, 3)));
            Assert.IsTrue(PlayerManager.ValidateDateRange("0-12-01=>0-01-06", At(2026, 12, 20)));
            Assert.IsFalse(PlayerManager.ValidateDateRange("0-12-01=>0-01-06", At(2026, 3, 3)));
        }

        [TestMethod]
        public void LooksFollowTheRule()
        {
            Item I(ItemCategory c, ItemType t) => new Item { Id = Guid.NewGuid(), Category = c, Type = t };
            var coat = I(ItemCategory.Skin, ItemType.Chest);
            var plate = I(ItemCategory.Armor, ItemType.Chest);
            var helmet = I(ItemCategory.Armor, ItemType.Helmet);
            var elfHat = I(ItemCategory.Skin, ItemType.Hat);
            var sword = I(ItemCategory.Weapon, ItemType.OneHandedSword);
            var staff = I(ItemCategory.Weapon, ItemType.TwoHandedStaff);
            var cane = I(ItemCategory.Skin, ItemType.OneHandedSword);
            var ring = I(ItemCategory.Ring, ItemType.Ring);

            Assert.IsTrue(Transmog.CanSkin(coat, plate));
            Assert.IsFalse(Transmog.CanSkin(coat, helmet));
            Assert.IsTrue(Transmog.CanSkin(elfHat, helmet)); // any head on any head
            Assert.IsTrue(Transmog.CanSkin(cane, sword));
            Assert.IsFalse(Transmog.CanSkin(cane, staff)); // a weapon only on its own type
            Assert.IsFalse(Transmog.CanSkin(plate, coat)); // a look takes no look
            Assert.IsFalse(Transmog.CanSkin(I(ItemCategory.Ring, ItemType.Ring), ring));

            Assert.IsTrue(Transmog.Follows(coat, plate, newHasLook: false));
            Assert.IsFalse(Transmog.Follows(coat, plate, newHasLook: true));
            Assert.IsFalse(Transmog.Follows(cane, staff, newHasLook: false));

            Assert.AreEqual(LookSlot.Chest, Transmog.ParseSlot("Chest"));
            Assert.AreEqual(LookSlot.Head, Transmog.ParseSlot("hat"));
            Assert.AreEqual(LookSlot.OffHand, Transmog.ParseSlot("shield"));
            Assert.AreEqual(LookSlot.None, Transmog.ParseSlot("banana"));
            Assert.AreEqual(LookSlot.Weapon, Transmog.SlotOf(ItemType.TwoHandedBow));
        }

        [TestMethod]
        public void LookItems_CannotBeWornAlone()
        {
            var look = new Item { Category = ItemCategory.Skin, Type = ItemType.Chest };
            var player = new RavenNest.BusinessLogic.Extended.WebsitePlayer { Skills = new RavenNest.BusinessLogic.Extended.SkillsExtended() };
            Assert.IsFalse(PlayerInventory.CanEquipItem(look, player));
            Assert.IsFalse(PlayerInventory.CanEquipItem(new DataModels.Item { Category = (int)ItemCategory.Skin, Type = (int)ItemType.Chest }, new DataModels.Skills()));
        }

        [TestMethod]
        public void EventMaterials_AreNoClassGear()
        {
            Assert.AreEqual(1000, (int)ItemMaterial.Yuletide);
            Assert.AreEqual(1001, (int)ItemMaterial.Elfin);
            Assert.AreEqual((int)ItemMaterial.Yuletide, (int)DataModels.ItemMaterial.Yuletide);
            Assert.AreEqual((int)ItemMaterial.Elfin, (int)DataModels.ItemMaterial.Elfin);
            Assert.IsFalse(ItemLines.IsClassGear(ItemMaterial.Yuletide));
            Assert.IsFalse(ItemLines.IsClassGear(ItemMaterial.Elfin));
            Assert.AreEqual(ItemLine.Plate, ItemLines.Of(ItemMaterial.Elfin));
            Assert.AreEqual(0, ItemLines.TierOf(ItemMaterial.Yuletide));
            Assert.IsTrue(ItemLines.IsClassGear(ItemMaterial.Wyrmkin));
            Assert.IsTrue(ItemLines.IsClassGear(ItemMaterial.Apprentice));
        }

        [TestMethod]
        public void TheWinterShop_IsWhole()
        {
            var field = typeof(RavenNest.BusinessLogic.Data.GameData).GetField("ChristmasItems", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var rows = ((IEnumerable)field.GetValue(null)).Cast<object>().ToList();
            T Get<T>(object row, string name) => (T)row.GetType().GetField(name).GetValue(row);

            Assert.AreEqual(15, rows.Count);
            Assert.AreEqual(rows.Count, rows.Select(r => Get<Guid>(r, "Id")).Distinct().Count());
            Assert.AreEqual(rows.Count, rows.Select(r => Get<string>(r, "Name")).Distinct().Count());
            foreach (var row in rows)
            {
                var name = Get<string>(row, "Name");
                var category = Get<DataModels.ItemCategory>(row, "Category");
                Assert.IsTrue(Get<int>(row, "Price") > 0, name);
                Assert.IsFalse(name.Contains('—') || name.Contains('–'), name);
                Assert.IsFalse(Get<string>(row, "Description").Contains('—'), name);
                if (category == DataModels.ItemCategory.Pet)
                {
                    Assert.IsTrue(Get<bool>(row, "Soulbound"), name);
                    Assert.IsNotNull(RavenNest.Combat.BattlePets.SpeciesForItem(Get<string>(row, "Prefab")), name);
                }
                else
                {
                    Assert.AreEqual(DataModels.ItemCategory.Skin, category, name);
                    Assert.IsFalse(Get<bool>(row, "Soulbound"), name);
                    Assert.IsTrue(Get<string>(row, "Models") != null || Get<string>(row, "Prefab") != null, name);
                }
            }

            int Price(string name) => Get<int>(rows.Single(r => Get<string>(r, "Name") == name), "Price");
            Assert.AreEqual(80, Price("Gingerbread Man"));
            Assert.AreEqual(120, Price("Frostwing"));
            Assert.AreEqual(30, Price("Santa Coat"));
        }
    }
}
