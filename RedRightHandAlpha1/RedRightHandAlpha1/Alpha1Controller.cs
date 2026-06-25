using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CustomPlayerEffects;
using InventorySystem.Items;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.WarheadEvents;
using LabApi.Features.Console;
using LabApi.Features.Extensions;
using LabApi.Features.Wrappers;
using PlayerRoles;
using UnityEngine;

namespace RedRightHandAlpha1
{
    public sealed class Alpha1Controller : MonoBehaviour
    {
        private readonly HsmHintService hints = new HsmHintService();
        private readonly AudioService audio = new AudioService();
        private readonly Dictionary<string, Alpha1Loadout> alpha1Players = new Dictionary<string, Alpha1Loadout>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float> evacuationStartedAt = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> lastEvacuationSecond = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<int> evacuatedPlayerIds = new HashSet<int>();
        private readonly HashSet<ushort> sniperWeaponSerials = new HashSet<ushort>();
        private readonly HashSet<ushort> marksmanWeaponSerials = new HashSet<ushort>();
        private readonly HashSet<ushort> filePickupSerials = new HashSet<ushort>();
        private readonly HashSet<ushort> fileItemSerials = new HashSet<ushort>();

        // 技能状态
        private readonly Dictionary<string, float> skillCooldownUntil = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float> skillActiveUntil = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> skillUsesRemaining = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> heavyEnergyAmmoActive = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float> specialistScanActiveUntil = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        // 狙击手射击间隔
        private readonly Dictionary<string, float> sniperLastFireTime = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        // 武器持有 HSM 提示计时
        private readonly Dictionary<string, float> heldWeaponHintNextShow = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        // 人质跟踪（被 A1 捆绑的 O4/设施主管）
        private readonly HashSet<string> cuffedHostages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> evacuatedHostageUserIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // C4 状态
        private bool c4Planted;
        private float c4DetonateAt;
        private bool c4CountdownAnnounced;

        private Alpha1Plugin plugin;
        private float nextEvacuationCheckAt;
        private bool fileAvailable;
        private bool fileCaptured;
        private string fileCarrierUserId = string.Empty;
        private bool aaCodeComplete;
        private bool aaShutdownComplete;
        private bool broadcastComplete;
        private bool oneMinuteAnnounced;
        private int alpha1CallCount;

        // 撤离点注册 ID（由 FinalEmergencyEscapePlugin 管理）
        private string evacuationZoneRegistrationId;

        private Alpha1Config Config { get { return plugin != null && plugin.Config != null ? plugin.Config : new Alpha1Config(); } }

        public void Initialize(Alpha1Plugin owner)
        {
            plugin = owner;
        }

        public void ResetRoundState()
        {
            alpha1Players.Clear();
            evacuationStartedAt.Clear();
            lastEvacuationSecond.Clear();
            evacuatedPlayerIds.Clear();
            sniperWeaponSerials.Clear();
            marksmanWeaponSerials.Clear();
            filePickupSerials.Clear();
            fileItemSerials.Clear();
            skillCooldownUntil.Clear();
            skillActiveUntil.Clear();
            skillUsesRemaining.Clear();
            heavyEnergyAmmoActive.Clear();
            specialistScanActiveUntil.Clear();
            sniperLastFireTime.Clear();
            heldWeaponHintNextShow.Clear();
            cuffedHostages.Clear();
            evacuatedHostageUserIds.Clear();
            fileAvailable = false;
            fileCaptured = false;
            fileCarrierUserId = string.Empty;
            aaCodeComplete = false;
            aaShutdownComplete = false;
            broadcastComplete = false;
            oneMinuteAnnounced = false;
            alpha1CallCount = 0;
            nextEvacuationCheckAt = 0f;
            c4Planted = false;
            c4DetonateAt = 0f;
            c4CountdownAnnounced = false;

            if (!string.IsNullOrEmpty(evacuationZoneRegistrationId))
            {
                UnregisterCustomEvacuationZone();
            }

            evacuationZoneRegistrationId = null;
            audio.Stop(Config);
            StopAllCoroutines();
        }

        public bool TryForceRole(string rank, Player target, out string response)
        {
            Alpha1Loadout loadout;
            if (!TryGetLoadout(rank, out loadout))
            {
                response = "Invalid Alpha-1 rank. Use commander|heavy|specialist|marksman|sniper|soldier.";
                return false;
            }

            if (target == null)
            {
                response = "Target player is invalid.";
                return false;
            }

            SpawnAlpha1(target, loadout, GetChaosSpawnPosition(target.Position, alpha1Players.Count));
            audio.PlayEntry(plugin);
            PlayCassie();
            Broadcast("设施安保警报：未经授权的 Alpha-1 单位已进入 Site-02。");
            response = "Spawned " + target.Nickname + " as " + loadout.DisplayName + ".";
            return true;
        }

        public bool TryCallAlpha1(out string response)
        {
            List<Player> candidates = Player.ReadyList
                .Where(player => player != null && (!player.IsAlive || player.Role == RoleTypeId.Spectator))
                .Concat(Player.DummyList.Where(p => p != null))
                .Distinct()
                .ToList();

            Alpha1Loadout[] loadouts = { Config.Commander, Config.Heavy, Config.Specialist, Config.Marksman, Config.Sniper, Config.Soldier };
            int count = Math.Min(candidates.Count, loadouts.Length);
            for (int i = 0; i < count; i++)
            {
                SpawnAlpha1(candidates[i], loadouts[i], GetChaosSpawnPosition(candidates[i].Position, i));
            }

            if (count > 0)
            {
                alpha1CallCount++;
                audio.PlayEntry(plugin);
                PlayCassie();
                Broadcast("设施安保警报：未经授权的 Alpha-1 单位已进入 Site-02。");
            }

            response = "Alpha-1 called. Spawned " + count + " member(s). Call count this round: " + alpha1CallCount + ".";
            return count > 0;
        }

