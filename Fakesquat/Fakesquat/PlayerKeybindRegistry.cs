using System;
using System.Collections.Generic;
using LabApi.Features.Wrappers;
using UnityEngine;

namespace Fakesquat
{
    internal sealed class PlayerKeybindRegistry
    {
        private readonly Dictionary<string, KeyCode> selectedKeys = new Dictionary<string, KeyCode>(StringComparer.OrdinalIgnoreCase);

        public KeyCode Get(Player player, KeyCode fallback)
        {
            if (player == null || string.IsNullOrWhiteSpace(player.UserId))
            {
                return fallback;
            }

            KeyCode keyCode;
            return selectedKeys.TryGetValue(player.UserId, out keyCode) ? keyCode : fallback;
        }

        public void Set(Player player, KeyCode keyCode)
        {
            if (player == null || string.IsNullOrWhiteSpace(player.UserId))
            {
                return;
            }

            selectedKeys[player.UserId] = keyCode;
        }

        public void Remove(Player player)
        {
            if (player == null || string.IsNullOrWhiteSpace(player.UserId))
            {
                return;
            }

            selectedKeys.Remove(player.UserId);
        }
    }
}
