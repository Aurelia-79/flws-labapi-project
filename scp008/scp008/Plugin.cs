using System;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features;
using LabApi.Features.Wrappers;
using LabApi.Loader.Features.Plugins;
using LabApi.Loader.Features.Plugins.Enums;
using UnityEngine;
using LabLogger = LabApi.Features.Console.Logger;

namespace Scp008
{
    public class Scp008Plugin : Plugin<Scp008Config>
    {
        private GameObject _controllerObject;
        private Scp008Controller _controller;

        public static Scp008Plugin Instance { get; private set; }

        public override string Name
        {
            get { return "SCP008Plugin"; }
        }

        public override string Description
        {
            get { return "Uses SCP-1853 as a single-round SCP-008 infection item with chained zombie conversion."; }
        }

        public override string Author
        {
            get { return "OpenAI"; }
        }

        public override Version Version
        {
            get { return new Version(1, 1, 1); }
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
            get { return "scp008.yml"; }
            set { base.ConfigFileName = value; }
        }

        public override void Enable()
        {
            Instance = this;

            CreateController();
            RegisterEvents();

            if (Round.IsRoundInProgress)
            {
                _controller.SpawnScp008ForRound();
            }

            LabLogger.Info("SCP008 plugin enabled.");
        }

        public override void Disable()
        {
            UnregisterEvents();
            DestroyController();

            Instance = null;

            LabLogger.Info("SCP008 plugin disabled.");
        }

        public bool TryGiveScp008ToPlayer(Player player, out string response)
        {
            if (_controller == null)
            {
                response = "SCP008 controller is not initialized.";
                return false;
            }

            return _controller.TryGiveScp008ToPlayer(player, out response);
        }

        public bool TryForceInfectPlayer(Player player, out string response)
        {
            if (_controller == null)
            {
                response = "SCP008 controller is not initialized.";
                return false;
            }

            return _controller.TryForceInfectPlayer(player, out response);
        }

        public bool TryForceSpawnBeta7(out string response)
        {
            if (_controller == null)
            {
                response = "SCP008 controller is not initialized.";
                return false;
            }

            return _controller.TryForceSpawnBeta7(out response);
        }

        private void CreateController()
        {
            if (_controller != null)
            {
                return;
            }

            _controllerObject = new GameObject("Scp008Controller");
            _controllerObject.hideFlags = HideFlags.HideAndDontSave;

            _controller = _controllerObject.AddComponent<Scp008Controller>();
            _controller.Initialize(this);
        }

        private void DestroyController()
        {
            if (_controller == null)
            {
                return;
            }

            _controller.ResetRoundState();
            _controller = null;

            if (_controllerObject != null)
            {
                UnityEngine.Object.Destroy(_controllerObject);
                _controllerObject = null;
            }
        }

        private void RegisterEvents()
        {
            ServerEvents.WaitingForPlayers += OnWaitingForPlayers;
            ServerEvents.RoundStarted += OnRoundStarted;
            ServerEvents.RoundEnded += OnRoundEnded;
            ServerEvents.RoundRestarted += OnRoundRestarted;

            PlayerEvents.PickedUpItem += OnPickedUpItem;
            PlayerEvents.UsingItem += OnUsingItem;
            PlayerEvents.ThrewItem += OnThrewItem;
            PlayerEvents.Death += OnDeath;
            PlayerEvents.ChangedRole += OnChangedRole;
        }

        private void UnregisterEvents()
        {
            ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
            ServerEvents.RoundStarted -= OnRoundStarted;
            ServerEvents.RoundEnded -= OnRoundEnded;
            ServerEvents.RoundRestarted -= OnRoundRestarted;

            PlayerEvents.PickedUpItem -= OnPickedUpItem;
            PlayerEvents.UsingItem -= OnUsingItem;
            PlayerEvents.ThrewItem -= OnThrewItem;
            PlayerEvents.Death -= OnDeath;
            PlayerEvents.ChangedRole -= OnChangedRole;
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
                _controller.SpawnScp008ForRound();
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

        private void OnPickedUpItem(PlayerPickedUpItemEventArgs ev)
        {
            if (_controller != null)
            {
                _controller.HandlePickedUpItem(ev);
            }
        }

        private void OnUsingItem(PlayerUsingItemEventArgs ev)
        {
            if (_controller != null)
            {
                _controller.HandleUsingItem(ev);
            }
        }

        private void OnThrewItem(PlayerThrewItemEventArgs ev)
        {
            if (_controller != null)
            {
                _controller.HandleThrewItem(ev);
            }
        }

        private void OnDeath(PlayerDeathEventArgs ev)
        {
            if (_controller != null)
            {
                _controller.HandlePlayerDeath(ev);
            }
        }

        private void OnChangedRole(PlayerChangedRoleEventArgs ev)
        {
            if (_controller != null)
            {
                _controller.HandleChangedRole(ev);
            }
        }
    }
}
