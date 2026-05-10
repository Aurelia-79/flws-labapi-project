using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using CustomPlayerEffects;
using InventorySystem.Items;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Features.Console;
using LabApi.Features.Extensions;
using LabApi.Features.Wrappers;
using LabApi.Loader;
using MapGeneration;
using PlayerRoles;
using UnityEngine;
using LabLogger = LabApi.Features.Console.Logger;

namespace Omaga1
{
    public sealed class LawLeftHandController : MonoBehaviour
    {
        private const string ForceUsageText = "用法：llh_force o4 <玩家>，llh_force suspect|hammer|law|evidence，或 llh_force hammer|law commander|sergeant|private [玩家]";

        private readonly System.Random random = new System.Random();
        private readonly HsmHintService hints = new HsmHintService();
        private readonly AudioPlayerBridge audio = new AudioPlayerBridge();

        private readonly Dictionary<ushort, RoundEvidence> evidenceByPickupSerial = new Dictionary<ushort, RoundEvidence>();
        private readonly Dictionary<string, HashSet<int>> discoveredEvidenceByUser = new Dictionary<string, HashSet<int>>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<int> submittedEvidenceIds = new HashSet<int>();
        private readonly List<RoundEvidence> submittedEvidence = new List<RoundEvidence>();
        private readonly Dictionary<string, SpecialMemberState> specialMembers = new Dictionary<string, SpecialMemberState>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> originalCustomInfo = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, PlayerInfoArea> originalInfoArea = new Dictionary<string, PlayerInfoArea>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float> sergeantCooldownUntil = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<ushort, RoundEvidence> evidenceByItemSerial = new Dictionary<ushort, RoundEvidence>();

        private LawLeftHandPlugin plugin;
        private LawLeftHandConfig Config { get { return plugin.Config ?? new LawLeftHandConfig(); } }

        private string configDirectory;
        private string pluginDirectory;
        private string o4UserId = string.Empty;
        private string suspectUserId = string.Empty;
        private bool hammerCalled;
        private bool suspectTaskComplete;
        private bool lawCalled;
        private bool lawMayCuffO4;
        private bool lawHostileToFacility;
        private bool o4Captured;
        private SpecialTeamKind pendingWaveTeam;
        private Coroutine captureCoroutine;

        public void Initialize(LawLeftHandPlugin owner)
        {
            plugin = owner;
            configDirectory = owner.GetConfigDirectory().FullName;
            pluginDirectory = ResolvePluginDirectory(owner);

            LoadAudio();
        }

        public void BeginRound()
        {
            ResetRoundState();
            LoadAudio();

            StartCoroutine(BeginRoundDelayed());
        }

        public void ResetRoundState()
        {
            StopAllCoroutines();

            captureCoroutine = null;
            DestroyEvidencePickups();
            RestoreAllIdentities();
            hints.ClearAll();

            evidenceByPickupSerial.Clear();
            evidenceByItemSerial.Clear();
            discoveredEvidenceByUser.Clear();
            submittedEvidenceIds.Clear();
            submittedEvidence.Clear();
            specialMembers.Clear();
            sergeantCooldownUntil.Clear();

            o4UserId = string.Empty;
            suspectUserId = string.Empty;
            hammerCalled = false;
            suspectTaskComplete = false;
            lawCalled = false;
            lawMayCuffO4 = false;
            lawHostileToFacility = false;
            o4Captured = false;
            pendingWaveTeam = SpecialTeamKind.None;
        }

        public bool TryCallHammer(Player player, out string response)
        {
            if (player == null)
            {
                response = "只能由玩家在客户端控制台执行。";
                return false;
            }

            if (!HasEnoughPlayersForAutomaticFeatures())
            {
                response = AutomaticFeatureDisabledResponse();
                return false;
            }

            if (!IsO4(player))
            {
                response = "你不是O4指挥官。";
                return false;
            }

            if (hammerCalled)
            {
                response = "落锤特遣队已经被呼叫。";
                return false;
            }

            if (!IsInBroadcastRoom(player))
            {
                response = "你必须在广播室内呼叫落锤特遣队。";
                return false;
            }

            hammerCalled = true;
            response = "呼叫成功，落锤特遣队将在 "
                + Config.HammerCallDelaySeconds.ToString("0", CultureInfo.InvariantCulture)
                + " 秒后刷新。";

            Broadcast("O4指挥官已在广播室呼叫落锤特遣队。");
            StartCoroutine(CallHammerAfterDelay());
            return true;
        }

        public bool TrySubmitEvidence(Player player, out string response)
        {
            if (player == null)
            {
                response = "只能由玩家在客户端控制台执行。";
                return false;
            }

            if (!HasEnoughPlayersForAutomaticFeatures())
            {
                response = AutomaticFeatureDisabledResponse();
                return false;
            }

            if (!IsSuspect(player))
            {
                response = "只有嫌疑科研可以提交证据。";
                return false;
            }

            if (suspectTaskComplete)
            {
                response = "证据任务已经完成，继续提交没有效果。";
                return false;
            }

            string userId = NormalizeUserId(player);
            HashSet<int> discovered;
            if (!discoveredEvidenceByUser.TryGetValue(userId, out discovered) || discovered.Count == 0)
            {
                response = "你还没有捡到任何证据对讲机。";
                return false;
            }

            RoundEvidence candidate = null;
            foreach (int id in discovered)
            {
                if (!submittedEvidenceIds.Contains(id))
                {
                    candidate = evidenceByPickupSerial.Values.FirstOrDefault(e => e.RoundId == id);
                    if (candidate != null)
                    {
                        break;
                    }
                }
            }

            if (candidate == null)
            {
                response = "你捡到的证据已经全部提交过，不能重复提交。";
                return false;
            }

            submittedEvidenceIds.Add(candidate.RoundId);
            submittedEvidence.Add(candidate);

            int needed = Math.Max(1, Config.RequiredEvidenceSubmissions);
            response = "证据已提交："
                + submittedEvidence.Count.ToString(CultureInfo.InvariantCulture)
                + "/"
                + needed.ToString(CultureInfo.InvariantCulture);

            ShowTemporary(player, "证据已提交\n" + candidate.Text);

            if (submittedEvidence.Count >= needed)
            {
                suspectTaskComplete = true;
                EvaluateSubmittedEvidence(player);
            }

            return true;
        }

