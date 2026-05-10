using System;
using System.Collections.Generic;
using HintServiceMeow.Core.Enum;
using HintServiceMeow.Core.Models.Hints;
using HintServiceMeow.Core.Utilities;
using LabApi.Features.Console;
using LabApi.Features.Wrappers;

namespace Omaga1
{
    public sealed class HsmHintService
    {
        private const string DefaultPersistentHintId = "law_left_hand_role";
        private readonly Dictionary<string, PersistentHintEntry> persistentHints = new Dictionary<string, PersistentHintEntry>();

        public void ShowPersistent(Player player, string text, int fontSize, float yCoordinate)
        {
            ShowPersistent(player, text, fontSize, yCoordinate, DefaultPersistentHintId);
        }

        public void ShowPersistent(Player player, string text, int fontSize, float yCoordinate, string hintId)
        {
            if (player == null || string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            hintId = string.IsNullOrWhiteSpace(hintId) ? DefaultPersistentHintId : hintId;
            RemovePersistent(player, hintId);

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
                    SyncSpeed = HintSyncSpeed.Fast,
                };

                PlayerDisplay.Get(player).AddHint(hint);
                persistentHints[BuildKey(player.PlayerId, hintId)] = new PersistentHintEntry(player.PlayerId, hint);
            }
            catch (Exception exception)
            {
                Logger.Error("Failed to show HSM persistent hint: " + exception);
                player.SendHint(text, 6f);
            }
        }

        public void ShowTemporary(Player player, string text, float duration, int fontSize, float yCoordinate)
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
                Logger.Error("Failed to show HSM temporary hint: " + exception);
                player.SendHint(text, duration);
            }
        }

        public void RemovePersistent(Player player)
        {
            RemovePersistent(player, DefaultPersistentHintId);
        }

        public void RemovePersistent(Player player, string hintId)
        {
            if (player == null)
            {
                return;
            }

            hintId = string.IsNullOrWhiteSpace(hintId) ? DefaultPersistentHintId : hintId;
            string key = BuildKey(player.PlayerId, hintId);
            PersistentHintEntry entry;
            if (!persistentHints.TryGetValue(key, out entry))
            {
                return;
            }

            try
            {
                PlayerDisplay.Get(player).RemoveHint(entry.Hint);
            }
            catch (Exception exception)
            {
                Logger.Warn("Failed to remove HSM persistent hint: " + exception.Message);
            }

            persistentHints.Remove(key);
        }

        public void ClearAll()
        {
            List<KeyValuePair<string, PersistentHintEntry>> entries =
                new List<KeyValuePair<string, PersistentHintEntry>>(persistentHints);

            foreach (KeyValuePair<string, PersistentHintEntry> entry in entries)
            {
                Player player = Player.Get(entry.Value.PlayerId);
                if (player != null)
                {
                    try
                    {
                        PlayerDisplay.Get(player).RemoveHint(entry.Value.Hint);
                    }
                    catch (Exception exception)
                    {
                        Logger.Warn("Failed to clear HSM persistent hint: " + exception.Message);
                    }
                }

                persistentHints.Remove(entry.Key);
            }

            persistentHints.Clear();
        }

        private static string BuildKey(int playerId, string hintId)
        {
            return playerId.ToString() + ":" + hintId;
        }

        private sealed class PersistentHintEntry
        {
            public PersistentHintEntry(int playerId, Hint hint)
            {
                PlayerId = playerId;
                Hint = hint;
            }

            public int PlayerId { get; private set; }

            public Hint Hint { get; private set; }
        }
    }
}
