using System;
using System.Collections.Generic;

namespace MedievalLife.Core.Social.Parties
{
    public enum PartyRole : byte
    {
        Member = 0,
        Leader = 1
    }

    [Serializable]
    public sealed class PartyMember
    {
        public ulong PlayerId;
        public PartyRole Role;
        public long JoinedAtUnixSeconds;
    }

    /// <summary>
    /// Temporary group for exploring, playing together, and completing quests.
    /// Explicitly distinct from Alliance (no shared diplomacy, emblem, or persistence required).
    /// </summary>
    [Serializable]
    public sealed class Party
    {
        public ulong PartyId;
        public ulong LeaderId;
        public long CreatedAtUnixSeconds;
        public List<PartyMember> Members = new List<PartyMember>();

        public ulong[] GetMemberIds()
        {
            ulong[] ids = new ulong[Members.Count];
            for (int i = 0; i < Members.Count; i++)
            {
                ids[i] = Members[i].PlayerId;
            }

            return ids;
        }
    }

    [Serializable]
    public sealed class PartyInvite
    {
        public ulong InviteId;
        public ulong PartyId;
        public ulong InvitedByPlayerId;
        public ulong TargetPlayerId;
        public long CreatedAtUnixSeconds;
        public long ExpiresAtUnixSeconds;
    }
}
