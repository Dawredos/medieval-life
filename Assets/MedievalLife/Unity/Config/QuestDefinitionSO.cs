using System.Collections.Generic;
using MedievalLife.Core.Extensions;
using MedievalLife.Core.Quests;
using UnityEngine;

namespace MedievalLife.Unity.Config
{
    [CreateAssetMenu(fileName = "QuestDefinition", menuName = "Medieval Life/Quest/Definisi Quest")]
    public sealed class QuestDefinitionSO : ScriptableObject
    {
        public string QuestId;
        public string TitleKey;
        public string DescriptionKey;
        public QuestCategory Category = QuestCategory.Side;
        public string QuestGiverNpcId;
        public QuestShareScope ShareScope = QuestShareScope.Individual;
        public QuestRepeatability Repeatability = QuestRepeatability.Once;
        public int CooldownSeconds;
        public int TimeLimitSeconds;
        public QuestPrerequisites Prerequisites = new QuestPrerequisites();
        public List<QuestObjectiveDefinition> Objectives = new List<QuestObjectiveDefinition>();
        public List<QuestRewardDefinition> Rewards = new List<QuestRewardDefinition>();

        public QuestDefinition ToCoreDefinition()
        {
            return new QuestDefinition
            {
                QuestId = QuestId,
                TitleKey = TitleKey,
                DescriptionKey = DescriptionKey,
                Category = Category,
                QuestGiverNpcId = QuestGiverNpcId,
                ShareScope = ShareScope,
                Repeatability = Repeatability,
                CooldownSeconds = CooldownSeconds,
                TimeLimitSeconds = TimeLimitSeconds,
                Prerequisites = Prerequisites ?? new QuestPrerequisites(),
                Objectives = new List<QuestObjectiveDefinition>(Objectives),
                Rewards = new List<QuestRewardDefinition>(Rewards)
            };
        }
    }
}
