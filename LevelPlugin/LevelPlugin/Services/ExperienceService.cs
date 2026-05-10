using System;
using SeeNoEvilLevelPlugin.Models;

namespace SeeNoEvilLevelPlugin.Services
{
    public static class ExperienceService
    {
        public const int MaxLevel = 100;

        public static int GetRequiredXpForLevel(int level)
        {
            int normalizedLevel = Clamp(level, 1, MaxLevel - 1);
            double requiredXp = (0.28d * normalizedLevel * normalizedLevel) + (14.8d * normalizedLevel) + 135d;
            return (int)Math.Round(requiredXp, MidpointRounding.AwayFromZero);
        }

        public static int GetDisplayRequiredXp(int level)
        {
            return level >= MaxLevel ? GetRequiredXpForLevel(MaxLevel - 1) : GetRequiredXpForLevel(level);
        }

        public static double GetProgressPercent(int level, int currentLevelXp)
        {
            if (level >= MaxLevel)
            {
                return 100d;
            }

            int requiredXp = GetRequiredXpForLevel(level);
            if (requiredXp <= 0)
            {
                return 100d;
            }

            double percent = (currentLevelXp / (double)requiredXp) * 100d;
            return Math.Round(percent, 1, MidpointRounding.AwayFromZero);
        }

        public static void AddExperience(PersistentPlayerStats stats, int amount)
        {
            if (stats == null || amount <= 0)
            {
                return;
            }

            if (stats.Level >= MaxLevel)
            {
                stats.Level = MaxLevel;
                stats.CurrentLevelXp = GetDisplayRequiredXp(MaxLevel);
                return;
            }

            int remainingAmount = amount;

            while (remainingAmount > 0 && stats.Level < MaxLevel)
            {
                int requiredXp = GetRequiredXpForLevel(stats.Level);
                int missingXp = requiredXp - stats.CurrentLevelXp;

                if (remainingAmount < missingXp)
                {
                    stats.CurrentLevelXp += remainingAmount;
                    remainingAmount = 0;
                    break;
                }

                remainingAmount -= missingXp;
                stats.Level++;

                if (stats.Level >= MaxLevel)
                {
                    stats.Level = MaxLevel;
                    stats.CurrentLevelXp = GetDisplayRequiredXp(MaxLevel);
                    remainingAmount = 0;
                    break;
                }

                stats.CurrentLevelXp = 0;
            }
        }

        private static int Clamp(int value, int minimum, int maximum)
        {
            if (value < minimum)
            {
                return minimum;
            }

            return value > maximum ? maximum : value;
        }
    }
}