        public bool TryCallLawLeftHand(Player player, out string response)
        {
            if (player == null)
            {
                response = "只能由玩家在客户端控制台执行。";
                return false;
            }

            if (!HasEnoughPlayersForAutomaticFeatures())
            {
                response = AutomaticFeatureDisabledResponse();
                return false;
            }

            if (!IsSuspect(player))
            {
                response = "只有嫌疑科研可以呼叫律法左手。";
                return false;
            }

            if (!suspectTaskComplete)
            {
                response = "你还没有提交满证据。";
                return false;
            }

            if (lawCalled)
            {
                response = "律法左手已经被呼叫。";
                return false;
            }

            lawCalled = true;
            response = "律法左手特遣队已呼叫。";
            Broadcast("嫌疑科研已呼叫律法左手特遣队。");

            string spawnResponse;
            if (!SpawnMtfWaveFor(SpecialTeamKind.LawLeftHand, out spawnResponse))
            {
                lawCalled = false;
                response = spawnResponse;
                return false;
            }

            return true;
        }

        public bool TryForceAction(IReadOnlyList<string> arguments, Player senderPlayer, out string response)
        {
            if (arguments == null || arguments.Count < 1)
            {
                response = ForceUsageText;
                return false;
            }

            string action = arguments[0];
            string normalized = (action ?? string.Empty).Trim().ToLowerInvariant();
            SpecialTeamKind forcedTeam;
            if (TryParseTeam(normalized, out forcedTeam) && arguments.Count >= 2)
            {
                SpecialMemberRank forcedRank;
                if (!TryParseRank(arguments[1], out forcedRank))
                {
                    response = "职位参数错误：commander|sergeant|private";
                    return false;
                }

                Player target = ResolveForceTarget(arguments, 2, senderPlayer);
                if (target == null)
                {
                    response = "找不到目标玩家。用法：llh_force hammer|law commander|sergeant|private [玩家]";
                    return false;
                }

                ApplyForcedSpecialMember(target, forcedTeam, forcedRank);
                response = "已将 " + target.Nickname + " 刷新为 " + GetTeamDisplayName(forcedTeam) + "-" + GetRankDisplayName(forcedRank) + "。";
                return true;
            }

            if (normalized == "o4" || normalized == "o4commander" || normalized == "o4指挥官")
            {
                if (arguments.Count < 2)
                {
                    response = "缺少目标玩家。用法：llh_force o4 <玩家>";
                    return false;
                }

                Player target = ResolveForceTarget(arguments, 1, senderPlayer);
                if (target == null)
                {
                    response = "找不到目标玩家。用法：llh_force o4 <玩家>";
                    return false;
                }

                ApplyO4Commander(target);
                response = "已将 " + target.Nickname + " 指定为 O4 指挥官。";
                return true;
            }

            if (normalized == "suspect" || normalized == "scientist" || normalized == "嫌疑科研")
            {
                SelectSuspectScientist();
                response = "已重新选择并刷新嫌疑科研。";
                return true;
            }

            if (normalized == "hammer" || normalized == "h" || normalized == "落锤")
            {
                if (!TryCallExternalHammerDawn(out response))
                {
                    return false;
                }

                hammerCalled = true;
                response = "已强制刷新 HammerDawnSec 的 Nu-7 落锤。";
                Broadcast("管理员已强制刷新落锤特遣队。");
                return true;
            }

            if (normalized == "law" || normalized == "left" || normalized == "律法左手")
            {
                if (!SpawnMtfWaveFor(SpecialTeamKind.LawLeftHand, out response))
                {
                    return false;
                }

                lawCalled = true;
                response = "已强制刷新律法左手特遣队。";
                Broadcast("管理员已强制刷新律法左手特遣队。");
                return true;
            }

            if (normalized == "evidence" || normalized == "ev" || normalized == "证据")
            {
                SpawnEvidenceForRound();
                response = "已重新刷新本局证据。";
                return true;
            }

            response = ForceUsageText;
            return false;
        }

        public void HandleWaveRespawning(WaveRespawningEventArgs ev)
        {
            if (pendingWaveTeam == SpecialTeamKind.None || ev == null || ev.Wave == null)
            {
                return;
            }

            if (ev.Wave.Faction != Faction.FoundationStaff)
            {
                return;
            }

            Broadcast(pendingWaveTeam == SpecialTeamKind.HammerDown
                ? "落锤特遣队正在进入设施。"
                : "律法左手特遣队正在进入设施。");
        }

        public void HandleWaveRespawned(WaveRespawnedEventArgs ev)
        {
            if (pendingWaveTeam == SpecialTeamKind.None || ev == null || ev.Wave == null)
            {
                return;
            }

            if (ev.Wave.Faction != Faction.FoundationStaff)
            {
                return;
            }

            SpecialTeamKind team = pendingWaveTeam;
            pendingWaveTeam = SpecialTeamKind.None;

            AssignSpecialTeam(team, ev.Players);

            if (team == SpecialTeamKind.HammerDown)
            {
                PlayCassie(Config.HammerCassieEnabled, Config.HammerCassieMessage, Config.HammerCassieSubtitle);
                audio.PlayGlobal(Config.HammerEntryMusicAlias, Config.HammerEntryMusicVolume);
            }
            else if (team == SpecialTeamKind.LawLeftHand)
            {
                Broadcast(Config.LawEngagementBroadcastText);
                PlayCassie(Config.LawLeftHandCassieEnabled, Config.LawLeftHandCassieMessage, Config.LawLeftHandCassieSubtitle);
                audio.PlayGlobal(Config.LawLeftHandEntryMusicAlias, Config.LawLeftHandEntryMusicVolume);
                EnsureCaptureCoroutine();
            }
        }

        public void HandlePlayerLeft(PlayerLeftEventArgs ev)
        {
            if (ev == null || ev.Player == null)
            {
                return;
            }

            string userId = NormalizeUserId(ev.Player);
            specialMembers.Remove(userId);
            discoveredEvidenceByUser.Remove(userId);
            sergeantCooldownUntil.Remove(userId);
            ClearPrimaryIdentityIfNeeded(ev.Player, userId);
        }

