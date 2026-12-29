using System.Collections.Generic;
using MedievalLife.Core.Factions;
using UnityEngine;

namespace MedievalLife.Unity.Config
{
    [CreateAssetMenu(fileName = "FactionDefinition", menuName = "Medieval Life/Faksi/Definisi Faksi")]
    public sealed class FactionDefinitionSO : ScriptableObject
    {
        public string FactionId;
        public string NameKey;
        public string LoreKey;
        public FactionType Type = FactionType.HumanKingdom;
        public string EmblemTag;
        public Color PrimaryColor = Color.blue;
        public string SettlementNameKey;
        public Vector2 SettlementPositionXZ;
        public List<string> RepresentativeNpcIds = new List<string>();
        public List<string> AvailableQuestIds = new List<string>();

        public FactionDefinition ToCoreDefinition()
        {
            Color32 c = PrimaryColor;
            uint rgba = ((uint)c.r << 24) | ((uint)c.g << 16) | ((uint)c.b << 8) | c.a;
            return new FactionDefinition
            {
                FactionId = FactionId,
                NameKey = NameKey,
                LoreKey = LoreKey,
                Type = Type,
                EmblemTag = EmblemTag,
                PrimaryColorRgba = rgba,
                SettlementNameKey = SettlementNameKey,
                SettlementX = SettlementPositionXZ.x,
                SettlementZ = SettlementPositionXZ.y,
                RepresentativeNpcIds = new List<string>(RepresentativeNpcIds),
                AvailableQuestIds = new List<string>(AvailableQuestIds)
            };
        }
    }
}
