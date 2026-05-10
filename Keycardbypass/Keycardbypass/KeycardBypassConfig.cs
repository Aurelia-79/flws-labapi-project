using System;
using LabApi.Loader.Features.Plugins.Configuration;

namespace Keycardbypass
{
    /// <summary>
    /// KeycardBypass 插件配置类
    /// </summary>
    public class KeycardBypassConfig : Properties
    {
        /// <summary>
        /// 插件总开关
        /// </summary>
        public bool IsPluginEnabled { get; set; } = true;

        /// <summary>
        /// 是否允许使用背包中的钥匙卡来打开对应权限的门
        /// </summary>
        public bool AllowBackpackKeycardOpen { get; set; } = true;

        /// <summary>
        /// 是否允许绕过检查点门（Checkpoint）
        /// </summary>
        public bool AllowCheckpointBypass { get; set; } = false;

        /// <summary>
        /// 是否允许绕过重型门（Heavy Door / Bulkhead Door）
        /// </summary>
        public bool AllowHeavyDoorBypass { get; set; } = false;

        /// <summary>
        /// 是否允许绕过撤离区门（Escape Door）
        /// </summary>
        public bool AllowEscapeDoorBypass { get; set; } = false;

        /// <summary>
        /// 是否在玩家成功使用背包钥匙卡开门时向其发送提示
        /// </summary>
        public bool SendHintOnSuccess { get; set; } = true;

        /// <summary>
        /// 是否在玩家尝试开门但背包中没有匹配钥匙卡时向其发送提示
        /// </summary>
        public bool SendHintOnFail { get; set; } = false;

        /// <summary>
        /// 是否将所有尝试开门的操作记录到控制台日志
        /// </summary>
        public bool DebugMode { get; set; } = false;

        /// <summary>
        /// 是否允许 SCP 角色使用背包钥匙卡功能
        /// </summary>
        public bool AllowScpToUse { get; set; } = false;

        /// <summary>
        /// 是否对管理员（RemoteAdmin）隐藏所有提示
        /// </summary>
        public bool HideHintsForAdmin { get; set; } = true;

        /// <summary>
        /// 成功提示消息
        /// </summary>
        public string HintSuccess { get; set; } = "背包钥匙卡已验证，门已解锁！";

        /// <summary>
        /// 无钥匙卡提示消息
        /// </summary>
        public string HintNoKeycard { get; set; } = "你没有对应权限的钥匙卡。";

        /// <summary>
        /// 创建默认配置
        /// </summary>
        public new static KeycardBypassConfig CreateDefault()
        {
            return new KeycardBypassConfig();
        }
    }
}