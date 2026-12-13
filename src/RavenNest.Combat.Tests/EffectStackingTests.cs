using RavenNest.Combat;
using Xunit;
using static RavenNest.Combat.EffectStacking;

namespace RavenNest.Combat.Tests
{
    public class EffectStackingTests
    {
        [Fact]
        public void FirstUseIsTheItemsOwnDuration()
        {
            Assert.Equal(Outcome.Fresh, Apply(0, 900, 0, 5, false, out var t));
            Assert.Equal(900, t);
        }

        [Fact]
        public void SameStrengthAddsThreeQuarters()
        {
            Assert.Equal(Outcome.Extended, Apply(600, 900, 5, 5, false, out var t));
            Assert.Equal(600 + 675, t);
        }

        [Fact]
        public void FerryScrollsReachAboutTwoHours()
        {
            // 15 min, then +11m 15s a scroll: 5 scrolls are an hour, 10 are 1h 56m 15s, the 11th is kept
            double left = 0;
            for (var i = 0; i < 10; ++i)
            {
                var o = Apply(left, 900, 5, 5, false, out left);
                Assert.True(Changes(o));
            }
            Assert.Equal(900 + 9 * 675, left);
            Assert.Equal(Outcome.Full, Apply(left, 900, 5, 5, false, out var after));
            Assert.Equal(left, after);
        }

        [Fact]
        public void FiveFerryScrollsAreAnHour()
        {
            double left = 0;
            for (var i = 0; i < 5; ++i) Apply(left, 900, 5, 5, false, out left);
            Assert.Equal(3600, left);
        }

        [Fact]
        public void AnExactFitAtTheCapIsAllowed()
        {
            Assert.Equal(Outcome.Extended, Apply(MaxSeconds - 450, 600, 1, 1, false, out var t));
            Assert.Equal(MaxSeconds, t);
            Assert.Equal(Outcome.Full, Apply(MaxSeconds - 449, 600, 1, 1, false, out _));
        }

        [Fact]
        public void AStrongerItemReplacesAtItsOwnDuration()
        {
            Assert.Equal(Outcome.Upgraded, Apply(100, 600, 0.2, 0.4, false, out var t));
            Assert.Equal(600, t);
        }

        [Fact]
        public void AWeakerItemWaitsForTheConfirmation()
        {
            Assert.Equal(Outcome.Weaker, Apply(500, 120, 0.4, 0.2, false, out var t));
            Assert.Equal(500, t);
            Assert.False(Changes(Outcome.Weaker));
            Assert.Equal(Outcome.Replaced, Apply(500, 120, 0.4, 0.2, true, out t));
            Assert.Equal(120, t);
            Assert.True(Changes(Outcome.Replaced));
        }

        [Fact]
        public void UsesUntilFullCountsTheRoom()
        {
            Assert.Equal(10, UsesUntilFull(0, 900));
            Assert.Equal(0, UsesUntilFull(900 + 9 * 675, 900));
        }

        [Fact]
        public void TheUseArgumentRoundTrips()
        {
            Assert.True(ParseUseArg(UseArg(830.4, true), out var s, out var r));
            Assert.Equal(830, s);
            Assert.True(r);
            Assert.True(ParseUseArg(UseArg(0, false), out s, out r));
            Assert.Equal(0, s);
            Assert.False(r);
            Assert.False(ParseUseArg("Kyo", out s, out r));
            Assert.False(ParseUseArg(null, out s, out r));
            Assert.False(ParseUseArg("ferry=60;replace", out s, out r)); // not from a game that words kept items
            Assert.Equal(0, s);
            Assert.False(r);
            ParseUseArg("stack;ferry=999999", out s, out _);
            Assert.Equal(MaxSeconds, s);
        }
    }
}
