using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace PlayerJoinLeaveLogger
{
    internal sealed class LastLoginStore
    {
        private readonly string path;
        private readonly Dictionary<string, string> lastLoginByUserId = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public LastLoginStore(string path)
        {
            this.path = path;
        }

        public void Load()
        {
            lastLoginByUserId.Clear();

            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                return;
            }

            try
            {
                using (FileStream stream = File.OpenRead(path))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(LastLoginData));
                    LastLoginData data = serializer.ReadObject(stream) as LastLoginData;
                    if (data == null || data.Users == null)
                    {
                        return;
                    }

                    foreach (LastLoginEntry entry in data.Users)
                    {
                        if (entry == null || string.IsNullOrWhiteSpace(entry.UserId) || string.IsNullOrWhiteSpace(entry.LastLogin))
                        {
                            continue;
                        }

                        lastLoginByUserId[entry.UserId] = entry.LastLogin;
                    }
                }
            }
            catch
            {
                lastLoginByUserId.Clear();
            }
        }

        public void Save()
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            LastLoginData data = new LastLoginData();
            foreach (KeyValuePair<string, string> pair in lastLoginByUserId)
            {
                data.Users.Add(new LastLoginEntry
                {
                    UserId = pair.Key,
                    LastLogin = pair.Value,
                });
            }

            using (FileStream stream = File.Create(path))
            {
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(LastLoginData));
                serializer.WriteObject(stream, data);
            }
        }

        public string GetLastLogin(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return string.Empty;
            }

            string value;
            return lastLoginByUserId.TryGetValue(userId, out value) ? value : string.Empty;
        }

        public void SetLastLogin(string userId, string lastLogin)
        {
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(lastLogin))
            {
                return;
            }

            lastLoginByUserId[userId] = lastLogin;
        }

        [DataContract]
        private sealed class LastLoginData
        {
            [DataMember(Name = "users")]
            public List<LastLoginEntry> Users { get; set; } = new List<LastLoginEntry>();
        }

        [DataContract]
        private sealed class LastLoginEntry
        {
            [DataMember(Name = "user_id")]
            public string UserId { get; set; }

            [DataMember(Name = "last_login")]
            public string LastLogin { get; set; }
        }
    }
}
