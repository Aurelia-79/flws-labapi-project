using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LabApi.Events.Arguments.ObjectiveEvents;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Console;
using LabApi.Features.Wrappers;
using PlayerRoles;
using UnityEngine;
using static Escape;
using LabLogger = LabApi.Features.Console.Logger;

namespace FinalEmergencyEscapePlugin
{
    public class EmergencyEscapeController : MonoBehaviour
    {
        private const string DefaultLightColorHex = "#F0C545";
        private const string AudioPlayerName = "FinalEmergencyEscapePlugin.AudioPlayer";
        private const string AudioClipName = "FinalEmergencyEscapePlugin.AudioClip";
        private const string EmergencyStartedChatMessage = "\u7D27\u6025\u64A4\u79BB\u5DF2\u5F00\u59CB\uFF0C\u8BF7\u7ACB\u5373\u524D\u5F80\u64A4\u79BB\u70B9\u64A4\u79BB\uFF01";
        private const string OneMinuteRemainingChatMessage = "\u7D27\u6025\u64A4\u79BB\u65F6\u95F4\u5269\u4F591\u5206\u949F\uFF01";
        private const string ThirtySecondsRemainingChatMessage = "\u7D27\u6025\u64A4\u79BB\u65F6\u95F4\u5269\u4F5930\u79D2\uFF01";

        private readonly HashSet<int> _customEscapedPlayers = new HashSet<int>();
        private readonly HashSet<int> _filmmakerEligiblePlayers = new HashSet<int>();
        private readonly Dictionary<string, CustomEvacuationZoneEntry> _customEvacuationZones = new Dictionary<string, CustomEvacuationZoneEntry>(StringComparer.OrdinalIgnoreCase);

        public static readonly RoleTypeId PostEscapeRole = RoleTypeId.Spectator;

        private EmergencyEscapePlugin _plugin;
        private bool _isMonitoringRound;
        private bool _isEmergencyEscapeActive;
        private bool _hasEmergencyEscapeStartedThisRound;
        private bool _purgeExecuted;
        private bool _oneMinuteChatMessageSent;
        private bool _thirtySecondsChatMessageSent;
        private bool _storedPreviousRoundLockState;
        private bool _previousRoundLockState;
        private double _emergencyStartedAtSeconds;
        private float _nextEscapeCheckAt;
        private int? _forcedAudioCandidateIndex;
        private string _loadedAudioPath;

        public bool IsEmergencyEscapeActive
        {
            get { return _isEmergencyEscapeActive; }
        }

        public bool HasEmergencyEscapeStartedThisRound
        {
            get { return _hasEmergencyEscapeStartedThisRound; }
        }

        public void Initialize(EmergencyEscapePlugin plugin)
        {
            _plugin = plugin;
        }

        public static bool IsNativeEscapeRole(RoleTypeId role)
        {
            switch (role)
            {
                case RoleTypeId.ClassD:
                case RoleTypeId.Scientist:
                    return true;
                default:
                    return false;
            }
        }

        public void BeginRoundMonitoring()
        {
            ResetRoundState();

            _isMonitoringRound = true;
            _customEscapedPlayers.Clear();
        }

        public bool TryForceActivate(int? forcedAudioIndex, out string message)
        {
            if (_plugin == null)
            {
                message = "Emergency escape plugin is not initialized.";
                return false;
            }

            if (!Round.IsRoundInProgress)
            {
                message = "Cannot start emergency escape because the round is not in progress.";
                return false;
            }

            if (_isEmergencyEscapeActive)
            {
                message = "Emergency escape is already active.";
                return false;
            }

            if (_hasEmergencyEscapeStartedThisRound)
            {
                message = "Emergency escape has already been used this round.";
                return false;
            }

            if (!_isMonitoringRound)
            {
                _isMonitoringRound = true;
                _customEscapedPlayers.Clear();
            }

            string audioSelectionMessage = null;
            if (forcedAudioIndex.HasValue)
            {
                if (!TrySetForcedAudioForRound(forcedAudioIndex.Value, false, out audioSelectionMessage))
                {
                    message = audioSelectionMessage;
                    return false;
                }
            }

            ActivateEmergencyEscape(_plugin.Config ?? new EmergencyEscapeConfig(), Round.Duration.TotalSeconds);

            if (string.IsNullOrEmpty(audioSelectionMessage))
            {
                message = string.Format(
                    "Emergency escape started immediately at round time {0:mm\\:ss}.",
                    Round.Duration);
            }
            else
            {
                message = string.Format(
                    "{0} Emergency escape started immediately at round time {1:mm\\:ss}.",
                    audioSelectionMessage,
                    Round.Duration);
            }

            return true;
        }

