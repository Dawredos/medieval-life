using System.Collections.Generic;
using MedievalLife.Core.NPC;
using UnityEngine;

namespace MedievalLife.Unity.Config
{
    [CreateAssetMenu(fileName = "NpcDefinition", menuName = "Medieval Life/NPC/Definisi NPC")]
    public sealed class NpcDefinitionSO : ScriptableObject
    {
        public string NpcId;
        public string NameKey;
        public string TitleKey;
        public NpcType Type = NpcType.Villager;
        public string FactionId;
        public string DefaultDialogueId;
        public List<string> OfferedQuestIds = new List<string>();
        public List<NpcInteractionType> SupportedInteractions = new List<NpcInteractionType>();
        public List<NpcScheduleSlot> Schedule = new List<NpcScheduleSlot>();
        public Vector3 InitialPosition;
        [Range(2f, 15f)] public float InteractionRadiusMeters = 6f;

        public NpcDefinition ToCoreDefinition()
        {
            return new NpcDefinition
            {
                NpcId = NpcId,
                NameKey = NameKey,
                TitleKey = TitleKey,
                Type = Type,
                FactionId = FactionId,
                DefaultDialogueId = DefaultDialogueId,
                OfferedQuestIds = new List<string>(OfferedQuestIds),
                SupportedInteractions = new List<NpcInteractionType>(SupportedInteractions),
                Schedule = new List<NpcScheduleSlot>(Schedule),
                PosX = InitialPosition.x,
                PosY = InitialPosition.y,
                PosZ = InitialPosition.z,
                InteractionRadiusMeters = InteractionRadiusMeters
            };
        }
    }
}
