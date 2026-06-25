using System.Collections.Generic;
using LabApi.Features.Wrappers;
using PlayerRoles;
using TextChatMeow.Enum;
using UnityEngine;

namespace TextChatMeow.Model
{
    internal sealed class ProximityChatMessage : AbstractChatMessage
    {
        private readonly HashSet<Player> receivers = new HashSet<Player>();

        public override ChatMessageType Type => ChatMessageType.ProximityChat;

        public override string Text { get; set; } = string.Empty;

        public ProximityChatMessage(string message, Player sender)
        {
            if (sender == null)
            {
                return;
            }

            Config config = ResolveConfig();
            foreach (Player player in Player.ReadyList)
            {
                if (player == null)
                {
                    continue;
                }

                if (sender.Team == Team.SCPs && player.Team == Team.SCPs)
                {
                    receivers.Add(player);
                    continue;
                }

                if (!config.ScpAndHumanProximityChat)
                {
                    if (sender.Team == Team.SCPs && player.Team != Team.SCPs)
                    {
                        continue;
                    }

                    if (player.Team == Team.SCPs)
                    {
                        continue;
                    }
                }

                float distance = Vector3.Distance(player.Position, sender.Position);
                if (distance <= config.ProximityChatDistance)
                {
                    receivers.Add(player);
                }
            }

            SenderNickname = sender.Nickname ?? string.Empty;
            SenderRoleType = sender.Role;
            SenderRoleColor = PlayerVisuals.ResolveRoleColor(sender);
            Text = message ?? string.Empty;
        }

        public override bool IsVisible(Player receiver)
        {
            return receiver != null && receivers.Contains(receiver);
        }

        private static Config ResolveConfig()
        {
            return Plugin.Instance != null ? Plugin.Instance.Config : new Config();
        }
    }
}