        public void HandlePlayerDeath(PlayerDeathEventArgs ev)
        {
            if (ev == null || ev.Player == null)
            {
                return;
            }

            string userId = NormalizeUserId(ev.Player);
            ClearPrimaryIdentityIfNeeded(ev.Player, userId);
        }

        public void HandlePlayerChangingRole(PlayerChangingRoleEventArgs ev)
        {
            if (ev == null || ev.Player == null)
            {
                return;
            }

            if (ev.NewRole == RoleTypeId.Spectator || ev.NewRole == RoleTypeId.None)
            {
                string userId = NormalizeUserId(ev.Player);
                specialMembers.Remove(userId);
                hints.RemovePersistent(ev.Player);
                hints.RemovePersistent(ev.Player, "law_left_hand_evidence");
            }
        }

        private void ClearPrimaryIdentityIfNeeded(Player player, string userId)
        {
            if (player == null)
            {
                return;
            }

            if (string.IsNullOrEmpty(userId))
            {
                userId = NormalizeUserId(player);
            }

            bool cleared = false;
            if (string.Equals(o4UserId, userId, StringComparison.OrdinalIgnoreCase))
            {
                o4UserId = string.Empty;
                cleared = true;
            }

            if (string.Equals(suspectUserId, userId, StringComparison.OrdinalIgnoreCase))
            {
                suspectUserId = string.Empty;
                cleared = true;
            }

            if (!cleared)
            {
                return;
            }

            RestoreIdentity(player);
            hints.RemovePersistent(player);
            hints.RemovePersistent(player, "law_left_hand_evidence");
            discoveredEvidenceByUser.Remove(userId);
        }

        public void HandlePlayerChangedItem(PlayerChangedItemEventArgs ev)
        {
            if (ev == null || ev.Player == null)
            {
                return;
            }

            UpdateHeldEvidenceHint(ev.Player, ev.NewItem);
        }

        public void HandlePlayerPickingUpItem(PlayerPickingUpItemEventArgs ev)
        {
            if (ev == null || ev.Player == null || ev.Pickup == null)
            {
                return;
            }

            if (ev.Pickup.Type != ItemType.Radio)
            {
                return;
            }

            RoundEvidence evidence;
            if (!evidenceByPickupSerial.TryGetValue(ev.Pickup.Serial, out evidence))
            {
                return;
            }

            string userId = NormalizeUserId(ev.Player);
            HashSet<int> discovered;
            if (!discoveredEvidenceByUser.TryGetValue(userId, out discovered))
            {
                discovered = new HashSet<int>();
                discoveredEvidenceByUser[userId] = discovered;
            }

            discovered.Add(evidence.RoundId);
            RegisterHeldEvidence(ev.Pickup, evidence);
            StartCoroutine(RegisterEvidenceItemAfterPickup(ev.Player, evidence));
            ShowTemporary(ev.Player, "你发现了一份证据\n" + evidence.Text);
        }

        public void HandlePlayerDroppingItem(PlayerDroppingItemEventArgs ev)
        {
            if (ev == null || ev.Player == null || ev.Item == null || ev.Item.Type != ItemType.Radio)
            {
                return;
            }

            SpecialMemberState state;
            if (!specialMembers.TryGetValue(NormalizeUserId(ev.Player), out state))
            {
                return;
            }

            if (state.Team != SpecialTeamKind.HammerDown)
            {
                return;
            }

            if (state.Rank == SpecialMemberRank.Commander)
            {
                HandleHammerCommanderSkill(ev, state);
                return;
            }

            if (state.Rank == SpecialMemberRank.Sergeant)
            {
                HandleHammerSergeantSkill(ev);
            }
        }

        public void HandlePlayerCuffing(PlayerCuffingEventArgs ev)
        {
            if (ev == null || ev.Player == null || ev.Target == null)
            {
                return;
            }

            if (lawMayCuffO4 && IsLawMember(ev.Player) && IsO4(ev.Target))
            {
                ev.IsAllowed = true;
            }
        }

        public void HandlePlayerCuffed(PlayerCuffedEventArgs ev)
        {
            if (ev == null || ev.Player == null || ev.Target == null)
            {
                return;
            }

            if (lawMayCuffO4 && IsLawMember(ev.Player) && IsO4(ev.Target))
            {
                ShowTemporary(ev.Player, "已束缚O4指挥官\n带他去地表撤离点完成抓捕。");
                ShowTemporary(ev.Target, "你已被律法左手束缚\n他们可以带你去地表撤离点。");
                EnsureCaptureCoroutine();
            }
        }

        public void HandlePlayerHurting(PlayerHurtingEventArgs ev)
        {
            if (ev == null || ev.Player == null || ev.Attacker == null)
            {
                return;
            }

            if (lawHostileToFacility)
            {
                bool attackerLaw = IsLawMember(ev.Attacker);
                bool victimLaw = IsLawMember(ev.Player);
                if (attackerLaw != victimLaw)
                {
                    ev.IsAllowed = true;
                }

                return;
            }

            if (!lawCalled)
            {
                return;
            }

            bool lawAttacker = IsLawMember(ev.Attacker);
            bool lawVictim = IsLawMember(ev.Player);
            bool o4SideAttacker = IsO4SideMember(ev.Attacker);
            bool o4SideVictim = IsO4SideMember(ev.Player);
            if ((lawAttacker && o4SideVictim) || (o4SideAttacker && lawVictim))
            {
                ev.IsAllowed = true;
            }
        }

        private bool IsO4SideMember(Player player)
        {
            SpecialMemberState state;
            return IsO4(player)
                || IsExternalHammerDawnMember(player)
                || (player != null
                    && specialMembers.TryGetValue(NormalizeUserId(player), out state)
                    && state.Team == SpecialTeamKind.HammerDown);
        }

        private bool HasEnoughPlayersForAutomaticFeatures()
        {
            int requiredPlayers = Math.Max(0, Config.MinimumPlayersForAutomaticFeatures);
            return requiredPlayers <= 0 || GetReadyPlayerCount() >= requiredPlayers;
        }

        private int GetReadyPlayerCount()
        {
            return Player.ReadyList.Count(player => player != null);
        }

