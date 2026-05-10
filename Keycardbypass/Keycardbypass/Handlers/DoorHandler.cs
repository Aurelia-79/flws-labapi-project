using System;
using System.Linq;
using LabApi.Events;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Console;
using LabApi.Features.Wrappers;

namespace Keycardbypass.Handlers
{
    /// <summary>
    /// 闂ㄧ澶勭悊鍣?- 澶勭悊鐜╁涓庨棬鐨勪氦浜?    /// </summary>
    public class DoorHandler
    {
        private readonly Keycardbypass _plugin;

        public DoorHandler(Keycardbypass plugin)
        {
            _plugin = plugin;
        }

        /// <summary>
        /// 娉ㄥ唽浜嬩欢澶勭悊鍣?        /// </summary>
        public void RegisterEvents()
        {
            try
            {
                // 娉ㄥ唽鐜╁涓庨棬浜や簰浜嬩欢
                PlayerEvents.InteractingDoor += OnPlayerInteractingDoor;
                Logger.Info($"[{_plugin.Name}] 闂ㄧ浜嬩欢澶勭悊鍣ㄥ凡娉ㄥ唽");
            }
            catch (Exception ex)
            {
                Logger.Info($"[{_plugin.Name}] 娉ㄥ唽闂ㄧ浜嬩欢澶勭悊鍣ㄥけ璐? {ex.Message}");
            }
        }

        /// <summary>
        /// 娉ㄩ攢浜嬩欢澶勭悊鍣?        /// </summary>
        public void UnregisterEvents()
        {
            try
            {
                PlayerEvents.InteractingDoor -= OnPlayerInteractingDoor;
                Logger.Info($"[{_plugin.Name}] 闂ㄧ浜嬩欢澶勭悊鍣ㄥ凡娉ㄩ攢");
            }
            catch (Exception ex)
            {
                Logger.Info($"[{_plugin.Name}] 娉ㄩ攢闂ㄧ浜嬩欢澶勭悊鍣ㄥけ璐? {ex.Message}");
            }
        }