        public void ResetRoundState()
        {
            _isMonitoringRound = false;
            _isEmergencyEscapeActive = false;
            _hasEmergencyEscapeStartedThisRound = false;
            _purgeExecuted = false;
            _oneMinuteChatMessageSent = false;
            _thirtySecondsChatMessageSent = false;
            _emergencyStartedAtSeconds = 0d;
            _nextEscapeCheckAt = 0f;
            _forcedAudioCandidateIndex = null;

            _customEscapedPlayers.Clear();
            _filmmakerEligiblePlayers.Clear();
            _customEvacuationZones.Clear();

            StopAudioLoop();
            Map.ResetColorOfLights();
            RestoreRoundLock();
        }

        public bool TrySetForcedAudioForRound(int oneBasedIndex, bool applyImmediately, out string message)
        {
            EmergencyEscapeConfig config = _plugin != null && _plugin.Config != null
                ? _plugin.Config
                : new EmergencyEscapeConfig();
            List<AudioCandidate> configuredCandidates = GetConfiguredAudioCandidates(config);

            if (configuredCandidates.Count == 0)
            {
                message = "No configured evacuation music candidates were found.";
                return false;
            }

            if (oneBasedIndex < 1 || oneBasedIndex > configuredCandidates.Count)
            {
                message = string.Format(
                    "Invalid evacuation music index {0}. Valid range is 1-{1}.",
                    oneBasedIndex,
                    configuredCandidates.Count);
                return false;
            }

            AudioCandidate selectedCandidate = configuredCandidates[oneBasedIndex - 1];
            if (!selectedCandidate.Exists)
            {
                message = string.Format(
                    "Configured evacuation music #{0} does not exist: {1}",
                    oneBasedIndex,
                    selectedCandidate.ResolvedPath);
                return false;
            }

            _forcedAudioCandidateIndex = oneBasedIndex - 1;

            if (applyImmediately && _isEmergencyEscapeActive)
            {
                StopAudioLoop();
                StartAudioLoop(config);
            }

            message = string.Format(
                "Evacuation music for this round has been locked to #{0}: {1}",
                oneBasedIndex,
                selectedCandidate.ConfiguredPath);
            return true;
        }

        public bool TryClearForcedAudioForRound(out string message)
        {
            _forcedAudioCandidateIndex = null;

            if (_isEmergencyEscapeActive)
            {
                StopAudioLoop();
                StartAudioLoop(_plugin != null && _plugin.Config != null ? _plugin.Config : new EmergencyEscapeConfig());
            }

            message = "Round evacuation music override cleared. The plugin will use random selection again.";
            return true;
        }

        public string GetAudioCandidateSummary()
        {
            EmergencyEscapeConfig config = _plugin != null && _plugin.Config != null
                ? _plugin.Config
                : new EmergencyEscapeConfig();
            List<AudioCandidate> configuredCandidates = GetConfiguredAudioCandidates(config);

            if (configuredCandidates.Count == 0)
            {
                return "No configured evacuation music candidates were found.";
            }

            List<string> lines = new List<string>();
            lines.Add(string.Format(
                "Configured evacuation music candidates ({0}):",
                configuredCandidates.Count));

            for (int i = 0; i < configuredCandidates.Count; i++)
            {
                AudioCandidate candidate = configuredCandidates[i];
                string selectedMarker = _forcedAudioCandidateIndex.HasValue && _forcedAudioCandidateIndex.Value == i
                    ? " [selected]"
                    : string.Empty;
                string existenceMarker = candidate.Exists ? string.Empty : " [missing]";
                lines.Add(string.Format(
                    "#{0}: {1}{2}{3}",
                    i + 1,
                    candidate.ConfiguredPath,
                    selectedMarker,
                    existenceMarker));
            }

            return string.Join("\n", lines.ToArray());
        }