        private string AutomaticFeatureDisabledResponse()
        {
            return "当前局内玩家不足 "
                + Math.Max(0, Config.MinimumPlayersForAutomaticFeatures).ToString(CultureInfo.InvariantCulture)
                + " 人，律法左手流程未启用；低人数时只能通过 RA 强制刷新。";
        }

        private IEnumerator BeginRoundDelayed()
        {
            yield return new WaitForSeconds(1.5f);

            if (!HasEnoughPlayersForAutomaticFeatures())
            {
                LabLogger.Info("LawLeftHand automatic round setup skipped: " + AutomaticFeatureDisabledResponse());
                yield break;
            }

            SelectO4Commander();
            SelectSuspectScientist();
            SpawnEvidenceForRound();
        }

        private IEnumerator CallHammerAfterDelay()
        {
            yield return new WaitForSeconds(Math.Max(0f, Config.HammerCallDelaySeconds));
            if (!HasEnoughPlayersForAutomaticFeatures())
            {
                hammerCalled = false;
                Broadcast(AutomaticFeatureDisabledResponse());
                yield break;
            }

            string response;
            if (!TryCallExternalHammerDawn(out response))
            {
                hammerCalled = false;
                LabLogger.Warn("LawLeftHand failed to call HammerDawnSec wave: " + response);
                Broadcast(response);
            }
        }

        private IEnumerator CaptureCheckLoop()
        {
            while (!o4Captured)
            {
                yield return new WaitForSeconds(Math.Max(0.1f, Config.CaptureCheckIntervalSeconds));
                CheckO4Capture();
            }
        }

        private void SelectO4Commander()
        {
            List<Player> scientists = Player.ReadyList
                .Where(p => p != null && p.Role == RoleTypeId.Scientist)
                .ToList();

            if (scientists.Count == 0)
            {
                LabLogger.Warn("LawLeftHand could not select O4 commander: no Scientist players.");
                o4UserId = string.Empty;
                return;
            }

            Player player = scientists[random.Next(scientists.Count)];
            ApplyO4Commander(player);
        }

        private void ApplyO4Commander(Player player)
        {
            if (player == null)
            {
                return;
            }

            string userId = NormalizeUserId(player);
            Player oldO4 = GetO4();
            if (oldO4 != null && oldO4 != player)
            {
                RestoreIdentity(oldO4);
                hints.RemovePersistent(oldO4);
                hints.RemovePersistent(oldO4, "law_left_hand_evidence");
            }

            if (string.Equals(suspectUserId, userId, StringComparison.OrdinalIgnoreCase))
            {
                suspectUserId = string.Empty;
            }

            specialMembers.Remove(userId);
            sergeantCooldownUntil.Remove(userId);
            hints.RemovePersistent(player);
            hints.RemovePersistent(player, "law_left_hand_evidence");

            o4UserId = userId;
            SaveOriginalIdentity(player);

            if (player.Role != RoleTypeId.Scientist)
            {
                player.SetRole(RoleTypeId.Scientist, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.All);
                StartCoroutine(ApplyO4CommanderAfterRole(player));
                return;
            }

            ApplyO4CommanderIdentityAndLoadout(player);
        }

        private IEnumerator ApplyO4CommanderAfterRole(Player player)
        {
            yield return new WaitForSeconds(0.4f);

            if (player == null || !IsO4(player))
            {
                yield break;
            }

            ApplyO4CommanderIdentityAndLoadout(player);
        }

        private void ApplyO4CommanderIdentityAndLoadout(Player player)
        {
            if (player == null || !IsO4(player))
            {
                return;
            }

            SetCustomInfo(player, Config.O4CustomInfo);
            ShowRoleHint(player, Config.O4HintText);
            player.AddItem(ItemType.KeycardFacilityManager);

            Vector3 spawnPosition;
            float rotation;
            if (RoleTypeId.FacilityGuard.TryGetRandomSpawnPoint(out spawnPosition, out rotation))
            {
                StartCoroutine(TeleportAfterRoleSettles(player, spawnPosition));
            }

            player.SendBroadcast("你被选为O4指挥官。", Config.BroadcastDurationSeconds, shouldClearPrevious: false);
        }

        private void SelectSuspectScientist()
        {
            Player oldSuspect = string.IsNullOrEmpty(suspectUserId) ? null : Player.Get(suspectUserId);
            if (oldSuspect != null)
            {
                RestoreIdentity(oldSuspect);
                hints.RemovePersistent(oldSuspect);
                hints.RemovePersistent(oldSuspect, "law_left_hand_evidence");
            }

            List<Player> classD = Player.ReadyList
                .Where(p => p != null && p.Role == RoleTypeId.ClassD)
                .ToList();

            if (classD.Count == 0)
            {
                LabLogger.Warn("LawLeftHand could not select suspect scientist: no Class-D players.");
                suspectUserId = string.Empty;
                return;
            }

            Player player = classD[random.Next(classD.Count)];
            suspectUserId = NormalizeUserId(player);
            SaveOriginalIdentity(player);
            player.SetRole(RoleTypeId.Scientist, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.All);

            StartCoroutine(ApplySuspectIdentityAfterRole(player));
        }

        private IEnumerator ApplySuspectIdentityAfterRole(Player player)
        {
            yield return new WaitForSeconds(0.4f);

            if (player == null || !IsSuspect(player))
            {
                yield break;
            }

            SetCustomInfo(player, Config.SuspectCustomInfo);
            ShowRoleHint(player, Config.SuspectHintText);
            player.SendBroadcast("你被选为嫌疑科研。", Config.BroadcastDurationSeconds, shouldClearPrevious: false);
        }

        private IEnumerator TeleportAfterRoleSettles(Player player, Vector3 position)
        {
            yield return new WaitForSeconds(0.25f);
            if (player != null && player.IsAlive)
            {
                player.Position = position + Vector3.up * 0.2f;
            }
        }

        private IEnumerator RegisterEvidenceItemAfterPickup(Player player, RoundEvidence evidence)
        {
            yield return new WaitForSeconds(0.2f);

            if (player == null || evidence == null)
            {
                yield break;
            }

            Item currentItem = player.CurrentItem;
            if (currentItem != null && currentItem.Type == ItemType.Radio)
            {
                evidenceByItemSerial[currentItem.Serial] = evidence;
                UpdateHeldEvidenceHint(player, currentItem);
            }
        }

