using System;
using System.Collections.Generic;
using MedievalLife.Core.Extensions;

namespace MedievalLife.Core.Quests
{
    public enum QuestCategory : byte
    {
        MainStory = 0,
        Side = 1,
        Survival = 2,
        Alliance = 3,
        War = 4,
        Exploration = 5
    }

    public enum QuestState : byte
    {
        Available = 0,
        Accepted = 1,
        InProgress = 2,
        Completed = 3,
        Failed = 4,
        Abandoned = 5
    }

    public enum QuestObjectiveType : byte
    {
        CollectItem = 0,
        GatherResource = 1,
        CraftItem = 2,
        VisitLocation = 3,
        InteractWithNpc = 4,
        DefeatTarget = 5,
        DeliverItem = 6,
        BuildStructure = 7,
        ProtectLocation = 8,
        CompleteCooperativeActivity = 9
    }

    public enum QuestRepeatability : byte
    {
        Once = 0,
        RepeatableWithCooldown = 1,
        Unlimited = 2
    }

    public enum QuestRewardType : byte
    {
        Resource = 0,
        CraftingMaterial = 1,
        Equipment = 2,
        Currency = 3,
        Experience = 4,
        Reputation = 5,
        CosmeticItem = 6,
        AllianceContribution = 7
    }

    [Serializable]
    public sealed class QuestObjectiveDefinition
    {
        public string ObjectiveId = string.Empty;
        public string DescriptionKey = string.Empty;
        public QuestObjectiveType Type = QuestObjectiveType.GatherResource;
        public string TargetId = string.Empty;
        public int RequiredAmount = 1;
        public string DependsOnObjectiveId = string.Empty; // Sequential dependency support
        public bool Optional;
    }

    [Serializable]
    public sealed class QuestRewardDefinition
    {
        public QuestRewardType Type = QuestRewardType.Currency;
        public string RewardId = string.Empty; // Item ID, faction ID, cosmetic ID, or empty for XP/currency
        public int Amount = 1;
    }

    [Serializable]
    public sealed class QuestPrerequisites
    {
        public List<string> CompletedQuestIds = new List<string>();
        public int MinReputation;
        public bool RequireAlliance;
        public bool RequireParty;
    }

    /// <summary>
    /// Data-driven quest definition (authored via ScriptableObject or JSON catalog).
    /// Zero individual quest logic is hardcoded in the engine.
    /// </summary>
    [Serializable]
    public sealed class QuestDefinition
    {
        public string QuestId = string.Empty;
        public string TitleKey = string.Empty;
        public string DescriptionKey = string.Empty;
        public QuestCategory Category = QuestCategory.Side;
        public string QuestGiverNpcId = string.Empty;
        public QuestShareScope ShareScope = QuestShareScope.Individual;
        public QuestRepeatability Repeatability = QuestRepeatability.Once;
        public int CooldownSeconds;
        public int TimeLimitSeconds; // 0 = no time limit
        public QuestPrerequisites Prerequisites = new QuestPrerequisites();
        public List<QuestObjectiveDefinition> Objectives = new List<QuestObjectiveDefinition>();
        public List<QuestRewardDefinition> Rewards = new List<QuestRewardDefinition>();

        public QuestObjectiveDefinition FindObjective(string objectiveId)
        {
            for (int i = 0; i < Objectives.Count; i++)
            {
                if (Objectives[i].ObjectiveId == objectiveId)
                {
                    return Objectives[i];
                }
            }

            return null;
        }
    }

    [Serializable]
    public sealed class QuestObjectiveProgress
    {
        public string ObjectiveId = string.Empty;
        public int CurrentAmount;
        public bool IsCompleted;
    }

    /// <summary>
    /// Server-authoritative runtime state for a player (or shared party/alliance) quest instance.
    /// </summary>
    [Serializable]
    public sealed class QuestInstance
    {
        public string InstanceId = string.Empty;
        public string QuestId = string.Empty;
        public ulong OwnerPlayerId;
        public QuestShareScope ShareScope = QuestShareScope.Individual;
        public ulong ScopeId; // 0 for Individual, PartyId for Party, AllianceId for Alliance
        public QuestState State = QuestState.Accepted;
        public long AcceptedAtUnixSeconds;
        public long ExpiresAtUnixSeconds; // 0 = unlimited
        public long CompletedAtUnixSeconds;
        public bool RewardsClaimed;
        public List<ulong> AuthorizedParticipantIds = new List<ulong>();
        public List<QuestObjectiveProgress> ObjectiveProgress = new List<QuestObjectiveProgress>();

        public QuestObjectiveProgress FindProgress(string objectiveId)
        {
            for (int i = 0; i < ObjectiveProgress.Count; i++)
            {
                if (ObjectiveProgress[i].ObjectiveId == objectiveId)
                {
                    return ObjectiveProgress[i];
                }
            }

            return null;
        }
    }

    [Serializable]
    public sealed class QuestRewardReceipt
    {
        public string ReceiptId = string.Empty;
        public string QuestId = string.Empty;
        public string InstanceId = string.Empty;
        public ulong PlayerId;
        public long ClaimedAtUnixSeconds;
        public List<QuestRewardDefinition> GrantedRewards = new List<QuestRewardDefinition>();
    }

    /// <summary>
    /// Lightweight per-player progression wallet updated only by server-validated rewards.
    /// </summary>
    [Serializable]
    public sealed class PlayerProgressionRecord
    {
        public ulong PlayerId;
        public int Experience;
        public int Level = 1;
        public int Currency;
        public int Reputation;
        public Dictionary<string, int> Items = new Dictionary<string, int>();
        public List<string> UnlockedCosmetics = new List<string>();
        public Dictionary<string, long> CompletedQuestTimestamps = new Dictionary<string, long>();
        public HashSet<string> ClaimedInstanceIds = new HashSet<string>();

        public int GetItemCount(string itemId)
        {
            int count;
            return Items != null && Items.TryGetValue(itemId, out count) ? count : 0;
        }

        public void AddItem(string itemId, int amount)
        {
            if (string.IsNullOrEmpty(itemId) || amount <= 0) return;
            if (Items == null) Items = new Dictionary<string, int>();
            int existing;
            Items.TryGetValue(itemId, out existing);
            Items[itemId] = existing + amount;
        }

        public int CalculateLevelFromXp()
        {
            // Simple balanced curve: 100 XP for Lv 2, +100 per level
            int lvl = 1;
            int remaining = Experience;
            int needed = 100;
            while (remaining >= needed)
            {
                remaining -= needed;
                lvl++;
                needed += 100;
            }

            return lvl;
        }
    }

    /// <summary>
    /// Serializable dictionary-free projection for DataContractJsonSerializer compatibility.
    /// </summary>
    [Serializable]
    public sealed class StringIntPair
    {
        public string Key = string.Empty;
        public int Value;
    }

    [Serializable]
    public sealed class StringLongPair
    {
        public string Key = string.Empty;
        public long Value;
    }

    [Serializable]
    public sealed class PlayerProgressionSnapshot
    {
        public ulong PlayerId;
        public int Experience;
        public int Level = 1;
        public int Currency;
        public int Reputation;
        public List<StringIntPair> Items = new List<StringIntPair>();
        public List<string> UnlockedCosmetics = new List<string>();
        public List<StringLongPair> CompletedQuests = new List<StringLongPair>();
        public List<string> ClaimedInstanceIds = new List<string>();
    }
}
