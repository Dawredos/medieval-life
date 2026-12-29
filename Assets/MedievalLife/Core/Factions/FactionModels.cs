using System;
using System.Collections.Generic;
using MedievalLife.Core.Extensions;

namespace MedievalLife.Core.Factions
{
    public enum FactionType : byte
    {
        HumanKingdom = 0,
        IndependentSettlement = 1,
        MerchantOrganization = 2,
        MercenaryGroup = 3,
        HostileFaction = 4
    }

    public enum ReputationStanding : byte
    {
        Hostile = 0,     // < -50
        Wary = 1,        // -50 .. -1
        Neutral = 2,     // 0 .. 24
        Friendly = 3,    // 25 .. 59
        Honored = 4,     // 60 .. 99
        Allied = 5       // >= 100
    }

    [Serializable]
    public sealed class FactionDefinition
    {
        public string FactionId = string.Empty;
        public string NameKey = string.Empty;
        public string LoreKey = string.Empty;
        public FactionType Type = FactionType.HumanKingdom;
        public string EmblemTag = string.Empty;
        public uint PrimaryColorRgba = 0x2F4F4FFF;
        public string SettlementNameKey = string.Empty;
        public float SettlementX;
        public float SettlementZ;
        public List<string> RepresentativeNpcIds = new List<string>();
        public List<string> AvailableQuestIds = new List<string>();
    }

    [Serializable]
    public sealed class FactionRelationRecord
    {
        public string FactionA = string.Empty;
        public string FactionB = string.Empty;
        public DiplomaticRelation Relation = DiplomaticRelation.Neutral;
    }

    [Serializable]
    public sealed class FactionReputationRecord
    {
        public ulong EntityId; // PlayerId or AllianceId
        public bool IsAlliance;
        public string FactionId = string.Empty;
        public int Value;
    }
}
