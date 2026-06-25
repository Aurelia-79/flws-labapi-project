using System;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features;
using LabApi.Features.Console;
using LabApi.Features.Wrappers;
using LabApi.Loader.Features.Plugins;
using LabApi.Loader.Features.Plugins.Enums;
using UnityEngine;
using LabLogger = LabApi.Features.Console.Logger;

namespace QuickResponseTeam
{
    public sealed class QrtPlugin : Plugin<QrtConfig>
    {
        private GameObject controllerObject;
        private QrtController controller;

        public static QrtPlugin Instance { get; private set; }

        public override string Name { get { return "QuickResponseTeam"; } }
        public override string Description { get { return "Facility director and QRT support team plugin."; } }
        public override string Author { get { return "OpenAI"; } }
        public override Version Version { get { return new Version(1, 0, 1); } }
        public override Version RequiredApiVersion { get { return new Version(LabApiProperties.CompiledVersion); } }
        public override LoadPriority Priority { get { return LoadPriority.Low; } }

        public override string ConfigFileName
        {
            get { return "quick_response_team.yml"; }
            set { base.ConfigFileName = value; }
        }

        public override void Enable()
        {
            Instance = this;
            CreateController();
            RegisterEvents();
            LabLogger.Info("QuickResponseTeam enabled.");
        }

        public override void Disable()
        {
            UnregisterEvents();
            DestroyController();
            Instance = null;
            LabLogger.Info("QuickResponseTeam disabled.");
        }

        public bool TryForceRole(string rank, Player target, out string response)
        {
            return controller != null
                ? controller.TryForceRole(rank, target, out response)
                : Fail("QRT controller is not initialized.", out response);
        }

        public bool TryForceDirector(Player target, out string response)
        {
            return controller != null
                ? controller.TryForceDirector(target, out response)
                : Fail("QRT controller is not initialized.", out response);
        }

        public bool TryCallQrt(Player caller, out string response)
        {
            return controller != null
                ? controller.TryCallQrt(caller, out response)
                : Fail("QRT controller is not initialized.", out response);
        }

        public bool IsDirector(Player player)
        {
            return controller != null && controller.IsDirector(player);
        }

        public string GetStatus()
        {
            return controller != null ? controller.GetStatus() : "QRT controller is not initialized.";
        }

        private static bool Fail(string message, out string response)
        {
            response = message;
            return false;
        }

        private void CreateController()
        {
            controllerObject = new GameObject("QuickResponseTeamController");
            controllerObject.hideFlags = HideFlags.HideAndDontSave;
            controller = controllerObject.AddComponent<QrtController>();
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
            PlayerEvents.DroppingItem += OnDroppingItem;
        }

        private void UnregisterEvents()
        {
            ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
            ServerEvents.RoundEnded -= OnRoundEnded;
            ServerEvents.RoundRestarted -= OnRoundRestarted;
            PlayerEvents.Left -= OnPlayerLeft;
            PlayerEvents.Death -= OnPlayerDeath;
            PlayerEvents.ChangingRole -= OnPlayerChangingRole;
            PlayerEvents.DroppingItem -= OnDroppingItem;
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

        private void OnDroppingItem(PlayerDroppingItemEventArgs ev)
        {
            controller?.HandleDroppingItem(ev);
        }
    }
}
