using System;
using HintServiceMeow.Core.Enum;
using HintServiceMeow.Core.Models.Hints;
using HintServiceMeow.Core.Utilities;
using LabApi.Features.Console;
using LabApi.Features.Wrappers;

namespace RedRightHandAlpha1
{
    public sealed class HsmHintService
    {
        public void Show(Player player, string text, float duration, int fontSize, float yCoordinate)
        {
            if (player == null || string.IsNullOrWhiteSpace(text))
            {
                return;
            }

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
                Logger.Warn("RedRightHandAlpha1 HSM fallback: " + exception.Message);
                player.SendHint(text, duration);
            }
        }
    }
}
