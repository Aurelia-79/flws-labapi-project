using System;
using System.Collections.Generic;
using System.Globalization;
using SeeNoEvilLevelPlugin.Configs;

namespace SeeNoEvilLevelPlugin.Utilities
{
    public static class GreetingResolver
    {
        public static string GetGreeting(IEnumerable<GreetingTimeRangeConfig> ranges, DateTime now)
        {
            TimeSpan current = now.TimeOfDay;

            foreach (GreetingTimeRangeConfig range in ranges)
            {
                if (string.IsNullOrWhiteSpace(range.Greeting) ||
                    !TryParse(range.Start, out TimeSpan start) ||
                    !TryParse(range.End, out TimeSpan end))
                {
                    continue;
                }

                if (Contains(current, start, end))
                {
                    return range.Greeting;
                }
            }

            return "你好";
        }

        private static bool TryParse(string value, out TimeSpan result)
        {
            return TimeSpan.TryParseExact(value, @"hh\:mm", CultureInfo.InvariantCulture, out result);
        }

        private static bool Contains(TimeSpan current, TimeSpan start, TimeSpan end)
        {
            if (start <= end)
            {
                return current >= start && current <= end;
            }

            return current >= start || current <= end;
        }
    }
}
