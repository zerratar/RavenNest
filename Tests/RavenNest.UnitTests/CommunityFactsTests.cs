using System;
using System.IO;
using System.Linq;
using System.Net;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RavenNest.Blazor.Services.Knowledge;

namespace RavenNest.UnitTests
{
    /// <summary>
    ///     The community bot's way in to the fact store: who is let in (CommunityGuard), and what
    ///     the store does with what the bot sends (proposals stay proposals, gaps are kept).
    /// </summary>
    [TestClass]
    public class CommunityFactsTests
    {
        private const string Key = "a-test-key-that-is-long-enough";

        private static readonly IPAddress Loopback = IPAddress.Loopback;
        private static readonly IPAddress Lan = IPAddress.Parse("192.168.1.20");

        private string folder;

        [TestInitialize]
        public void Init()
        {
            folder = Path.Combine(Path.GetTempPath(), "ravennest-fact-tests", Guid.NewGuid().ToString("N"));
        }

        [TestCleanup]
        public void Cleanup()
        {
            try { Directory.Delete(folder, true); } catch { }
        }

        private FactService Store() => new FactService(null, folder);

        // ---- the guard -------------------------------------------------------------------------

        [TestMethod]
        public void Guard_NoKeyConfigured_IsNotConfigured_WhateverIsSent()
        {
            Assert.AreEqual(CommunityGuardResult.NotConfigured, CommunityGuard.Check(null, Loopback, Key, false));
            Assert.AreEqual(CommunityGuardResult.NotConfigured,
                CommunityGuard.Check(new CommunitySettings(), Loopback, "", false));
            Assert.AreEqual(CommunityGuardResult.NotConfigured,
                CommunityGuard.Check(new CommunitySettings { Key = "   " }, Loopback, "   ", false));
        }

        [TestMethod]
        public void Guard_ShortKey_CountsAsNoKey()
        {
            var settings = new CommunitySettings { Key = "short" };
            Assert.AreEqual(CommunityGuardResult.NotConfigured, CommunityGuard.Check(settings, Loopback, "short", false));
        }

        [TestMethod]
        public void Guard_Loopback_WithTheKey_IsAllowed()
        {
            var settings = new CommunitySettings { Key = Key };
            Assert.AreEqual(CommunityGuardResult.Allowed, CommunityGuard.Check(settings, Loopback, Key, false));
            Assert.AreEqual(CommunityGuardResult.Allowed, CommunityGuard.Check(settings, IPAddress.IPv6Loopback, Key, false));
            Assert.AreEqual(CommunityGuardResult.Allowed,
                CommunityGuard.Check(settings, IPAddress.Parse("::ffff:127.0.0.1"), Key, false));
        }

        [TestMethod]
        public void Guard_MissingOrWrongKey_IsRefused()
        {
            var settings = new CommunitySettings { Key = Key };
            Assert.AreEqual(CommunityGuardResult.KeyRefused, CommunityGuard.Check(settings, Loopback, null, false));
            Assert.AreEqual(CommunityGuardResult.KeyRefused, CommunityGuard.Check(settings, Loopback, "", false));
            Assert.AreEqual(CommunityGuardResult.KeyRefused, CommunityGuard.Check(settings, Loopback, Key + "x", false));
            Assert.AreEqual(CommunityGuardResult.KeyRefused, CommunityGuard.Check(settings, Loopback, Key.ToUpperInvariant(), false));
        }

        [TestMethod]
        public void Guard_OtherAddress_IsRefused_EvenWithTheKey()
        {
            var settings = new CommunitySettings { Key = Key };
            Assert.AreEqual(CommunityGuardResult.AddressRefused, CommunityGuard.Check(settings, Lan, Key, false));
            Assert.AreEqual(CommunityGuardResult.AddressRefused, CommunityGuard.Check(settings, null, Key, false));
        }

