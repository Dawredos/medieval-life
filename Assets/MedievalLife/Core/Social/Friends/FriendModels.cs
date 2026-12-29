using System;

namespace MedievalLife.Core.Social.Friends
{
    [Serializable]
    public sealed class PlayerPrivacySettings
    {
        public ulong PlayerId;
        public bool AllowFriendRequests = true;
        public bool AllowPartyInvites = true;
        public bool AllowAllianceInvites = true;
        public bool AllowProximityChat = true;
        public bool ShareOnlineStatusWithFriends = true;
        public bool ShowReputationPublicly = true;

        public PlayerPrivacySettings Clone()
        {
            return new PlayerPrivacySettings
            {
                PlayerId = PlayerId,
                AllowFriendRequests = AllowFriendRequests,
                AllowPartyInvites = AllowPartyInvites,
                AllowAllianceInvites = AllowAllianceInvites,
                AllowProximityChat = AllowProximityChat,
                ShareOnlineStatusWithFriends = ShareOnlineStatusWithFriends,
                ShowReputationPublicly = ShowReputationPublicly
            };
        }
    }

    [Serializable]
    public sealed class FriendRelationRecord
    {
        public ulong PlayerA;
        public ulong PlayerB;
        public long FriendsSinceUnixSeconds;
    }

    [Serializable]
    public sealed class BlockRecord
    {
        public ulong BlockerId;
        public ulong BlockedId;
        public long BlockedAtUnixSeconds;
    }

    [Serializable]
    public sealed class FriendRequest
    {
        public ulong RequestId;
        public ulong FromPlayerId;
        public ulong ToPlayerId;
        public long CreatedAtUnixSeconds;
        public long ExpiresAtUnixSeconds;
    }

    [Serializable]
    public sealed class FriendEntryView
    {
        public ulong PlayerId;
        public string DisplayName = string.Empty;
        public int Reputation;
        public byte Status;
        public bool IsOnline;
        public long FriendsSinceUnixSeconds;
    }
}
