using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RavenNest.BusinessLogic.Game;
using RavenNest.DataModels;

namespace RavenNest.UnitTests
{
    /// <summary>What a boat or a pet may be called (NameFilter), and when a stream's game counts as there.</summary>
    [TestClass]
    public class NameFilterTests
    {
        [TestMethod]
        [DataRow("Salty Goose")]
        [DataRow("Queen Anne's Revenge")]
        [DataRow("Moby Dick")]
        [DataRow("Scunthorpe Express")]
        [DataRow("Maine Coon")]
        [DataRow("Raccoon")]
        [DataRow("Peacock")]
        [DataRow("Cockatoo")]
        [DataRow("Shiitake")]
        [DataRow("Pussycat")]
        [DataRow("Pussy Willow")]
        [DataRow("Bass Player")]
        [DataRow("Assassin")]
        [DataRow("Classy Lass")]
        [DataRow("Grape Soda")]
        [DataRow("Nigel of Niger")]
        [DataRow("Titanic")]
        [DataRow("Blue Tit")]
        [DataRow("Spicy Chinchilla")]
        [DataRow("Dickens")]
        [DataRow("Cucumber")]
        [DataRow("Pen Island")]
        [DataRow("Document 5")]
        [DataRow("Therapist")]
        [DataRow("Hell or High Water")]
        [DataRow("Damn Fine Boat")]
        [DataRow("S S Minnow")]
        [DataRow("USS Enterprise")]
        [DataRow("HMS Victory 2")]
        [DataRow("Smörgåsbord")]
        [DataRow("Ägir")]
        [DataRow("カモメ")]
        [DataRow("")]
        [DataRow(null)]
        public void FineNames_Pass(string name) => Assert.IsTrue(NameFilter.IsFine(name), name);

        // in rot13, as in the filter
        [TestMethod]
        [DataRow("fuvg")]
        [DataRow("Uby1 Fu1g")]
        [DataRow("Shpx Lbh")]
        [DataRow("Zbgurefuhpxre Shpxre")]
        [DataRow("fhhhpx zl shhhpxvat obng")]
        [DataRow("s h p x")]
        [DataRow("S-H-P-X guvf")]
        [DataRow("sh px")]
        [DataRow("sh px vg")]
        [DataRow("siipx")]
        [DataRow("fu!g")]
        [DataRow("n$$ubyr")]
        [DataRow("Ovt Pbpxf")]
        [DataRow("fbz ovgpurf")]
        [DataRow("shúpx")]
        [DataRow("Fphagubecr Phag")]
        public void Swearing_IsRefused(string rot13)
        {
            var name = new string(rot13.Select(c => c >= 'a' && c <= 'z' ? (char)('a' + (c - 'a' + 13) % 26) : c >= 'A' && c <= 'Z' ? (char)('A' + (c - 'A' + 13) % 26) : c).ToArray());
            Assert.IsFalse(NameFilter.IsFine(name), name);
        }

        [TestMethod]
        public void AGameThatOnlyRests_IsStillThere()
        {
            var now = DateTime.UtcNow;
            Assert.IsFalse(PlayerManager.IsGameThere(null, now));
            Assert.IsFalse(PlayerManager.IsGameThere(new SessionState(), now));
            Assert.IsTrue(PlayerManager.IsGameThere(new SessionState { LastConnected = now.AddSeconds(-2), LastExpRequest = now.AddMinutes(-20) }, now));
            Assert.IsTrue(PlayerManager.IsGameThere(new SessionState { LastExpRequest = now.AddSeconds(-30) }, now));
            Assert.IsFalse(PlayerManager.IsGameThere(new SessionState { LastConnected = now.AddMinutes(-3), LastExpRequest = now.AddMinutes(-3) }, now));
        }
    }
}
