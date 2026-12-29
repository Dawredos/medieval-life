using System;

namespace MedievalLife.Core.Social.Chat
{
    public enum ChatChannel : byte
    {
        Party = 0,
        Alliance = 1,
        Proximity = 2,
        System = 3
    }

    [Serializable]
    public sealed class ChatMessage
    {
        public ulong MessageId;
        public ChatChannel Channel;
        public ulong ScopeId; // PartyId, AllianceId, or 0 for proximity/system
        public ulong SenderId;
        public string SenderName = string.Empty;
        public string Content = string.Empty;
        public long SentAtUnixSeconds;
    }
}
