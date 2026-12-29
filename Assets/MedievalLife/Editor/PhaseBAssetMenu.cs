using System.Collections.Generic;
using MedievalLife.Core.Content;
using MedievalLife.Core.NPC;
using MedievalLife.Core.Quests;
using MedievalLife.Unity.Config;
using UnityEditor;
using UnityEngine;

namespace MedievalLife.Editor
{
    public static class PhaseBAssetMenu
    {
        [MenuItem("Medieval Life/Buat Aset Starter Quest & NPC (Fase B)")]
        public static void CreateStarterPhaseBAssets()
        {
            EnsureFolder("Assets/MedievalLife", "Resources");
            EnsureFolder("Assets/MedievalLife/Resources", "Quests");
            EnsureFolder("Assets/MedievalLife/Resources", "NPC");
            EnsureFolder("Assets/MedievalLife/Resources", "Dialogues");

            List<QuestDefinition> quests = StarterContentCatalog.CreateDefaultQuests();
            for (int i = 0; i < quests.Count; i++)
            {
                QuestDefinition q = quests[i];
                string path = "Assets/MedievalLife/Resources/Quests/" + q.QuestId + ".asset";
                if (AssetDatabase.LoadAssetAtPath<QuestDefinitionSO>(path) != null) continue;

                QuestDefinitionSO asset = ScriptableObject.CreateInstance<QuestDefinitionSO>();
                asset.QuestId = q.QuestId;
                asset.TitleKey = q.TitleKey;
                asset.DescriptionKey = q.DescriptionKey;
                asset.Category = q.Category;
                asset.QuestGiverNpcId = q.QuestGiverNpcId;
                asset.ShareScope = q.ShareScope;
                asset.Repeatability = q.Repeatability;
                asset.CooldownSeconds = q.CooldownSeconds;
                asset.TimeLimitSeconds = q.TimeLimitSeconds;
                asset.Prerequisites = q.Prerequisites;
                asset.Objectives = q.Objectives;
                asset.Rewards = q.Rewards;
                AssetDatabase.CreateAsset(asset, path);
            }

            List<NpcDefinition> npcs = StarterContentCatalog.CreateDefaultNpcs();
            for (int i = 0; i < npcs.Count; i++)
            {
                NpcDefinition n = npcs[i];
                string path = "Assets/MedievalLife/Resources/NPC/" + n.NpcId + ".asset";
                if (AssetDatabase.LoadAssetAtPath<NpcDefinitionSO>(path) != null) continue;

                NpcDefinitionSO asset = ScriptableObject.CreateInstance<NpcDefinitionSO>();
                asset.NpcId = n.NpcId;
                asset.NameKey = n.NameKey;
                asset.TitleKey = n.TitleKey;
                asset.Type = n.Type;
                asset.FactionId = n.FactionId;
                asset.DefaultDialogueId = n.DefaultDialogueId;
                asset.OfferedQuestIds = n.OfferedQuestIds;
                asset.SupportedInteractions = n.SupportedInteractions;
                asset.Schedule = n.Schedule;
                asset.InitialPosition = new Vector3(n.PosX, n.PosY, n.PosZ);
                asset.InteractionRadiusMeters = n.InteractionRadiusMeters;
                AssetDatabase.CreateAsset(asset, path);
            }

            List<DialogueTree> dialogues = StarterContentCatalog.CreateDefaultDialogues();
            for (int i = 0; i < dialogues.Count; i++)
            {
                DialogueTree d = dialogues[i];
                string path = "Assets/MedievalLife/Resources/Dialogues/" + d.DialogueId + ".asset";
                if (AssetDatabase.LoadAssetAtPath<DialogueTreeSO>(path) != null) continue;

                DialogueTreeSO asset = ScriptableObject.CreateInstance<DialogueTreeSO>();
                asset.DialogueId = d.DialogueId;
                asset.StartNodeId = d.StartNodeId;
                asset.Nodes = d.Nodes;
                AssetDatabase.CreateAsset(asset, path);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Medieval Life] Aset starter Quest, NPC, dan Dialog Fase B berhasil dibuat.");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string full = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
