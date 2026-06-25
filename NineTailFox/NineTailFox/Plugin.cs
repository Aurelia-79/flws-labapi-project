using System;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features;
using LabApi.Features.Console;
using LabApi.Loader.Features.Plugins;
using LabApi.Loader.Features.Plugins.Enums;
using UnityEngine;
using LabLogger = LabApi.Features.Console.Logger;

namespace NineTailFox
{
    public sealed class NtfPlugin : Plugin<NtfConfig>
    {
        private GameObject controllerObject;
        private NtfController controller;
        private SssKeybindAdapter sssAdapter;

        public static NtfPlugin Instance { get; private set; }
        public NtfController Controller => controller;

        public override string Name => "NineTailFox";
        public override string Description => "Nine Tail Fox MTF independent team plugin with skills and entry music.";
        public override string Author => "SCP:SL Plugin";
        public override Version Version => new Version(1, 0, 0);
        public override Version RequiredApiVersion => new Version(LabApiProperties.CompiledVersion);
        public override LoadPriority Priority => LoadPriority.Low;

        public override string ConfigFileName
        {
            get => "nine_tail_fox.yml";
            set => base.ConfigFileName = value;
        }

        public override void Enable()
        {
            Instance = this;
            CreateController();
            RegisterEvents();
            sssAdapter = new SssKeybindAdapter(this);
            sssAdapter.Enable();
            LabLogger.Info("NineTailFox enabled.");
        }

        public override void Disable()
        {
            sssAdapter?.Disable();
            sssAdapter = null;
            UnregisterEvents();
            DestroyController();
            Instance = null;
            LabLogger.Info("NineTailFox disabled.");
        }

        private void CreateController()
        {
            controllerObject = new GameObject("NineTailFoxController");
            controllerObject.hideFlags = HideFlags.HideAndDontSave;
            controller = controllerObject.AddComponent<NtfController>();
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
            PlayerEvents.Hurting += OnPlayerHurting;
            PlayerEvents.ChangingAttachments += OnPlayerChangingAttachments;
            PlayerEvents.ReloadingWeapon += OnPlayerReloadingWeapon;
            PlayerEvents.ShootingWeapon += OnPlayerShootingWeapon;
            PlayerEvents.ShotWeapon += OnPlayerShotWeapon;
        }

        private void UnregisterEvents()
        {
            ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
            ServerEvents.RoundEnded -= OnRoundEnded;
            ServerEvents.RoundRestarted -= OnRoundRestarted;
            PlayerEvents.Left -= OnPlayerLeft;
            PlayerEvents.Death -= OnPlayerDeath;
            PlayerEvents.ChangingRole -= OnPlayerChangingRole;
            PlayerEvents.Hurting -= OnPlayerHurting;
            PlayerEvents.ChangingAttachments -= OnPlayerChangingAttachments;
            PlayerEvents.ReloadingWeapon -= OnPlayerReloadingWeapon;
            PlayerEvents.ShootingWeapon -= OnPlayerShootingWeapon;
            PlayerEvents.ShotWeapon -= OnPlayerShotWeapon;
        }

        private void OnWaitingForPlayers() => controller?.OnWaitingForPlayers();
        private void OnRoundEnded(RoundEndedEventArgs ev) => controller?.ResetRoundState();
        private void OnRoundRestarted() => controller?.ResetRoundState();
        private void OnPlayerLeft(PlayerLeftEventArgs ev) => controller?.HandlePlayerLeft(ev);
        private void OnPlayerDeath(PlayerDeathEventArgs ev) => controller?.HandlePlayerDeath(ev);
        private void OnPlayerChangingRole(PlayerChangingRoleEventArgs ev) => controller?.HandlePlayerChangingRole(ev);
        private void OnPlayerHurting(PlayerHurtingEventArgs ev) => controller?.HandleHurting(ev);
        private void OnPlayerChangingAttachments(PlayerChangingAttachmentsEventArgs ev) => controller?.HandleChangingAttachments(ev);
        private void OnPlayerReloadingWeapon(PlayerReloadingWeaponEventArgs ev) => controller?.HandleReloadingWeapon(ev);
        private void OnPlayerShootingWeapon(PlayerShootingWeaponEventArgs ev) => controller?.HandleShootingWeapon(ev);
        private void OnPlayerShotWeapon(PlayerShotWeaponEventArgs ev) => controller?.HandleShotWeapon(ev);
    }
}