        private void RegisterHeldEvidence(Item item, RoundEvidence evidence)
        {
            if (item == null || evidence == null)
            {
                return;
            }

            evidenceByItemSerial[item.Serial] = evidence;
        }

        private void RegisterHeldEvidence(Pickup pickup, RoundEvidence evidence)
        {
            if (pickup == null || evidence == null)
            {
                return;
            }

            evidenceByItemSerial[pickup.Serial] = evidence;
        }

        private void UpdateHeldEvidenceHint(Player player, Item item)
        {
            if (player == null)
            {
                return;
            }

            hints.RemovePersistent(player, "law_left_hand_evidence");

            if (item == null || item.Type != ItemType.Radio)
            {
                return;
            }

            RoundEvidence evidence;
            if (!evidenceByItemSerial.TryGetValue(item.Serial, out evidence))
            {
                return;
            }

            string text = Config.EvidenceHeldHintPrefix + "\n" + evidence.Text;
            hints.ShowPersistent(
                player,
                text,
                Config.EvidenceHeldHintFontSize,
                Config.EvidenceHeldHintYCoordinate,
                "law_left_hand_evidence");
        }

        private void SpawnEvidenceForRound()
        {
            DestroyEvidencePickups();

            List<EvidenceDefinition> candidates = EvidenceTextLoader.Load(
                Config.EvidenceTextFilePath,
                configDirectory,
                pluginDirectory);

            int spawnCount = Math.Max(1, Config.EvidenceSpawnCount);
            int fakeCount = Math.Max(0, Math.Min(Config.FakeEvidenceCount, spawnCount));

            List<EvidenceDefinition> selected = candidates
                .OrderBy(_ => random.Next())
                .Take(spawnCount)
                .ToList();

            while (selected.Count < spawnCount)
            {
                selected.Add(new EvidenceDefinition(selected.Count + 1, "临时证据记录 #" + (selected.Count + 1).ToString(CultureInfo.InvariantCulture)));
            }

            HashSet<int> fakeIndexes = new HashSet<int>(
                Enumerable.Range(0, selected.Count).OrderBy(_ => random.Next()).Take(fakeCount));

            List<Room> rooms = GetEvidenceSpawnRooms();
            if (rooms.Count == 0)
            {
                LabLogger.Warn("LawLeftHand could not spawn evidence: no valid rooms.");
                return;
            }

            for (int index = 0; index < selected.Count; index++)
            {
                Room room = rooms[random.Next(rooms.Count)];
                Vector3 position = room.Position + Vector3.up * Config.EvidenceSpawnHeightOffset + RandomSmallOffset();
                Pickup pickup = Pickup.Create(ItemType.Radio, position);
                if (pickup == null)
                {
                    continue;
                }

                pickup.Spawn();

                RoundEvidence evidence = new RoundEvidence(index + 1, selected[index].Text, fakeIndexes.Contains(index), pickup.Serial);
                evidenceByPickupSerial[pickup.Serial] = evidence;
            }

            LabLogger.Info("LawLeftHand spawned "
                + evidenceByPickupSerial.Count.ToString(CultureInfo.InvariantCulture)
                + " evidence radios. Fake evidence count: "
                + fakeCount.ToString(CultureInfo.InvariantCulture));
        }

