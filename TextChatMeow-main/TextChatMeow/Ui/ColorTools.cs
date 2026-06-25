using UnityEngine;

namespace TextChatMeow.Ui
{
    internal static class ColorTools
    {
        public static string ToHex(Color color)
        {
            Color32 color32 = color;
            return $"#{color32.r:X2}{color32.g:X2}{color32.b:X2}";
        }
    }
}
