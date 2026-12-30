using Microsoft.VisualStudio.TestTools.UnitTesting;
using RavenNest.BusinessLogic.Game;
using RavenNest.Models;

namespace RavenNest.UnitTests
{
    [TestClass]
    public class ClanRankTests
    {
        private static readonly ClanRole[] roles =
        {
            new ClanRole { Name = "Officer", Level = 3 },
            new ClanRole { Name = "Inactive", Level = 0 },
            new ClanRole { Name = "Recruit", Level = 1 },
            new ClanRole { Name = "Member", Level = 2 },
        };

        [TestMethod]
        public void Promote_IsOneRankUp()
        {
            Assert.AreEqual("Member", ClanManager.NextRank(roles, 1, true).Name);
            Assert.AreEqual("Officer", ClanManager.NextRank(roles, 2, true).Name);
            Assert.IsNull(ClanManager.NextRank(roles, 3, true));
        }

        [TestMethod]
        public void Demote_IsOneRankDown_NeverToInactive()
        {
            Assert.AreEqual("Member", ClanManager.NextRank(roles, 3, false).Name);
            Assert.AreEqual("Recruit", ClanManager.NextRank(roles, 2, false).Name);
            Assert.IsNull(ClanManager.NextRank(roles, 1, false));
        }
    }
}
