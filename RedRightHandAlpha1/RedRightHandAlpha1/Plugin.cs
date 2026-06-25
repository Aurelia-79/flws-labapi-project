using System;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Arguments.WarheadEvents;
using LabApi.Events.Handlers;
using LabApi.Features;
using LabApi.Features.Console;
using LabApi.Features.Wrappers;
using LabApi.Loader.Features.Plugins;
using LabApi.Loader.Features.Plugins.Enums;
using UnityEngine;
using LabLogger = LabApi.Features.Console.Logger;

namespace RedRightHandAlpha1
{
    public sealed class Alpha1Plugin : Plugin<Alpha1Config>
    {
        private GameObject controllerObject;
        private Alpha1Controller controller;

        public static Alpha1Plugin Instance { get; private set; }

        public override string Name { get { return "RedRightHandAlpha1"; } }
        public override string Description { get { return "Alpha-1 Red Right Hand mission, loadouts, music, file objective, C4, skills, and Gate A evacuation."; } }
        public override string Author { get { return "OpenAI"; } }
        public override Version Version { get { return new Version(2, 0, 0); } }
        public override Version RequiredApiVersion { get { return new Version(LabApiProperties.CompiledVersion); } }
        public override LoadPriority Priority { get { return LoadPriority.Low; } }

        public override string ConfigFileName
        {
            get { return "red_right_hand_alpha1.yml"; }
            set { base.ConfigFileName = value; }
        }

        public Alpha1Controller Controller { get { return controller; } }

        public override void Enable()
        {
            Instance = this;
            CreateController();
            RegisterEvents();
            LabLogger.Info("RedRightHandAlpha1 v2.0 enabled.");
        }

        public override void Disable()
        {
            UnregisterEvents();
            DestroyController();
            Instance = null;
            LabLogger.Info("RedRightHandAlpha1 disabled.");
        }

        public bool TryForceRole(string rank, Player target, out string response)
        {
            if (controller == null)
            {
                response = "Alpha-1 controller is not initialized.";
                return false;
            }

            return controller.TryForceRole(rank, target, out response);
        }

        public bool TryCallAlpha1(out string response)
        {
            if (controller == null)
            {
                response = "Alpha-1 controller is not initialized.";
                return false;
            }

            return controller.TryCallAlpha1(out response);
        }

        public bool TrySetObjective(string objective, string action, out string response)
        {
            if (controller == null)
            {
                response = "Alpha-1 controller is not initialized.";
                return false;
            }

            return controller.TrySetObjective(objective, action, out response);
        }

        public bool TryActivateSkill(Player player, out string response)
        {
            if (controller == null)
            {
                response = "Alpha-1 controller is not initialized.";
                return false;
            }

            return controller.TryActivateSkill(player, out response);
        }

        public string GetStatus()
        {
            return controller != null ? controller.GetStatus() : "Alpha-1 controller is not initialized.";
        }

        private void CreateController()
        {
            controllerObject = new GameObject("RedRightHandAlpha1Controller");
            controllerObject.hideFlags = HideFlags.HideAndDontSave;
            controller = controllerObject.AddComponent<Alpha1Controller>();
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
            ServerEvents.RoundEnded += OnRoundEnded;
            ServerEvents.RoundRestarted += OnRoundRestarted;
            PlayerEvents.Left += OnPlayerLeft;
            PlayerEvents.Death += OnPlayerDeath;
            PlayerEvents.ChangingRole += OnPlayerChangingRole;
            PlayerEvents.PickedUpItem += OnPickedUpItem;
            PlayerEvents.ChangedItem += OnChangedItem;
            PlayerEvents.Cuffed += OnCuffed;
            PlayerEvents.Hurting += OnHurting;
            WarheadEvents.Starting += OnWarheadStarting;
        }

        private void UnregisterEvents()
        {
            ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
            ServerEvents.RoundEnded -= OnRoundEnded;
            ServerEvents.RoundRestarted -= OnRoundRestarted;
            PlayerEvents.Left -= OnPlayerLeft;
            PlayerEvents.Death -= OnPlayerDeath;
            PlayerEvents.ChangingRole -= OnPlayerChangingRole;
            PlayerEvents.PickedUpItem -= OnPickedUpItem;
            PlayerEvents.ChangedItem -= OnChangedItem;
            PlayerEvents.Cuffed -= OnCuffed;
            PlayerEvents.Hurting -= OnHurting;
            WarheadEvents.Starting -= OnWarheadStarting;
        }

        private void OnWaitingForPlayers()
        {
            controller?.ResetRoundState();
        }

        private void OnRoundEnded(RoundEndedEventArgs ev)
        {
            controller?.ResetRoundState();
        }

        private void OnRoundRestarted()
        {
            controller?.ResetRoundState();
        }

        private void OnPlayerLeft(PlayerLeftEventArgs ev)
        {
            controller?.HandlePlayerLeft(ev);
        }

        private void OnPlayerDeath(PlayerDeathEventArgs ev)
        {
            controller?.HandlePlayerDeath(ev);
        }

        private void OnPlayerChangingRole(PlayerChangingRoleEventArgs ev)
        {
            controller?.HandlePlayerChangingRole(ev);
        }

        private void OnPickedUpItem(PlayerPickedUpItemEventArgs ev)
        {
            controller?.HandlePickedUpItem(ev);
        }

        private void OnChangedItem(PlayerChangedItemEventArgs ev)
        {
            // O4 文件 Radio 持有检测将由 Update() 中的持有武器提示轮询处理
        }

        private void OnCuffed(PlayerCuffedEventArgs ev)
        {
            controller?.HandlePlayerCuffed(ev);
        }

        private void OnHurting(PlayerHurtingEventArgs ev)
        {
            controller?.HandleHurting(ev);
        }

        private void OnWarheadStarting(WarheadStartingEventArgs ev)
        {
            controller?.HandleWarheadStarting(ev);
        }
    }
}