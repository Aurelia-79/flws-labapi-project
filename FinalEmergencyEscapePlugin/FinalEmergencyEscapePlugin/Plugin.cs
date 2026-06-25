using System;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features;
using LabApi.Features.Console;
using LabApi.Features.Wrappers;
using LabApi.Loader;
using LabApi.Loader.Features.Plugins;
using LabApi.Loader.Features.Plugins.Enums;
using PlayerRoles;
using UnityEngine;
using LabLogger = LabApi.Features.Console.Logger;

namespace FinalEmergencyEscapePlugin
{
    public class EmergencyEscapePlugin : Plugin<EmergencyEscapeConfig>
    {
        private GameObject _controllerObject;
        private EmergencyEscapeController _controller;

        public static EmergencyEscapePlugin Instance { get; private set; }

        public override string Name { get; } = "FinalEmergencyEscapePlugin";

        public override string Description { get; } = "Starts a configurable final emergency escape sequence late in the round.";

        public override string Author { get; } = "OpenAI";

        public override Version Version { get; } = new Version(1, 4, 0);

        public override Version RequiredApiVersion { get; } = new Version(LabApiProperties.CompiledVersion);

        public override LoadPriority Priority { get; } = LoadPriority.Lowest;

        public EmergencyEscapeController Controller
        {
            get { return _controller; }
        }

        public bool TryForceStartEmergencyEscape(int? forcedAudioIndex, out string message)
        {
            if (_controller == null)
            {
                message = "Emergency escape controller is not initialized.";
                return false;
            }

            return _controller.TryForceActivate(forcedAudioIndex, out message);
        }

        public bool TrySetRoundAudioOverride(int oneBasedIndex, out string message)
        {
            if (_controller == null)
            {
                message = "Emergency escape controller is not initialized.";
                return false;
            }

            return _controller.TrySetForcedAudioForRound(oneBasedIndex, true, out message);
        }

        public bool TryClearRoundAudioOverride(out string message)
        {
            if (_controller == null)
            {
                message = "Emergency escape controller is not initialized.";
                return false;
            }

            return _controller.TryClearForcedAudioForRound(out message);
        }

        public string GetRoundAudioCandidateSummary()
        {
            if (_controller == null)
            {
                return "Emergency escape controller is not initialized.";
            }

            return _controller.GetAudioCandidateSummary();
        }

        public bool TryTogglePlayerDirectorMode(Player player, out string message)
        {
            if (_controller == null)
            {
                message = "Emergency escape controller is not initialized.";
                return false;
            }

            return _controller.TryToggleSpectatorFilmmaker(player, out message);
        }

        public bool TryProcessCustomEmergencyEscape(Player player, Bounds escapeZone, out string message)
        {
            if (_controller == null)
            {
                message = "Emergency escape controller is not initialized.";
                return false;
            }

            if (!_controller.IsEmergencyEscapeActive)
            {
                message = "Emergency escape is not active.";
                return false;
            }

            if (_controller.TryProcessCustomEscape(player, escapeZone))
            {
                message = "Custom emergency escape processed.";
                return true;
            }

            message = "Custom emergency escape was blocked by an event or invalid player state.";
            return false;
        }

        /// <summary>
        /// 注册一个自定义撤离区，返回注册 ID。
        /// </summary>
        public string RegisterCustomEvacuationZone(string id, Bounds zone, Func<Player, bool> playerFilter, float requiredStandSeconds, string countdownText)
        {
            if (_controller == null)
            {
                return "error:controller_not_initialized";
            }

            return _controller.RegisterCustomEvacuationZone(id, zone, playerFilter, requiredStandSeconds, countdownText);
        }

        /// <summary>
        /// 取消注册自定义撤离区。
        /// </summary>
        public void UnregisterCustomEvacuationZone(string id)
        {
            if (_controller == null) return;
            _controller.UnregisterCustomEvacuationZone(id);
        }