        private List<Room> GetEvidenceSpawnRooms()
        {
            List<Room> rooms = new List<Room>();
            foreach (Room room in Room.List)
            {
                if (room == null || room.IsDestroyed)
                {
                    continue;
                }

                string zoneName = room.Zone.ToString();
                if (Config.EvidenceAvoidSurfaceRooms && zoneName.IndexOf("Surface", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continue;
                }

                string roomName = room.Name.ToString();
                if (!MatchesAnyKeyword(roomName, Config.EvidenceSpawnRoomNameKeywords))
                {
                    continue;
                }

                rooms.Add(room);
            }

            return rooms;
        }

        private static bool MatchesAnyKeyword(string text, IEnumerable<string> keywords)
        {
            if (keywords == null)
            {
                return true;
            }

            bool hasKeyword = false;
            foreach (string keyword in keywords)
            {
                if (string.IsNullOrWhiteSpace(keyword))
                {
                    continue;
                }

                hasKeyword = true;
                if ((text ?? string.Empty).IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return !hasKeyword;
        }

        private Vector3 RandomSmallOffset()
        {
            float x = (float)(random.NextDouble() * 2.0 - 1.0);
            float z = (float)(random.NextDouble() * 2.0 - 1.0);
            return new Vector3(x, 0f, z);
        }

        private bool TryCallExternalHammerDawn(out string response)
        {
            Type eventHandlerType = null;
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                eventHandlerType = assembly.GetType("HammerDawnSec.EventHandler", false);
                if (eventHandlerType != null)
                {
                    break;
                }
            }

            if (eventHandlerType == null)
            {
                response = "HammerDawnSec 插件未加载，无法呼叫 Nu-7 落锤。";
                return false;
            }

            MethodInfo method = eventHandlerType.GetMethod(
                "TrySpawnWave",
                BindingFlags.Public | BindingFlags.Static,
                null,
                new[] { typeof(string).MakeByRefType() },
                null);

            if (method == null)
            {
                response = "HammerDawnSec 插件版本不支持外部呼叫 Nu-7 落锤。";
                return false;
            }

            object[] parameters = { string.Empty };
            try
            {
                object result = method.Invoke(null, parameters);
                response = parameters[0] as string ?? string.Empty;
                return result is bool && (bool)result;
            }
            catch (Exception exception)
            {
                response = "调用 HammerDawnSec 刷新 Nu-7 落锤失败：" + exception.Message;
                return false;
            }
        }

        private bool IsExternalHammerDawnMember(Player player)
        {
            if (player == null)
            {
                return false;
            }

            Type customRoleType = null;
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                customRoleType = assembly.GetType("HammerDawnSec.CustomRole", false);
                if (customRoleType != null)
                {
                    break;
                }
            }

            if (customRoleType == null)
            {
                return false;
            }

            FieldInfo trackedPlayersField = customRoleType.GetField("TrackedPlayers", BindingFlags.Public | BindingFlags.Static);
            if (trackedPlayersField == null)
            {
                return false;
            }

            IDictionary trackedPlayers = trackedPlayersField.GetValue(null) as IDictionary;
            return trackedPlayers != null && trackedPlayers.Contains(player.NetworkId);
        }

        private bool SpawnMtfWaveFor(SpecialTeamKind team, out string response)
        {
            if (pendingWaveTeam != SpecialTeamKind.None)
            {
                response = "已有一个特殊波次正在等待刷新。";
                LabLogger.Warn("LawLeftHand tried to start a special wave while another one is pending.");
                return false;
            }

            if (RespawnWaves.PrimaryMtfWave == null)
            {
                response = "当前无法取得主要 MTF 波次。";
                LabLogger.Warn("Primary MTF wave is not available.");
                return false;
            }

            pendingWaveTeam = team;
            RespawnWaves.PrimaryMtfWave.InstantRespawn();
            response = "特殊波次已触发。";
            return true;
        }

        private void ApplyForcedSpecialMember(Player player, SpecialTeamKind team, SpecialMemberRank rank)
        {
            if (player == null || team == SpecialTeamKind.None || rank == SpecialMemberRank.None)
            {
                return;
            }

            RoleTypeId role = RoleTypeId.NtfPrivate;
            if (rank == SpecialMemberRank.Commander)
            {
                role = RoleTypeId.NtfCaptain;
            }
            else if (rank == SpecialMemberRank.Sergeant)
            {
                role = RoleTypeId.NtfSergeant;
            }

            player.SetRole(role, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.All);
            StartCoroutine(ApplyForcedSpecialMemberAfterRole(player, team, rank));
        }

        private IEnumerator ApplyForcedSpecialMemberAfterRole(Player player, SpecialTeamKind team, SpecialMemberRank rank)
        {
            yield return new WaitForSeconds(0.4f);

            if (player == null)
            {
                yield break;
            }

            string userId = NormalizeUserId(player);
            specialMembers[userId] = new SpecialMemberState(team, rank);

            if (team == SpecialTeamKind.HammerDown)
            {
                ApplyHammerMember(player, rank);
            }
            else if (team == SpecialTeamKind.LawLeftHand)
            {
                lawCalled = true;
                ApplyLawMember(player, rank);
                EnsureCaptureCoroutine();
            }
        }

        private Player ResolveForceTarget(IReadOnlyList<string> arguments, int startIndex, Player senderPlayer)
        {
            if (arguments == null || arguments.Count <= startIndex)
            {
                return senderPlayer;
            }

            string input = string.Join(" ", arguments.Skip(startIndex).ToArray()).Trim();
            if (string.IsNullOrWhiteSpace(input) || input == ".")
            {
                return senderPlayer;
            }

            int playerId;
            if (int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out playerId))
            {
                Player byId = Player.Get(playerId);
                if (byId != null)
                {
                    return byId;
                }
            }

            Player byUserId = Player.Get(input);
            if (byUserId != null)
            {
                return byUserId;
            }

            Player byNickname = Player.GetByNickname(input);
            if (byNickname != null)
            {
                return byNickname;
            }

            return Player.GetByDisplayName(input);
        }

        private static bool TryParseTeam(string value, out SpecialTeamKind team)
        {
            string normalized = (value ?? string.Empty).Trim().ToLowerInvariant();
            if (normalized == "hammer" || normalized == "h" || normalized == "落锤")
            {
                team = SpecialTeamKind.HammerDown;
                return true;
            }

            if (normalized == "law" || normalized == "left" || normalized == "律法左手")
            {
                team = SpecialTeamKind.LawLeftHand;
                return true;
            }

            team = SpecialTeamKind.None;
            return false;
        }

        private static bool TryParseRank(string value, out SpecialMemberRank rank)
        {
            string normalized = (value ?? string.Empty).Trim().ToLowerInvariant();
            if (normalized == "commander" || normalized == "captain" || normalized == "cmd" || normalized == "指挥官")
            {
                rank = SpecialMemberRank.Commander;
                return true;
            }

            if (normalized == "sergeant" || normalized == "sgt" || normalized == "中士")
            {
                rank = SpecialMemberRank.Sergeant;
                return true;
            }

            if (normalized == "private" || normalized == "soldier" || normalized == "pvt" || normalized == "列兵" || normalized == "士兵")
            {
                rank = SpecialMemberRank.Soldier;
                return true;
            }

            rank = SpecialMemberRank.None;
            return false;
        }

        private static string GetTeamDisplayName(SpecialTeamKind team)
        {
            return team == SpecialTeamKind.HammerDown ? "落锤" : "律法左手";
        }

        private static string GetRankDisplayName(SpecialMemberRank rank)
        {
            if (rank == SpecialMemberRank.Commander)
            {
                return "指挥官";
            }

            if (rank == SpecialMemberRank.Sergeant)
            {
                return "中士";
            }

            return "列兵";
        }

        private void AssignSpecialTeam(SpecialTeamKind team, IReadOnlyList<Player> players)
        {
            if (players == null || players.Count == 0)
            {
                return;
            }

            List<Player> actualPlayers = players.Where(p => p != null).ToList();
            Player commander = actualPlayers.FirstOrDefault(p => p.Role == RoleTypeId.NtfCaptain) ?? actualPlayers.FirstOrDefault();
            Player sergeant = actualPlayers.FirstOrDefault(p => p.Role == RoleTypeId.NtfSergeant && p != commander);
            if (sergeant == null)
            {
                sergeant = actualPlayers.FirstOrDefault(p => p != commander);
            }

            foreach (Player player in actualPlayers)
            {
                SpecialMemberRank rank = SpecialMemberRank.Soldier;
                if (player == commander)
                {
                    rank = SpecialMemberRank.Commander;
                }
                else if (player == sergeant)
                {
                    rank = SpecialMemberRank.Sergeant;
                }

                string userId = NormalizeUserId(player);
                specialMembers[userId] = new SpecialMemberState(team, rank);

                if (team == SpecialTeamKind.HammerDown)
                {
                    ApplyHammerMember(player, rank);
                }
                else
                {
                    ApplyLawMember(player, rank);
                }
            }
        }