        [TestMethod]
        public void Guard_ConfiguredAddress_IsAllowed_AndOnlyThatOne()
        {
            var settings = new CommunitySettings
            {
                Key = Key,
                AllowedAddresses = new[] { " 192.168.1.20 ", "not an address", "" }
            };

            Assert.AreEqual(CommunityGuardResult.Allowed, CommunityGuard.Check(settings, Lan, Key, false));
            Assert.AreEqual(CommunityGuardResult.Allowed,
                CommunityGuard.Check(settings, IPAddress.Parse("::ffff:192.168.1.20"), Key, false));
            Assert.AreEqual(CommunityGuardResult.AddressRefused,
                CommunityGuard.Check(settings, IPAddress.Parse("192.168.1.21"), Key, false));
            Assert.AreEqual(CommunityGuardResult.KeyRefused, CommunityGuard.Check(settings, Lan, "wrong", false));
        }

        [TestMethod]
        public void Guard_ForwardedRequest_IsRefused_EvenFromLoopbackWithTheKey()
        {
            // A proxy on the same machine makes every visitor look local. The bot calls directly.
            var settings = new CommunitySettings { Key = Key };
            Assert.AreEqual(CommunityGuardResult.AddressRefused, CommunityGuard.Check(settings, Loopback, Key, true));
        }

        // ---- proposals and gaps ----------------------------------------------------------------

        [TestMethod]
        public void Propose_IsProposed_AndInvisibleToSearch()
        {
            var store = Store();

            var fact = store.Propose(
                "Why does my character stop training after a raid?",
                "It goes back to what it was training once the raid ends.",
                new[] { "raids", "training" },
                FactOrigin.Discord, "discord", "solved ticket, names removed", null, "the community bot");

            Assert.AreEqual(FactStatus.Proposed, fact.Status);
            Assert.AreEqual(FactOrigin.Discord, fact.Origin);
            Assert.AreNotEqual(Guid.Empty, fact.Id);

            Assert.AreEqual(1, store.GetByStatus(FactStatus.Proposed).Count);
            Assert.AreEqual(0, store.Search("character stop training after raid",
                new FactSearchOptions { RecordGaps = false }).Hits.Count);

            // Accepted by an administrator, and only then, it can be found.
            Assert.IsTrue(store.Accept(fact.Id, "an admin"));
            Assert.AreEqual(fact.Id, store.Search("character stop training after raid",
                new FactSearchOptions { RecordGaps = false }).Hits.First().Fact.Id);
        }

        [TestMethod]
        public void Propose_TheSameTwice_IsOneProposal()
        {
            var store = Store();

            var first = store.Propose("A title", "A body", null, FactOrigin.Discord, "discord", null, null, "the community bot");
            var second = store.Propose(" a TITLE ", "A body", null, FactOrigin.Discord, "discord", null, null, "the community bot");

            Assert.AreEqual(first.Id, second.Id);
            Assert.AreEqual(1, store.CountProposed(FactOrigin.Discord));
            Assert.AreEqual(0, store.CountProposed(FactOrigin.Site));
        }

        [TestMethod]
        public void Posted_IsPublished_AndFoundBySearch()
        {
            var store = Store();

            var fact = store.AddPosted(
                "What is the chance of a Legendary from an S-rank break?",
                "One in two hundred, a little better after each miss.",
                null, "discord", "found in the code by investigation 7", null, "the owner, by posting it on Discord");

            Assert.AreEqual(FactStatus.Published, fact.Status);
            Assert.AreEqual("the owner, by posting it on Discord", fact.AcceptedBy);
            Assert.AreEqual(fact.Id, store.Search("chance legendary S-rank break",
                new FactSearchOptions { RecordGaps = false }).Hits.First().Fact.Id);
            Assert.AreEqual(1, store.CountPostedSince(DateTime.UtcNow.AddDays(-1), "the owner, by posting it on Discord"));
        }

