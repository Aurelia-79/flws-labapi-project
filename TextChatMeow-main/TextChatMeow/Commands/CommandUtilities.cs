using System.Text.RegularExpressions;

namespace TextChatMeow.Commands
{
    public static class CommandUtilities
    {
        public static string ClearTags(string str)
        {
            if (string.IsNullOrWhiteSpace(str))
            {
                return string.Empty;
            }

            return Regex.Replace(str, @"<[^>]*>", string.Empty, RegexOptions.IgnoreCase | RegexOptions.Compiled);
        }
    }
}
