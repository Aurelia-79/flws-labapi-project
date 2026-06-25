using System;
using HintServiceMeow.Core.Enum;
using HintServiceMeow.Core.Models.Hints;
using HintServiceMeow.Core.Utilities;
using LabApi.Features.Console;
using LabApi.Features.Wrappers;

namespace NineTailFox
{
    public sealed class HsmHintService
    {
        public void Show(Player player, string text, float duration, int fontSize, float yCoordinate)
        {
            if (player == null || string.IsNullOrWhiteSpace(text))
                return;

            try
            {
                Hint hint = new Hint
                {
                    Text = text,
                    FontSize = fontSize,
                    Alignment = HintAlignment.Center,
                    YCoordinate = yCoordinate,
                    YCoordinateAlign = HintVerticalAlign.Middle,
                    SyncSpeed = HintSyncSpeed.Fast,
                };
                PlayerDisplay.Get(player).ShowHint(hint, duration);
            }
            catch (Exception exception)
            {
                Logger.Warn("HSM fallback: " + exception.Message);
                player.SendHint(text, duration);
            }
        }

        public void ShowPersistent(Player player, string hintId, string text, int fontSize, float yCoordinate)
        {
            if (player == null || string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(hintId))
                return;

            try
            {
                Hint hint = new Hint
                {
                    Id = hintId,
                    Text = text,
                    FontSize = fontSize,
                    Alignment = HintAlignment.Center,
                    YCoordinate = yCoordinate,
                    YCoordinateAlign = HintVerticalAlign.Middle,
                    SyncSpeed = HintSyncSpeed.Fastest,
                };

                PlayerDisplay display = PlayerDisplay.Get(player);
                display.RemoveHint(hintId);
                display.AddHint(hint);
            }
            catch (Exception exception)
            {
                Logger.Warn("HSM persistent fallback: " + exception.Message);
            }
        }

        public void RemovePersistent(Player player, string hintId)
        {
            if (player == null || string.IsNullOrWhiteSpace(hintId))
                return;

            try
            {
                PlayerDisplay.Get(player).RemoveHint(hintId);
            }
            catch (Exception exception)
            {
                Logger.Warn("HSM remove fallback: " + exception.Message);
            }
        }

        public void RemoveAllForPlayer(Player player)
        {
            if (player == null)
                return;

            try
            {
                PlayerDisplay.Get(player).ClearHint();
            }
            catch
            {
            }
        }
    }
}