        public override void LoadConfigs()
        {
            base.LoadConfigs();

            EmergencyEscapeConfig config = Config ?? new EmergencyEscapeConfig();
            string configPath = this.GetConfigPath(ConfigFileName);
            int audioCount = config.AudioFilePaths != null
                ? config.AudioFilePaths.Count
                : 0;

            LabLogger.Info(string.Format(
                "Emergency escape config loaded from: {0}",
                configPath));
            LabLogger.Info(string.Format(
                "Emergency escape config summary: trigger={0}s purge={1}s audio_candidates={2} cassie_background={3} light_color={4}",
                config.EmergencyTriggerSeconds,
                config.PurgeDelaySeconds,
                audioCount,
                config.PlayCassieBackground,
                config.LightColorHex ?? "<null>"));

            if (config.AudioFilePaths == null || config.AudioFilePaths.Count == 0)
            {
                LabLogger.Warn("Emergency escape config audio_file_paths is empty after loading.");
                return;
            }

            for (int i = 0; i < config.AudioFilePaths.Count; i++)
            {
                LabLogger.Info(string.Format(
                    "Emergency escape config audio_file_paths[{0}] = {1}",
                    i,
                    config.AudioFilePaths[i] ?? "<null>"));
            }
        }

        public override void Enable()
        {
            Instance = this;

            CreateController();
            RegisterEvents();

            if (Round.IsRoundInProgress)
            {
                _controller.BeginRoundMonitoring();
            }

            LabLogger.Info("Emergency escape plugin v1.4.0 enabled.");
        }

        public override void Disable()
        {
            UnregisterEvents();
            DestroyController();

            Instance = null;

            LabLogger.Info("Emergency escape plugin disabled.");
        }

        private void CreateController()
        {
            if (_controller != null)
            {
                return;
            }

            _controllerObject = new GameObject("FinalEmergencyEscapeController");
            _controllerObject.hideFlags = HideFlags.HideAndDontSave;

            _controller = _controllerObject.AddComponent<EmergencyEscapeController>();
            _controller.Initialize(this);
        }

        private void DestroyController()
        {
            if (_controller == null)
            {
                return;
            }

            _controller.ReleaseResources();
            _controller = null;

            if (_controllerObject != null)
            {
                UnityEngine.Object.Destroy(_controllerObject);
                _controllerObject = null;
            }
        }

        private void RegisterEvents()
        {
            PlayerEvents.Escaping += OnPlayerEscaping;
            PlayerEvents.Escaped += OnPlayerEscaped;

            ServerEvents.WaitingForPlayers += OnWaitingForPlayers;
            ServerEvents.RoundStarted += OnRoundStarted;
            ServerEvents.RoundEnded += OnRoundEnded;
            ServerEvents.RoundRestarted += OnRoundRestarted;
        }

        private void UnregisterEvents()
        {
            PlayerEvents.Escaping -= OnPlayerEscaping;
            PlayerEvents.Escaped -= OnPlayerEscaped;

            ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
            ServerEvents.RoundStarted -= OnRoundStarted;
            ServerEvents.RoundEnded -= OnRoundEnded;
            ServerEvents.RoundRestarted -= OnRoundRestarted;
        }

        private void OnWaitingForPlayers()
        {
            if (_controller != null)
            {
                _controller.ResetRoundState();
            }
        }

        private void OnRoundStarted()
        {
            if (_controller != null)
            {
                _controller.BeginRoundMonitoring();
            }
        }

        private void OnRoundEnded(RoundEndedEventArgs ev)
        {
            if (_controller != null)
            {
                _controller.ResetRoundState();
            }
        }

        private void OnRoundRestarted()
        {
            if (_controller != null)
            {
                _controller.ResetRoundState();
            }
        }

        private void OnPlayerEscaping(PlayerEscapingEventArgs ev)
        {
            if (_controller == null || !_controller.IsEmergencyEscapeActive)
            {
                return;
            }

            if (!EmergencyEscapeController.IsNativeEscapeRole(ev.OldRole))
            {
                return;
            }

            ev.NewRole = EmergencyEscapeController.PostEscapeRole;
        }

        private void OnPlayerEscaped(PlayerEscapedEventArgs ev)
        {
            if (_controller == null || !_controller.HasEmergencyEscapeStartedThisRound)
            {
                return;
            }

            if (!EmergencyEscapeController.IsNativeEscapeRole(ev.OldRole))
            {
                return;
            }

            if (ev.Player == null)
            {
                return;
            }

            _controller.MarkPlayerEligibleForFilmmaker(ev.Player);

            if (ev.Player.Role != EmergencyEscapeController.PostEscapeRole)
            {
                ev.Player.SetRole(EmergencyEscapeController.PostEscapeRole, RoleChangeReason.Escaped, RoleSpawnFlags.All);
            }
        }
    }
}