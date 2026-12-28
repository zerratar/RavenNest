using Microsoft.VisualStudio.TestTools.UnitTesting;
using RavenNest.BusinessLogic.Game;

namespace RavenNest.UnitTests
{
    /// <summary>Boat names in the look's recipe (BoatLooks), and what stays soulbound after disenchanting.</summary>
    [TestClass]
    public class BoatNameTests
    {
        [TestMethod]
        public void Name_SurvivesARoundTrip_AndALookChange()
        {
            var tag = BoatLooks.Format("Sloop", BoatLooks.Parse("Sloop", null), "Salty Goose");
            Assert.AreEqual("Salty Goose", BoatLooks.NameOf(tag));
            var look = BoatLooks.Parse("Sloop", tag);
            look["sails"] = 7;
            var changed = BoatLooks.Format("Sloop", look, BoatLooks.NameOf(tag));
            Assert.AreEqual("Salty Goose", BoatLooks.NameOf(changed));
            Assert.AreEqual(7, BoatLooks.Parse("Sloop", changed)["sails"]);
        }

        [TestMethod]
        public void NoName_LeavesTheRecipeAsItWas()
        {
            var tag = BoatLooks.Format("Rowboat", BoatLooks.Parse("Rowboat", null));
            Assert.AreEqual("look:1;flag=0", tag);
            Assert.IsNull(BoatLooks.NameOf(tag));
            Assert.IsNull(BoatLooks.NameOf(null));
        }

        [TestMethod]
        [DataRow("  Salty   Goose ", "Salty Goose")]
        [DataRow("x;hull=2;name=y", "xhull2namey")]
        [DataRow("evil.com/abc", "evilcomabc")]
        [DataRow("!kill Bob", "kill Bob")]
        [DataRow("Queen Anne's Revenge", "Queen Anne's Revenge")]
        [DataRow("12345678901234567890123456789", "123456789012345678901234")]
        [DataRow("---", null)]
        [DataRow("", null)]
        [DataRow(null, null)]
        public void CleanName_KeepsWhatCanBeSaid(string name, string expected) => Assert.AreEqual(expected, BoatLooks.CleanName(name));

        [TestMethod]
        public void StaysSoulbound_OnlyWhatIsBoundByItself()
        {
            Assert.IsFalse(EnchantmentManager.StaysSoulbound(new DataModels.Item { Name = "Rune Platebody" }));
            Assert.IsTrue(EnchantmentManager.StaysSoulbound(new DataModels.Item { Name = "Anything", Soulbound = true }));
            Assert.IsTrue(EnchantmentManager.StaysSoulbound(new DataModels.Item { Name = "Oolongs Jade Charm" }));
            Assert.IsTrue(EnchantmentManager.StaysSoulbound(new DataModels.Item { Name = "Golden Axe" }));
        }
    }
}
