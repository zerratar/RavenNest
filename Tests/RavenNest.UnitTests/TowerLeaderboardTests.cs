using Microsoft.VisualStudio.TestTools.UnitTesting;
using RavenNest.BusinessLogic.Game;
using RavenNest.DataModels;
using System;
using System.Linq;

namespace RavenNest.UnitTests
{
    [TestClass]
    public class TowerLeaderboardTests
    {
        private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid();

        private static TowerClear Clear(Guid stream, int step, int hour, bool repeat = false) => new TowerClear
        {
            Id = Guid.NewGuid(), UserId = stream, Floor = step, Cleared = new DateTime(2026, 12, 16, hour, 0, 0, DateTimeKind.Utc), Repeat = repeat ? true : (bool?)null,
        };

        [TestMethod]
        public void RepeatKillsDoNotChangeAStreamsPlace()
        {
            // the clears come in any order: here A's repeat kills before its first clear
            var ranked = TowerManager.HighestClears(new[]
            {
                Clear(A, 70, 12, true), Clear(A, 70, 5, true), Clear(B, 70, 2), Clear(A, 70, 1), Clear(C, 69, 0), Clear(A, 69, 0), Clear(C, 60, 13, true),
            }).ToList();

            CollectionAssert.AreEqual(new[] { A, B, C }, ranked.Select(x => x.UserId).ToList());
            CollectionAssert.AreEqual(new[] { 1, 2, 0 }, ranked.Select(x => x.Cleared.Hour).ToList());
        }
    }
}
