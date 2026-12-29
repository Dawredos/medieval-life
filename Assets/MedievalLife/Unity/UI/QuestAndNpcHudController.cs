using System.Collections.Generic;
using System.Text;
using MedievalLife.Core;
using MedievalLife.Core.NPC;
using MedievalLife.Core.Quests;
using MedievalLife.Unity.Networking;
using UnityEngine;
using UnityEngine.UI;

namespace MedievalLife.Unity.UI
{
    /// <summary>
    /// Functional UI controller for Quest Journal, progress tracking, rewards, and NPC branching dialogue.
    /// Defaults strictly to Bahasa Indonesia localization keys.
    /// </summary>
    public sealed class QuestAndNpcHudController : MonoBehaviour
    {
        [Header("Identitas Pemain Lokal")]
        [SerializeField] private ulong _localPlayerId;

        [Header("Panel Quest")]
        [SerializeField] private Text _questListText;
        [SerializeField] private Text _progressionSummaryText;
        [SerializeField] private Text _feedbackText;

        [Header("Panel Dialog NPC")]
        [SerializeField] private Text _npcSpeakerText;
        [SerializeField] private Text _npcBodyText;
        [SerializeField] private Text _npcChoicesText;

        private readonly StringBuilder _sb = new StringBuilder(512);
        private DialogueView _currentDialogue;

        private PhaseBRuntime PhaseB => MedievalLifeNetworkBootstrap.Instance?.PhaseB;
        private PhaseARuntime PhaseA => MedievalLifeNetworkBootstrap.Instance?.Runtime;

        public void SetLocalPlayer(ulong playerId)
        {
            _localPlayerId = playerId;
            RefreshQuestPanel();
        }

        public void RefreshQuestPanel()
        {
            if (PhaseB == null || PhaseA == null) return;

            if (_progressionSummaryText != null)
            {
                PlayerProgressionRecord prog = PhaseB.Quests.GetOrCreateProgression(_localPlayerId);
                _progressionSummaryText.text =
                    "Lv " + prog.Level + " | XP: " + prog.Experience +
                    " | Koin: " + prog.Currency +
                    " | Reputasi: " + prog.Reputation;
            }

            if (_questListText == null) return;
            List<QuestInstance> active = PhaseB.Quests.GetActiveQuestsForPlayer(_localPlayerId);
            _sb.Length = 0;
            _sb.Append("Quest Aktif (").Append(active.Count).AppendLine("):");

            for (int i = 0; i < active.Count; i++)
            {
                QuestInstance inst = active[i];
                QuestDefinition def = PhaseB.Quests.GetDefinition(inst.QuestId);
                if (def == null) continue;

                string title = PhaseA.Localization.Get(def.TitleKey);
                string stateText = PhaseA.Localization.Get(GetStateKey(inst.State));
                _sb.Append("- ").Append(title).Append(" [").Append(stateText).AppendLine("]");

                for (int o = 0; o < def.Objectives.Count; o++)
                {
                    QuestObjectiveDefinition obj = def.Objectives[o];
                    QuestObjectiveProgress p = inst.FindProgress(obj.ObjectiveId);
                    int curr = p != null ? p.CurrentAmount : 0;
                    _sb.Append("   • ").Append(PhaseA.Localization.Get(obj.DescriptionKey))
                       .Append(" (").Append(curr).Append("/").Append(obj.RequiredAmount).AppendLine(")");
                }
            }

            _questListText.text = _sb.ToString();
        }

        public void OnClickAcceptQuest(string questId)
        {
            if (PhaseB == null || PhaseA == null) return;
            var res = PhaseB.Quests.AcceptQuest(_localPlayerId, questId);
            ShowFeedback(PhaseA.Localize(res));
            RefreshQuestPanel();
        }

        public void OnClickAbandonQuest(string questId)
        {
            if (PhaseB == null || PhaseA == null) return;
            var res = PhaseB.Quests.AbandonQuest(_localPlayerId, questId);
            ShowFeedback(PhaseA.Localize(res));
            RefreshQuestPanel();
        }

        public void OnClickClaimReward(string questId)
        {
            if (PhaseB == null || PhaseA == null) return;
            var res = PhaseB.Quests.ClaimRewards(_localPlayerId, questId);
            ShowFeedback(PhaseA.Localize(res));
            RefreshQuestPanel();
        }

        public void OnClickInteractNpc(string npcId)
        {
            if (PhaseB == null || PhaseA == null) return;
            var res = PhaseB.Npcs.InteractWithNpc(_localPlayerId, npcId);
            if (!res.Success)
            {
                ShowFeedback(PhaseA.Localize(res));
                return;
            }

            _currentDialogue = res.Value;
            RenderDialogue();
            RefreshQuestPanel();
        }

        public void OnClickDialogueChoice(int choiceIndex)
        {
            if (PhaseB == null || PhaseA == null || _currentDialogue == null) return;
            if (choiceIndex < 0 || choiceIndex >= _currentDialogue.AvailableChoices.Count) return;

            string choiceId = _currentDialogue.AvailableChoices[choiceIndex].ChoiceId;
            var res = PhaseB.Npcs.ChooseDialogueOption(_localPlayerId, choiceId);
            if (!res.Success)
            {
                ShowFeedback(PhaseA.Localize(res));
                return;
            }

            _currentDialogue = res.Value;
            if (!string.IsNullOrEmpty(_currentDialogue.ActionMessageKey))
            {
                ShowFeedback(PhaseA.Localization.Format(_currentDialogue.ActionMessageKey, _currentDialogue.ActionMessageArgs));
            }

            RenderDialogue();
            RefreshQuestPanel();
        }

        public void OnClickCloseDialogue()
        {
            if (PhaseB != null) PhaseB.Npcs.CloseDialogue(_localPlayerId);
            _currentDialogue = null;
            if (_npcBodyText != null) _npcBodyText.text = string.Empty;
            if (_npcChoicesText != null) _npcChoicesText.text = string.Empty;
        }

        private void RenderDialogue()
        {
            if (_currentDialogue == null || _currentDialogue.Ended)
            {
                OnClickCloseDialogue();
                return;
            }

            if (_npcSpeakerText != null)
            {
                _npcSpeakerText.text = PhaseA.Localization.Get(_currentDialogue.SpeakerKey);
            }

            if (_npcBodyText != null)
            {
                _npcBodyText.text = PhaseA.Localization.Get(_currentDialogue.TextKey);
            }

            if (_npcChoicesText != null)
            {
                _sb.Length = 0;
                for (int i = 0; i < _currentDialogue.AvailableChoices.Count; i++)
                {
                    _sb.Append(i + 1).Append(". ")
                       .AppendLine(PhaseA.Localization.Get(_currentDialogue.AvailableChoices[i].TextKey));
                }

                _npcChoicesText.text = _sb.ToString();
            }
        }

        private static string GetStateKey(QuestState state)
        {
            switch (state)
            {
                case QuestState.Available: return "quest.state.available";
                case QuestState.Accepted: return "quest.state.accepted";
                case QuestState.InProgress: return "quest.state.in_progress";
                case QuestState.Completed: return "quest.state.completed";
                case QuestState.Failed: return "quest.state.failed";
                default: return "quest.state.abandoned";
            }
        }

        private void ShowFeedback(string message)
        {
            if (_feedbackText != null) _feedbackText.text = message;
        }
    }
}
