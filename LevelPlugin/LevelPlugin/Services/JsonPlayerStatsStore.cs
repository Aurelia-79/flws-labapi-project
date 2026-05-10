using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using SeeNoEvilLevelPlugin.Models;

namespace SeeNoEvilLevelPlugin.Services
{
    public sealed class JsonPlayerStatsStore : IPlayerStatsStore, IDisposable
    {
        private readonly string dataFilePath;
        private readonly object syncRoot = new object();
        private readonly DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(List<PersistentPlayerStats>));
        private readonly Dictionary<string, PersistentPlayerStats> cache = new Dictionary<string, PersistentPlayerStats>(StringComparer.OrdinalIgnoreCase);

        private bool isLoaded;

        public JsonPlayerStatsStore(string dataFilePath)
        {
            this.dataFilePath = dataFilePath;
        }

        public void Initialize()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(dataFilePath) ?? ".");

            lock (syncRoot)
            {
                EnsureLoaded();

                if (!File.Exists(dataFilePath) || new FileInfo(dataFilePath).Length == 0)
                {
                    SaveUnsafe();
                }
            }
        }

        public PersistentPlayerStats LoadOrCreate(string userId, string lastKnownName)
        {
            lock (syncRoot)
            {
                EnsureLoaded();

                if (cache.TryGetValue(userId, out PersistentPlayerStats existing))
                {
                    return existing;
                }

                PersistentPlayerStats created = new PersistentPlayerStats
                {
                    UserId = userId,
                    LastKnownName = lastKnownName,
                    CreatedAtUtc = DateTime.UtcNow,
                    UpdatedAtUtc = DateTime.UtcNow,
                };

                cache[userId] = created;
                SaveUnsafe();
                return created;
            }
        }

        public void Save(PersistentPlayerStats stats)
        {
            lock (syncRoot)
            {
                EnsureLoaded();
                cache[stats.UserId] = stats;
                SaveUnsafe();
            }
        }

        public void Dispose()
        {
        }

        private void EnsureLoaded()
        {
            if (isLoaded)
            {
                return;
            }

            cache.Clear();

            if (File.Exists(dataFilePath))
            {
                using (FileStream stream = File.OpenRead(dataFilePath))
                {
                    if (stream.Length > 0)
                    {
                        List<PersistentPlayerStats>? loaded = serializer.ReadObject(stream) as List<PersistentPlayerStats>;
                    if (loaded != null)
                    {
                        foreach (PersistentPlayerStats stats in loaded)
                        {
                            if (string.IsNullOrWhiteSpace(stats.UserId))
                            {
                                continue;
                            }

                            cache[stats.UserId] = stats;
                        }
                    }
                    }
                }
            }

            isLoaded = true;
        }

        private void SaveUnsafe()
        {
            using (FileStream stream = File.Create(dataFilePath))
            {
                serializer.WriteObject(stream, cache.Values.OrderBy(static x => x.UserId).ToList());
            }
        }
    }
}
