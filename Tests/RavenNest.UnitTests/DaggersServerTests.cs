using Microsoft.VisualStudio.TestTools.UnitTesting;
using RavenNest.Combat;
using RavenNest.Models;

namespace RavenNest.UnitTests
{
    /// <summary>Daggers on the server (the game's docs/daggers-design.md): the Rogue line's threat and the "!equip daggers" word.</summary>
    [TestClass]
    public class DaggersServerTests
    {
        private static GearStats PieceStats(ItemLine line, int tier, DataModels.ItemType type)
        {
            var method = typeof(RavenNest.BusinessLogic.Data.GameData).GetMethod("ClassGearStats", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            return GearStats.Parse((string)method.Invoke(null, new object[] { line, tier, type }));
        }

        [TestMethod]
        public void RogueLine_TakesThreatOff_NightstalkerFive_NightfallEight()
        {
            foreach (var (tier, threat) in new[] { (1, -0.01), (5, -0.05), (8, -0.08) })
            {
                var set = new GearStats();
                foreach (var type in new[] { DataModels.ItemType.Helmet, DataModels.ItemType.Chest, DataModels.ItemType.Gloves, DataModels.ItemType.Leggings, DataModels.ItemType.Boots })
                {
                    var piece = PieceStats(ItemLine.Rogue, tier, type);
                    Assert.IsTrue(piece[GearStat.Threat] <= 0, "a piece never adds threat, tier " + tier);
                    set.Add(piece);
                }
                Assert.AreEqual(threat, set[GearStat.Threat], 1e-9, "threat, tier " + tier);
                // the rest of the line is as it was
                Assert.IsTrue(set[GearStat.AttackSpeed] > 0 && set[GearStat.CritChance] > 0);
            }
            // no other line takes threat off
            Assert.AreEqual(0, PieceStats(ItemLine.Melee, 8, DataModels.ItemType.Chest)[GearStat.Threat]);
        }

        [TestMethod]
        public void TheDaggersWord_IsNoOutfit()
        {
            Assert.IsTrue(RavenNest.BusinessLogic.Game.PlayerManager.IsDaggersWord("daggers"));
            Assert.IsTrue(RavenNest.BusinessLogic.Game.PlayerManager.IsDaggersWord(" Dagger "));
            Assert.IsFalse(RavenNest.BusinessLogic.Game.PlayerManager.IsDaggersWord("rogue"));
            Assert.IsFalse(RavenNest.BusinessLogic.Game.PlayerManager.IsDaggersWord(null));
            Assert.IsNull(GearOutfit.Parse("daggers"));
        }
    }
}
