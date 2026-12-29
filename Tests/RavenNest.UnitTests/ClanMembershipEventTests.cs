using System;
using System.Linq;
using MessagePack;
using MessagePack.Resolvers;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RavenNest.Models;

namespace RavenNest.UnitTests
{
    /// <summary>The event as GameData.CreateSessionEvent writes it and the game's GameEventHandler reads it.</summary>
    [TestClass]
    public class ClanMembershipEventTests
    {
        private static ClanMembershipChanged Send(ClanMembershipChanged change)
            => MessagePackSerializer.Deserialize<ClanMembershipChanged>(
                MessagePackSerializer.Serialize(change, ContractlessStandardResolver.Options), ContractlessStandardResolver.Options);

        [TestMethod]
        public void Joining_CarriesTheClanAndTheRank()
        {
            var sent = new ClanMembershipChanged
            {
                CharacterId = Guid.NewGuid(),
                Clan = new Clan { Id = Guid.NewGuid(), OwnerUserId = Guid.NewGuid(), Owner = "someone", Name = "NerdJock", Level = 14, ClanSkills = new[] { new ClanSkill { Id = Guid.NewGuid(), Name = "Enchanting", Level = 7 } } },
                Role = new ClanRole { Id = Guid.NewGuid(), Name = "Officer", Level = 3, CapeStyle = 2, Joined = DateTime.UtcNow },
            };

            var got = Send(sent);
            Assert.AreEqual(sent.CharacterId, got.CharacterId);
            Assert.AreEqual(sent.Clan.Id, got.Clan.Id);
            Assert.AreEqual(sent.Clan.OwnerUserId, got.Clan.OwnerUserId);
            Assert.AreEqual("NerdJock", got.Clan.Name);
            Assert.AreEqual(7, got.Clan.ClanSkills.Single().Level);
            Assert.AreEqual(sent.Role.Id, got.Role.Id);
            Assert.AreEqual(2, got.Role.CapeStyle);
        }

        [TestMethod]
        public void Leaving_HasNoClan()
        {
            var got = Send(new ClanMembershipChanged { CharacterId = Guid.NewGuid() });
            Assert.IsNull(got.Clan);
            Assert.IsNull(got.Role);
        }
    }
}