        public bool TrySetObjective(string objective, string action, out string response)
        {
            bool complete = string.Equals(action, "complete", StringComparison.OrdinalIgnoreCase);
            bool reset = string.Equals(action, "reset", StringComparison.OrdinalIgnoreCase);
            if (!complete && !reset)
            {
                response = "Objective action must be complete or reset.";
                return false;
            }

            string normalized = (objective ?? string.Empty).Trim().ToLowerInvariant();
            if (normalized == "aa_code")
            {
                aaCodeComplete = complete;
                response = complete ? Config.AaCodeCompleteText : "防空代码支线已重置。";
            }
            else if (normalized == "aa_shutdown")
            {
                aaShutdownComplete = complete;
                response = complete ? Config.AaShutdownCompleteText : "防空关闭支线已重置。";
            }
            else if (normalized == "broadcast")
            {
                broadcastComplete = complete;
                response = complete ? Config.BroadcastCompleteText : "广播室支线已重置。";
            }
            else
            {
                response = "Unknown objective. Use aa_code|aa_shutdown|broadcast.";
                return false;
            }

            Broadcast(response);
            return true;
        }

        public string GetStatus()
        {
            return string.Format(
                "Alpha-1 members={0}, alpha1_call_count={1}, file_available={2}, file_captured={3}, file_carrier={4}, aa_code={5}, aa_shutdown={6}, broadcast={7}, c4_planted={8}, hostages={9}",
                alpha1Players.Count,
                alpha1CallCount,
                fileAvailable,
                fileCaptured,
                string.IsNullOrEmpty(fileCarrierUserId) ? "<none>" : fileCarrierUserId,
                aaCodeComplete,
                aaShutdownComplete,
                broadcastComplete,
                c4Planted,
                cuffedHostages.Count);
        }

        public void HandlePlayerLeft(PlayerLeftEventArgs ev)
        {
            if (ev == null || ev.Player == null)
            {
                return;
            }

            ClearPlayer(ev.Player);
        }

        public void HandlePlayerChangingRole(PlayerChangingRoleEventArgs ev)
        {
            if (ev == null || ev.Player == null)
            {
                return;
            }

            if (ev.NewRole == RoleTypeId.Spectator || ev.NewRole == RoleTypeId.None)
            {
                ClearPlayer(ev.Player);
            }
        }

        public void HandlePlayerDeath(PlayerDeathEventArgs ev)
        {
            if (ev == null || ev.Player == null)
            {
                return;
            }

            if (IsMissionTarget(ev.Player))
            {
                MarkFileAvailable(ev.Player.Position, "target down");
            }

            ClearPlayer(ev.Player);
        }

        public void HandlePlayerCuffed(PlayerCuffedEventArgs ev)
        {
            if (ev == null || ev.Player == null || ev.Target == null)
            {
                return;
            }

            if (IsAlpha1(ev.Player) && IsMissionTarget(ev.Target))
            {
                string targetUserId = NormalizeUserId(ev.Target);
                cuffedHostages.Add(targetUserId);
                MarkFileAvailable(ev.Target.Position, "target captured");
            }
        }

        public void HandlePickedUpItem(PlayerPickedUpItemEventArgs ev)
        {
            if (ev == null || ev.Player == null || ev.Item == null)
            {
                return;
            }

            if (filePickupSerials.Contains(ev.Item.Serial) && IsAlpha1(ev.Player))
            {
                fileCaptured = true;
                fileCarrierUserId = NormalizeUserId(ev.Player);
                fileItemSerials.Add(ev.Item.Serial);
                Broadcast(Config.FileCapturedText);
                hints.Show(ev.Player, Config.FilePickupHintText, Config.TemporaryHintDurationSeconds, Config.TemporaryHintFontSize, Config.TemporaryHintYCoordinate);
            }
        }

        public void HandleHurting(PlayerHurtingEventArgs ev)
        {
            if (ev == null || ev.Attacker == null || ev.Player == null)
            {
                return;
            }

            // 人质保护：禁止 CI 恶意击杀已被 A1 捆绑的人质
            if (ev.Attacker.Faction == Faction.FoundationEnemy && IsHostageCuffed(ev.Player))
            {
                ev.IsAllowed = false;
                hints.Show(ev.Attacker, Config.HostageProtectedHintText, Config.TemporaryHintDurationSeconds, Config.TemporaryHintFontSize, Config.TemporaryHintYCoordinate);
                return;
            }

            // 处理伤害抗性——对 A1 玩家受到的伤害进行抗性减伤
            string victimUserId = NormalizeUserId(ev.Player);
            Alpha1Loadout victimLoadout;
            if (alpha1Players.TryGetValue(victimUserId, out victimLoadout) && victimLoadout != null)
            {
                float resistance = Math.Max(0.01f, victimLoadout.DamageResistance);
                float originalDamage = GetDamageFromHandler(ev.DamageHandler);
                if (originalDamage > 0 && resistance < 1.0f)
                {
                    TrySetDamage(ev.DamageHandler, originalDamage * resistance);
                }
            }

            // 自定义武器伤害
            if (ev.Attacker.CurrentItem == null)
            {
                return;
            }

            ushort weaponSerial = ev.Attacker.CurrentItem.Serial;

            // 狙击手武器：150 真伤
            if (sniperWeaponSerials.Contains(weaponSerial))
            {
                string sniperUserId = NormalizeUserId(ev.Attacker);
                float now = Time.unscaledTime;
                float lastFire;
                if (sniperLastFireTime.TryGetValue(sniperUserId, out lastFire))
                {
                    float cooldown = Math.Max(0f, Config.SniperFireCooldownSeconds);
                    if (now - lastFire < cooldown)
                    {
                        ev.IsAllowed = false;
                        return;
                    }
                }

                sniperLastFireTime[sniperUserId] = now;
                TrySetDamage(ev.DamageHandler, 150f);
                return;
            }

            // 精确射手武器：50 伤害（受抗性和穿甲减伤）
            if (marksmanWeaponSerials.Contains(weaponSerial))
            {
                TrySetDamage(ev.DamageHandler, 50f);
                return;
            }

            // 重装能量弹药：绕过所有护甲和抗性——伤害已由 Base 伤害直接施加，不再被护甲减免
            string heavyUserId = NormalizeUserId(ev.Attacker);
            if (heavyEnergyAmmoActive.Contains(heavyUserId))
            {
                float currentDamage = GetDamageFromHandler(ev.DamageHandler);
                if (currentDamage > 0)
                {
                    // 直接以 true damage 方式应用伤害
                    ev.Player.Health -= currentDamage;
                    ev.IsAllowed = false;
                }
            }

            // 096 狂暴拦截：战斗专家看 096 脸不会狂暴
            if (IsSpecialist(ev.Player) && IsScp096(ev.Attacker))
            {
                // 096 凝视触发狂暴时，如果被害者是战斗专家，阻止狂暴触发
                // 注意：096 的狂暴机制是客户端触发的；服务器端可以阻止 096 增怒
                ev.IsAllowed = false;
            }
        }

