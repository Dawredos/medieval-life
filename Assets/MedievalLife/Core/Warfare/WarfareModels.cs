using System;
using System.Collections.Generic;

namespace MedievalLife.Core.Warfare
{
    public enum WarObjectiveType : byte
    {
        DefendSettlement = 0,
        ProtectResources = 1,
        CaptureObjective = 2,
        EscortNpc = 3,
        SecureLocation = 4,
        DefendInfrastructure = 5
    }

    public enum BattleState : byte
    {
        Scheduled = 0,
        Active = 1,
        Ended = 2
    }

    [Serializable]
    public sealed class WarObjectiveState
    {
        public string ObjectiveId = string.Empty;
        public WarObjectiveType Type;
        public string LabelKey = string.Empty;
        public int Progress;
        public int TargetProgress = 100;
        public bool Completed;
        public ulong ControlledByAllianceId;
    }

    [Serializable]
    public sealed class WarBattleSession
    {
        public ulong BattleId;
        public ulong AttackerAllianceId;
        public ulong DefenderAllianceId;
        public ulong TargetSettlementId; // Optional
        public BattleState State = BattleState.Active;
        public long StartedAtUnixSeconds;
        public long EndsAtUnixSeconds;
        public int AttackerScore;
        public int DefenderScore;
        public ulong WinnerAllianceId;
        public List<WarObjectiveState> Objectives = new List<WarObjectiveState>();
    }
}
