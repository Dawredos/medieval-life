using MedievalLife.Core.Networking;
using UnityEngine;

namespace MedievalLife.Unity.Config
{
    [CreateAssetMenu(fileName = "NetworkSessionConfig", menuName = "Medieval Life/Konfigurasi/Sesi Jaringan")]
    public sealed class NetworkSessionConfigSO : ScriptableObject
    {
        [Range(2, 10)] public int MaxConcurrentPlayers = 10;
        [Range(10, 100)] public int MaxFriendsPerPlayer = 50;
        [Range(2, 10)] public int MaxPartySize = 5;
        [Range(2, 50)] public int MaxAllianceMembers = 10;
        [Range(5, 30)] public int MaxAllianceAnnouncements = 15;
        [Range(10, 100)] public int MaxChatHistoryPerChannel = 40;
        [Range(60, 240)] public int MaxChatMessageLength = 180;
        [Range(10f, 60f)] public float ProximityChatRadiusMeters = 25f;
        [Min(60)] public int InviteExpirySeconds = 300;
        [Min(200)] public int ChatMinIntervalMs = 500;
        public string SaveFileName = "medieval_life_phase_a.json";

        public NetworkSessionConfig ToCoreConfig()
        {
            NetworkSessionConfig cfg = new NetworkSessionConfig
            {
                MaxConcurrentPlayers = MaxConcurrentPlayers,
                MaxFriendsPerPlayer = MaxFriendsPerPlayer,
                MaxPartySize = MaxPartySize,
                MaxAllianceMembers = MaxAllianceMembers,
                MaxAllianceAnnouncements = MaxAllianceAnnouncements,
                MaxChatHistoryPerChannel = MaxChatHistoryPerChannel,
                MaxChatMessageLength = MaxChatMessageLength,
                ProximityChatRadiusMeters = ProximityChatRadiusMeters,
                InviteExpirySeconds = InviteExpirySeconds,
                ChatMinIntervalMs = ChatMinIntervalMs
            };
            cfg.ClampToHardwareBudget();
            return cfg;
        }
    }
}