        public void HandleWarheadStarting(WarheadStartingEventArgs ev)
        {
            if (ev == null || ev.Player == null)
            {
                return;
            }

            if (Round.Duration.TotalSeconds >= Math.Max(0f, Config.WarheadFoundationBlockSeconds))
            {
                return;
            }

            if (ev.Player.Faction != Faction.FoundationStaff)
            {
                return;
            }

            ev.IsAllowed = false;
            string message = Config.WarheadBlockedHintText;
            TextChatBridge.SendToPlayer(ev.Player, message);
            hints.Show(ev.Player, message, Config.TemporaryHintDurationSeconds, Config.TemporaryHintFontSize, Config.TemporaryHintYCoordinate);
        }

        /// <summary>
        /// 客户端命令：A1 成员使用技能
        /// </summary>
        public bool TryActivateSkill(Player player, out string response)
        {
            if (player == null)
            {
                response = "无效的玩家。";
                return false;
            }

            string userId = NormalizeUserId(player);
            Alpha1Loadout loadout;
            if (!alpha1Players.TryGetValue(userId, out loadout) || loadout == null || loadout.Skill == null)
            {
                response = "你的角色没有可用技能。";
                return false;
            }

            SkillDefinition skill = loadout.Skill;
            float now = Time.unscaledTime;

            // 检查冷却
            float cooldownEnd;
            if (skillCooldownUntil.TryGetValue(userId, out cooldownEnd) && now < cooldownEnd)
            {
                float remaining = Mathf.CeilToInt(cooldownEnd - now);
                response = string.Format(skill.CooldownHintText, remaining);
                return false;
            }

            // 检查使用次数
            int remainingUses;
            if (!skillUsesRemaining.TryGetValue(userId, out remainingUses))
            {
                remainingUses = skill.MaxUsesPerRound;
            }

            if (skill.MaxUsesPerRound > 0 && remainingUses <= 0)
            {
                response = Config.HeavySkillExhaustedHint;
                return false;
            }

            // 激活技能
            skillActiveUntil[userId] = now + skill.DurationSeconds;
            skillCooldownUntil[userId] = now + skill.CooldownSeconds;
            if (skill.MaxUsesPerRound > 0)
            {
                skillUsesRemaining[userId] = remainingUses - 1;
            }

            // 执行技能效果
            ExecuteSkillEffect(player, loadout, skill);

            hints.Show(player, skill.ActivationHintSelf, Config.TemporaryHintDurationSeconds, Config.SkillHintFontSize, Config.SkillHintYCoordinate);
            response = skill.ActivationHintSelf;
            return true;
        }

        /// <summary>
        /// 客户端命令：部署 C4 炸弹
        /// </summary>
        public bool TryPlantC4(Player player, out string response)
        {
            if (player == null)
            {
                response = "无效的玩家。";
                return false;
            }

            if (!IsAlpha1(player))
            {
                response = "你不是 Alpha-1 成员。";
                return false;
            }

            if (c4Planted)
            {
                response = "C4 已经部署过了。";
                return false;
            }

            // 检查是否在广播室（通过房间名称匹配）
            if (!IsInBroadcastRoom(player.Room))
            {
                response = "你必须在广播室内才能部署 C4。";
                return false;
            }

            c4Planted = true;
            c4DetonateAt = Time.unscaledTime + Math.Max(1f, Config.C4CountdownSeconds);
            c4CountdownAnnounced = false;

            // 通知所有基金会成员
            foreach (Player p in Player.ReadyList)
            {
                if (p == null || !p.IsAlive) continue;
                if (p.Faction != Faction.FoundationStaff && p.Faction != Faction.FoundationEnemy) continue;
                hints.Show(p, Config.C4PlantedHintText, Config.TemporaryHintDurationSeconds, Config.TemporaryHintFontSize, Config.TemporaryHintYCoordinate);
            }

            response = "C4 已部署，" + Config.C4CountdownSeconds + " 秒后引爆。";
            return true;
        }

