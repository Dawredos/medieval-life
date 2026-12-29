using System;
using System.Collections.Generic;
using MedievalLife.Core.Extensions;

namespace MedievalLife.Core.Diplomacy
{
    [Serializable]
    public sealed class AllianceDiplomacyRecord
    {
        public ulong AllianceA;
        public ulong AllianceB;
        public DiplomaticRelation Relation = DiplomaticRelation.Neutral;
        public long UpdatedAtUnixSeconds;
        public long WarStartsAtUnixSeconds; // Preparation period gate
        public long TruceUntilUnixSeconds;
    }

    [Serializable]
    public sealed class PeaceProposal
    {
        public ulong ProposalId;
        public ulong FromAllianceId;
        public ulong ToAllianceId;
        public int TruceDurationSeconds = 86400;
        public string Terms = string.Empty;
        public long CreatedAtUnixSeconds;
        public long ExpiresAtUnixSeconds;
    }

    [Serializable]
    public sealed class WarHistoryEntry
    {
        public ulong EntryId;
        public ulong AttackerAllianceId;
        public ulong DefenderAllianceId;
        public long StartedAtUnixSeconds;
        public long EndedAtUnixSeconds;
        public ulong WinnerAllianceId; // 0 = draw / peace
        public string SummaryKey = string.Empty;
    }

    [Serializable]
    public sealed class DiplomacyConfig
    {
        public int WarPreparationSeconds = 1800; // 30 minutes default prep
        public int DefaultTruceSeconds = 86400;    // 24 hours
        public int PeaceProposalExpirySeconds = 3600;
        public int NewSettlementProtectionSeconds = 86400;
        public bool ProtectOfflineDefenders = true;
    }
}
