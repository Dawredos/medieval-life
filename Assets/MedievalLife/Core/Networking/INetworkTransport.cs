using System;

namespace MedievalLife.Core.Networking
{
    /// <summary>
    /// Compact message categories routed across the NGO/Mirror-agnostic network transport.
    /// </summary>
    public enum NetworkEventKind : ushort
    {
        None = 0,
        FriendUpdated = 10,
        FriendRequestReceived = 11,
        PartyUpdated = 20,
        PartyInviteReceived = 21,
        PartyDisbanded = 22,
        AllianceUpdated = 30,
        AllianceInviteReceived = 31,
        AllianceAnnouncementAdded = 32,
        AllianceDisbanded = 33,
        ChatMessageReceived = 40,
        SystemNotification = 50,
        QuestUpdated = 60,
        QuestCompleted = 61,
        QuestRewardClaimed = 62,
        DialogueUpdated = 70,
        NpcStateUpdated = 71,
        WarDeclared = 80,
        BattleStarted = 81,
        BattleEnded = 82,
        TerritoryUpdated = 90,
        TradeUpdated = 100
    }

    [Serializable]
    public struct NetworkEnvelope
    {
        public NetworkEventKind EventKind;
        public ulong TargetPlayerId;
        public string PayloadKey;
        public string[] PayloadArgs;
        public long ServerUnixSeconds;
    }

    /// <summary>
    /// Abstraction over Unity Netcode for GameObjects (NGO), Mirror, or in-memory loopback.
    /// Keeps Core gameplay strictly decoupled from a specific networking library.
    /// </summary>
    public interface INetworkTransport
    {
        bool IsServer { get; }
        void SendToClient(ulong targetPlayerId, NetworkEnvelope envelope);
        void BroadcastToPlayers(ulong[] targetPlayerIds, NetworkEnvelope envelope);
    }
}
