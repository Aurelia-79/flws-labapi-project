using System;
using SeeNoEvilLevelPlugin.Models;

namespace SeeNoEvilLevelPlugin.Services
{
    public interface IPlayerStatsStore : IDisposable
    {
        void Initialize();

        PersistentPlayerStats LoadOrCreate(string userId, string lastKnownName);

        void Save(PersistentPlayerStats stats);
    }
}