        private void Update()
        {
            if (plugin == null || !Round.IsRoundInProgress)
            {
                return;
            }

            float now = Time.unscaledTime;

            // 撤离系统轮询
            if (now >= nextEvacuationCheckAt)
            {
                nextEvacuationCheckAt = now + Math.Max(0.05f, Config.EvacuationCheckIntervalSeconds);
                UpdateEvacuationState();
            }

            // 武器持有 HSM 提示
            UpdateHeldWeaponHints(now);

            // 技能持续时间检查
            UpdateSkillStates(now);

            // C4 倒计时
            UpdateC4State(now);
        }

        // ════════════════════════════════════════════════════════
        // 技能效果执行
        // ════════════════════════════════════════════════════════

        private void ExecuteSkillEffect(Player player, Alpha1Loadout loadout, SkillDefinition skill)
        {
            string userId = NormalizeUserId(player);

            // 指挥官——鼓舞士气：周围 CI 单位 +35 AHP
            if (loadout == Config.Commander)
            {
                foreach (Player target in Player.ReadyList)
                {
                    if (target == null || !target.IsAlive) continue;
                    if (target.Faction != Faction.FoundationEnemy) continue;
                    float distance = Vector3.Distance(player.Position, target.Position);
                    if (distance <= 20f)
                    {
                        try
                        {
                            target.ReferenceHub.playerEffectsController.EnableEffect<Invigorated>();
                        }
                        catch { }
                        hints.Show(target, Config.CommanderBuffRecipientHint, Config.TemporaryHintDurationSeconds, Config.SkillHintFontSize, Config.SkillHintYCoordinate);
                    }
                }
            }

            // 重装——能量弹药
            if (loadout == Config.Heavy)
            {
                heavyEnergyAmmoActive.Add(userId);
            }

            // 战斗专家——人员扫描目镜
            if (loadout == Config.Specialist)
            {
                specialistScanActiveUntil[userId] = Time.unscaledTime + skill.DurationSeconds;
            }
        }

        private void UpdateSkillStates(float now)
        {
            // 重装能量弹药过期
            List<string> expiredHeavy = new List<string>();
            foreach (string userId in heavyEnergyAmmoActive)
            {
                float activeEnd;
                if (!skillActiveUntil.TryGetValue(userId, out activeEnd) || now >= activeEnd)
                {
                    expiredHeavy.Add(userId);
                }
            }

            foreach (string userId in expiredHeavy)
            {
                heavyEnergyAmmoActive.Remove(userId);
            }

            // 战斗专家扫描
            foreach (KeyValuePair<string, float> kvp in specialistScanActiveUntil.ToList())
            {
                if (now < kvp.Value)
                {
                    UpdateSpecialistScan(kvp.Key);
                }
                else
                {
                    specialistScanActiveUntil.Remove(kvp.Key);
                }
            }

            // 冷却状态 HSM 提示
            foreach (KeyValuePair<string, Alpha1Loadout> kvp in alpha1Players)
            {
                string userId = kvp.Key;
                Alpha1Loadout loadout = kvp.Value;
                if (loadout == null || loadout.Skill == null) continue;

                float cooldownEnd;
                if (!skillCooldownUntil.TryGetValue(userId, out cooldownEnd) || now >= cooldownEnd)
                {
                    continue;
                }

                Player player = GetPlayerByUserId(userId);
                if (player == null || !player.IsAlive) continue;

                float remaining = cooldownEnd - now;
                // 每 2 秒刷新一次冷却提示
                string hintText = string.Format(loadout.Skill.CooldownHintText, Mathf.CeilToInt(remaining));
                hints.Show(player, hintText, 2.1f, Config.SkillHintFontSize, Config.SkillHintYCoordinate);
            }
        }

        private void UpdateSpecialistScan(string userId)
        {
            Player specialist = GetPlayerByUserId(userId);
            if (specialist == null || !specialist.IsAlive) return;

            List<string> scanLines = new List<string>();
            scanLines.Add("人员扫描目镜（" + Mathf.CeilToInt(specialistScanActiveUntil[userId] - Time.unscaledTime) + "s）");

            foreach (Player target in Player.ReadyList)
            {
                if (target == null || !target.IsAlive) continue;
                if (target.Faction != Faction.FoundationStaff) continue;
                float distance = Vector3.Distance(specialist.Position, target.Position);
                if (distance <= 120f)
                {
                    string roleName = target.Role.ToString();
                    scanLines.Add(string.Format("{0} - {1}m", roleName, Mathf.RoundToInt(distance)));
                }
            }

            if (scanLines.Count > 1)
            {
                // 右侧 HSM 显示扫描结果，仅战斗专家自己可见
                hints.Show(specialist, string.Join("\n", scanLines.ToArray()), 1f, Config.ScanResultFontSize, Config.ScanResultYCoordinate);
            }
        }

        // ════════════════════════════════════════════════════════
        // 武器持有 HSM 提示
        // ════════════════════════════════════════════════════════

        private void UpdateHeldWeaponHints(float now)
        {
            foreach (KeyValuePair<string, Alpha1Loadout> kvp in alpha1Players)
            {
                string userId = kvp.Key;
                Alpha1Loadout loadout = kvp.Value;
                if (loadout == null || !loadout.HasCustomWeapon || string.IsNullOrEmpty(loadout.HeldWeaponHintText))
                {
                    continue;
                }

                float nextShow;
                if (heldWeaponHintNextShow.TryGetValue(userId, out nextShow) && now < nextShow)
                {
                    continue;
                }

                Player player = GetPlayerByUserId(userId);
                if (player == null || !player.IsAlive || player.CurrentItem == null)
                {
                    continue;
                }

                ushort heldSerial = player.CurrentItem.Serial;
                bool isCustomWeapon = sniperWeaponSerials.Contains(heldSerial) || marksmanWeaponSerials.Contains(heldSerial);
                if (!isCustomWeapon)
                {
                    continue;
                }

                hints.Show(player, loadout.HeldWeaponHintText, Config.HeldWeaponHintDurationSeconds, Config.SkillHintFontSize, Config.SkillHintYCoordinate);
                heldWeaponHintNextShow[userId] = now + Config.HeldWeaponHintDurationSeconds + 1f;
            }
        }

