using System;
using System.Collections.Generic;
using System.Linq;
using LabApi.Features.Console;
using LabApi.Features.Wrappers;
using MEC;
using TextChatMeow.Model;

namespace TextChatMeow
{
    internal static class MessagesList
    {
        private static readonly object SyncRoot = new object();
        private static readonly LinkedList<AbstractChatMessage> MessageList = new LinkedList<AbstractChatMessage>();

        private static CoroutineHandle countdownCoroutine;

        public static void Initialize()
        {
            Shutdown();
            countdownCoroutine = Timing.RunCoroutine(MessageListCoroutineMethod());
            DebugLogger.Info("MessagesList initialized. Expiration coroutine started=" + countdownCoroutine.IsRunning + ".");
        }

        public static void Shutdown()
        {
            if (countdownCoroutine.IsRunning)
            {
                Timing.KillCoroutines(countdownCoroutine);
                DebugLogger.Info("MessagesList expiration coroutine killed.");
            }

            countdownCoroutine = default;
            ClearMessageList();
            DebugLogger.Info("MessagesList shutdown completed.");
        }

        public static void AddMessage(AbstractChatMessage message)
        {
            if (message == null)
            {
                return;
            }

            lock (SyncRoot)
            {
                MessageList.AddFirst(message);

                int maxCacheCount = Math.Max(50, ResolveConfig().VisibleMessageSlots * 10);
                while (MessageList.Count > maxCacheCount)
                {
                    MessageList.RemoveLast();
                }

                DebugLogger.Info("Message added. Type=" + message.Type + ", Sender=" + message.SenderNickname + ", CacheCount=" + MessageList.Count + ", Text='" + message.Text + "'.");
            }

            Logger.Info(message.ToString());
        }

        public static void RemoveMessage(AbstractChatMessage message)
        {
            if (message == null)
            {
                return;
            }

            lock (SyncRoot)
            {
                MessageList.Remove(message);
                DebugLogger.Info("Message removed manually. CacheCount=" + MessageList.Count + ".");
            }
        }

        public static IReadOnlyList<AbstractChatMessage> GetVisibleMessages(Player receiver, int maxCount)
        {
            if (receiver == null || maxCount <= 0)
            {
                return Array.Empty<AbstractChatMessage>();
            }

            lock (SyncRoot)
            {
                AbstractChatMessage[] visible = MessageList
                    .Where(message => message != null && message.IsVisible(receiver))
                    .Take(maxCount)
                    .ToArray();
                DebugLogger.Verbose("Visible message query. Receiver=" + DescribePlayer(receiver) + ", RequestedMax=" + maxCount + ", VisibleCount=" + visible.Length + ", CacheCount=" + MessageList.Count + ".");
                return visible;
            }
        }

        public static void ClearMessageList()
        {
            lock (SyncRoot)
            {
                int removed = MessageList.Count;
                MessageList.Clear();
                DebugLogger.Info("Message list cleared. RemovedCount=" + removed + ".");
            }
        }

        private static IEnumerator<float> MessageListCoroutineMethod()
        {
            while (true)
            {
                try
                {
                    CleanupExpiredMessages();
                }
                catch (Exception ex)
                {
                    Logger.Error("TextChatMeow failed while cleaning expired chat messages.");
                    Logger.Error(ex);
                }

                yield return Timing.WaitForSeconds(0.5f);
            }
        }

        private static void CleanupExpiredMessages()
        {
            Config config = ResolveConfig();
            if (!config.MessagesDisappears)
            {
                return;
            }

            TimeSpan timeout = TimeSpan.FromSeconds(Math.Max(0, config.MessagesDisappearTime));
            DateTime expireBefore = DateTime.UtcNow - timeout;

            lock (SyncRoot)
            {
                int removed = 0;
                while (MessageList.Last != null &&
                       MessageList.Last.Value != null &&
                       MessageList.Last.Value.TimeSent <= expireBefore)
                {
                    MessageList.RemoveLast();
                    removed++;
                }

                if (removed > 0)
                {
                    DebugLogger.Info("Expired messages cleaned. RemovedCount=" + removed + ", CacheCount=" + MessageList.Count + ", TimeoutSeconds=" + timeout.TotalSeconds + ".");
                }
            }
        }

        private static Config ResolveConfig()
        {
            return Plugin.Instance != null ? Plugin.Instance.Config : new Config();
        }

        private static string DescribePlayer(Player player)
        {
            if (player == null)
            {
                return "null";
            }

            return player.Nickname + " [" + player.PlayerId + ", " + player.Role + ", " + player.Team + "]";
        }
    }
}
