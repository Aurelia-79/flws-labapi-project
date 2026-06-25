using System.Collections.Generic;
using LabApi.Features.Wrappers;

namespace TextChatMeow.Ui
{
    internal static class ChatDisplaySettingsStore
    {
        private static readonly object SyncRoot = new object();
        private static readonly Dictionary<int, ChatDisplaySettings> SettingsByPlayerId = new Dictionary<int, ChatDisplaySettings>();

        public static ChatDisplaySettings Get(Player player, Config config)
        {
            if (config == null)
            {
                config = new Config();
            }

            if (player == null)
            {
                return CreateDefault(config);
            }

            lock (SyncRoot)
            {
                if (!SettingsByPlayerId.TryGetValue(player.PlayerId, out ChatDisplaySettings settings))
                {
                    settings = CreateDefault(config);
                    SettingsByPlayerId[player.PlayerId] = settings;
                }

                return settings;
            }
        }

        public static void SetVisible(Player player, bool visible, Config config)
        {
            ChatDisplaySettings settings = Get(player, config);
            lock (SyncRoot)
            {
                settings.Visible = visible;
            }
        }

        public static void SetX(Player player, float xCoordinate, Config config)
        {
            ChatDisplaySettings settings = Get(player, config);
            lock (SyncRoot)
            {
                settings.XCoordinate = xCoordinate;
            }
        }

        public static void SetY(Player player, float yCoordinate, Config config)
        {
            ChatDisplaySettings settings = Get(player, config);
            lock (SyncRoot)
            {
                settings.YCoordinate = yCoordinate;
            }
        }

        public static void Remove(Player player)
        {
            if (player == null)
            {
                return;
            }

            lock (SyncRoot)
            {
                SettingsByPlayerId.Remove(player.PlayerId);
            }
        }

        public static void Clear()
        {
            lock (SyncRoot)
            {
                SettingsByPlayerId.Clear();
            }
        }

        private static ChatDisplaySettings CreateDefault(Config config)
        {
            return new ChatDisplaySettings
            {
                Visible = true,
                XCoordinate = config.MessageXCoordinate,
                YCoordinate = config.MessageYCoordinate,
            };
        }
    }
}
