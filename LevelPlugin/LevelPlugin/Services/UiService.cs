using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Text;
using HintServiceMeow.Core.Enum;
using HintServiceMeow.Core.Utilities;
using LabApi.Features.Wrappers;
using SeeNoEvilLevelPlugin.Configs;
using SeeNoEvilLevelPlugin.Models;
using SeeNoEvilLevelPlugin.Utilities;
using Hint = HintServiceMeow.Core.Models.Hints.Hint;

namespace SeeNoEvilLevelPlugin.Services
{
    public sealed class UiService
    {
        private const double FontScaleMultiplier = 1.05d;
        private const string SeeNoEvilColor = "#F70E0E";
        private const string HearNoEvilColor = "#73FFFA";
        private const string SeparatorColor = "#FFFFFF";
        private static readonly Regex PlaceholderRegex = new Regex(@"\{([a-zA-Z0-9_]+)\}", RegexOptions.Compiled);

        private readonly Plugin plugin;
        private readonly PlayerStatsService playerStatsService;
        private readonly SeeNoEvilLevelPluginConfig config;
        private readonly Dictionary<string, Hint> bottomHints = new Dictionary<string, Hint>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Hint> roundEndHints = new Dictionary<string, Hint>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> bottomHudCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> hiddenHudPlayers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public UiService(Plugin plugin, PlayerStatsService playerStatsService, SeeNoEvilLevelPluginConfig config)
        {
            this.plugin = plugin;
            this.playerStatsService = playerStatsService;
            this.config = config;
        }

        public void EnsureBottomHints(IEnumerable<Player> players)
        {
            foreach (Player player in players)
            {
                EnsureBottomHint(player);
            }
        }

        public void EnsureBottomHint(Player player)
        {
            if (!IsTrackablePlayer(player) || !IsHudVisible(player))
            {
                return;
            }

            PlayerDisplay display = PlayerDisplay.Get(player);
            if (bottomHints.TryGetValue(player.UserId, out Hint existingHint))
            {
                display.RemoveHint(existingHint);
            }

            Hint hint = CreateBottomHint(player);
            display.AddHint(hint);
            bottomHints[player.UserId] = hint;
        }

        public void RefreshPlayers(IEnumerable<Player> players)
        {
            foreach (Player player in players)
            {
                RefreshPlayer(player);
            }
        }

        public void RefreshPlayer(Player? player)
        {
            if (!IsTrackablePlayer(player))
            {
                return;
            }

            Player trackedPlayer = player!;
            if (!IsHudVisible(trackedPlayer))
            {
                return;
            }

            PlayerDisplay.Get(trackedPlayer).ForceUpdate(true);
        }

        public void ShowRoundEndSummaries(IEnumerable<Player> players, IReadOnlyDictionary<string, int> roundExperience)
        {
            foreach (Player player in players)
            {
                if (!IsTrackablePlayer(player) || !IsHudVisible(player))
                {
                    continue;
                }

                if (!roundExperience.TryGetValue(player.UserId, out int expGettedInThisRound))
                {
                    continue;
                }

                Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["roundXp"] = expGettedInThisRound.ToString(CultureInfo.InvariantCulture),
                };

                Hint summaryHint = new Hint
                {
                    Text = ApplyStyleOverrides(RenderTemplate(config.HudText.RoundEndSummaryTemplate, config.HudText.RoundEndSummaryColor, values)),
                    FontSize = ScaleFontSize(config.RoundEndSummaryFontSize),
                    Alignment = HintAlignment.Center,
                    XCoordinate = 0f,
                    YCoordinate = config.RoundEndSummaryYCoordinate,
                    YCoordinateAlign = HintVerticalAlign.Middle,
                    SyncSpeed = HintSyncSpeed.Fast,
                };

                PlayerDisplay display = PlayerDisplay.Get(player);
                if (roundEndHints.TryGetValue(player.UserId, out Hint existingHint))
                {
                    display.RemoveHint(existingHint);
                }

                display.ShowHint(summaryHint, config.RoundEndSummaryDurationSeconds);
                display.ForceUpdate(true);
                roundEndHints[player.UserId] = summaryHint;
            }
        }

        public void RemovePlayer(Player player)
        {
            if (!IsTrackablePlayer(player))
            {
                return;
            }

            if (bottomHints.TryGetValue(player.UserId, out Hint hint))
            {
                PlayerDisplay.Get(player).RemoveHint(hint);
                bottomHints.Remove(player.UserId);
            }

            if (roundEndHints.TryGetValue(player.UserId, out Hint roundEndHint))
            {
                PlayerDisplay.Get(player).RemoveHint(roundEndHint);
                roundEndHints.Remove(player.UserId);
            }

            hiddenHudPlayers.Remove(player.UserId);
        }

        public void SetHudVisible(Player player, bool visible)
        {
            if (!IsTrackablePlayer(player))
            {
                return;
            }

            if (visible)
            {
                hiddenHudPlayers.Remove(player.UserId);
                EnsureBottomHint(player);
                RefreshPlayer(player);
                return;
            }

            hiddenHudPlayers.Add(player.UserId);

            PlayerDisplay display = PlayerDisplay.Get(player);
            if (bottomHints.TryGetValue(player.UserId, out Hint bottomHint))
            {
                display.RemoveHint(bottomHint);
                bottomHints.Remove(player.UserId);
            }

            if (roundEndHints.TryGetValue(player.UserId, out Hint roundEndHint))
            {
                display.RemoveHint(roundEndHint);
                roundEndHints.Remove(player.UserId);
            }

            display.ForceUpdate(true);
        }