        // ════════════════════════════════════════════════════════
        // C4 系统
        // ════════════════════════════════════════════════════════

        private void UpdateC4State(float now)
        {
            if (!c4Planted) return;

            if (now >= c4DetonateAt)
            {
                DetonateC4();
                return;
            }

            // 倒计时 HSM 提示给 A1 成员
            float remaining = c4DetonateAt - now;
            if (!c4CountdownAnnounced || remaining <= 10f)
            {
                c4CountdownAnnounced = true;
                foreach (KeyValuePair<string, Alpha1Loadout> kvp in alpha1Players)
                {
                    Player player = GetPlayerByUserId(kvp.Key);
                    if (player != null && player.IsAlive)
                    {
                        hints.Show(player, string.Format(Config.C4CountdownText, Mathf.CeilToInt(remaining)), 1f, Config.SkillHintFontSize, Config.SkillHintYCoordinate);
                    }
                }
            }
        }

        private void DetonateC4()
        {
            c4Planted = false;

            // 广播室门口生成阻挡墙
            SpawnBroadcastRoomBarrier();

            // 处死广播室内所有玩家（含 A1）
            int killed = 0;
            foreach (Player player in Player.ReadyList)
            {
                if (player == null || !player.IsAlive) continue;
                if (IsInBroadcastRoom(player.Room))
                {
                    player.Kill(Config.C4KillReason);
                    killed++;
                }
            }

            Broadcast(Config.C4DetonatedBroadcastText);

            // 所有 A1 成员 +200 经验
            int reward = Config.C4ExperienceReward;
            if (reward > 0)
            {
                foreach (KeyValuePair<string, Alpha1Loadout> kvp in alpha1Players)
                {
                    LevelPluginBridge.GrantExperience(kvp.Key, reward);
                }
            }

            LabApi.Features.Console.Logger.Info(string.Format("C4 detonated in broadcast room. Killed {0} players, A1 reward {1} XP.", killed, reward));
        }

        private void SpawnBroadcastRoomBarrier()
        {
            try
            {
                Room broadcastRoom = null;
                foreach (Room room in Room.List)
                {
                    if (room != null && IsBroadcastRoomName(room.Name.ToString()))
                    {
                        broadcastRoom = room;
                        break;
                    }
                }

                if (broadcastRoom == null)
                {
                    LabApi.Features.Console.Logger.Warn("C4 barrier: broadcast room not found.");
                    return;
                }

                // 在广播室门口生成 Unity Primitive 立方体阻挡
                GameObject barrier = GameObject.CreatePrimitive(PrimitiveType.Cube);
                barrier.name = "A1_C4_Barrier";
                barrier.transform.position = broadcastRoom.Position;
                barrier.transform.localScale = new Vector3(3f, 3f, 1f);

                // 5 分钟自动消失
                UnityEngine.Object.Destroy(barrier, 300f);

                LabApi.Features.Console.Logger.Info("C4 barrier spawned at broadcast room.");
            }
            catch (Exception ex)
            {
                LabApi.Features.Console.Logger.Error("C4 barrier spawn failed: " + ex.Message);
            }
        }

        private bool IsInBroadcastRoom(Room room)
        {
            return room != null && IsBroadcastRoomName(room.Name.ToString());
        }