        public void MarkPlayerEligibleForFilmmaker(Player player)
        {
            if (player == null)
            {
                return;
            }

            _filmmakerEligiblePlayers.Add(player.PlayerId);
        }

        public bool TryToggleSpectatorFilmmaker(Player player, out string message)
        {
            if (player == null)
            {
                message = "You are not a valid player.";
                return false;
            }

            if (!_hasEmergencyEscapeStartedThisRound)
            {
                message = "Emergency escape has not started this round.";
                return false;
            }

            if (player.Role != RoleTypeId.Spectator && player.Role != RoleTypeId.Filmmaker)
            {
                message = "You must be a spectator or filmmaker to use this command.";
                return false;
            }

            if (!_filmmakerEligiblePlayers.Contains(player.PlayerId))
            {
                message = "You are not eligible to use filmmaker mode this round.";
                return false;
            }

            if (player.Role == RoleTypeId.Spectator)
            {
                player.SetRole(RoleTypeId.Filmmaker, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.All);
                message = "You have been switched to filmmaker mode.";
                return true;
            }

            player.SetRole(RoleTypeId.Spectator, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.All);
            message = "You have been switched back to spectator.";
            return true;
        }

        private void RegisterCurrentSpectatorsAsFilmmakerEligible()
        {
            foreach (Player player in Player.ReadyList)
            {
                if (player == null || player.Role != RoleTypeId.Spectator)
                {
                    continue;
                }

                _filmmakerEligiblePlayers.Add(player.PlayerId);
            }
        }

        public void ReleaseResources()
        {
            ResetRoundState();

            if (AudioClipStorage.AudioClips.ContainsKey(AudioClipName))
            {
                AudioClipStorage.DestroyClip(AudioClipName);
            }

            _loadedAudioPath = null;
        }

        private void Update()
        {
            if (_plugin == null || !_isMonitoringRound || !Round.IsRoundInProgress)
            {
                return;
            }

            EmergencyEscapeConfig config = _plugin.Config ?? new EmergencyEscapeConfig();
            double elapsedSeconds = Round.Duration.TotalSeconds;

            if (!_isEmergencyEscapeActive)
            {
                if (!_hasEmergencyEscapeStartedThisRound &&
                    elapsedSeconds >= Math.Max(0, config.EmergencyTriggerSeconds))
                {
                    ActivateEmergencyEscape(config, elapsedSeconds);
                }

                return;
            }

            HandleCustomEscapes(config);
            EnsureRoundLockedWhileEmergencyActive();
            UpdateTextChatCountdownMessages(config, elapsedSeconds);

            if (!_purgeExecuted && elapsedSeconds - _emergencyStartedAtSeconds >= Math.Max(0, config.PurgeDelaySeconds))
            {
                ExecutePurge(config);
            }
        }