        public void ClearAll(IEnumerable<Player> players)
        {
            foreach (Player player in players)
            {
                if (!IsTrackablePlayer(player))
                {
                    continue;
                }

                PlayerDisplay.Get(player).ClearHint();
            }

            bottomHints.Clear();
            roundEndHints.Clear();
            bottomHudCache.Clear();
            hiddenHudPlayers.Clear();
        }

        private bool IsHudVisible(Player player)
        {
            return !hiddenHudPlayers.Contains(player.UserId);
        }

        private Hint CreateBottomHint(Player player)
        {
            return new Hint
            {
                FontSize = ScaleFontSize(config.BottomHintFontSize),
                Alignment = HintAlignment.Center,
                XCoordinate = 0f,
                YCoordinate = config.BottomHintYCoordinate,
                YCoordinateAlign = HintVerticalAlign.Bottom,
                SyncSpeed = HintSyncSpeed.Fast,
                AutoText = ev =>
                {
                    string text = BuildBottomHudText(player);
                    bottomHudCache[player.UserId] = text;
                    ev.NextUpdateDelay = TimeSpan.FromSeconds(config.HudRefreshIntervalSeconds);
                    return text;
                },
            };
        }

        private string BuildBottomHudText(Player player)
        {
            DateTime localNow = DateTime.Now;
            PlayerHudSnapshot snapshot = playerStatsService.GetHudSnapshot(player, DateTime.UtcNow);
            Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["version"] = plugin.Version.ToString(3),
                ["greeting"] = GreetingResolver.GetGreeting(config.GreetingRanges, localNow),
                ["username"] = snapshot.DisplayName,
                ["tps"] = Server.Tps.ToString("0", CultureInfo.InvariantCulture),
                ["level"] = snapshot.Level.ToString(CultureInfo.InvariantCulture),
                ["xp"] = snapshot.CurrentLevelXp.ToString(CultureInfo.InvariantCulture),
                ["requiredXp"] = snapshot.RequiredLevelXp.ToString(CultureInfo.InvariantCulture),
                ["progress"] = DisplayFormatter.FormatPercent(snapshot.ProgressPercent),
                ["totalDamage"] = DisplayFormatter.FormatDamage(snapshot.TotalDamageCaused),
                ["totalPlayTime"] = DisplayFormatter.FormatDuration(snapshot.TotalPlayTimeSeconds),
                ["roundDamage"] = DisplayFormatter.FormatDamage(snapshot.RoundDamageCaused),
                ["roundKills"] = snapshot.RoundKills.ToString(CultureInfo.InvariantCulture),
            };

            StringBuilder builder = new StringBuilder(256);
            builder.Append(ApplyStyleOverrides(RenderTemplate(config.HudText.HeaderTemplate, config.HudText.HeaderColor, values)));
            builder.AppendLine();
            builder.Append(ApplyStyleOverrides(RenderTemplate(config.HudText.GreetingLineTemplate, config.HudText.GreetingLineColor, values)));
            builder.AppendLine();
            builder.Append(ApplyStyleOverrides(RenderTemplate(config.HudText.StatsLineTemplate, config.HudText.StatsLineColor, values)));
            builder.AppendLine();
            builder.Append(ApplyStyleOverrides(RenderTemplate(config.HudText.RoundStatsLineTemplate, config.HudText.RoundStatsLineColor, values)));
            string text = builder.ToString();
            bottomHudCache[player.UserId] = text;
            return text;
        }

        private static bool IsTrackablePlayer(Player? player)
        {
            return player != null &&
                   player.IsPlayer &&
                   player.IsReady &&
                   !player.IsHost &&
                   !string.IsNullOrWhiteSpace(player.UserId);
        }

        private static int ScaleFontSize(int originalFontSize)
        {
            double scaledSize = originalFontSize * FontScaleMultiplier;
            return Math.Max(1, (int)Math.Ceiling(scaledSize));
        }

        private static string ColorText(string text, string color)
        {
            return string.Format(CultureInfo.InvariantCulture, "<b><color={0}>{1}</color></b>", color, text);
        }

        private static string PlainValue(string text)
        {
            return string.Format(CultureInfo.InvariantCulture, "<b>{0}</b>", text);
        }

        private static string ApplyStyleOverrides(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            return text
                .Replace("非礼", ColorOnlyText("非礼", SeeNoEvilColor))
                .Replace("勿视", ColorOnlyText("勿视", HearNoEvilColor))
                .Replace("|", ColorOnlyText("|", SeparatorColor));
        }

        private static string RenderTemplate(string template, string color, IReadOnlyDictionary<string, string> values)
        {
            if (string.IsNullOrEmpty(template))
            {
                return string.Empty;
            }

            StringBuilder builder = new StringBuilder(template.Length * 2);
            int currentIndex = 0;

            foreach (Match match in PlaceholderRegex.Matches(template))
            {
                if (match.Index > currentIndex)
                {
                    builder.Append(ColorText(template.Substring(currentIndex, match.Index - currentIndex), color));
                }

                string key = match.Groups[1].Value;
                if (values.TryGetValue(key, out string? value))
                {
                    builder.Append(PlainValue(value));
                }
                else
                {
                    builder.Append(ColorText(match.Value, color));
                }

                currentIndex = match.Index + match.Length;
            }

            if (currentIndex < template.Length)
            {
                builder.Append(ColorText(template.Substring(currentIndex), color));
            }

            return builder.ToString();
        }

        private static string ColorOnlyText(string text, string color)
        {
            return string.Format(CultureInfo.InvariantCulture, "<color={0}>{1}</color>", color, text);
        }

        private string GetCachedBottomHudText(Player player)
        {
            return bottomHudCache.TryGetValue(player.UserId, out string cachedText)
                ? cachedText
                : BuildBottomHudText(player);
        }
    }
}
