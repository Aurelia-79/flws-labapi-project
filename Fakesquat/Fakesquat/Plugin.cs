using System;
using System.Collections.Generic;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features;
using LabApi.Features.Wrappers;
using LabApi.Loader.Features.Plugins;
using LabApi.Loader.Features.Plugins.Enums;
using UnityEngine;
using LabLogger = LabApi.Features.Console.Logger;

namespace Fakesquat
{
    public sealed class FakeSquatPlugin : Plugin<FakeSquatConfig>
    {
        private readonly FakeSquatStateManager stateManager = new FakeSquatStateManager();
        private readonly PlayerKeybindRegistry keybindRegistry = new PlayerKeybindRegistry();
        private readonly HsmHintService hintService = new HsmHintService();
        private SssKeybindAdapter sssAdapter;

        public static FakeSquatPlugin Instance { get; private set; }

        public override string Name
        {
            get { return "Fakesquat"; }
        }

        public override string Description
        {
            get { return "Adds a player-triggered fake squat stance by shrinking player height and showing HSM hints."; }
        }

        public override string Author
        {
            get { return "OpenAI"; }
        }

        public override Version Version
        {
            get { return new Version(1, 0, 13); }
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
            get { return "fakesquat.yml"; }
            set { base.ConfigFileName = value; }
        }

        public override void Enable()
        {
            Instance = this;

            if (!Config.IsEnabled)
            {
                LabLogger.Info("Fakesquat is disabled in config.");
                return;
            }

            RegisterEvents();
            sssAdapter = new SssKeybindAdapter(this);
            sssAdapter.Enable();

            LabLogger.Info("Fakesquat enabled.");
        }

        public override void Disable()
        {
            if (sssAdapter != null)
            {
                sssAdapter.Disable();
                sssAdapter = null;
            }

            UnregisterEvents();
            stateManager.ResetAll(Player.ReadyList);

            Instance = null;
            LabLogger.Info("Fakesquat disabled.");
        }

        internal void HandleKeybindTriggered(Player player)
        {
            if (!Config.IsEnabled || !IsEligible(player))
            {
                return;
            }

            bool nowFakeSquatting = stateManager.Toggle(player, Config.FakeCrouchYScale);
            string hintText = nowFakeSquatting
                ? Config.EnterFakeCrouchHint
                : Config.ExitFakeCrouchHint;
            hintService.ShowStatus(player, hintText, Config.HintDurationSeconds);
        }

        internal void UpdateSelectedKey(Player player, KeyCode keyCode)
        {
            keybindRegistry.Set(player, keyCode);
        }

        internal KeyCode GetSelectedKey(Player player)
        {
            return keybindRegistry.Get(player, Config.DefaultTriggerKey);
        }

        private void RegisterEvents()
        {
            PlayerEvents.Joined += OnJoined;
            PlayerEvents.Left += OnLeft;
            PlayerEvents.ChangedRole += OnChangedRole;
            PlayerEvents.Death += OnDeath;
            PlayerEvents.MovementStateChanged += OnMovementStateChanged;

            ServerEvents.RoundRestarted += OnRoundRestarted;
            ServerEvents.WaitingForPlayers += OnWaitingForPlayers;
        }

        private void UnregisterEvents()
        {
            PlayerEvents.Joined -= OnJoined;
            PlayerEvents.Left -= OnLeft;
            PlayerEvents.ChangedRole -= OnChangedRole;
            PlayerEvents.Death -= OnDeath;
            PlayerEvents.MovementStateChanged -= OnMovementStateChanged;

            ServerEvents.RoundRestarted -= OnRoundRestarted;
            ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
        }

        private void OnJoined(PlayerJoinedEventArgs ev)
        {
            if (ev.Player == null)
            {
                return;
            }

            keybindRegistry.Set(ev.Player, Config.DefaultTriggerKey);
            stateManager.Reset(ev.Player);
        }

        private void OnLeft(PlayerLeftEventArgs ev)
        {
            if (ev.Player == null)
            {
                return;
            }

            stateManager.Reset(ev.Player);
            keybindRegistry.Remove(ev.Player);
        }

        private void OnChangedRole(PlayerChangedRoleEventArgs ev)
        {
            if (ev.Player == null)
            {
                return;
            }

            stateManager.Reset(ev.Player);
        }

        private void OnDeath(PlayerDeathEventArgs ev)
        {
            if (ev.Player == null)
            {
                return;
            }

            stateManager.Reset(ev.Player);
        }

        private void OnMovementStateChanged(PlayerMovementStateChangedEventArgs ev)
        {
            if (ev.Player == null)
            {
                return;
            }

            stateManager.RefreshMovementSpeed(ev.Player);
        }

        private void OnRoundRestarted()
        {
            stateManager.ResetAll(Player.ReadyList);
        }

        private void OnWaitingForPlayers()
        {
            stateManager.ResetAll(Player.ReadyList);
        }

        private static bool IsEligible(Player player)
        {
            return player != null &&
                   player.IsPlayer &&
                   player.IsReady &&
                   player.IsAlive &&
                   !player.IsSCP &&
                   !player.IsHost &&
                   !string.IsNullOrWhiteSpace(player.UserId);
        }
    }
}