        private static bool IsBroadcastRoomName(string roomName)
        {
            if (string.IsNullOrEmpty(roomName)) return false;
            return roomName.IndexOf("Broadcast", StringComparison.OrdinalIgnoreCase) >= 0
                || roomName.IndexOf("Brd", StringComparison.OrdinalIgnoreCase) >= 0
                || roomName.IndexOf("广播", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // ════════════════════════════════════════════════════════
        // 生成与装备
        // ════════════════════════════════════════════════════════

        private void SpawnAlpha1(Player player, Alpha1Loadout loadout, Vector3 spawnPosition)
        {
            string userId = NormalizeUserId(player);
            alpha1Players[userId] = loadout;

            // 初始化技能使用次数
            if (loadout.Skill != null && loadout.Skill.MaxUsesPerRound > 0)
            {
                skillUsesRemaining[userId] = loadout.Skill.MaxUsesPerRound;
            }

            player.SetRole(loadout.Role, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.All);
            StartCoroutine(FinalizeSpawn(player.ReferenceHub, spawnPosition, loadout));
        }

        private System.Collections.IEnumerator FinalizeSpawn(ReferenceHub hub, Vector3 position, Alpha1Loadout loadout)
        {
            yield return null;
            yield return null;

            Player player = Player.Get(hub);
            if (player == null)
            {
                yield break;
            }

            player.Position = position;
            player.CustomInfo = loadout.DisplayName;
            player.ClearInventory(true, true);

            foreach (ItemType itemType in loadout.Items)
            {
                Item item = player.AddItem(itemType);
                if (item != null && loadout.HasCustomWeapon && itemType == ItemType.GunE11SR)
                {
                    if (loadout == Config.Sniper)
                    {
                        sniperWeaponSerials.Add(item.Serial);
                    }
                    else if (loadout == Config.Marksman)
                    {
                        marksmanWeaponSerials.Add(item.Serial);
                    }
                }
            }

            foreach (KeyValuePair<ItemType, ushort> ammo in loadout.Ammo)
            {
                player.SetAmmo(ammo.Key, ammo.Value);
            }

            player.MaxHealth = loadout.Health;
            player.Health = loadout.Health;
            hints.Show(player, loadout.HintText, Config.RoleHintDurationSeconds, Config.RoleHintFontSize, Config.RoleHintYCoordinate);
            TextChatBridge.SendToPlayer(player, loadout.HintText);
        }

        private Vector3 GetChaosSpawnPosition(Vector3 fallbackPosition, int index)
        {
            Vector3 position;
            float rotation;
            if (RoleTypeId.ChaosRifleman.TryGetRandomSpawnPoint(out position, out rotation))
            {
                return position + BuildSpawnOffset(index);
            }

            if (RoleTypeId.ChaosConscript.TryGetRandomSpawnPoint(out position, out rotation))
            {
                return position + BuildSpawnOffset(index);
            }

            return fallbackPosition + BuildSpawnOffset(index);
        }

        private Vector3 BuildSpawnOffset(int index)
        {
            float spacing = Math.Max(0f, Config.Alpha1SpawnSpacing);
            int column = index % 3;
            int row = index / 3;
            return new Vector3((column - 1) * spacing, 0f, row * spacing);
        }

        // ════════════════════════════════════════════════════════
        // 撤离系统（将迁移到 FinalEmergencyEscapePlugin）
        // ════════════════════════════════════════════════════════

        private void UpdateEvacuationState()
        {
            bool active = IsEvacuationActive();
            if (active && !oneMinuteAnnounced)
            {
                oneMinuteAnnounced = true;
                Broadcast(Config.OneMinuteEvacuationMessage);

                // 注册 A1 撤离点到 FinalEmergencyEscapePlugin
                RegisterCustomEvacuationZone();
            }

            List<string> seen = new List<string>();
            foreach (Player player in Player.ReadyList.ToList())
            {
                if (player == null || !player.IsAlive || !IsAlpha1(player) || evacuatedPlayerIds.Contains(player.PlayerId))
                {
                    continue;
                }

                string userId = NormalizeUserId(player);
                seen.Add(userId);
                bool inZone = active && IsInGateAEvacuationZone(player.Position);
                if (!inZone)
                {
                    evacuationStartedAt.Remove(userId);
                    lastEvacuationSecond.Remove(userId);
                    continue;
                }

                float started;
                if (!evacuationStartedAt.TryGetValue(userId, out started))
                {
                    started = Time.unscaledTime;
                    evacuationStartedAt[userId] = started;
                }

                int remaining = Math.Max(0, Mathf.CeilToInt(Config.GateAEvacuationRequiredSeconds - (Time.unscaledTime - started)));
                int last;
                if (!lastEvacuationSecond.TryGetValue(userId, out last) || last != remaining)
                {
                    lastEvacuationSecond[userId] = remaining;
                    hints.Show(player, string.Format(Config.EvacuationCountdownText, remaining), 1.2f, Config.EvacHintFontSize, Config.EvacHintYCoordinate);
                }

                // 持有文件必须撤离提示
                if (string.Equals(fileCarrierUserId, userId, StringComparison.OrdinalIgnoreCase) && remaining <= 10)
                {
                    hints.Show(player, Config.FileRequiredText, 1.2f, Config.EvacHintFontSize, Config.EvacHintYCoordinate);
                }

                if (remaining <= 0)
                {
                    Evacuate(player);
                }
            }

            foreach (string userId in evacuationStartedAt.Keys.ToList())
            {
                if (!seen.Contains(userId))
                {
                    evacuationStartedAt.Remove(userId);
                    lastEvacuationSecond.Remove(userId);
                }
            }
        }

        private bool IsEvacuationActive()
        {
            try
            {
                return Warhead.IsDetonationInProgress && Warhead.DetonationTime <= 60f;
            }
            catch
            {
                return false;
            }
        }

        private bool IsInGateAEvacuationZone(Vector3 position)
        {
            float minZ = Math.Min(Config.GateAEvacuationMinZ, Config.GateAEvacuationMaxZ);
            float maxZ = Math.Max(Config.GateAEvacuationMinZ, Config.GateAEvacuationMaxZ);
            return Math.Abs(position.x - Config.GateAEvacuationCenterX) <= Math.Max(0f, Config.GateAEvacuationXTolerance)
                && Math.Abs(position.y - Config.GateAEvacuationCenterY) <= Math.Max(0f, Config.GateAEvacuationYTolerance)
                && position.z >= minZ
                && position.z <= maxZ;
        }

        private void Evacuate(Player player)
        {
            string userId = NormalizeUserId(player);

            Bounds escapeZone = BuildGateAEvacuationBounds();
            string bridgeMessage;
            if (!FinalEmergencyEscapeBridge.TryProcessCustomEscape(player, escapeZone, out bridgeMessage))
            {
                if (!string.IsNullOrWhiteSpace(bridgeMessage))
                {
                    LabApi.Features.Console.Logger.Warn("Alpha-1 Gate A evacuation failed: " + bridgeMessage);
                    hints.Show(player, bridgeMessage, Config.TemporaryHintDurationSeconds, Config.TemporaryHintFontSize, Config.TemporaryHintYCoordinate);
                }

                evacuationStartedAt.Remove(userId);
                lastEvacuationSecond.Remove(userId);
                return;
            }

            evacuatedPlayerIds.Add(player.PlayerId);
            evacuationStartedAt.Remove(userId);
            lastEvacuationSecond.Remove(userId);
            Broadcast(player.Nickname + " " + Config.EvacuatedText);

            // 人质奖励检查：撤离后检查多少人质被带出
            CheckHostageEvacuationReward();
        }

        private Bounds BuildGateAEvacuationBounds()
        {
            float minZ = Math.Min(Config.GateAEvacuationMinZ, Config.GateAEvacuationMaxZ);
            float maxZ = Math.Max(Config.GateAEvacuationMinZ, Config.GateAEvacuationMaxZ);
            float xTolerance = Math.Max(0.1f, Config.GateAEvacuationXTolerance);
            float yTolerance = Math.Max(0.1f, Config.GateAEvacuationYTolerance);
            Vector3 center = new Vector3(
                Config.GateAEvacuationCenterX,
                Config.GateAEvacuationCenterY,
                (minZ + maxZ) / 2f);
            Vector3 size = new Vector3(
                xTolerance * 2f,
                yTolerance * 2f,
                Math.Max(0.1f, maxZ - minZ));
            return new Bounds(center, size);
        }

        private void RegisterCustomEvacuationZone()
        {
            if (!string.IsNullOrEmpty(evacuationZoneRegistrationId)) return;

            try
            {
                Bounds zone = BuildGateAEvacuationBounds();
                foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type type = assembly.GetType("FinalEmergencyEscapePlugin.EmergencyEscapePlugin", false);
                    object instance = type != null
                        ? type.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null, null)
                        : null;

                    MethodInfo method = instance != null
                        ? instance.GetType().GetMethod("RegisterCustomEvacuationZone", BindingFlags.Public | BindingFlags.Instance)
                        : null;

                    if (method == null) continue;

                    object[] args = { "a1_gate_a", zone, new Func<Player, bool>(IsAlpha1), Config.GateAEvacuationRequiredSeconds, null };
                    object result = method.Invoke(instance, args);
                    if (result is string)
                    {
                        evacuationZoneRegistrationId = (string)result;
                    }
                }
            }
            catch (Exception ex)
            {
                LabApi.Features.Console.Logger.Warn("Failed to register A1 evacuation zone: " + ex.Message);
            }
        }

