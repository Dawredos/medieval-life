using System;
using System.Collections.Generic;
using MedievalLife.Core.Networking;
using MedievalLife.Core.Quests;

namespace MedievalLife.Core.NPC
{
    public sealed class DialogueView
    {
        public string NpcId = string.Empty;
        public string SpeakerKey = string.Empty;
        public string TextKey = string.Empty;
        public List<DialogueChoice> AvailableChoices = new List<DialogueChoice>();
        public bool Ended;
        public string ActionMessageKey = string.Empty;
        public string[] ActionMessageArgs;
    }

    /// <summary>
    /// Server-authoritative NPC & branching Dialogue service optimized for Android 4 GB RAM.
    /// Uses low-frequency schedule ticks instead of per-frame AI updates.
    /// </summary>
    public sealed class NpcService
    {
        private readonly Dictionary<string, NpcDefinition> _npcs = new Dictionary<string, NpcDefinition>();
        private readonly Dictionary<string, NpcRuntimeState> _runtimeStates = new Dictionary<string, NpcRuntimeState>();
        private readonly Dictionary<string, DialogueTree> _dialogues = new Dictionary<string, DialogueTree>();
        private readonly Dictionary<ulong, ActiveDialogueSession> _sessions = new Dictionary<ulong, ActiveDialogueSession>();

        private readonly PhaseARuntime _phaseA;
        private readonly QuestService _quests;
        private readonly IClock _clock;

        public NpcService(PhaseARuntime phaseA, QuestService quests)
        {
            _phaseA = phaseA;
            _quests = quests;
            _clock = phaseA.Clock;
        }

        public void RegisterNpc(NpcDefinition definition)
        {
            if (definition == null || string.IsNullOrEmpty(definition.NpcId)) return;
            _npcs[definition.NpcId] = definition;
            _runtimeStates[definition.NpcId] = new NpcRuntimeState
            {
                NpcId = definition.NpcId,
                Activity = NpcActivityState.Idle,
                PosX = definition.PosX,
                PosY = definition.PosY,
                PosZ = definition.PosZ,
                LastUpdatedUnixSeconds = _clock.UnixSeconds
            };
        }

        public void RegisterDialogue(DialogueTree tree)
        {
            if (tree == null || string.IsNullOrEmpty(tree.DialogueId)) return;
            _dialogues[tree.DialogueId] = tree;
        }

        public NpcDefinition GetNpc(string npcId)
        {
            NpcDefinition def;
            return _npcs.TryGetValue(npcId, out def) ? def : null;
        }

        public NpcRuntimeState GetNpcState(string npcId)
        {
            NpcRuntimeState state;
            return _runtimeStates.TryGetValue(npcId, out state) ? state : null;
        }

        public List<NpcDefinition> GetAllNpcs()
        {
            return new List<NpcDefinition>(_npcs.Values);
        }

        /// <summary>
        /// Throttled schedule updater (call once every few game-minutes, NOT every frame)
        /// to keep CPU usage minimal on Android 4 GB RAM.
        /// </summary>
        public void UpdateNpcSchedules(int gameHourOfDay)
        {
            int hour = gameHourOfDay % 24;
            if (hour < 0) hour += 24;
            long now = _clock.UnixSeconds;

            foreach (NpcDefinition npc in _npcs.Values)
            {
                if (npc.Schedule == null || npc.Schedule.Count == 0) continue;

                NpcRuntimeState state = _runtimeStates[npc.NpcId];
                for (int i = 0; i < npc.Schedule.Count; i++)
                {
                    NpcScheduleSlot slot = npc.Schedule[i];
                    bool inRange = slot.StartHour <= slot.EndHour
                        ? (hour >= slot.StartHour && hour < slot.EndHour)
                        : (hour >= slot.StartHour || hour < slot.EndHour);

                    if (inRange)
                    {
                        state.Activity = slot.Activity;
                        state.PosX = slot.TargetX;
                        state.PosY = slot.TargetY;
                        state.PosZ = slot.TargetZ;
                        state.LastUpdatedUnixSeconds = now;
                        break;
                    }
                }
            }
        }

        public ServerResult<DialogueView> InteractWithNpc(ulong playerId, string npcId)
        {
            PlayerIdentity player = _phaseA.GetPlayer(playerId);
            if (player == null)
            {
                return ServerResult<DialogueView>.Fail(NetworkErrorCode.PlayerNotFound, "common.error.player_not_found");
            }

            NpcDefinition npc = GetNpc(npcId);
            if (npc == null)
            {
                return ServerResult<DialogueView>.Fail(NetworkErrorCode.NotFound, "npc.not_found");
            }

            NpcRuntimeState state = _runtimeStates[npcId];
            float dx = player.PosX - state.PosX;
            float dy = player.PosY - state.PosY;
            float dz = player.PosZ - state.PosZ;
            float distSq = dx * dx + dy * dy + dz * dz;
            float maxDist = npc.InteractionRadiusMeters > 0f ? npc.InteractionRadiusMeters : 5f;
            if (distSq > maxDist * maxDist)
            {
                return ServerResult<DialogueView>.Fail(NetworkErrorCode.Conflict, "npc.too_far");
            }

            // Trigger any InteractWithNpc quest objectives automatically on server
            _quests.RecordObjectiveProgress(playerId, QuestObjectiveType.InteractWithNpc, npcId, 1);

            DialogueTree tree;
            if (!_dialogues.TryGetValue(npc.DefaultDialogueId, out tree))
            {
                return ServerResult<DialogueView>.Fail(NetworkErrorCode.NotFound, "dialogue.not_found");
            }

            DialogueNode startNode = tree.FindNode(tree.StartNodeId);
            if (startNode == null)
            {
                return ServerResult<DialogueView>.Fail(NetworkErrorCode.NotFound, "dialogue.not_found");
            }

            _sessions[playerId] = new ActiveDialogueSession
            {
                PlayerId = playerId,
                NpcId = npcId,
                DialogueId = tree.DialogueId,
                CurrentNodeId = startNode.NodeId,
                StartedAtUnixSeconds = _clock.UnixSeconds
            };

            DialogueView view = BuildNodeView(playerId, npcId, startNode);
            return ServerResult<DialogueView>.Ok(view);
        }

