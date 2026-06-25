using System;
using LabApi.Features.Wrappers;
using PlayerRoles;
using TextChatMeow.Enum;
using UnityEngine;

namespace TextChatMeow.Model
{
    internal abstract class AbstractChatMessage
    {
        public DateTime TimeSent { get; set; } = DateTime.UtcNow;

        public abstract ChatMessageType Type { get; }

        public string SenderNickname { get; set; } = string.Empty;
        public RoleTypeId SenderRoleType { get; set; } = RoleTypeId.None;
        public Color SenderRoleColor { get; set; } = Color.white;

        public abstract string Text { get; set; }

        public override string ToString()
        {
            return $"Text: {Text} | TimeSent: {TimeSent:O} | Type: {Type} | SenderNickname: {SenderNickname} | SenderRoleType: {SenderRoleType}";
        }

        public abstract bool IsVisible(Player receiver);
    }
}
