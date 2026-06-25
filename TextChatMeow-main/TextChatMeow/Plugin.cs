using System;
using System.Linq;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features;
using LabApi.Features.Console;
using LabApi.Features.Wrappers;
using LabApi.Loader;
using LabApi.Loader.Features.Plugins;
using LabApi.Loader.Features.Plugins.Enums;
using TextChatMeow.MessageHandler;
using TextChatMeow.Ui;

namespace TextChatMeow
{
    public sealed class Plugin : Plugin<Config>
    {
        public static Plugin Instance { get; private set; }

        public Translation Translation { get; } = new Translation();
        private SssChatSettingsService sssChatSettingsService;

        public override string Name { get; } = "TextChatMeow";
        public override string Description { get; } = "Text chat plugin for SCP: Secret Laboratory using LabAPI.";
        public override string Author { get; } = "MeowServerOwner/OpenAI";
        public override Version Version { get; } = new Version(2, 1, 0);
        public override Version RequiredApiVersion { get; } = new Version(LabApiProperties.CompiledVersion);
        public override LoadPriority Priority { get; } = LoadPriority.Low;

        public override void Enable()
        {
            Instance = this;
            DebugLogger.Info("Enable started. Version=" + Version + ", RequiredApiVersion=" + RequiredApiVersion + ", ReadyPlayers=" + Player.ReadyList.Count());

            MessagesList.Initialize();
            RegisterEvents();
            DebugLogger.Info("Events registered and message list initialized.");

            sssChatSettingsService = new SssChatSettingsService(Config);
            sssChatSettingsService.Enable();

            if (!HsmBridge.IsAvailable)
            {
                Logger.Warn("TextChatMeow started without HintServiceMeow. The plugin will keep chat logic active, but the on-screen chat UI is disabled.");
            }
            else
            {
                DebugLogger.Info("HintServiceMeow bridge is available during plugin enable.");
            }

            foreach (Player player in Player.ReadyList)
            {
                DebugLogger.Info("Creating display manager for ready player " + DescribePlayer(player) + ".");
                DisplayManager.CreateMessageManager(player);
                sssChatSettingsService.SendToPlayer(player);
            }

            Logger.Info("TextChatMeow enabled.");
        }

        public override void Disable()
        {
            DebugLogger.Info("Disable started.");
            UnregisterEvents();
            sssChatSettingsService?.Disable();
            sssChatSettingsService = null;
            DisplayManager.ClearAll();
            MessagesList.Shutdown();

            Instance = null;

            Logger.Info("TextChatMeow disabled.");
        }

        private static void RegisterEvents()
        {
            PlayerEvents.Joined += OnPlayerJoined;
            PlayerEvents.Spawned += OnPlayerSpawned;
            PlayerEvents.Left += OnPlayerLeft;

            ServerEvents.WaitingForPlayers += OnWaitingForPlayers;
            ServerEvents.RoundEnded += OnRoundEnded;
            ServerEvents.RoundRestarted += OnRoundRestarted;
            DebugLogger.Info("Registered player and server event handlers.");
        }

        private static void UnregisterEvents()
        {
            PlayerEvents.Joined -= OnPlayerJoined;
            PlayerEvents.Spawned -= OnPlayerSpawned;
            PlayerEvents.Left -= OnPlayerLeft;

            ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
            ServerEvents.RoundEnded -= OnRoundEnded;
            ServerEvents.RoundRestarted -= OnRoundRestarted;
            DebugLogger.Info("Unregistered player and server event handlers.");
        }

        private static void OnPlayerJoined(PlayerJoinedEventArgs ev)
        {
            Player player = ev != null ? ev.Player : null;
            DebugLogger.Info("Player joined: " + DescribePlayer(player) + ".");
            DisplayManager.CreateMessageManager(player);
            Instance?.sssChatSettingsService?.SendToPlayer(player);
        }

        private static void OnPlayerSpawned(PlayerSpawnedEventArgs ev)
        {
            DebugLogger.Info("Player spawned: " + DescribePlayer(ev != null ? ev.Player : null) + ".");
            DisplayManager.CreateMessageManager(ev != null ? ev.Player : null);
            Instance?.sssChatSettingsService?.SendToPlayer(ev != null ? ev.Player : null);
        }

        private static void OnPlayerLeft(PlayerLeftEventArgs ev)
        {
            DebugLogger.Info("Player left: " + DescribePlayer(ev != null ? ev.Player : null) + ".");
            DisplayManager.RemoveMessageManager(ev != null ? ev.Player : null);
        }

        private static void OnWaitingForPlayers()
        {
            DebugLogger.Info("WaitingForPlayers received. Clearing chat message list.");
            MessagesList.ClearMessageList();
        }

        private static void OnRoundEnded(RoundEndedEventArgs ev)
        {
            DebugLogger.Info("RoundEnded received. Clearing chat message list.");
            MessagesList.ClearMessageList();
        }

        private static void OnRoundRestarted()
        {
            DebugLogger.Info("RoundRestarted received. Clearing chat message list.");
            MessagesList.ClearMessageList();
        }

        private static string DescribePlayer(Player player)
        {
            if (player == null)
            {
                return "null";
            }

            return player.Nickname + " [" + player.PlayerId + ", " + player.UserId + ", " + player.Role + ", " + player.Team + "]";
        }
    }
}
