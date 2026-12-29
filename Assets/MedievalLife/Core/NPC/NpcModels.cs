using System;
using System.Collections.Generic;

namespace MedievalLife.Core.NPC
{
    public enum NpcType : byte
    {
        Villager = 0,
        Merchant = 1,
        Blacksmith = 2,
        Farmer = 3,
        Guard = 4,
        Traveler = 5,
        QuestGiver = 6,
        FactionRepresentative = 7
    }

    public enum NpcInteractionType : byte
    {
        Dialogue = 0,
        QuestOffer = 1,
        QuestProgress = 2,
        Trading = 3,
        Information = 4,
        ReputationCheck = 5
    }

    public enum NpcActivityState : byte
    {
        Idle = 0,
        Working = 1,
        Patrolling = 2,
        Resting = 3,
        Talking = 4
    }

    [Serializable]
    public sealed class NpcScheduleSlot
    {
        public int StartHour; // 0-23
        public int EndHour;   // 0-23
        public NpcActivityState Activity = NpcActivityState.Idle;
        public float TargetX;
        public float TargetY;
        public float TargetZ;
    }

    [Serializable]
    public sealed class NpcDefinition
    {
        public string NpcId = string.Empty;
        public string NameKey = string.Empty;
        public string TitleKey = string.Empty;
        public NpcType Type = NpcType.Villager;
        public string FactionId = string.Empty;
        public string DefaultDialogueId = string.Empty;
        public List<string> OfferedQuestIds = new List<string>();
        public List<NpcInteractionType> SupportedInteractions = new List<NpcInteractionType>();
        public List<NpcScheduleSlot> Schedule = new List<NpcScheduleSlot>();
        public float PosX;
        public float PosY;
        public float PosZ;
        public float InteractionRadiusMeters = 5f;
    }

    [Serializable]
    public sealed class DialogueCondition
    {
        public int MinReputation = int.MinValue;
        public string RequiredCompletedQuestId = string.Empty;
        public string RequiredActiveQuestId = string.Empty;
        public bool RequireAlliance;
    }

    [Serializable]
    public sealed class DialogueChoice
    {
        public string ChoiceId = string.Empty;
        public string TextKey = string.Empty;
        public string NextNodeId = string.Empty; // Empty ends dialogue
        public string OfferQuestId = string.Empty; // Optional side action: offer quest
        public string ClaimQuestId = string.Empty; // Optional side action: claim reward
        public bool OpenTrade;
        public DialogueCondition Condition = new DialogueCondition();
    }

    [Serializable]
    public sealed class DialogueNode
    {
        public string NodeId = string.Empty;
        public string SpeakerKey = string.Empty;
        public string TextKey = string.Empty;
        public List<DialogueChoice> Choices = new List<DialogueChoice>();
    }

    [Serializable]
    public sealed class DialogueTree
    {
        public string DialogueId = string.Empty;
        public string StartNodeId = string.Empty;
        public List<DialogueNode> Nodes = new List<DialogueNode>();

        public DialogueNode FindNode(string nodeId)
        {
            for (int i = 0; i < Nodes.Count; i++)
            {
                if (Nodes[i].NodeId == nodeId)
                {
                    return Nodes[i];
                }
            }

            return null;
        }
    }

    [Serializable]
    public sealed class ActiveDialogueSession
    {
        public ulong PlayerId;
        public string NpcId = string.Empty;
        public string DialogueId = string.Empty;
        public string CurrentNodeId = string.Empty;
        public long StartedAtUnixSeconds;
    }

    /// <summary>
    /// Lightweight Android-friendly NPC runtime state updated at low frequency (throttled).
    /// </summary>
    [Serializable]
    public sealed class NpcRuntimeState
    {
        public string NpcId = string.Empty;
        public NpcActivityState Activity = NpcActivityState.Idle;
        public float PosX;
        public float PosY;
        public float PosZ;
        public long LastUpdatedUnixSeconds;
    }
}