        private void ActivateEmergencyEscape(EmergencyEscapeConfig config, double elapsedSeconds)
        {
            if (_isEmergencyEscapeActive)
            {
                return;
            }

            _hasEmergencyEscapeStartedThisRound = true;
            _isEmergencyEscapeActive = true;
            _purgeExecuted = false;
            _oneMinuteChatMessageSent = false;
            _thirtySecondsChatMessageSent = false;
            _emergencyStartedAtSeconds = elapsedSeconds;
            _nextEscapeCheckAt = 0f;

            RegisterCurrentSpectatorsAsFilmmakerEligible();
            StoreAndLockRound();
            ApplyFacilityLightColor(config.LightColorHex);
            PlayCassie(config);
            TextChatBridge.SendToAll(EmergencyStartedChatMessage);
            StartAudioLoop(config);
            UpdateTextChatCountdownMessages(config, elapsedSeconds);

            LabLogger.Info(string.Format(
                "Emergency escape activated at round time {0:F1}s. Purge scheduled after {1}s.",
                elapsedSeconds,
                Math.Max(0, config.PurgeDelaySeconds)));
        }

#if false
        private void ActivateEmergencyEscapeLegacy(EmergencyEscapeConfig config, double elapsedSeconds)
        {
            if (_isEmergencyEscapeActive)
            {
                return;
            }

            _hasEmergencyEscapeStartedThisRound = true;
            _isEmergencyEscapeActive = true;
            _purgeExecuted = false;
            _oneMinuteChatMessageSent = false;
            _thirtySecondsChatMessageSent = false;
            _emergencyStartedAtSeconds = elapsedSeconds;
            _nextEscapeCheckAt = 0f;
            _nextBroadcastUpdateAt = 0f;

            RegisterCurrentSpectatorsAsFilmmakerEligible();
            StoreAndLockRound();
            ApplyFacilityLightColor(config.LightColorHex);
            PlayCassie(config);
            StartAudioLoop(config);
            UpdateEmergencyBroadcast(config, elapsedSeconds, true);
            TextChatBridge.SendToAll("紧急撤离已开始，请立即撤离！");

            LabLogger.Info(string.Format(
                "Emergency escape activated at round time {0:F1}s. Purge scheduled after {1}s.",
                elapsedSeconds,
                Math.Max(0, config.PurgeDelaySeconds)));
        }

#endif
        /// <summary>
        /// 注册一个自定义撤离区，返回注册 ID。其他插件可以通过此 API 注册自己的撤离区。
        /// </summary>
        public string RegisterCustomEvacuationZone(string id, Bounds zone, System.Func<Player, bool> playerFilter, float requiredStandSeconds, string countdownText)
        {
            if (string.IsNullOrEmpty(id))
            {
                id = "custom_" + UnityEngine.Random.Range(1000, 9999);
            }

            _customEvacuationZones[id] = new CustomEvacuationZoneEntry
            {
                Id = id,
                Zone = zone,
                PlayerFilter = playerFilter,
                RequiredStandSeconds = requiredStandSeconds,
                CountdownText = countdownText,
                StandingSince = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase),
                LastCountdownSecond = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase),
                EscapedPlayerIds = new HashSet<int>()
            };