        private void ApplyHammerMember(Player player, SpecialMemberRank rank)
        {
            if (rank == SpecialMemberRank.Commander)
            {
                ShowRoleHint(player, Config.HammerCommanderHintText);
                return;
            }

            if (rank == SpecialMemberRank.Sergeant)
            {
                ShowRoleHint(player, Config.HammerSergeantHintText);
                return;
            }

            player.MaxHealth = Math.Max(player.MaxHealth, Config.HammerSoldierMaxHealth);
            player.Health = player.MaxHealth;
            player.AddItem(ItemType.GrenadeHE);
            ShowRoleHint(player, Config.HammerSoldierHintText);
        }

        private void ApplyLawMember(Player player, SpecialMemberRank rank)
        {
            if (rank == SpecialMemberRank.Commander)
            {
                ShowRoleHint(player, Config.LawCommanderHintText);
                return;
            }

            if (rank == SpecialMemberRank.Sergeant)
            {
                ShowRoleHint(player, Config.LawSergeantHintText);
                return;
            }

            ShowRoleHint(player, Config.LawSoldierHintText);
        }

        private void ShowRoleHint(Player player, string text)
        {
            if (Config.RoleHintDurationSeconds > 0f)
            {
                hints.ShowTemporary(
                    player,
                    text,
                    Config.RoleHintDurationSeconds,
                    Config.RoleHintFontSize,
                    Config.RoleHintYCoordinate);
                return;
            }

            hints.ShowPersistent(player, text, Config.RoleHintFontSize, Config.RoleHintYCoordinate);
        }

        private void HandleHammerCommanderSkill(PlayerDroppingItemEventArgs ev, SpecialMemberState state)
        {
            ev.IsAllowed = false;

            if (state.CommanderSkillUsed)
            {
                ShowTemporary(ev.Player, "落锤指挥官技能已经使用过。");
                return;
            }

            state.CommanderSkillUsed = true;
            ev.Player.RemoveItem(ev.Item);
            ev.Player.AddItem(ItemType.ParticleDisruptor);
            ev.Player.MaxArtificialHealth = Math.Max(ev.Player.MaxArtificialHealth, Config.HammerCommanderArtificialHealth);
            ev.Player.ArtificialHealth = Config.HammerCommanderArtificialHealth;

            ShowTemporary(ev.Player, "已授权电炮\nAHP已稳定至 "
                + Config.HammerCommanderArtificialHealth.ToString("0", CultureInfo.InvariantCulture));
        }

        private void HandleHammerSergeantSkill(PlayerDroppingItemEventArgs ev)
        {
            string userId = NormalizeUserId(ev.Player);
            float now = Time.time;
            float cooldownUntil;
            if (sergeantCooldownUntil.TryGetValue(userId, out cooldownUntil) && cooldownUntil > now)
            {
                ev.IsAllowed = false;
                ShowTemporary(ev.Player, "技能冷却中："
                    + Math.Ceiling(cooldownUntil - now).ToString(CultureInfo.InvariantCulture)
                    + " 秒");
                return;
            }

            ev.IsAllowed = false;
            ev.Player.RemoveItem(ev.Item);
            sergeantCooldownUntil[userId] = now + Math.Max(0f, Config.HammerSergeantSkillCooldownSeconds);

            int affected = 0;
            foreach (Player target in Player.ReadyList)
            {
                if (target == null || !target.IsAlive || target == ev.Player)
                {
                    continue;
                }

                if (!target.IsSCP && !target.IsChaos)
                {
                    continue;
                }

                if ((target.Position - ev.Player.Position).sqrMagnitude > Config.HammerSergeantSkillRadius * Config.HammerSergeantSkillRadius)
                {
                    continue;
                }

                target.EnableEffect<Flashed>(1, Config.HammerSergeantBlindDurationSeconds, true);
                affected++;
            }

            ShowTemporary(ev.Player, "闪光压制已释放\n影响目标：" + affected.ToString(CultureInfo.InvariantCulture));
        }

        private void EvaluateSubmittedEvidence(Player suspect)
        {
            bool allFake = submittedEvidence.Count > 0 && submittedEvidence.All(e => e.IsFake);
            if (allFake)
            {
                lawHostileToFacility = true;
                lawMayCuffO4 = false;
                ShowTemporary(suspect, "你提交的证据全是假证据。");
                Broadcast(Config.LawHostileBroadcastText);

                Player o4 = GetO4();
                if (o4 != null)
                {
                    o4.SendBroadcast(Config.O4FakeEvidenceBroadcastText, Config.BroadcastDurationSeconds, shouldClearPrevious: false);
                }

                return;
            }

            lawMayCuffO4 = true;
            lawHostileToFacility = false;
            ShowTemporary(suspect, "证据任务完成\n你现在可以呼叫律法左手。");
        }

        private void CheckO4Capture()
        {
            if (!lawMayCuffO4 || o4Captured)
            {
                return;
            }

            Player o4 = GetO4();
            if (o4 == null || !o4.IsAlive || !o4.IsDisarmed)
            {
                return;
            }

            if (!IsCaptureRoom(o4))
            {
                return;
            }

            bool hasLawNearby = Player.ReadyList.Any(p =>
                p != null
                && p.IsAlive
                && IsLawMember(p)
                && (p.Position - o4.Position).sqrMagnitude <= 100f);

            if (!hasLawNearby)
            {
                return;
            }

            o4Captured = true;
            Broadcast(Config.O4CapturedBroadcastText);
            o4.SetRole(RoleTypeId.Spectator, RoleChangeReason.Escaped, RoleSpawnFlags.All);
        }

