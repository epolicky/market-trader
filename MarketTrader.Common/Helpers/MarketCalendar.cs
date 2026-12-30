namespace MarketTrader.Common.Helpers
{
    /// <summary>
    /// Works out the regular NYSE holidays and early-close days by rule, so no yearly list is needed.
    /// Unscheduled closures are not covered.
    /// </summary>
    public static class MarketCalendar
    {
        // Five minutes before the close, in Central time (3:00 PM normally, noon on early-close days).
        private static readonly TimeSpan RegularStopTime = new(14, 55, 0);
        private static readonly TimeSpan EarlyStopTime = new(11, 55, 0);

        public static bool IsMarketHoliday(DateTime date) => GetHolidays(date.Year).Contains(date.Date);

        /// <summary>
        /// The day after Thanksgiving, plus July 3 and December 24 when they are trading days.
        /// </summary>
        public static bool IsEarlyClose(DateTime date)
        {
            var day = date.Date;
            var isCandidate = day == NthWeekday(day.Year, 11, DayOfWeek.Thursday, 4).AddDays(1) ||
                              day is { Month: 7, Day: 3 } or { Month: 12, Day: 24 };

            return isCandidate &&
                   day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) &&
                   !IsMarketHoliday(day);
        }

        public static TimeSpan GetStopTime(DateTime date) => IsEarlyClose(date) ? EarlyStopTime : RegularStopTime;

        public static IReadOnlyList<DateTime> GetHolidays(int year)
        {
            var holidays = new List<DateTime>
            {
                NthWeekday(year, 1, DayOfWeek.Monday, 3),    // Martin Luther King, Jr. Day
                NthWeekday(year, 2, DayOfWeek.Monday, 3),    // Washington's Birthday
                EasterSunday(year).AddDays(-2),              // Good Friday
                LastMonday(year, 5),                         // Memorial Day
                Observed(new DateTime(year, 6, 19)),         // Juneteenth
                Observed(new DateTime(year, 7, 4)),          // Independence Day
                NthWeekday(year, 9, DayOfWeek.Monday, 1),    // Labor Day
                NthWeekday(year, 11, DayOfWeek.Thursday, 4), // Thanksgiving Day
                Observed(new DateTime(year, 12, 25))         // Christmas Day
            };

            // The market stays open on the Friday before a Saturday New Year's Day.
            var newYearsDay = new DateTime(year, 1, 1);
            if (newYearsDay.DayOfWeek != DayOfWeek.Saturday)
                holidays.Add(Observed(newYearsDay));

            holidays.Sort();
            return holidays;
        }

        private static DateTime Observed(DateTime holiday) => holiday.DayOfWeek switch
        {
            DayOfWeek.Saturday => holiday.AddDays(-1),
            DayOfWeek.Sunday => holiday.AddDays(1),
            _ => holiday
        };

        private static DateTime NthWeekday(int year, int month, DayOfWeek dayOfWeek, int occurrence)
        {
            var first = new DateTime(year, month, 1);
            var offset = ((int)dayOfWeek - (int)first.DayOfWeek + 7) % 7;
            return first.AddDays(offset + 7 * (occurrence - 1));
        }

        private static DateTime LastMonday(int year, int month)
        {
            var last = new DateTime(year, month, DateTime.DaysInMonth(year, month));
            return last.AddDays(-(((int)last.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7));
        }

        // Anonymous Gregorian algorithm
        private static DateTime EasterSunday(int year)
        {
            var a = year % 19;
            var b = year / 100;
            var c = year % 100;
            var d = b / 4;
            var e = b % 4;
            var f = (b + 8) / 25;
            var g = (b - f + 1) / 3;
            var h = (19 * a + b - d - g + 15) % 30;
            var i = c / 4;
            var k = c % 4;
            var l = (32 + 2 * e + 2 * i - h - k) % 7;
            var m = (a + 11 * h + 22 * l) / 451;
            var month = (h + l - 7 * m + 114) / 31;
            var day = (h + l - 7 * m + 114) % 31 + 1;
            return new DateTime(year, month, day);
        }
    }
}
