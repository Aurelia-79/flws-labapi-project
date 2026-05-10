using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;

namespace WarnPlugin.Data
{
    public sealed class PlayerDisciplineStore
    {
        private readonly string filePath;
        private readonly Dictionary<string, PlayerDisciplineRecord> records =
            new Dictionary<string, PlayerDisciplineRecord>(StringComparer.OrdinalIgnoreCase);

        public PlayerDisciplineStore(string filePath)
        {
            this.filePath = filePath;
        }

        public void Load()
        {
            records.Clear();

            if (!File.Exists(filePath))
            {
                return;
            }

            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(PlayerDisciplineStoreModel));
            using (FileStream stream = File.OpenRead(filePath))
            {
                PlayerDisciplineStoreModel model = serializer.ReadObject(stream) as PlayerDisciplineStoreModel;
                if (model == null || model.Players == null)
                {
                    return;
                }

                foreach (PlayerDisciplineRecord record in model.Players)
                {
                    if (record == null || string.IsNullOrWhiteSpace(record.UserId))
                    {
                        continue;
                    }

                    record.UserId = NormalizeUserId(record.UserId);
                    if (record.Warnings == null)
                    {
                        record.Warnings = new List<WarningEntry>();
                    }

                    records[record.UserId] = record;
                }
            }
        }

        public void Save()
        {
            string directoryPath = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }

            PlayerDisciplineStoreModel model = new PlayerDisciplineStoreModel();
            List<PlayerDisciplineRecord> snapshot = new List<PlayerDisciplineRecord>(records.Values);
            snapshot.Sort((left, right) => string.Compare(left.UserId, right.UserId, StringComparison.OrdinalIgnoreCase));
            model.Players = snapshot;

            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(PlayerDisciplineStoreModel));
            using (FileStream stream = File.Create(filePath))
            {
                serializer.WriteObject(stream, model);
            }
        }

        public bool TryGet(string userId, out PlayerDisciplineRecord record)
        {
            return records.TryGetValue(NormalizeUserId(userId), out record);
        }

        public PlayerDisciplineRecord GetOrCreate(string userId, string nickname)
        {
            string normalizedUserId = NormalizeUserId(userId);
            PlayerDisciplineRecord record;
            if (!records.TryGetValue(normalizedUserId, out record))
            {
                record = new PlayerDisciplineRecord();
                record.UserId = normalizedUserId;
                record.LastKnownNickname = nickname ?? string.Empty;
                records[normalizedUserId] = record;
                return record;
            }

            if (!string.IsNullOrWhiteSpace(nickname))
            {
                record.LastKnownNickname = nickname;
            }

            return record;
        }

        public void UpdateNickname(string userId, string nickname)
        {
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(nickname))
            {
                return;
            }

            GetOrCreate(userId, nickname).LastKnownNickname = nickname;
        }

        public WarningEntry AddWarning(string userId, string nickname, string reason, string issuedBy)
        {
            PlayerDisciplineRecord record = GetOrCreate(userId, nickname);
            WarningEntry entry = new WarningEntry();
            entry.Reason = reason ?? string.Empty;
            entry.IssuedBy = issuedBy ?? string.Empty;
            entry.IssuedAtUtc = DateTime.UtcNow.ToString("o");
            record.Warnings.Add(entry);
            return entry;
        }

        public int RemoveWarnings(string userId, string nickname, int amount)
        {
            PlayerDisciplineRecord record = GetOrCreate(userId, nickname);
            int safeAmount = Math.Max(0, amount);
            int removable = Math.Min(record.Warnings.Count, safeAmount);
            if (removable <= 0)
            {
                return 0;
            }

            record.Warnings.RemoveRange(record.Warnings.Count - removable, removable);
            return removable;
        }

        public int AddLowCred(string userId, string nickname, int amount)
        {
            PlayerDisciplineRecord record = GetOrCreate(userId, nickname);
            record.LowCredCount = Math.Max(0, record.LowCredCount + Math.Max(0, amount));
            return record.LowCredCount;
        }

        public int SetLowCred(string userId, string nickname, int amount)
        {
            PlayerDisciplineRecord record = GetOrCreate(userId, nickname);
            record.LowCredCount = Math.Max(0, amount);
            return record.LowCredCount;
        }

        public int RemoveLowCred(string userId, string nickname, int amount)
        {
            PlayerDisciplineRecord record = GetOrCreate(userId, nickname);
            record.LowCredCount = Math.Max(0, record.LowCredCount - Math.Max(0, amount));
            return record.LowCredCount;
        }

        public int ReduceLowCredOnEscape(string userId, string nickname)
        {
            PlayerDisciplineRecord record = GetOrCreate(userId, nickname);
            if (record.LowCredCount <= 0)
            {
                return 0;
            }

            record.LowCredCount -= 1;
            return record.LowCredCount;
        }

        public static string NormalizeUserId(string userId)
        {
            return (userId ?? string.Empty).Trim();
        }
    }
}
