using System;
using System.Collections.Generic;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features;
using LabApi.Features.Console;
using LabApi.Features.Wrappers;
using LabApi.Loader;
using LabApi.Loader.Features.Plugins;
using LabApi.Loader.Features.Plugins.Enums;
using UnityEngine;
using LabLogger = LabApi.Features.Console.Logger;

namespace Omaga1
{
    public sealed class LawLeftHandPlugin : Plugin<LawLeftHandConfig>
    {
        private GameObject controllerObject;
        private LawLeftHandController controller;

        public static LawLeftHandPlugin Instance { get; private set; }

        public override string Name
        {
            get { return "LawLeftHand"; }
        }

        public override string Description
        {
            get { return "O4 corruption investigation mode with Hammer Down, Law Left Hand, evidence, and HSM prompts."; }
        }

        public override string Author
        {
            get { return "OpenAI"; }
        }

        public override Version Version
        {
            get { return new Version(1, 0, 2); }
        }

        public override Version RequiredApiVersion
        {
            get { return new Version(LabApiProperties.CompiledVersion); }
        }

        public override LoadPriority Priority
        {
            get { return LoadPriority.Low; }
        }

        public override string ConfigFileName
        {
            get { return "law_left_hand.yml"; }
            set { base.ConfigFileName = value; }
        }

        public LawLeftHandController Controller
        {
            get { return controller; }
        }

        public override void Enable()
        {
            Instance = this;

            CreateController();
            RegisterEvents();

            if (Round.IsRoundInProgress)
            {
                controller.BeginRound();
            }

            LabLogger.Info("LawLeftHand plugin enabled. Config directory: " + this.GetConfigDirectory().FullName);
        }

        public override void Disable()
        {
            UnregisterEvents();
            DestroyController();

            Instance = null;

            LabLogger.Info("LawLeftHand plugin disabled.");
        }

        public bool TryCallHammer(Player player, out string response)
        {
            if (controller == null)
            {
                response = "律法左手插件控制器未初始化。";;
                return false;
            }

            return controller.TryCallHammer(player, out response);
        }

        public bool TrySubmitEvidence(Player player, out string response)
        {
            if (controller == null)
            {
                response = "律法左手插件控制器未初始化。";;
                return false;
            }

            return controller.TrySubmitEvidence(player, out response);
        }

        public bool TryCallLawLeftHand(Player player, out string response)
        {
            if (controller == null)
            {
                response = "律法左手插件控制器未初始化。";;
                return false;
            }

            return controller.TryCallLawLeftHand(player, out response);
        }

        public bool TryForceAction(IReadOnlyList<string> arguments, Player senderPlayer, out string response)
        {
            if (controller == null)
            {
                response = "律法左手插件控制器未初始化。";;
                return false;
            }

            return controller.TryForceAction(arguments, senderPlayer, out response);
        }

        public bool IsO4Commander(Player player)
        {
            return controller != null && controller.IsO4Commander(player);
        }

        public string GetO4CommanderUserId()
        {
            return controller != null ? controller.GetO4CommanderUserId() : string.Empty;
        }

        /// <summary>
        /// 获取 O4 指挥官随身携带的证据文件 Radio 的 item serial。
        /// </summary>
        public ushort GetO4EvidenceRadioSerial()
        {
            return controller != null ? controller.GetO4EvidenceRadioSerial() : (ushort)0;
        }

        /// <summary>
        /// 将一个已存在的拾取物（Radio）注册为证据，捡起时自动显示 HSM 文本。
        /// </summary>
        public void RegisterEvidencePickup(ushort pickupSerial, string evidenceText)
        {
            if (controller != null)
            {
                controller.RegisterEvidencePickup(pickupSerial, evidenceText);
            }
        }

        public void MarkO4FileAvailable(string reason)
        {
            if (controller != null)
            {
                controller.MarkO4FileAvailable(reason);
            }
        }

        /// <summary>
        /// 生成一个携带 O4 证据文本的 Radio 对讲机，返回拾取物 serial。
        /// </summary>
        public ushort SpawnO4EvidenceRadio(Vector3 position, string evidenceText)
        {
            if (controller == null)
            {
                LabLogger.Warn("LawLeftHand: SpawnO4EvidenceRadio called but controller is not initialized.");
                return 0;
            }

            return controller.SpawnO4EvidenceRadio(position, evidenceText);
        }

        private void CreateController()
        {
            if (controller != null)
            {
                return;
            }

            controllerObject = new GameObject("LawLeftHandController");
            controllerObject.hideFlags = HideFlags.HideAndDontSave;

            controller = controllerObject.AddComponent<LawLeftHandController>();
            controller.Initialize(this);
        }

