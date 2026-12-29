using System;

namespace MedievalLife.Core.Networking
{
    public enum PlayerPresenceStatus : byte
    {
        Offline = 0,
        Online = 1,
        Away = 2,
        Busy = 3,
        InBattle = 4
    }

    /// <summary>
    /// Compact server-replicated player profile and session identity.
    /// Designed for lightweight replication across a maximum of 10 concurrent players.
    /// </summary>
    [Serializable]
    public sealed class PlayerIdentity
    {
        public ulong PlayerId;
        public string DisplayName = string.Empty;
        public PlayerPresenceStatus Status = PlayerPresenceStatus.Offline;
        public int Reputation;
        public string TitleKey = string.Empty;
        public long LastSeenUnixSeconds;

        // Compact spatial position for proximity chat foundation (no UnityEngine dependency)
        public float PosX;
        public float PosY;
        public float PosZ;

        public bool IsOnline { get { return Status != PlayerPresenceStatus.Offline; } }

        public PlayerIdentity Clone()
        {
            return new PlayerIdentity
            {
                PlayerId = PlayerId,
                DisplayName = DisplayName,
                Status = Status,
                Reputation = Reputation,
                TitleKey = TitleKey,
                LastSeenUnixSeconds = LastSeenUnixSeconds,
                PosX = PosX,
                PosY = PosY,
                PosZ = PosZ
            };
        }
    }
}