        private bool IsCaptureRoom(Player player)
        {
            Room room = player.Room ?? player.CachedRoom;
            if (room == null)
            {
                return false;
            }

            string roomName = room.Name.ToString();
            foreach (string keyword in Config.CaptureRoomNameKeywords ?? new List<string>())
            {
                if (!string.IsNullOrWhiteSpace(keyword) && roomName.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return Config.AllowAnySurfaceRoomCapture
                && room.Zone.ToString().IndexOf("Surface", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private bool IsInBroadcastRoom(Player player)
        {
            Room room = player.Room ?? player.CachedRoom;
            if (room == null)
            {
                return false;
            }

            string roomName = room.Name.ToString();
            foreach (string keyword in Config.BroadcastRoomNameKeywords ?? new List<string>())
            {
                if (!string.IsNullOrWhiteSpace(keyword) && roomName.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            foreach (Door door in room.Doors)
            {
                if (door != null && door.DoorName.ToString().IndexOf("Intercom", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsO4(Player player)
        {
            return player != null && string.Equals(NormalizeUserId(player), o4UserId, StringComparison.OrdinalIgnoreCase);
        }

        private Player GetO4()
        {
            return string.IsNullOrEmpty(o4UserId) ? null : Player.Get(o4UserId);
        }

        private bool IsSuspect(Player player)
        {
            return player != null && string.Equals(NormalizeUserId(player), suspectUserId, StringComparison.OrdinalIgnoreCase);
        }

        private bool IsLawMember(Player player)
        {
            SpecialMemberState state;
            return player != null
                && specialMembers.TryGetValue(NormalizeUserId(player), out state)
                && state.Team == SpecialTeamKind.LawLeftHand;
        }

        private void EnsureCaptureCoroutine()
        {
            if (captureCoroutine == null)
            {
                captureCoroutine = StartCoroutine(CaptureCheckLoop());
            }
        }

        private void DestroyEvidencePickups()
        {
            List<ushort> serials = evidenceByPickupSerial.Keys.ToList();
            foreach (ushort serial in serials)
            {
                Pickup pickup = Pickup.Get(serial);
                if (pickup != null && !pickup.IsDestroyed)
                {
                    pickup.Destroy();
                }
            }
        }

        private void SaveOriginalIdentity(Player player)
        {
            if (player == null)
            {
                return;
            }

            string userId = NormalizeUserId(player);
            if (string.IsNullOrEmpty(userId))
            {
                return;
            }

            if (!originalCustomInfo.ContainsKey(userId))
            {
                originalCustomInfo[userId] = player.CustomInfo ?? string.Empty;
            }

            if (!originalInfoArea.ContainsKey(userId))
            {
                originalInfoArea[userId] = player.InfoArea;
            }
        }

        private void SetCustomInfo(Player player, string text)
        {
            if (player == null)
            {
                return;
            }

            SaveOriginalIdentity(player);
            player.CustomInfo = text ?? string.Empty;
            player.InfoArea = player.InfoArea | PlayerInfoArea.CustomInfo;
        }

        private void RestoreAllIdentities()
        {
            foreach (Player player in Player.ReadyList)
            {
                if (player == null)
                {
                    continue;
                }

                string userId = NormalizeUserId(player);
                string customInfo;
                if (originalCustomInfo.TryGetValue(userId, out customInfo))
                {
                    player.CustomInfo = customInfo;
                }

                PlayerInfoArea infoArea;
                if (originalInfoArea.TryGetValue(userId, out infoArea))
                {
                    player.InfoArea = infoArea;
                }
            }

            originalCustomInfo.Clear();
            originalInfoArea.Clear();
        }

        private void LoadAudio()
        {
            audio.LoadClip(
                ResolvePluginRelativePath(Config.HammerEntryMusicPath),
                Config.HammerEntryMusicAlias);

            audio.LoadClip(
                ResolvePluginRelativePath(Config.LawLeftHandEntryMusicPath),
                Config.LawLeftHandEntryMusicAlias);
        }

        private void PlayCassie(bool enabled, string message, string subtitle)
        {
            if (!enabled || string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            try
            {
                Announcer.Message(message, subtitle ?? string.Empty);
            }
            catch (Exception exception)
            {
                LabLogger.Warn("LawLeftHand failed to play CASSIE announcement: " + exception.Message);
            }
        }

        private void RestoreIdentity(Player player)
        {
            if (player == null)
            {
                return;
            }

            string userId = NormalizeUserId(player);
            string customInfo;
            if (originalCustomInfo.TryGetValue(userId, out customInfo))
            {
                player.CustomInfo = customInfo;
                originalCustomInfo.Remove(userId);
            }

            PlayerInfoArea infoArea;
            if (originalInfoArea.TryGetValue(userId, out infoArea))
            {
                player.InfoArea = infoArea;
                originalInfoArea.Remove(userId);
            }
        }

        private string ResolvePluginDirectory(LawLeftHandPlugin owner)
        {
            try
            {
                string location = owner.GetType().Assembly.Location;
                if (!string.IsNullOrWhiteSpace(location) && location.IndexOfAny(Path.GetInvalidPathChars()) < 0)
                {
                    string directory = Path.GetDirectoryName(location);
                    if (!string.IsNullOrWhiteSpace(directory))
                    {
                        return directory;
                    }
                }
            }
            catch (Exception exception)
            {
                LabLogger.Warn("LawLeftHand could not resolve plugin DLL directory, using config directory instead: " + exception.Message);
            }

            return configDirectory;
        }

        private string ResolvePluginRelativePath(string configuredPath)
        {
            if (string.IsNullOrWhiteSpace(configuredPath) || Path.IsPathRooted(configuredPath))
            {
                return configuredPath;
            }

            string configPath = TryCombinePath(configDirectory, configuredPath);
            if (!string.IsNullOrEmpty(configPath) && File.Exists(configPath))
            {
                return configPath;
            }

            string pluginPath = TryCombinePath(pluginDirectory, configuredPath);
            return string.IsNullOrEmpty(pluginPath) ? configuredPath : pluginPath;
        }

        private static string TryCombinePath(string directory, string relativePath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(directory))
                {
                    return relativePath;
                }

                return Path.Combine(directory, relativePath);
            }
            catch
            {
                return relativePath;
            }
        }

        private void ShowTemporary(Player player, string text)
        {
            hints.ShowTemporary(
                player,
                text,
                Config.TemporaryHintDurationSeconds,
                Config.TemporaryHintFontSize,
                Config.TemporaryHintYCoordinate);
        }

        private void Broadcast(string text)
        {
            if (!string.IsNullOrWhiteSpace(text))
            {
                Server.SendBroadcast(text, Config.BroadcastDurationSeconds, shouldClearPrevious: false);
            }
        }

        private static string NormalizeUserId(Player player)
        {
            if (player == null)
            {
                return string.Empty;
            }

            if (!string.IsNullOrWhiteSpace(player.UserId))
            {
                return player.UserId.Trim();
            }

            return "playerid:" + player.PlayerId.ToString(CultureInfo.InvariantCulture);
        }
    }
}