        private void DestroyController()
        {
            if (controller != null)
            {
                controller.ResetRoundState();
                controller = null;
            }

            if (controllerObject != null)
            {
                UnityEngine.Object.Destroy(controllerObject);
                controllerObject = null;
            }
        }

        private void RegisterEvents()
        {
            ServerEvents.WaitingForPlayers += OnWaitingForPlayers;
            ServerEvents.RoundStarted += OnRoundStarted;
            ServerEvents.RoundEnded += OnRoundEnded;
            ServerEvents.RoundRestarted += OnRoundRestarted;
            ServerEvents.CassieAnnouncing += OnCassieAnnouncing;
            PlayerEvents.Left += OnPlayerLeft;
            PlayerEvents.Death += OnPlayerDeath;
            PlayerEvents.ChangingRole += OnPlayerChangingRole;
            PlayerEvents.ChangedItem += OnPlayerChangedItem;
            PlayerEvents.PickingUpItem += OnPlayerPickingUpItem;
            PlayerEvents.DroppingItem += OnPlayerDroppingItem;
            PlayerEvents.Cuffing += OnPlayerCuffing;
            PlayerEvents.Cuffed += OnPlayerCuffed;
            PlayerEvents.Hurting += OnPlayerHurting;
        }

        private void UnregisterEvents()
        {
            ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
            ServerEvents.RoundStarted -= OnRoundStarted;
            ServerEvents.RoundEnded -= OnRoundEnded;
            ServerEvents.RoundRestarted -= OnRoundRestarted;
            ServerEvents.CassieAnnouncing -= OnCassieAnnouncing;
            PlayerEvents.Left -= OnPlayerLeft;
            PlayerEvents.Death -= OnPlayerDeath;
            PlayerEvents.ChangingRole -= OnPlayerChangingRole;
            PlayerEvents.ChangedItem -= OnPlayerChangedItem;
            PlayerEvents.PickingUpItem -= OnPlayerPickingUpItem;
            PlayerEvents.DroppingItem -= OnPlayerDroppingItem;
            PlayerEvents.Cuffing -= OnPlayerCuffing;
            PlayerEvents.Cuffed -= OnPlayerCuffed;
            PlayerEvents.Hurting -= OnPlayerHurting;
        }

        private void OnWaitingForPlayers()
        {
            if (controller != null)
            {
                controller.ResetRoundState();
            }
        }

        private void OnRoundStarted()
        {
            if (controller != null)
            {
                controller.BeginRound();
            }
        }

        private void OnRoundEnded(RoundEndedEventArgs ev)
        {
            if (controller != null)
            {
                controller.ResetRoundState();
            }
        }

        private void OnRoundRestarted()
        {
            if (controller != null)
            {
                controller.ResetRoundState();
            }
        }

        private void OnCassieAnnouncing(CassieAnnouncingEventArgs ev)
        {
            if (controller != null)
            {
                controller.HandleCassieAnnouncing(ev);
            }
        }

        private void OnPlayerLeft(PlayerLeftEventArgs ev)
        {
            if (controller != null)
            {
                controller.HandlePlayerLeft(ev);
            }
        }

        private void OnPlayerDeath(PlayerDeathEventArgs ev)
        {
            if (controller != null)
            {
                controller.HandlePlayerDeath(ev);
            }
        }

        private void OnPlayerChangingRole(PlayerChangingRoleEventArgs ev)
        {
            if (controller != null)
            {
                controller.HandlePlayerChangingRole(ev);
            }
        }

        private void OnPlayerChangedItem(PlayerChangedItemEventArgs ev)
        {
            if (controller != null)
            {
                controller.HandlePlayerChangedItem(ev);
            }
        }

        private void OnPlayerPickingUpItem(PlayerPickingUpItemEventArgs ev)
        {
            if (controller != null)
            {
                controller.HandlePlayerPickingUpItem(ev);
            }
        }

        private void OnPlayerDroppingItem(PlayerDroppingItemEventArgs ev)
        {
            if (controller != null)
            {
                controller.HandlePlayerDroppingItem(ev);
            }
        }

        private void OnPlayerCuffing(PlayerCuffingEventArgs ev)
        {
            if (controller != null)
            {
                controller.HandlePlayerCuffing(ev);
            }
        }

        private void OnPlayerCuffed(PlayerCuffedEventArgs ev)
        {
            if (controller != null)
            {
                controller.HandlePlayerCuffed(ev);
            }
        }

        private void OnPlayerHurting(PlayerHurtingEventArgs ev)
        {
            if (controller != null)
            {
                controller.HandlePlayerHurting(ev);
            }
        }
    }
}