            LabLogger.Info(string.Format("Custom evacuation zone registered: {0}", id));
            return id;
        }

        /// <summary>
        /// 取消注册自定义撤离区。
        /// </summary>
        public void UnregisterCustomEvacuationZone(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            _customEvacuationZones.Remove(id);
            LabLogger.Info(string.Format("Custom evacuation zone unregistered: {0}", id));
        }

        private void HandleCustomEscapes(EmergencyEscapeConfig config)
        {
            float interval = Mathf.Max(0.05f, config.EscapeCheckIntervalSeconds);
            if (Time.unscaledTime < _nextEscapeCheckAt)
            {
                return;
            }

            _nextEscapeCheckAt = Time.unscaledTime + interval;

            foreach (Player player in Player.ReadyList)
            {
                if (player == null || player.IsHost || player.IsDummy || !player.IsAlive)
                {
                    continue;
                }

                if (IsNativeEscapeRole(player.Role))
                {
                    continue;
                }

                if (_customEscapedPlayers.Contains(player.PlayerId))
                {
                    continue;
                }

                Bounds escapeZone;
                if (!TryGetEscapeZone(player.Position, out escapeZone))
                {
                    continue;
                }

                TryProcessCustomEscape(player, escapeZone);
            }

            // 检查自定义撤离区（如 Alpha-1 撤离点等）
            CheckCustomEvacuationZones();
        }

        private void CheckCustomEvacuationZones()
        {
            if (_customEvacuationZones.Count == 0) return;

            float now = Time.unscaledTime;

            foreach (KeyValuePair<string, CustomEvacuationZoneEntry> kvp in _customEvacuationZones)
            {
                CustomEvacuationZoneEntry entry = kvp.Value;
                List<string> seen = new List<string>();

                foreach (Player player in Player.ReadyList)
                {
                    if (player == null || player.IsHost || player.IsDummy || !player.IsAlive)
                        continue;
                    if (entry.EscapedPlayerIds.Contains(player.PlayerId))
                        continue;
                    if (entry.PlayerFilter != null && !entry.PlayerFilter(player))
                        continue;
                    if (!entry.Zone.Contains(player.Position))
                    {
                        entry.StandingSince.Remove(player.UserId);
                        entry.LastCountdownSecond.Remove(player.UserId);
                        continue;
                    }

                    string userId = player.UserId;
                    seen.Add(userId);

                    float started;
                    if (!entry.StandingSince.TryGetValue(userId, out started))
                    {
                        started = now;
                        entry.StandingSince[userId] = started;
                    }

                    int remaining = Math.Max(0, Mathf.CeilToInt(entry.RequiredStandSeconds - (now - started)));
                    int last;
                    if (!entry.LastCountdownSecond.TryGetValue(userId, out last) || last != remaining)
                    {
                        entry.LastCountdownSecond[userId] = remaining;
                        if (!string.IsNullOrEmpty(entry.CountdownText))
                        {
                            string hintText = string.Format(entry.CountdownText, remaining);
                            SendCustomHint(player, hintText);
                        }
                    }

                    if (remaining <= 0)
                    {
                        entry.EscapedPlayerIds.Add(player.PlayerId);
                        entry.StandingSince.Remove(userId);
                        entry.LastCountdownSecond.Remove(userId);
                        TryProcessCustomEscape(player, entry.Zone);
                    }
                }

                // 清理不在撤离区的玩家记录
                foreach (string userId in entry.StandingSince.Keys.ToList())
                {
                    if (!seen.Contains(userId))
                    {
                        entry.StandingSince.Remove(userId);
                        entry.LastCountdownSecond.Remove(userId);
                    }
                }
            }
        }

        private static void SendCustomHint(Player player, string text)
        {
            if (player == null || string.IsNullOrEmpty(text)) return;
            try
            {
                player.SendHint(text, 1.5f);
            }
            catch
            {
            }
        }

        public bool TryProcessCustomEscape(Player player, Bounds escapeZone)
        {
            if (player == null)
            {
                return false;
            }

            RoleTypeId oldRole = player.Role;
            RoleTypeId newRole = PostEscapeRole;
            EscapeScenarioType escapeScenario = GetEscapeScenario(oldRole);

            PlayerEscapingEventArgs escapingEvent = new PlayerEscapingEventArgs(
                player.ReferenceHub,
                oldRole,
                newRole,
                escapeScenario,
                escapeZone);

            PlayerEvents.OnEscaping(escapingEvent);
            if (!escapingEvent.IsAllowed)
            {
                return false;
            }

            EscapingObjectiveEventArgs objectiveEscapingEvent = new EscapingObjectiveEventArgs(
                player.ReferenceHub,
                player.Faction,
                0f,
                0f,
                oldRole,
                newRole,
                false);

            ObjectiveEvents.OnEscapingCompleting(objectiveEscapingEvent);
            if (!objectiveEscapingEvent.IsAllowed)
            {
                return false;
            }

            _customEscapedPlayers.Add(player.PlayerId);
            MarkPlayerEligibleForFilmmaker(player);

            player.SetRole(newRole, RoleChangeReason.Escaped, RoleSpawnFlags.All);

            PlayerEscapedEventArgs escapedEvent = new PlayerEscapedEventArgs(
                player.ReferenceHub,
                oldRole,
                newRole,
                escapeScenario,
                escapeZone);

            PlayerEvents.OnEscaped(escapedEvent);

            EscapedObjectiveEventArgs objectiveEscapedEvent = new EscapedObjectiveEventArgs(
                player.ReferenceHub,
                objectiveEscapingEvent.Faction,
                objectiveEscapingEvent.InfluenceToGrant,
                objectiveEscapingEvent.TimeToGrant,
                objectiveEscapingEvent.SendToPlayers,
                oldRole,
                newRole);

            ObjectiveEvents.OnEscapedCompleted(objectiveEscapedEvent);

            LabLogger.Info(string.Format(
                "Custom emergency escape processed for {0} from role {1}.",
                player.LogName,
                oldRole));

            return true;
        }

        private void ExecutePurge(EmergencyEscapeConfig config)
        {
            _purgeExecuted = true;

            int purgedPlayers = 0;
            foreach (Player player in Player.ReadyList)
            {
                if (player == null || player.IsHost || player.IsDummy || !player.IsAlive)
                {
                    continue;
                }

                if (!player.Kill(config.PurgeKillReason))
                {
                    player.Kill();
                }

                purgedPlayers++;
            }

            _isEmergencyEscapeActive = false;
            _isMonitoringRound = false;
            _nextEscapeCheckAt = 0f;
            StopAudioLoop();
            UnlockRoundAfterEmergency();

            LabLogger.Info(string.Format(
                "Emergency escape purge executed. Killed {0} players.",
                purgedPlayers));
        }

        private void PlayCassie(EmergencyEscapeConfig config)
        {
            string ttsMessage = config.CassieTtsMessage ?? string.Empty;
            string subtitles = config.CassieSubtitles ?? string.Empty;

            if (ttsMessage.Length == 0 && subtitles.Length == 0)
            {
                return;
            }

            Announcer.Message(ttsMessage, subtitles, config.PlayCassieBackground, 0f, 0f);
        }

        private void UpdateTextChatCountdownMessages(EmergencyEscapeConfig config, double elapsedSeconds)
        {
            double purgeDelaySeconds = Math.Max(0d, config.PurgeDelaySeconds);
            double remainingSeconds = Math.Max(0d, purgeDelaySeconds - (elapsedSeconds - _emergencyStartedAtSeconds));

            if (!_oneMinuteChatMessageSent && purgeDelaySeconds >= 60d && remainingSeconds <= 60d)
            {
                _oneMinuteChatMessageSent = true;
                TextChatBridge.SendToAll(OneMinuteRemainingChatMessage);
            }

            if (!_thirtySecondsChatMessageSent && purgeDelaySeconds >= 30d && remainingSeconds <= 30d)
            {
                _thirtySecondsChatMessageSent = true;
                TextChatBridge.SendToAll(ThirtySecondsRemainingChatMessage);
            }
        }

        private string BuildEmergencyBroadcastMessageLegacy(int remainingSeconds)
        {
            TimeSpan remaining = TimeSpan.FromSeconds(remainingSeconds);

            return string.Format(
                "<align=center><size=42><color=#F0C545><b>最终紧急撤离已启动</b></color></size>\n" +
                "<size=28><color=#FFFFFF>设施清除倒计时 <color=#FF5C5C><b>{0:mm\\:ss}</b></color></color></size>\n" +
                "<size=22><color=#FFFC18>请立即前往地表逃生区撤离</color></size>\n" +
                "<size=20><color=#C9E7FF>撤离期间所有阵营和角色均可离场</color></size></align>",
                remaining);
        }

        private void ApplyFacilityLightColor(string colorHex)
        {
            Color color;
            string resolvedHex = string.IsNullOrWhiteSpace(colorHex) ? DefaultLightColorHex : colorHex;

            if (!ColorUtility.TryParseHtmlString(resolvedHex, out color))
            {
                LabLogger.Warn(string.Format(
                    "Failed to parse emergency light color '{0}', falling back to {1}.",
                    resolvedHex,
                    DefaultLightColorHex));

                ColorUtility.TryParseHtmlString(DefaultLightColorHex, out color);
            }

            Map.SetColorOfLights(color);
        }

        private string BuildEmergencyBroadcastMessage(int remainingSeconds)
        {
            TimeSpan remaining = TimeSpan.FromSeconds(remainingSeconds);

            return string.Format(
                "<align=center><size=42><color=#F0C545><b>\u6700\u7EC8\u7D27\u6025\u64A4\u79BB\u5DF2\u542F\u52A8</b></color></size>\n" +
                "<size=28><color=#FFFFFF>\u8BBE\u65BD\u51C0\u5316\u5012\u8BA1\u65F6 <color=#FF5C5C><b>{0:mm\\:ss}</b></color></color></size>\n" +
                "<size=22><color=#FFFC18>\u8BF7\u7ACB\u5373\u524D\u5F80\u5730\u8868\u64A4\u79BB\u70B9</color></size>\n" +
                "<size=20><color=#C9E7FF>\u64A4\u79BB\u671F\u95F4\u6240\u6709\u9635\u8425\u548C\u89D2\u8272\u5747\u53EF\u64A4\u79BB</color></size></align>",
                remaining);
        }

        private void StartAudioLoop(EmergencyEscapeConfig config)
        {
            string resolvedAudioPath;
            string selectedDisplayPath;
            if (!TrySelectAudioPath(config, out resolvedAudioPath, out selectedDisplayPath))
            {
                return;
            }

            if (!EnsureAudioClipLoaded(resolvedAudioPath))
            {
                return;
            }

            AudioPlayer audioPlayer = AudioPlayer.CreateOrGet(AudioPlayerName);
            if (audioPlayer == null)
            {
                LabLogger.Error("Failed to create emergency escape audio player.");
                return;
            }

            audioPlayer.GetOrAddSpeaker("Main", isSpatial: false, maxDistance: 5000f);
            audioPlayer.RemoveAllClips();
            audioPlayer.AddClip(AudioClipName, loop: true);

            LabLogger.Info(string.Format(
                "Emergency escape audio selected: {0}",
                selectedDisplayPath));
        }

        private void StopAudioLoop()
        {
            AudioPlayer audioPlayer;
            if (!AudioPlayer.TryGet(AudioPlayerName, out audioPlayer) || audioPlayer == null)
            {
                return;
            }

            audioPlayer.RemoveAllClips();
            audioPlayer.Destroy();
        }

        private bool EnsureAudioClipLoaded(string resolvedAudioPath)
        {
            if (string.Equals(_loadedAudioPath, resolvedAudioPath, StringComparison.OrdinalIgnoreCase) &&
                AudioClipStorage.AudioClips.ContainsKey(AudioClipName))
            {
                return true;
            }

            if (AudioClipStorage.AudioClips.ContainsKey(AudioClipName))
            {
                AudioClipStorage.DestroyClip(AudioClipName);
            }

            if (!AudioClipStorage.LoadClip(resolvedAudioPath, AudioClipName))
            {
                LabLogger.Error(string.Format(
                    "Failed to load emergency escape audio clip from {0}. Ensure it is a mono 48kHz .ogg file.",
                    resolvedAudioPath));
                return false;
            }

            _loadedAudioPath = resolvedAudioPath;
            return true;
        }

        private bool TrySelectAudioPath(EmergencyEscapeConfig config, out string resolvedAudioPath, out string selectedDisplayPath)
        {
            List<AudioCandidate> configuredCandidates = GetConfiguredAudioCandidates(config);
            if (configuredCandidates.Count == 0)
            {
                LabLogger.Warn("Emergency escape audio_file_paths is empty. Skipping audio playback.");
                resolvedAudioPath = null;
                selectedDisplayPath = null;
                return false;
            }

            LabLogger.Info(string.Format(
                "Emergency escape configured audio candidates count: {0}",
                configuredCandidates.Count));

            List<AudioCandidate> validCandidates = new List<AudioCandidate>();
            for (int i = 0; i < configuredCandidates.Count; i++)
            {
                AudioCandidate candidate = configuredCandidates[i];
                LabLogger.Info(string.Format(
                    "Emergency escape audio candidate [{0}/{1}] raw='{2}' resolved='{3}'",
                    i + 1,
                    configuredCandidates.Count,
                    candidate.ConfiguredPath,
                    candidate.ResolvedPath));

                if (!candidate.Exists)
                {
                    LabLogger.Warn(string.Format(
                        "Configured emergency escape audio file was not found and will be ignored: {0}",
                        candidate.ResolvedPath));
                    continue;
                }

                validCandidates.Add(candidate);
            }

            if (validCandidates.Count == 0)
            {
                LabLogger.Error(string.Format(
                    "Emergency escape valid audio candidates count: 0 / {0}",
                    configuredCandidates.Count));
                LabLogger.Error("No valid emergency escape audio files were found in the configured list.");
                resolvedAudioPath = null;
                selectedDisplayPath = null;
                return false;
            }

            LabLogger.Info(string.Format(
                "Emergency escape valid audio candidates count: {0} / {1}",
                validCandidates.Count,
                configuredCandidates.Count));

            for (int i = 0; i < validCandidates.Count; i++)
            {
                LabLogger.Info(string.Format(
                    "Emergency escape valid audio candidate [{0}/{1}]: {2}",
                    i + 1,
                    validCandidates.Count,
                    validCandidates[i].ResolvedPath));
            }

            if (_forcedAudioCandidateIndex.HasValue)
            {
                int forcedIndex = _forcedAudioCandidateIndex.Value;
                if (forcedIndex >= 0 && forcedIndex < configuredCandidates.Count)
                {
                    AudioCandidate forcedCandidate = configuredCandidates[forcedIndex];
                    if (!forcedCandidate.Exists)
                    {
                        LabLogger.Error(string.Format(
                            "Forced emergency escape audio candidate #{0} was selected for this round but the file was not found: {1}",
                            forcedIndex + 1,
                            forcedCandidate.ResolvedPath));
                        resolvedAudioPath = null;
                        selectedDisplayPath = null;
                        return false;
                    }

                    resolvedAudioPath = forcedCandidate.ResolvedPath;
                    selectedDisplayPath = string.Format(
                        "#{0}: {1}",
                        forcedIndex + 1,
                        forcedCandidate.ConfiguredPath);
                    return true;
                }

                LabLogger.Warn(string.Format(
                    "Forced emergency escape audio candidate #{0} is outside the configured range 1-{1}. Falling back to random selection.",
                    forcedIndex + 1,
                    configuredCandidates.Count));
                _forcedAudioCandidateIndex = null;
            }

            AudioCandidate selectedCandidate = validCandidates[UnityEngine.Random.Range(0, validCandidates.Count)];
            resolvedAudioPath = selectedCandidate.ResolvedPath;
            selectedDisplayPath = selectedCandidate.ConfiguredPath;
            return true;
        }

        private List<AudioCandidate> GetConfiguredAudioCandidates(EmergencyEscapeConfig config)
        {
            List<AudioCandidate> candidates = new List<AudioCandidate>();
            if (config == null || config.AudioFilePaths == null)
            {
                return candidates;
            }

            for (int i = 0; i < config.AudioFilePaths.Count; i++)
            {
                string configuredPath = config.AudioFilePaths[i];
                if (string.IsNullOrWhiteSpace(configuredPath))
                {
                    continue;
                }

                string resolvedPath = ResolveAudioFilePath(configuredPath);
                candidates.Add(new AudioCandidate(
                    configuredPath,
                    resolvedPath,
                    File.Exists(resolvedPath)));
            }

            return candidates;
        }

        private string ResolveAudioFilePath(string configuredPath)
        {
            if (Path.IsPathRooted(configuredPath))
            {
                return configuredPath;
            }

            string pluginDirectory = Path.GetDirectoryName(_plugin.FilePath);
            if (!string.IsNullOrEmpty(pluginDirectory))
            {
                return Path.GetFullPath(Path.Combine(pluginDirectory, configuredPath));
            }

            return Path.GetFullPath(configuredPath);
        }

        private bool TryGetEscapeZone(Vector3 position, out Bounds escapeZone)
        {
            foreach (Bounds zone in Map.EscapeZones)
            {
                if (zone.Contains(position))
                {
                    escapeZone = zone;
                    return true;
                }
            }

            escapeZone = default(Bounds);
            return false;
        }

        private EscapeScenarioType GetEscapeScenario(RoleTypeId role)
        {
            switch (role)
            {
                case RoleTypeId.ClassD:
                    return EscapeScenarioType.ClassD;
                case RoleTypeId.Scientist:
                    return EscapeScenarioType.Scientist;
                default:
                    return EscapeScenarioType.Custom;
            }
        }

        private void StoreAndLockRound()
        {
            if (!_storedPreviousRoundLockState)
            {
                _previousRoundLockState = Round.IsLocked;
                _storedPreviousRoundLockState = true;
            }

            Round.IsLocked = true;
        }

        private void EnsureRoundLockedWhileEmergencyActive()
        {
            if (_isEmergencyEscapeActive && !Round.IsLocked)
            {
                Round.IsLocked = true;
            }
        }

        private void RestoreRoundLock()
        {
            if (!_storedPreviousRoundLockState)
            {
                return;
            }

            Round.IsLocked = _previousRoundLockState;
            _storedPreviousRoundLockState = false;
        }

        private void UnlockRoundAfterEmergency()
        {
            Round.IsLocked = false;
            _previousRoundLockState = false;
            _storedPreviousRoundLockState = false;
        }

        private sealed class CustomEvacuationZoneEntry
        {
            public string Id;
            public Bounds Zone;
            public Func<Player, bool> PlayerFilter;
            public float RequiredStandSeconds;
            public string CountdownText;
            public Dictionary<string, float> StandingSince;
            public Dictionary<string, int> LastCountdownSecond;
            public HashSet<int> EscapedPlayerIds;
        }

        private sealed class AudioCandidate
        {
            public AudioCandidate(string configuredPath, string resolvedPath, bool exists)
            {
                ConfiguredPath = configuredPath;
                ResolvedPath = resolvedPath;
                Exists = exists;
            }

            public string ConfiguredPath { get; private set; }

            public string ResolvedPath { get; private set; }

            public bool Exists { get; private set; }
        }
    }
}