        /// <summary>
        /// 澶勭悊鐜╁涓庨棬浜や簰浜嬩欢
        /// </summary>
        private void OnPlayerInteractingDoor(PlayerInteractingDoorEventArgs args)
        {
            try
            {
                // 鑾峰彇褰撳墠绔彛鐨勯厤缃?                string port = GetCurrentPort();
                var config = _plugin.GetConfigForPort(port);
                
                // 妫€鏌ユ彃浠舵槸鍚﹀惎鐢?                if (!config.IsPluginEnabled)
                {
                    if (config.DebugMode)
                        Logger.Info($"[{_plugin.Name}] [DEBUG] 鎻掍欢宸茬鐢紝璺宠繃澶勭悊");
                    return;
                }

                // 妫€鏌ユ槸鍚﹀厑璁歌儗鍖呴挜鍖欏崱寮€闂?                if (!config.AllowBackpackKeycardOpen)
                {
                    if (config.DebugMode)
                        Logger.Info($"[{_plugin.Name}] [DEBUG] 鑳屽寘閽ュ寵鍗″紑闂ㄥ姛鑳藉凡绂佺敤");
                    return;
                }

                // 妫€鏌ョ帺瀹舵槸鍚﹀厑璁镐娇鐢ㄦ鍔熻兘
                if (!IsPlayerAllowed(args.Player, config))
                {
                    if (config.DebugMode)
                        Logger.Info($"[{_plugin.Name}] [DEBUG] 鐜╁ {args.Player.Nickname} 涓嶅厑璁镐娇鐢ㄦ鍔熻兘");
                    return;
                }

                // 妫€鏌ラ棬绫诲瀷鏄惁鍏佽缁曡繃
                if (!IsDoorTypeAllowed(args.Door, config))
                {
                    if (config.DebugMode)
                        Logger.Info($"[{_plugin.Name}] [DEBUG] 闂ㄧ被鍨嬩笉鍏佽缁曡繃: {args.Door.NameTag}");
                    return;
                }

                // 妫€鏌ョ帺瀹惰儗鍖呬腑鏄惁鏈夊尮閰嶇殑閽ュ寵鍗?                if (HasMatchingKeycardInBackpack(args.Player, args.Door))
                {
                    // 鍏佽寮€闂?                    args.IsAllowed = true;
                    args.CanOpen = true;

                    // 鍙戦€佹彁绀烘秷鎭紙濡傛灉鍚敤锛?                    if (config.SendHintOnSuccess && !ShouldHideHint(args.Player, config))
                    {
                        SendHintToPlayer(args.Player, config.HintSuccess);
                    }

                    // 璋冭瘯鏃ュ織
                    if (config.DebugMode)
                    {
                        Logger.Info($"[{_plugin.Name}] [DEBUG] 鐜╁ {args.Player.Nickname} 浣跨敤鑳屽寘閽ュ寵鍗℃墦寮€浜嗛棬: {args.Door.NameTag}");
                        Logger.Info($"[{_plugin.Name}] [DEBUG] 闂ㄦ潈闄? {args.Door.Permissions}");
                    }
                }
                else
                {
                    // 鍙戦€佹棤閽ュ寵鍗℃彁绀猴紙濡傛灉鍚敤锛?                    if (config.SendHintOnFail && !ShouldHideHint(args.Player, config))
                    {
                        SendHintToPlayer(args.Player, config.HintNoKeycard);
                    }

                    // 璋冭瘯鏃ュ織
                    if (config.DebugMode)
                    {
                        Logger.Info($"[{_plugin.Name}] [DEBUG] 鐜╁ {args.Player.Nickname} 灏濊瘯寮€闂ㄤ絾鑳屽寘涓病鏈夊尮閰嶇殑閽ュ寵鍗?);
                        Logger.Info($"[{_plugin.Name}] [DEBUG] 闂ㄦ墍闇€鏉冮檺: {args.Door.Permissions}");
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Info($"[{_plugin.Name}] 澶勭悊闂ㄤ氦浜掍簨浠舵椂鍙戠敓閿欒: {ex.Message}");
                
                // 灏濊瘯鑾峰彇閰嶇疆鏉ユ鏌ヨ皟璇曟ā寮?                try
                {
                    var config = _plugin.GetConfigForPort(GetCurrentPort());
                    if (config.DebugMode)
                    {
                        Logger.Info($"[{_plugin.Name}] [DEBUG] 鍫嗘爤璺熻釜: {ex.StackTrace}");
                    }
                }
                catch
                {
                    // 蹇界暐閰嶇疆鑾峰彇閿欒
                }
            }
        }

        /// <summary>
        /// 鑾峰彇褰撳墠鏈嶅姟鍣ㄧ鍙?        /// </summary>
        private string GetCurrentPort()
        {
            try
            {
                // 杩欓噷闇€瑕佹牴鎹疄闄呮儏鍐佃幏鍙栧綋鍓嶆湇鍔″櫒绔彛
                // 鏆傛椂杩斿洖榛樿绔彛鎴栫涓€涓厤缃殑绔彛
                var ports = _plugin.GetAllPorts();
                return ports.FirstOrDefault() ?? "7777";
            }
            catch
            {
                return "7777";
            }
        }

        /// <summary>
        /// 妫€鏌ョ帺瀹舵槸鍚﹀厑璁镐娇鐢ㄦ鍔熻兘
        /// </summary>
        private bool IsPlayerAllowed(Player player, KeycardBypassConfig config)
        {
            try
            {
                // 妫€鏌ユ槸鍚︽槸 SCP 瑙掕壊
                if (player.IsSCP && !config.AllowScpToUse)
                {
                    if (config.DebugMode)
                        Logger.Info($"[{_plugin.Name}] [DEBUG] SCP 瑙掕壊涓嶅厑璁镐娇鐢ㄨ儗鍖呴挜鍖欏崱鍔熻兘");
                    return false;
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 妫€鏌ラ棬绫诲瀷鏄惁鍏佽缁曡繃
        /// </summary>
        private bool IsDoorTypeAllowed(Door door, KeycardBypassConfig config)
        {
            try
            {
                string doorName = door.NameTag?.ToLower() ?? "";
                
                // 妫€鏌ユ鏌ョ偣闂?                if (doorName.Contains("checkpoint") && !config.AllowCheckpointBypass)
                {
                    if (config.DebugMode)
                        Logger.Info($"[{_plugin.Name}] [DEBUG] 妫€鏌ョ偣闂ㄤ笉鍏佽缁曡繃: {doorName}");
                    return false;
                }

                // 妫€鏌ラ噸鍨嬮棬
                if ((doorName.Contains("heavy") || doorName.Contains("bulkhead")) && !config.AllowHeavyDoorBypass)
                {
                    if (config.DebugMode)
                        Logger.Info($"[{_plugin.Name}] [DEBUG] 閲嶅瀷闂ㄤ笉鍏佽缁曡繃: {doorName}");
                    return false;
                }

                // 妫€鏌ユ挙绂诲尯闂?                if (doorName.Contains("escape") && !config.AllowEscapeDoorBypass)
                {
                    if (config.DebugMode)
                        Logger.Info($"[{_plugin.Name}] [DEBUG] 鎾ょ鍖洪棬涓嶅厑璁哥粫杩? {doorName}");
                    return false;
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 妫€鏌ョ帺瀹惰儗鍖呬腑鏄惁鏈夊尮閰嶇殑閽ュ寵鍗?        /// </summary>
        private bool HasMatchingKeycardInBackpack(Player player, Door door)
        {
            try
            {
                // 鑾峰彇闂ㄦ墍闇€鐨勬潈闄?                var requiredPermissions = door.Permissions;
                
                // 濡傛灉闂ㄤ笉闇€瑕佺壒瀹氭潈闄愶紝鍒欏厑璁搁€氳繃
                if (IsNonePermission(requiredPermissions))
                {
                    if (_plugin.GetConfigForPort(GetCurrentPort()).DebugMode)
                        Logger.Info($"[{_plugin.Name}] [DEBUG] 闂ㄤ笉闇€瑕佺壒瀹氭潈闄愶紝鍏佽閫氳繃");
                    return true;
                }

                // 妫€鏌ョ帺瀹剁殑鐗╁搧
                var items = player.Items;
                if (items == null || !items.Any())
                {
                    if (_plugin.GetConfigForPort(GetCurrentPort()).DebugMode)
                        Logger.Info($"[{_plugin.Name}] [DEBUG] 鐜╁鑳屽寘涓虹┖");
                    return false;
                }

                // 妫€鏌ユ瘡涓墿鍝佹槸鍚︽槸閽ュ寵鍗″苟涓旀湁瓒冲鐨勬潈闄?                foreach (var item in items)
                {
                    if (item is KeycardItem keycard)
                    {
                        // 妫€鏌ラ挜鍖欏崱鏉冮檺鏄惁鍖归厤
                        if (HasRequiredPermissions(keycard.Permissions, requiredPermissions))
                        {
                            if (_plugin.GetConfigForPort(GetCurrentPort()).DebugMode)
                            {
                                Logger.Info($"[{_plugin.Name}] [DEBUG] 鎵惧埌鍖归厤鐨勯挜鍖欏崱:");
                                Logger.Info($"[{_plugin.Name}] [DEBUG]   閽ュ寵鍗℃潈闄? {keycard.Permissions}");
                                Logger.Info($"[{_plugin.Name}] [DEBUG]   闂ㄦ墍闇€鏉冮檺: {requiredPermissions}");
                                Logger.Info($"[{_plugin.Name}] [DEBUG]   閽ュ寵鍗＄被鍨? {keycard.Type}");
                            }
                            return true;
                        }
                        else if (_plugin.GetConfigForPort(GetCurrentPort()).DebugMode)
                        {
                            Logger.Info($"[{_plugin.Name}] [DEBUG] 閽ュ寵鍗℃潈闄愪笉瓒?");
                            Logger.Info($"[{_plugin.Name}] [DEBUG]   閽ュ寵鍗℃潈闄? {keycard.Permissions}");
                            Logger.Info($"[{_plugin.Name}] [DEBUG]   闂ㄦ墍闇€鏉冮檺: {requiredPermissions}");
                        }
                    }
                }

                if (_plugin.GetConfigForPort(GetCurrentPort()).DebugMode)
                    Logger.Info($"[{_plugin.Name}] [DEBUG] 鏈壘鍒板尮閰嶇殑閽ュ寵鍗?);

                return false;
            }
            catch (Exception ex)
            {
                Logger.Info($"[{_plugin.Name}] 妫€鏌ヨ儗鍖呴挜鍖欏崱鏃跺彂鐢熼敊璇? {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 妫€鏌ユ潈闄愭槸鍚︿负 None
        /// </summary>
        private bool IsNonePermission(object permission)
        {
            try
            {
                // 灏濊瘯杞崲涓烘灇涓惧苟妫€鏌ユ槸鍚︿负榛樿鍊?                if (permission is Enum enumValue)
                {
                    return Convert.ToInt32(enumValue) == 0;
                }
                return permission == null || permission.ToString() == "None";
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 妫€鏌ユ槸鍚︽湁瓒冲鐨勬潈闄?        /// </summary>
        private bool HasRequiredPermissions(object keycardPermissions, object requiredPermissions)
        {
            try
            {
                // 濡傛灉閮芥槸鏋氫妇锛屼娇鐢ㄤ綅杩愮畻
                if (keycardPermissions is Enum keycardEnum && requiredPermissions is Enum requiredEnum)
                {
                    int keycardValue = Convert.ToInt32(keycardEnum);
                    int requiredValue = Convert.ToInt32(requiredEnum);
                    return (keycardValue & requiredValue) == requiredValue;
                }
                
                // 鍚﹀垯浣跨敤瀛楃涓叉瘮杈?                return keycardPermissions.ToString() == requiredPermissions.ToString();
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 鏄惁搴旇瀵圭帺瀹堕殣钘忔彁绀?        /// </summary>
        private bool ShouldHideHint(Player player, KeycardBypassConfig config)
        {
            try
            {
                // 妫€鏌ユ槸鍚﹀绠＄悊鍛橀殣钘忔彁绀?                if (config.HideHintsForAdmin && player.RemoteAdminAccess)
                    return true;

                return false;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 鍚戠帺瀹跺彂閫佹彁绀烘秷鎭?        /// </summary>
        private void SendHintToPlayer(Player player, string message)
        {
            try
            {
                // 鏄剧ず鎻愮ず娑堟伅锛堥粯璁ゆ樉绀?绉掞級
                player.SendHint(message, 3f);
                
                if (_plugin.GetConfigForPort(GetCurrentPort()).DebugMode)
                    Logger.Info($"[{_plugin.Name}] [DEBUG] 鍚戠帺瀹?{player.Nickname} 鍙戦€佹彁绀? {message}");
            }
            catch (Exception ex)
            {
                Logger.Info($"[{_plugin.Name}] 鍙戦€佹彁绀烘秷鎭け璐? {ex.Message}");
            }
        }
    }
}