        [TestMethod]
        public void Posted_AcceptsTheSameProposal_AndIsNotPublishedTwice()
        {
            var store = Store();
            var proposed = store.Propose("A title", "A body", null, FactOrigin.Discord, "discord", null, null, "the community bot");

            var posted = store.AddPosted("A title", "A body", null, "discord", null, null, "the owner");
            var again = store.AddPosted("a title", "A body", null, "discord", null, null, "the owner");

            Assert.AreEqual(proposed.Id, posted.Id);
            Assert.AreEqual(posted.Id, again.Id);
            Assert.AreEqual(FactStatus.Published, store.Get(proposed.Id).Status);
            Assert.AreEqual(0, store.CountProposed(FactOrigin.Discord));
        }

        [TestMethod]
        public void Proposals_SurviveAReload()
        {
            var fact = Store().Propose("A title", "A body", new[] { "tag" }, FactOrigin.Discord, "ticket", "a note", "https://example.com/x", "the community bot");

            var loaded = Store().Get(fact.Id);

            Assert.IsNotNull(loaded);
            Assert.AreEqual(FactStatus.Proposed, loaded.Status);
            Assert.AreEqual(FactOrigin.Discord, loaded.Origin);
            Assert.AreEqual("ticket", loaded.OriginLabel);
            Assert.AreEqual("a note", loaded.Context);
            Assert.AreEqual("https://example.com/x", loaded.SourceUrl);
        }

        [TestMethod]
        public void RecordGap_KeepsTheQuestion_AndCountsARepeat()
        {
            var store = Store();

            store.RecordGap("can pets fight in the tower", "discord", "searched pets, tower");
            store.RecordGap("Can pets fight in the tower", "discord", null);

            var gaps = store.GetMisses();
            Assert.AreEqual(1, gaps.Count);
            Assert.AreEqual(2, gaps[0].Times);
            Assert.AreEqual("discord", gaps[0].Origin);
            Assert.AreEqual("searched pets, tower", gaps[0].Note);
            Assert.AreEqual(1, store.GetCounts().Gaps);
        }

        [TestMethod]
        public void Counts_SayWhatIsThere()
        {
            var store = Store();

            store.Save(new Fact { Title = "One", Body = "Body", Source = FactSource.Admin, Status = FactStatus.Published });
            store.Save(new Fact { Title = "Two", Body = "Body", Source = FactSource.Admin, Status = FactStatus.Retired });
            store.Propose("Three", "Body", null, FactOrigin.Discord, "discord", null, null, "the community bot");

            var counts = store.GetCounts();

            Assert.AreEqual(3, counts.Total);
            Assert.AreEqual(1, counts.Published);
            Assert.AreEqual(1, counts.Proposed);
            Assert.AreEqual(1, counts.Retired);
            Assert.AreEqual(1, counts.PublishedBySource["Admin"]);
            Assert.IsNull(counts.LastRefreshUtc);
        }

        // ---- visibility ------------------------------------------------------------------------

        [TestMethod]
        public void Search_NeverReturnsInternal_AndSpoilersOnlyWhenAsked()
        {
            var store = Store();

            store.Save(new Fact { Title = "Moonblossom boss weakness", Body = "Fire.", Status = FactStatus.Published, Visibility = FactVisibility.Spoiler });
            store.Save(new Fact { Title = "Moonblossom drop rates", Body = "Internal numbers.", Status = FactStatus.Published, Visibility = FactVisibility.Internal });
            store.Save(new Fact { Title = "Moonblossom Keep", Body = "The sixth floor of the tower.", Status = FactStatus.Published });

            var plain = store.Search("moonblossom", new FactSearchOptions { RecordGaps = false });
            Assert.AreEqual(1, plain.Hits.Count);
            Assert.AreEqual("Moonblossom Keep", plain.Hits[0].Fact.Title);

            var spoilers = store.Search("moonblossom", new FactSearchOptions { RecordGaps = false, IncludeSpoilers = true });
            Assert.AreEqual(2, spoilers.Hits.Count);
            Assert.IsFalse(spoilers.Hits.Any(x => x.Fact.Visibility == FactVisibility.Internal));
        }
    }
}
