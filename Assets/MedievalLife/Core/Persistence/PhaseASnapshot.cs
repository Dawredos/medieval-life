using System;
using System.Collections.Generic;
using MedievalLife.Core.Alliances;
using MedievalLife.Core.Networking;
using MedievalLife.Core.Social.Friends;

namespace MedievalLife.Core.Persistence
{
    /// <summary>
    /// Serializable snapshot of persistent Phase A state (friends, blocks, privacy,
    /// players, alliances, role configs, and announcements).
    /// Note: Parties are intentionally ephemeral and NOT persisted across server restarts.
    /// </summary>
    [Serializable]
    public sealed class PhaseASnapshot
    {
        public int SchemaVersion = 1;
        public long SavedAtUnixSeconds;
        public ulong NextAllianceId = 1;
        public ulong NextInviteId = 1;
        public ulong NextAnnouncementId = 1;

        public List<PlayerIdentity> Players = new List<PlayerIdentity>();
        public List<PlayerPrivacySettings> PrivacySettings = new List<PlayerPrivacySettings>();
        public List<FriendRelationRecord> FriendRelations = new List<FriendRelationRecord>();
        public List<BlockRecord> Blocks = new List<BlockRecord>();
        public List<Alliance> Alliances = new List<Alliance>();
    }

    public interface IStateStore
    {
        void Save(PhaseASnapshot snapshot);
        PhaseASnapshot Load();
    }

    public sealed class InMemoryStateStore : IStateStore
    {
        private PhaseASnapshot _stored;

        public void Save(PhaseASnapshot snapshot)
        {
            _stored = snapshot;
        }

        public PhaseASnapshot Load()
        {
            return _stored;
        }
    }
}
