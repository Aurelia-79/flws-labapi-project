using System;
using System.Collections.Generic;
using HintServiceMeow.Core.Enum;
using HintServiceMeow.Core.Utilities;
using LabApi.Features.Wrappers;
using Hint = HintServiceMeow.Core.Models.Hints.Hint;

namespace Fakesquat
{
    internal sealed class HsmHintService
    {
        private readonly Dictionary<string, Hint> activeHints = new Dictionary<string, Hint>(StringComparer.OrdinalIgnoreCase);

        public void ShowStatus(Player player, string text, float durationSeconds)
        {
            if (player == null || string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(player.UserId))
            {
                return;
            }

            PlayerDisplay display = PlayerDisplay.Get(player);
            Hint existingHint;
            if (activeHints.TryGetValue(player.UserId, out existingHint))
            {
                display.RemoveHint(existingHint);
                activeHints.Remove(player.UserId);
            }

            Hint hint = new Hint
            {
                Text = $"<b><color=#F4F1E8>{text}</color></b>",
                FontSize = 30,
                Alignment = HintAlignment.Center,
                XCoordinate = 0f,
                YCoordinate = 580f,
                YCoordinateAlign = HintVerticalAlign.Middle,
                SyncSpeed = HintSyncSpeed.Fast,
            };

            display.ShowHint(hint, durationSeconds);
            display.ForceUpdate(true);
            activeHints[player.UserId] = hint;
        }
    }
}
