using LabApi.Features.Wrappers;
using PlayerRoles;
using UnityEngine;

namespace TextChatMeow
{
    internal static class PlayerVisuals
    {
        public static Color ResolveRoleColor(Player player)
        {
            if (player == null)
            {
                return Color.white;
            }

            switch (player.Team)
            {
                case Team.SCPs:
                    return Parse("#FF4D4D");
                case Team.FoundationForces:
                    return Parse("#4DA6FF");
                case Team.ChaosInsurgency:
                    return Parse("#3AA655");
                case Team.Scientists:
                    return Parse("#FFD54F");
                case Team.ClassD:
                    return Parse("#FF9800");
                case Team.Dead:
                    return Parse("#B0BEC5");
                case Team.OtherAlive:
                    return Parse("#E0E0E0");
                default:
                    return Color.white;
            }
        }

        private static Color Parse(string htmlColor)
        {
            if (ColorUtility.TryParseHtmlString(htmlColor, out Color color))
            {
                return color;
            }

            return Color.white;
        }
    }
}
