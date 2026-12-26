using System;
using RavenNest.Models;
using Xunit;

namespace RavenNest.Combat.Tests
{
    /// <summary>The birthday cake's calendar: one cake for every birthday the account has seen.</summary>
    public class BirthdayCalendarTests
    {
        private static int Cake(string day, DateTime made, DateTime today)
            => BirthdayCalendar.PartyToday(day, BirthdayCalendar.FirstYear(day, made), today);

        [Fact]
        public void CountsTheBirthdaysSinceTheAccountWasMade()
        {
            var made = new DateTime(2020, 8, 17);
            Assert.Equal(1, Cake("10-08", made, new DateTime(2020, 10, 8)));
            Assert.Equal(8, Cake("10-08", made, new DateTime(2027, 10, 8)));
            Assert.Equal(1, Cake("03-02", made, new DateTime(2021, 3, 2)));
            Assert.Equal(0, Cake("03-02", made, new DateTime(2020, 3, 2)));
            Assert.Equal(1, Cake("08-17", made, new DateTime(2020, 8, 17)));
        }

        [Fact]
        public void OnlyOnTheDay()
        {
            var made = new DateTime(2020, 8, 17);
            Assert.Equal(0, Cake("10-08", made, new DateTime(2027, 10, 7, 23, 59, 0)));
            Assert.Equal(8, Cake("10-08", made, new DateTime(2027, 10, 8, 23, 59, 0)));
            Assert.Equal(0, Cake("10-08", made, new DateTime(2027, 10, 9)));
        }

        [Fact]
        public void TheLeapDayIsHeldOnThe28thInOtherYears()
        {
            var made = new DateTime(2021, 2, 28);
            Assert.Equal(1, Cake("02-29", made, new DateTime(2021, 2, 28)));
            Assert.Equal(4, Cake("02-29", made, new DateTime(2024, 2, 29)));
            Assert.Equal(0, Cake("02-29", made, new DateTime(2024, 2, 28)));
        }

        [Fact]
        public void NothingForNoDay()
        {
            foreach (var day in new[] { null, "", "13-01", "02-30", "10/08", "1-8", "abcde", "00-10" })
            {
                Assert.False(BirthdayCalendar.TryDay(day, out _, out _));
                Assert.Equal(0, Cake(day, new DateTime(2020, 1, 1), new DateTime(2027, 10, 8)));
            }
        }
    }
}
