using MarketTrader.Common.Helpers;
using NUnit.Framework;

namespace MarketTrader.Tests;

public class MarketCalendarTests
{
    // Published NYSE holidays. 2027 has several on moved days; 2028 has no New Year's closure because January 1 is a Saturday.
    [TestCase(2026, "01-01 01-19 02-16 04-03 05-25 06-19 07-03 09-07 11-26 12-25")]
    [TestCase(2027, "01-01 01-18 02-15 03-26 05-31 06-18 07-05 09-06 11-25 12-24")]
    [TestCase(2028, "01-17 02-21 04-14 05-29 06-19 07-04 09-04 11-23 12-25")]
    public void Holidays_match_the_exchange(int year, string expected)
    {
        var holidays = MarketCalendar.GetHolidays(year).Select(x => x.ToString("MM-dd"));

        Assert.That(string.Join(" ", holidays), Is.EqualTo(expected));
    }

    [TestCase(2025, "07-03 11-28 12-24")]
    [TestCase(2026, "11-27 12-24")] // July 3 is the holiday itself
    [TestCase(2027, "11-26")]       // July 3 is a Saturday and December 24 is the holiday
    [TestCase(2028, "07-03 11-24")] // December 24 is a Sunday
    public void Early_closes_match_the_exchange(int year, string expected)
    {
        var days = Enumerable.Range(0, DateTime.IsLeapYear(year) ? 366 : 365)
            .Select(x => new DateTime(year, 1, 1).AddDays(x))
            .Where(MarketCalendar.IsEarlyClose)
            .Select(x => x.ToString("MM-dd"));

        Assert.That(string.Join(" ", days), Is.EqualTo(expected));
    }

    [Test]
    public void Time_of_day_does_not_matter()
    {
        Assert.That(MarketCalendar.IsMarketHoliday(new DateTime(2026, 12, 25, 8, 0, 0)), Is.True);
        Assert.That(MarketCalendar.IsEarlyClose(new DateTime(2026, 12, 24, 8, 0, 0)), Is.True);
    }

    [Test]
    public void Stops_five_minutes_before_the_close()
    {
        Assert.That(MarketCalendar.GetStopTime(new DateTime(2026, 12, 15)), Is.EqualTo(new TimeSpan(14, 55, 0)));
        Assert.That(MarketCalendar.GetStopTime(new DateTime(2026, 12, 24)), Is.EqualTo(new TimeSpan(11, 55, 0)));
    }
}