        public ServerResult<DialogueView> ChooseDialogueOption(ulong playerId, string choiceId)
        {
            ActiveDialogueSession session;
            if (!_sessions.TryGetValue(playerId, out session))
            {
                return ServerResult<DialogueView>.Fail(NetworkErrorCode.NotFound, "dialogue.session_not_found");
            }

            DialogueTree tree;
            if (!_dialogues.TryGetValue(session.DialogueId, out tree))
            {
                _sessions.Remove(playerId);
                return ServerResult<DialogueView>.Fail(NetworkErrorCode.NotFound, "dialogue.not_found");
            }

            DialogueNode currentNode = tree.FindNode(session.CurrentNodeId);
            if (currentNode == null)
            {
                _sessions.Remove(playerId);
                return ServerResult<DialogueView>.Fail(NetworkErrorCode.NotFound, "dialogue.not_found");
            }

            DialogueChoice selected = null;
            for (int i = 0; i < currentNode.Choices.Count; i++)
            {
                if (currentNode.Choices[i].ChoiceId == choiceId)
                {
                    selected = currentNode.Choices[i];
                    break;
                }
            }

            if (selected == null || !EvaluateCondition(playerId, selected.Condition))
            {
                return ServerResult<DialogueView>.Fail(NetworkErrorCode.Unauthorized, "dialogue.choice_invalid");
            }

            string actionKey = string.Empty;
            string[] actionArgs = null;

            if (!string.IsNullOrEmpty(selected.OfferQuestId))
            {
                ServerResult<QuestInstance> qRes = _quests.AcceptQuest(playerId, selected.OfferQuestId);
                actionKey = qRes.MessageKey;
                actionArgs = qRes.MessageArgs;
            }
            else if (!string.IsNullOrEmpty(selected.ClaimQuestId))
            {
                ServerResult<QuestRewardReceipt> rRes = _quests.ClaimRewards(playerId, selected.ClaimQuestId);
                actionKey = rRes.MessageKey;
                actionArgs = rRes.MessageArgs;
            }
            else if (selected.OpenTrade)
            {
                actionKey = "npc.trade.coming_soon";
            }

            if (string.IsNullOrEmpty(selected.NextNodeId))
            {
                _sessions.Remove(playerId);
                DialogueView endView = new DialogueView
                {
                    NpcId = session.NpcId,
                    Ended = true,
                    ActionMessageKey = string.IsNullOrEmpty(actionKey) ? "dialogue.ended" : actionKey,
                    ActionMessageArgs = actionArgs
                };
                return ServerResult<DialogueView>.Ok(endView, endView.ActionMessageKey, endView.ActionMessageArgs);
            }

            DialogueNode nextNode = tree.FindNode(selected.NextNodeId);
            if (nextNode == null)
            {
                _sessions.Remove(playerId);
                return ServerResult<DialogueView>.Ok(new DialogueView { NpcId = session.NpcId, Ended = true }, "dialogue.ended");
            }

            session.CurrentNodeId = nextNode.NodeId;
            DialogueView nextView = BuildNodeView(playerId, session.NpcId, nextNode);
            nextView.ActionMessageKey = actionKey;
            nextView.ActionMessageArgs = actionArgs;
            return ServerResult<DialogueView>.Ok(nextView, string.IsNullOrEmpty(actionKey) ? "common.ok" : actionKey, actionArgs);
        }

        public void CloseDialogue(ulong playerId)
        {
            _sessions.Remove(playerId);
        }

        private DialogueView BuildNodeView(ulong playerId, string npcId, DialogueNode node)
        {
            DialogueView view = new DialogueView
            {
                NpcId = npcId,
                SpeakerKey = node.SpeakerKey,
                TextKey = node.TextKey
            };

            for (int i = 0; i < node.Choices.Count; i++)
            {
                DialogueChoice c = node.Choices[i];
                if (EvaluateCondition(playerId, c.Condition))
                {
                    view.AvailableChoices.Add(c);
                }
            }

            return view;
        }

        private bool EvaluateCondition(ulong playerId, DialogueCondition condition)
        {
            if (condition == null) return true;

            PlayerProgressionRecord prog = _quests.GetOrCreateProgression(playerId);
            if (condition.MinReputation != int.MinValue && prog.Reputation < condition.MinReputation)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(condition.RequiredCompletedQuestId) &&
                !prog.CompletedQuestTimestamps.ContainsKey(condition.RequiredCompletedQuestId))
            {
                return false;
            }

            if (!string.IsNullOrEmpty(condition.RequiredActiveQuestId) &&
                !_quests.HasActiveQuest(playerId, condition.RequiredActiveQuestId))
            {
                return false;
            }

            if (condition.RequireAlliance && _phaseA.Alliances.GetAllianceOfPlayer(playerId) == null)
            {
                return false;
            }

            return true;
        }
    }
}