        private void UnregisterCustomEvacuationZone()
        {
            if (string.IsNullOrEmpty(evacuationZoneRegistrationId)) return;

            try
            {
                foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type type = assembly.GetType("FinalEmergencyEscapePlugin.EmergencyEscapePlugin", false);
                    object instance = type != null
                        ? type.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null, null)
                        : null;

                    MethodInfo method = instance != null
                        ? instance.GetType().GetMethod("UnregisterCustomEvacuationZone", BindingFlags.Public | BindingFlags.Instance)
                        : null;

                    if (method == null) continue;
                    method.Invoke(instance, new object[] { evacuationZoneRegistrationId });
                }
            }
            catch
            {
            }

            evacuationZoneRegistrationId = null;
        }

        // ════════════════════════════════════════════════════════
        // 人质与经验系统
        // ════════════════════════════════════════════════════════

        private void CheckHostageEvacuationReward()
        {
            int hostageCount = 0;
            foreach (Player player in Player.ReadyList)
            {
                if (player == null || !player.IsAlive) continue;
                string userId = NormalizeUserId(player);
                if (cuffedHostages.Contains(userId) && IsInGateAEvacuationZone(player.Position))
                {
                    if (!evacuatedHostageUserIds.Contains(userId))
                    {
                        evacuatedHostageUserIds.Add(userId);
                        hostageCount++;
                    }
                }
            }

            if (hostageCount > 0)
            {
                int rewardPerHostage = 200;
                foreach (KeyValuePair<string, Alpha1Loadout> kvp in alpha1Players)
                {
                    LevelPluginBridge.GrantExperience(kvp.Key, rewardPerHostage * hostageCount);
                }

                Broadcast(string.Format(Config.HostageEvacuationRewardText, rewardPerHostage * hostageCount));
            }
        }

        private bool IsHostageCuffed(Player player)
        {
            if (player == null) return false;
            string userId = NormalizeUserId(player);
            return cuffedHostages.Contains(userId);
        }

        // ════════════════════════════════════════════════════════
        // 文件系统
        // ════════════════════════════════════════════════════════

        private void MarkFileAvailable(Vector3 position, string reason)
        {
            if (fileCaptured)
            {
                return;
            }

            fileAvailable = true;
            Omaga1Bridge.MarkO4FileAvailable(reason);

            // 查找 O4 掉落点附近的 Radio 拾取物——即 O4 随身携带的证据文件
            ushort droppedRadioSerial = FindO4EvidenceRadioPickup(position);

            if (droppedRadioSerial > 0)
            {
                // 将掉落的 Radio 注册到 Omaga1 的 O1 证据系统，捡起时自动显示 HSM 文本
                Omaga1Bridge.RegisterEvidencePickup(droppedRadioSerial, Config.O4FileText);
                filePickupSerials.Add(droppedRadioSerial);
                LabApi.Features.Console.Logger.Info(string.Format("Alpha-1 found O4 evidence radio pickup serial={0}", droppedRadioSerial));
            }
            else
            {
                // 未找到 O4 的 Radio，回退生成一个新的证据 Radio
                ushort fallbackSerial = Omaga1Bridge.SpawnO4EvidenceRadio(position, Config.O4FileText);
                if (fallbackSerial > 0)
                {
                    filePickupSerials.Add(fallbackSerial);
                }
                else
                {
                    Pickup pickup = Pickup.Create(ItemType.Radio, position + Vector3.up * 0.3f);
                    if (pickup != null)
                    {
                        pickup.Spawn();
                        filePickupSerials.Add(pickup.Serial);
                    }
                }
            }

            Broadcast(Config.FileDropBroadcastText);
        }

        /// <summary>
        /// 在目标位置附近搜索 Radio 拾取物，尝试找到 O4 指挥官携带的证据文件 Radio。
        /// </summary>
        private static ushort FindO4EvidenceRadioPickup(Vector3 position)
        {
            try
            {
                foreach (Pickup pickup in Pickup.List)
                {
                    if (pickup == null || pickup.IsDestroyed) continue;
                    if (pickup.Type != ItemType.Radio) continue;
                    float distance = Vector3.Distance(position, pickup.Position);
                    if (distance <= 2f)
                    {
                        return pickup.Serial;
                    }
                }
            }
            catch
            {
            }

            return 0;
        }

        private bool IsMissionTarget(Player player)
        {
            return Omaga1Bridge.IsO4(player) || IsQrtDirector(player);
        }

        private bool IsQrtDirector(Player player)
        {
            try
            {
                foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type type = assembly.GetType("QuickResponseTeam.QrtPlugin", false);
                    object instance = type != null ? type.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null, null) : null;
                    MethodInfo method = instance != null ? instance.GetType().GetMethod("IsDirector", BindingFlags.Public | BindingFlags.Instance) : null;
                    object value = method != null ? method.Invoke(instance, new object[] { player }) : null;
                    if (value is bool && (bool)value)
                    {
                        return true;
                    }
                }
            }
            catch
            {
            }

            return false;
        }

        // ════════════════════════════════════════════════════════
        // 辅助方法
        // ════════════════════════════════════════════════════════

        private bool IsAlpha1(Player player)
        {
            return player != null && alpha1Players.ContainsKey(NormalizeUserId(player));
        }

        private bool IsSpecialist(Player player)
        {
            if (player == null) return false;
            Alpha1Loadout loadout;
            return alpha1Players.TryGetValue(NormalizeUserId(player), out loadout) && loadout == Config.Specialist;
        }

        private static bool IsScp096(Player player)
        {
            return player != null && player.Role == RoleTypeId.Scp096;
        }

        private void ClearPlayer(Player player)
        {
            if (player == null)
            {
                return;
            }

            string userId = NormalizeUserId(player);
            alpha1Players.Remove(userId);
            evacuationStartedAt.Remove(userId);
            lastEvacuationSecond.Remove(userId);
            sniperLastFireTime.Remove(userId);
            heldWeaponHintNextShow.Remove(userId);
            skillCooldownUntil.Remove(userId);
            skillActiveUntil.Remove(userId);
            skillUsesRemaining.Remove(userId);
            heavyEnergyAmmoActive.Remove(userId);
            specialistScanActiveUntil.Remove(userId);
            if (string.Equals(fileCarrierUserId, userId, StringComparison.OrdinalIgnoreCase))
            {
                fileCarrierUserId = string.Empty;
            }

            player.CustomInfo = string.Empty;
        }

        private bool TryGetLoadout(string rank, out Alpha1Loadout loadout)
        {
            switch ((rank ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "commander":
                case "cmd":
                case "指挥官":
                    loadout = Config.Commander;
                    return true;
                case "heavy":
                case "重装":
                    loadout = Config.Heavy;
                    return true;
                case "specialist":
                case "expert":
                case "战斗专家":
                    loadout = Config.Specialist;
                    return true;
                case "marksman":
                case "精确射手":
                    loadout = Config.Marksman;
                    return true;
                case "sniper":
                case "狙击手":
                    loadout = Config.Sniper;
                    return true;
                case "soldier":
                case "士兵":
                    loadout = Config.Soldier;
                    return true;
                default:
                    loadout = null;
                    return false;
            }
        }

        private void Broadcast(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            Server.SendBroadcast(message, Config.BroadcastDurationSeconds, shouldClearPrevious: false);
            TextChatBridge.SendToAll(message);
        }

        /// <summary>
        /// CASSIE 仅对 A1 成员可见——通过 HSM + TextChat 发送。
        /// </summary>
        private void PlayCassie()
        {
            if (!Config.CassieEnabled || string.IsNullOrWhiteSpace(Config.CassieSubtitle))
            {
                return;
            }

            try
            {
                foreach (KeyValuePair<string, Alpha1Loadout> kvp in alpha1Players)
                {
                    Player player = GetPlayerByUserId(kvp.Key);
                    if (player != null && player.IsAlive)
                    {
                        hints.Show(player, Config.CassieSubtitle, Config.RoleHintDurationSeconds, Config.RoleHintFontSize, Config.RoleHintYCoordinate);
                        TextChatBridge.SendToPlayer(player, Config.CassieMessage);
                    }
                }
            }
            catch (Exception exception)
            {
                LabApi.Features.Console.Logger.Warn("Alpha-1 CASSIE failed: " + exception.Message);
            }
        }

        private Player GetPlayerByUserId(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return null;
            Player player = Player.Get(userId);
            if (player != null) return player;

            foreach (Player p in Player.ReadyList)
            {
                if (p != null && string.Equals(NormalizeUserId(p), userId, StringComparison.OrdinalIgnoreCase))
                {
                    return p;
                }
            }

            return null;
        }

        private static string NormalizeUserId(Player player)
        {
            return player != null && !string.IsNullOrEmpty(player.UserId)
                ? player.UserId
                : (player != null ? player.PlayerId.ToString() : string.Empty);
        }

        private static void TrySetDamage(object damageHandler, float damage)
        {
            if (damageHandler == null)
            {
                return;
            }

            try
            {
                PropertyInfo property = damageHandler.GetType().GetProperty("Damage", BindingFlags.Public | BindingFlags.Instance);
                if (property != null && property.CanWrite)
                {
                    property.SetValue(damageHandler, damage, null);
                }
            }
            catch
            {
            }
        }

        private static float GetDamageFromHandler(object damageHandler)
        {
            if (damageHandler == null) return 0f;
            try
            {
                PropertyInfo property = damageHandler.GetType().GetProperty("Damage", BindingFlags.Public | BindingFlags.Instance);
                if (property != null)
                {
                    object value = property.GetValue(damageHandler, null);
                    if (value is float) return (float)value;
                }
            }
            catch
            {
            }

            return 0f;
        }
    }
}