using MedievalLife.Core.Networking;

namespace MedievalLife.Core.Extensions
{
    /// <summary>
    /// Forward-looking integration contracts for Phases B-E so later systems plug cleanly
    /// into Phase A without modifying or replacing existing social/alliance logic.
    /// </summary>
    public enum QuestShareScope : byte
    {
        Individual = 0,
        Party = 1,
        Alliance = 2
    }

    public enum DiplomaticRelation : byte
    {
        Neutral = 0,
        Friendly = 1,
        Hostile = 2,
        AtWar = 3,
        Truce = 4
    }

    /// <summary>Phase B: Data-driven Quest Engine hook.</summary>
    public interface IQuestProgressHook
    {
        void NotifyObjectiveEvent(ulong playerId, string objectiveType, string targetId, int amount, QuestShareScope scope);
    }

    /// <summary>Phase C: Faction, Reputation & Territory validation hook.</summary>
    public interface ITerritoryAccessService
    {
        ServerResult ValidateBuildPermission(ulong playerId, float worldX, float worldZ);
        ServerResult ValidateDestroyPermission(ulong playerId, float worldX, float worldZ);
    }

    /// <summary>Phase D: Server-authoritative Combat & Warfare hook.</summary>
    public interface IWarfareService
    {
        ServerResult DeclareWar(ulong actorPlayerId, ulong targetAllianceId);
        DiplomaticRelation GetRelation(ulong allianceA, ulong allianceB);
    }

    /// <summary>Phase E: Economy, Trading & Shared Storage hook.</summary>
    public interface IAllianceStorageService
    {
        ServerResult DepositItem(ulong playerId, ulong allianceId, string itemId, int quantity);
        ServerResult WithdrawItem(ulong playerId, ulong allianceId, string itemId, int quantity);
    }
}
