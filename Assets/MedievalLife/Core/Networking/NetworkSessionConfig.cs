using System;

namespace MedievalLife.Core.Networking
{
    /// <summary>
    /// Server-side session limits and tuning constants respecting the 10-player cap
    /// and Android 4 GB RAM target.
    /// </summary>
    [Serializable]
    public sealed class NetworkSessionConfig
    {
        public int MaxConcurrentPlayers = 10;
        public int MaxFriendsPerPlayer = 50;
        public int MaxPartySize = 5;
        public int MaxAllianceMembers = 10;
        public int MaxAllianceAnnouncements = 15;
        public int MaxChatHistoryPerChannel = 40;
        public int MaxChatMessageLength = 180;
        public int MaxDescriptionLength = 240;
        public int MaxAnnouncementLength = 240;
        public int InviteExpirySeconds = 300;
        public int FriendRequestExpirySeconds = 86400;
        public float ProximityChatRadiusMeters = 25f;

        // Anti-spam rate limits
        public int ChatMinIntervalMs = 500;
        public int ActionMinIntervalMs = 200;

        public void ClampToHardwareBudget()
        {
            if (MaxConcurrentPlayers < 1) MaxConcurrentPlayers = 1;
            if (MaxConcurrentPlayers > 10) MaxConcurrentPlayers = 10;
            if (MaxPartySize < 2) MaxPartySize = 2;
            if (MaxPartySize > MaxConcurrentPlayers) MaxPartySize = MaxConcurrentPlayers;
            if (MaxAllianceMembers < 2) MaxAllianceMembers = 2;
            if (MaxAllianceMembers > 50) MaxAllianceMembers = 50;
            if (MaxChatHistoryPerChannel > 100) MaxChatHistoryPerChannel = 100;
        }
    }
}
