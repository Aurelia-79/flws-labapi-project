using System;
using System.Collections.Generic;
using System.Reflection;
using LabApi.Features.Wrappers;
using PlayerRoles.FirstPersonControl;
using UnityEngine;

namespace Fakesquat
{
    internal sealed class FakeSquatStateManager
    {
        private static readonly Vector3 StandingScale = Vector3.one;
        private static readonly PropertyInfo SyncMovementStateProperty = typeof(FirstPersonMovementModule).GetProperty(
            "SyncMovementState",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        private const PlayerMovementState LockedMovementState = PlayerMovementState.Sneaking;

        private readonly Dictionary<string, bool> fakeSquatStates = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, MovementSpeedSnapshot> movementSnapshots = new Dictionary<string, MovementSpeedSnapshot>(StringComparer.OrdinalIgnoreCase);

        public bool Toggle(Player player, float crouchYScale)
        {
            if (player == null || string.IsNullOrWhiteSpace(player.UserId))
            {
                return false;
            }

            bool nextState = !IsFakeSquatting(player);
            fakeSquatStates[player.UserId] = nextState;
            ApplyScale(player, crouchYScale, nextState);
            return nextState;
        }

        public bool IsFakeSquatting(Player player)
        {
            if (player == null || string.IsNullOrWhiteSpace(player.UserId))
            {
                return false;
            }

            bool state;
            return fakeSquatStates.TryGetValue(player.UserId, out state) && state;
        }

        public void Reset(Player player)
        {
            if (player == null)
            {
                return;
            }

            RestoreMovementSpeed(player);

            if (!string.IsNullOrWhiteSpace(player.UserId))
            {
                fakeSquatStates.Remove(player.UserId);
                movementSnapshots.Remove(player.UserId);
            }

            player.Scale = StandingScale;
        }

        public void ResetAll(IEnumerable<Player> players)
        {
            foreach (Player player in players)
            {
                if (player == null)
                {
                    continue;
                }

                RestoreMovementSpeed(player);
                player.Scale = StandingScale;
            }

            fakeSquatStates.Clear();
            movementSnapshots.Clear();
        }

        public void RefreshMovementSpeed(Player player)
        {
            if (!IsFakeSquatting(player))
            {
                return;
            }

            ApplySneakSpeed(player);
        }

        private void ApplyScale(Player player, float crouchYScale, bool enabled)
        {
            if (enabled)
            {
                float targetY = Mathf.Clamp(crouchYScale, 0.1f, 1f);
                player.Scale = new Vector3(1f, targetY, 1f);
                ApplySneakSpeed(player);
                return;
            }

            player.Scale = StandingScale;
            RestoreMovementSpeed(player);
        }

        private void ApplySneakSpeed(Player player)
        {
            IFpcRole fpcRole = player.ReferenceHub.roleManager.CurrentRole as IFpcRole;
            if (fpcRole == null || string.IsNullOrWhiteSpace(player.UserId))
            {
                return;
            }

            FirstPersonMovementModule movementModule = fpcRole.FpcModule;
            if (!movementSnapshots.ContainsKey(player.UserId))
            {
                movementSnapshots[player.UserId] = new MovementSpeedSnapshot(
                    movementModule.WalkSpeed,
                    movementModule.SprintSpeed,
                    movementModule.CrouchSpeed);
            }

            float sneakSpeed = movementModule.SneakSpeed;
            float sprintMultiplier = player.ReferenceHub.inventory == null
                ? 1f
                : Mathf.Max(0.01f, player.ReferenceHub.inventory.SprintSpeedMultiplier);

            movementModule.WalkSpeed = sneakSpeed;
            movementModule.SprintSpeed = sneakSpeed / sprintMultiplier;
            movementModule.CrouchSpeed = sneakSpeed;
            LockMovementState(movementModule);
        }

        private static void LockMovementState(FirstPersonMovementModule movementModule)
        {
            movementModule.CurrentMovementState = LockedMovementState;
            if (SyncMovementStateProperty != null)
            {
                SyncMovementStateProperty.SetValue(movementModule, LockedMovementState, null);
            }
        }

        private void RestoreMovementSpeed(Player player)
        {
            IFpcRole fpcRole = player.ReferenceHub.roleManager.CurrentRole as IFpcRole;
            if (fpcRole == null || string.IsNullOrWhiteSpace(player.UserId))
            {
                return;
            }

            MovementSpeedSnapshot snapshot;
            if (!movementSnapshots.TryGetValue(player.UserId, out snapshot))
            {
                return;
            }

            FirstPersonMovementModule movementModule = fpcRole.FpcModule;
            movementModule.WalkSpeed = snapshot.WalkSpeed;
            movementModule.SprintSpeed = snapshot.SprintSpeed;
            movementModule.CrouchSpeed = snapshot.CrouchSpeed;
            movementSnapshots.Remove(player.UserId);
        }

        private struct MovementSpeedSnapshot
        {
            public MovementSpeedSnapshot(float walkSpeed, float sprintSpeed, float crouchSpeed)
            {
                WalkSpeed = walkSpeed;
                SprintSpeed = sprintSpeed;
                CrouchSpeed = crouchSpeed;
            }

            public float WalkSpeed { get; }

            public float SprintSpeed { get; }

            public float CrouchSpeed { get; }
        }
    }
}
