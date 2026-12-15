using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace RavenNest.Combat.Tests
{
    /// <summary>The tower boss rush (the game's docs/tower-rush-and-auto-design.md): its order, its range and its pace.</summary>
    public class TowerRushTests
    {
        private static Func<int, int> AllBack(int highestBeaten) => s => s >= 1 && s <= highestBeaten ? 0 : -1;

        [Fact]
        public void TheDefaultRangeStartsWhereTheLegendariesStartOnceTheStreamGotThere()
        {
            Assert.Equal(Tower.StepOf(3, 1), Legendary.TowerStep);
            Assert.Equal(Legendary.TowerStep, TowerRush.DefaultFrom(Tower.TopFloor));
            Assert.Equal(Legendary.TowerStep, TowerRush.DefaultFrom(Legendary.TowerStep));
            Assert.Equal(1, TowerRush.DefaultFrom(Legendary.TowerStep - 1));
            Assert.Equal(1, TowerRush.DefaultFrom(3));
        }

        [Fact]
        public void BossesComeInOrderAndDoneOnesAreLeftOut()
        {
            var done = new HashSet<int>();
            var order = new List<int>();
            var cursor = 5;
            for (var i = 0; i < 20; i++)
            {
                var next = TowerRush.Next(5, 12, cursor, done, AllBack(30));
                if (next == 0) break;
                order.Add(next);
                done.Add(next);
                cursor = next + 1;
            }
            Assert.Equal(Enumerable.Range(5, 8).ToList(), order);
        }

        [Fact]
        public void AwayBossesAreSkippedAndSweptUpOnceTheyAreBack()
        {
            var away = new HashSet<int> { 7, 9 };
            Func<int, int> backIn = s => away.Contains(s) ? 600 : 0;
            var done = new HashSet<int>();
            Assert.Equal(new[] { 7, 9 }, TowerRush.Away(5, 10, backIn));
            Assert.Equal(new[] { 5, 6, 8, 10 }, TowerRush.Back(5, 10, backIn));

            var order = new List<int>();
            var cursor = 5;
            void Run()
            {
                for (var i = 0; i < 20; i++)
                {
                    var next = TowerRush.Next(5, 10, cursor, done, backIn);
                    if (next == 0) return;
                    order.Add(next);
                    done.Add(next);
                    cursor = next + 1;
                }
            }
            // a scroll is read when the rush reached 8: 7 comes back and is fought in the sweep after 10
            for (var i = 0; i < 3; i++)
            {
                var next = TowerRush.Next(5, 10, cursor, done, backIn);
                order.Add(next);
                done.Add(next);
                cursor = next + 1;
            }
            Assert.Equal(new[] { 5, 6, 8 }, order);
            away.Remove(7);
            Run();
            Assert.Equal(new[] { 5, 6, 8, 10, 7 }, order);
            // 9 never came back: the rush is over
            Assert.Equal(0, TowerRush.Next(5, 10, cursor, done, backIn));
        }

        [Fact]
        public void NothingBackSaysTheBossBackSoonest()
        {
            Func<int, int> backIn = s => s == 3 ? 900 : s == 4 ? 300 : s == 5 ? 1200 : -1;
            Assert.Equal(0, TowerRush.Next(1, 10, 1, new HashSet<int>(), backIn));
            Assert.Equal(4, TowerRush.NextBack(1, 10, backIn, out var seconds));
            Assert.Equal(300, seconds);
            Assert.Equal(0, TowerRush.NextBack(6, 10, backIn, out _));
        }

        [Fact]
        public void ChatRangesTurnIntoSteps()
        {
            var top = Tower.TopFloor;
            Assert.True(TowerRush.TryParseRange("", top, out var from, out var to));
            Assert.Equal((Legendary.TowerStep, top), (from, to));
            Assert.True(TowerRush.TryParseRange("all", top, out from, out to));
            Assert.Equal((1, top), (from, to));
            // a number alone is a floor (the owner's call A10)
            Assert.True(TowerRush.TryParseRange("4", top, out from, out to));
            Assert.Equal((Tower.FirstStep(4), Tower.LastStep(4)), (from, to));
            Assert.True(TowerRush.TryParseRange("floor 2", top, out from, out to));
            Assert.Equal((Tower.FirstStep(2), Tower.LastStep(2)), (from, to));
            Assert.True(TowerRush.TryParseRange("3-1", top, out from, out to));
            Assert.Equal((Tower.StepOf(3, 1), top), (from, to));
            Assert.True(TowerRush.TryParseRange("3-1 4-10", top, out from, out to));
            Assert.Equal((Tower.StepOf(3, 1), Tower.StepOf(4, 10)), (from, to));
            Assert.True(TowerRush.TryParseRange("4-10 to 3-1", top, out from, out to));
            Assert.Equal((Tower.StepOf(3, 1), Tower.StepOf(4, 10)), (from, to));
            Assert.True(TowerRush.TryParseRange("2 3", top, out from, out to));
            Assert.Equal((Tower.FirstStep(2), Tower.LastStep(3)), (from, to));
            // two numbers going down are a part: "3 1" is 3-1 on (it was floors 1 to 3)
            Assert.True(TowerRush.TryParseRange("3 1", top, out from, out to));
            Assert.Equal((Tower.StepOf(3, 1), top), (from, to));
        }

        [Fact]
        public void RangesStopAtTheHighestBeatenPartAndRefuseNonsense()
        {
            // the stream beat up to 2-4: floor 2 is its parts so far, the default starts at 1-1
            var highest = Tower.StepOf(2, 4);
            Assert.True(TowerRush.TryParseRange("2", highest, out var from, out var to));
            Assert.Equal((Tower.FirstStep(2), highest), (from, to));
            Assert.True(TowerRush.TryParseRange("", highest, out from, out to));
            Assert.Equal((1, highest), (from, to));
            Assert.False(TowerRush.TryParseRange("3", highest, out _, out _));
            Assert.False(TowerRush.TryParseRange("dragons", highest, out _, out _));
            Assert.False(TowerRush.TryParseRange("9-99", highest, out _, out _));
            Assert.False(TowerRush.TryParseRange("1-1 1-2 1-3", highest, out _, out _));
            Assert.False(TowerRush.TryParseRange("", 0, out _, out _));
        }

        [Fact]
        public void AFortyBossRushIsSaidToTakeAboutAnHourAndAHalf()
        {
            // 3-1 to 6-10: four floors of ten parts, four of them floor bosses
            var steps = Enumerable.Range(Tower.StepOf(3, 1), 40).ToList();
            Assert.Equal(4, steps.Count(Tower.IsFloorBoss));
            var low = TowerRush.EstimateMinutes(steps);
            Assert.Equal(84, low);
            var high = TowerRush.EstimateMaxMinutes(low);
            Assert.InRange(high, 95, 105);
        }

        [Fact]
        public void TwoWinsOfARushAreNeverCloserThanTheServerAllows()
        {
            // the shortest a next win can come: the break, then the countdown, then a fight of no time at all
            foreach (var fall in new[] { 3.2, 6.5 })
            {
                var won = 1000.0;
                var countdownFrom = Math.Max(won + TowerRush.BreakAfter(fall), TowerRush.CountdownNotBefore(won));
                var nextWin = countdownFrom + TowerRush.CountdownSeconds;
                Assert.True(nextWin - won >= TowerRush.MinWinGapSeconds);
                Assert.True(TowerRush.MinWinGapSeconds > 30);
            }
            Assert.Equal(TowerRush.BreakSeconds, TowerRush.BreakAfter(3.2));
            Assert.Equal(TowerRush.BreakSeconds, TowerRush.BreakAfter(6.5));
            Assert.Equal(13.5, TowerRush.BreakAfter(12));
        }

        [Fact]
        public void ARushLengthReadsAsHoursMinutesAndSeconds()
        {
            Assert.Equal("1:24:10", TowerRush.Duration(5050));
            Assert.Equal("42:05", TowerRush.Duration(2525));
            Assert.Equal("0:09", TowerRush.Duration(9));
        }
    }
}
