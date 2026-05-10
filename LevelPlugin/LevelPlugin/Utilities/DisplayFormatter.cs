using System;
using System.Globalization;

namespace SeeNoEvilLevelPlugin.Utilities
{
    public static class DisplayFormatter
    {
        public static string FormatDuration(long totalSeconds)
        {
            if (totalSeconds < 0)
            {
                totalSeconds = 0;
            }

            long hours = totalSeconds / 3600;
            long minutes = (totalSeconds % 3600) / 60;
            long seconds = totalSeconds % 60;

            return string.Format(
                CultureInfo.InvariantCulture,
                "{0}h {1}m {2}s",
                hours,
                minutes,
                seconds);
        }

        public static string FormatPercent(double value)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", value);
        }

        public static string FormatDamage(double value)
        {
            double rounded = Math.Round(value, 1, MidpointRounding.AwayFromZero);
            return rounded.ToString("0.#", CultureInfo.InvariantCulture);
        }
    }
}
