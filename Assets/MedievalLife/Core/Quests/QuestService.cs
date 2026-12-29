using System;
using System.Collections.Generic;
using MedievalLife.Core.Alliances;
using MedievalLife.Core.Extensions;
using MedievalLife.Core.Localization;
using MedievalLife.Core.Networking;
using MedievalLife.Core.Social.Parties;

namespace MedievalLife.Core.Quests
{
    /// <summary>
    /// Server-authoritative, data-driven Quest Engine supporting:
    /// - All 6 categories (Main, Side, Survival, Alliance, War, Exploration)
    /// - All 10 objective types & sequential dependencies
    /// - Optional time limits & repeatability cooldowns
    /// - Individual, Party, and Alliance shared progression scopes
    /// - Anti-duplication reward validation and authorized-group checks
    /// </summary>
    public sealed class QuestService : IQuestProgressHook
    {
        private readonly Dictionary<string, QuestDefinition> _catalog = new Dictionary<string, QuestDefinition>();
        private readonly Dictionary<string, QuestInstance> _activeInstances = new Dictionary<string, QuestInstance>();
        private readonly Dictionary<ulong, PlayerProgressionRecord> _progression = new Dictionary<ulong, PlayerProgressionRecord>();

        private readonly PhaseARuntime _phaseA;
        private readonly INetworkTransport _transport;
        private readonly ILocalizationService _localization;
        private readonly IClock _clock;
        private ulong _nextInstanceSeq = 1;
        private ulong _nextReceiptSeq = 1;

        public QuestService(PhaseARuntime phaseA)
        {
            _phaseA = phaseA;
            _transport = phaseA.Transport;
            _localization = phaseA.Localization;
            _clock = phaseA.Clock;
        }

        public void RegisterQuest(QuestDefinition definition)
        {
            if (definition == null || string.IsNullOrEmpty(definition.QuestId))
            {
                return;
            }

            _catalog[definition.QuestId] = definition;
        }

        public void RegisterQuests(IEnumerable<QuestDefinition> definitions)
        {
            if (definitions == null) return;
            foreach (QuestDefinition def in definitions)
            {
                RegisterQuest(def);
            }
        }

        public QuestDefinition GetDefinition(string questId)
        {
            if (string.IsNullOrEmpty(questId)) return null;
            QuestDefinition def;
            return _catalog.TryGetValue(questId, out def) ? def : null;
        }

        public List<QuestDefinition> GetAllDefinitions()
        {
            return new List<QuestDefinition>(_catalog.Values);
        }

        public PlayerProgressionRecord GetOrCreateProgression(ulong playerId)
        {
            PlayerProgressionRecord rec;
            if (!_progression.TryGetValue(playerId, out rec))
            {
                rec = new PlayerProgressionRecord { PlayerId = playerId, Level = 1 };
                _progression[playerId] = rec;
            }

            return rec;
        }

        public bool HasCompletedQuest(ulong playerId, string questId)
        {
            PlayerProgressionRecord rec = GetOrCreateProgression(playerId);
            return rec.CompletedQuestTimestamps.ContainsKey(questId);
        }

        public bool HasActiveQuest(ulong playerId, string questId)
        {
            return FindActiveInstanceForPlayer(playerId, questId) != null;
        }

        public List<QuestDefinition> GetAvailableQuestsForPlayer(ulong playerId, string npcIdFilter)
        {
            List<QuestDefinition> list = new List<QuestDefinition>();
            foreach (QuestDefinition def in _catalog.Values)
            {
                if (!string.IsNullOrEmpty(npcIdFilter) && def.QuestGiverNpcId != npcIdFilter)
                {
                    continue;
                }

                ServerResult check = CanAcceptQuest(playerId, def);
                if (check.Success)
                {
                    list.Add(def);
                }
            }

            return list;
        }

        public List<QuestInstance> GetActiveQuestsForPlayer(ulong playerId)
        {
            PruneAndExpireTimedQuests();
            List<QuestInstance> list = new List<QuestInstance>();
            foreach (QuestInstance inst in _activeInstances.Values)
            {
                if (inst.State == QuestState.Abandoned || inst.State == QuestState.Failed)
                {
                    continue;
                }

                if (inst.State == QuestState.Completed && inst.RewardsClaimed)
                {
                    continue;
                }

                if (IsPlayerAuthorized(inst, playerId))
                {
                    list.Add(inst);
                }
            }

            return list;
        }

        public ServerResult<QuestInstance> AcceptQuest(ulong playerId, string questId)
        {
            PruneAndExpireTimedQuests();

            if (_phaseA.GetPlayer(playerId) == null)
            {
                return ServerResult<QuestInstance>.Fail(NetworkErrorCode.PlayerNotFound, "common.error.player_not_found");
            }

            QuestDefinition def = GetDefinition(questId);
            if (def == null)
            {
                return ServerResult<QuestInstance>.Fail(NetworkErrorCode.NotFound, "quest.not_found");
            }

            ServerResult check = CanAcceptQuest(playerId, def);
            if (!check.Success)
            {
                return ServerResult<QuestInstance>.Fail(check.ErrorCode, check.MessageKey, check.MessageArgs);
            }

            long now = _clock.UnixSeconds;
            ulong scopeId = 0;
            List<ulong> participants = new List<ulong>();

            if (def.ShareScope == QuestShareScope.Party)
            {
                Party party = _phaseA.Parties.GetPartyOfPlayer(playerId);
                if (party != null)
                {
                    scopeId = party.PartyId;
                    ulong[] ids = party.GetMemberIds();
                    for (int i = 0; i < ids.Length; i++) participants.Add(ids[i]);
                }
                else
                {
                    participants.Add(playerId);
                }
            }
            else if (def.ShareScope == QuestShareScope.Alliance)
            {
                Alliance alliance = _phaseA.Alliances.GetAllianceOfPlayer(playerId);
                if (alliance != null)
                {
                    scopeId = alliance.AllianceId;
                    ulong[] ids = alliance.GetMemberIds();
                    for (int i = 0; i < ids.Length; i++) participants.Add(ids[i]);
                }
                else
                {
                    participants.Add(playerId);
                }
            }
            else
            {
                participants.Add(playerId);
            }

            string instanceId = "qi_" + (_nextInstanceSeq++) + "_" + questId;
            QuestInstance instance = new QuestInstance
            {
                InstanceId = instanceId,
                QuestId = def.QuestId,
                OwnerPlayerId = playerId,
                ShareScope = def.ShareScope,
                ScopeId = scopeId,
                State = QuestState.Accepted,
                AcceptedAtUnixSeconds = now,
                ExpiresAtUnixSeconds = def.TimeLimitSeconds > 0 ? now + def.TimeLimitSeconds : 0,
                AuthorizedParticipantIds = participants
            };

            for (int i = 0; i < def.Objectives.Count; i++)
            {
                instance.ObjectiveProgress.Add(new QuestObjectiveProgress
                {
                    ObjectiveId = def.Objectives[i].ObjectiveId,
                    CurrentAmount = 0,
                    IsCompleted = false
                });
            }

            _activeInstances[instanceId] = instance;

            string title = _localization.Get(def.TitleKey);
            _transport.BroadcastToPlayers(participants.ToArray(), new NetworkEnvelope
            {
                EventKind = NetworkEventKind.QuestUpdated,
                PayloadKey = "quest.accepted",
                PayloadArgs = new[] { title },
                ServerUnixSeconds = now
            });

            return ServerResult<QuestInstance>.Ok(instance, "quest.accepted", title);
        }

        public ServerResult AbandonQuest(ulong playerId, string questId)
        {
            QuestInstance inst = FindActiveInstanceForPlayer(playerId, questId);
            if (inst == null)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "quest.not_found");
            }

            if (inst.ShareScope != QuestShareScope.Individual && inst.OwnerPlayerId != playerId)
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            inst.State = QuestState.Abandoned;
            _activeInstances.Remove(inst.InstanceId);

            QuestDefinition def = GetDefinition(questId);
            string title = def != null ? _localization.Get(def.TitleKey) : questId;
            return ServerResult.Ok("quest.abandoned", title);
        }

        /// <summary>
        /// Server-side progress notification entry point implementing IQuestProgressHook.
        /// Validates sequential dependencies and updates Individual, Party, or Alliance quests cleanly.
        /// </summary>
        public void NotifyObjectiveEvent(ulong playerId, string objectiveType, string targetId, int amount, QuestShareScope scope)
        {
            if (string.IsNullOrEmpty(objectiveType) || amount <= 0)
            {
                return;
            }

            QuestObjectiveType parsedType;
            if (!Enum.TryParse(objectiveType, true, out parsedType))
            {
                return;
            }

            RecordObjectiveProgress(playerId, parsedType, targetId, amount);
        }

        public int RecordObjectiveProgress(ulong playerId, QuestObjectiveType type, string targetId, int amount)
        {
            PruneAndExpireTimedQuests();
            if (amount <= 0) return 0;

            int updatedCount = 0;
            long now = _clock.UnixSeconds;

            foreach (QuestInstance inst in _activeInstances.Values)
            {
                if (inst.State != QuestState.Accepted && inst.State != QuestState.InProgress)
                {
                    continue;
                }

                if (!IsPlayerAuthorizedForProgress(inst, playerId))
                {
                    continue;
                }

                QuestDefinition def = GetDefinition(inst.QuestId);
                if (def == null) continue;

                bool anyChanged = false;
                for (int i = 0; i < def.Objectives.Count; i++)
                {
                    QuestObjectiveDefinition objDef = def.Objectives[i];
                    if (objDef.Type != type) continue;
                    if (!string.IsNullOrEmpty(objDef.TargetId) &&
                        !string.Equals(objDef.TargetId, targetId, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    QuestObjectiveProgress prog = inst.FindProgress(objDef.ObjectiveId);
                    if (prog == null || prog.IsCompleted) continue;

                    // Enforce sequential objective dependency
                    if (!string.IsNullOrEmpty(objDef.DependsOnObjectiveId))
                    {
                        QuestObjectiveProgress depProg = inst.FindProgress(objDef.DependsOnObjectiveId);
                        if (depProg == null || !depProg.IsCompleted)
                        {
                            continue;
                        }
                    }

                    prog.CurrentAmount += amount;
                    if (prog.CurrentAmount >= objDef.RequiredAmount)
                    {
                        prog.CurrentAmount = objDef.RequiredAmount;
                        prog.IsCompleted = true;
                    }

                    anyChanged = true;
                }

                if (!anyChanged) continue;

                updatedCount++;
                if (inst.State == QuestState.Accepted)
                {
                    inst.State = QuestState.InProgress;
                }

                string title = _localization.Get(def.TitleKey);
                if (AreRequiredObjectivesComplete(def, inst))
                {
                    inst.State = QuestState.Completed;
                    inst.CompletedAtUnixSeconds = now;
                    _transport.BroadcastToPlayers(inst.AuthorizedParticipantIds.ToArray(), new NetworkEnvelope
                    {
                        EventKind = NetworkEventKind.QuestCompleted,
                        PayloadKey = "quest.completed",
                        PayloadArgs = new[] { title },
                        ServerUnixSeconds = now
                    });
                }
                else
                {
                    _transport.BroadcastToPlayers(inst.AuthorizedParticipantIds.ToArray(), new NetworkEnvelope
                    {
                        EventKind = NetworkEventKind.QuestUpdated,
                        PayloadKey = "quest.progressed",
                        PayloadArgs = new[] { title },
                        ServerUnixSeconds = now
                    });
                }
            }

            return updatedCount;
        }

        public ServerResult<QuestRewardReceipt> ClaimRewards(ulong playerId, string questId)
        {
            PruneAndExpireTimedQuests();

            QuestInstance inst = FindCompletedUnclaimedInstanceForPlayer(playerId, questId);
            if (inst == null)
            {
                QuestInstance active = FindActiveInstanceForPlayer(playerId, questId);
                if (active != null && active.State != QuestState.Completed)
                {
                    return ServerResult<QuestRewardReceipt>.Fail(NetworkErrorCode.Conflict, "quest.reward.not_ready");
                }

                return ServerResult<QuestRewardReceipt>.Fail(NetworkErrorCode.NotFound, "quest.not_found");
            }

            if (!IsPlayerAuthorized(inst, playerId))
            {
                return ServerResult<QuestRewardReceipt>.Fail(NetworkErrorCode.Unauthorized, "quest.reward.unauthorized");
            }

            PlayerProgressionRecord wallet = GetOrCreateProgression(playerId);
            if (wallet.ClaimedInstanceIds.Contains(inst.InstanceId))
            {
                return ServerResult<QuestRewardReceipt>.Fail(NetworkErrorCode.AlreadyExists, "quest.reward.already_claimed");
            }

            // Re-verify scope membership so removed members cannot exploit restricted Alliance/Party rewards
            if (inst.ShareScope == QuestShareScope.Alliance)
            {
                Alliance currentAlliance = _phaseA.Alliances.GetAllianceOfPlayer(playerId);
                if (currentAlliance == null || currentAlliance.AllianceId != inst.ScopeId)
                {
                    return ServerResult<QuestRewardReceipt>.Fail(NetworkErrorCode.Unauthorized, "quest.reward.unauthorized");
                }
            }
            else if (inst.ShareScope == QuestShareScope.Party)
            {
                Party currentParty = _phaseA.Parties.GetPartyOfPlayer(playerId);
                if (currentParty == null || currentParty.PartyId != inst.ScopeId)
                {
                    return ServerResult<QuestRewardReceipt>.Fail(NetworkErrorCode.Unauthorized, "quest.reward.unauthorized");
                }
            }

            QuestDefinition def = GetDefinition(inst.QuestId);
            if (def == null)
            {
                return ServerResult<QuestRewardReceipt>.Fail(NetworkErrorCode.NotFound, "quest.not_found");
            }

            long now = _clock.UnixSeconds;
            QuestRewardReceipt receipt = new QuestRewardReceipt
            {
                ReceiptId = "rcpt_" + (_nextReceiptSeq++),
                QuestId = def.QuestId,
                InstanceId = inst.InstanceId,
                PlayerId = playerId,
                ClaimedAtUnixSeconds = now
            };

            // Atomic server-side grant & anti-duplication mark
            wallet.ClaimedInstanceIds.Add(inst.InstanceId);
            wallet.CompletedQuestTimestamps[def.QuestId] = now;

            for (int i = 0; i < def.Rewards.Count; i++)
            {
                QuestRewardDefinition r = def.Rewards[i];
                ApplyReward(playerId, wallet, r);
                receipt.GrantedRewards.Add(new QuestRewardDefinition
                {
                    Type = r.Type,
                    RewardId = r.RewardId,
                    Amount = r.Amount
                });
            }

            // Individual quest is immediately fully claimed; shared quests stay open until all authorized members claim
            if (inst.ShareScope == QuestShareScope.Individual || AllAuthorizedPlayersClaimed(inst))
            {
                inst.RewardsClaimed = true;
                _activeInstances.Remove(inst.InstanceId);
            }

            string title = _localization.Get(def.TitleKey);
            _transport.SendToClient(playerId, new NetworkEnvelope
            {
                EventKind = NetworkEventKind.QuestRewardClaimed,
                TargetPlayerId = playerId,
                PayloadKey = "quest.reward.claimed",
                PayloadArgs = new[] { title },
                ServerUnixSeconds = now
            });

            return ServerResult<QuestRewardReceipt>.Ok(receipt, "quest.reward.claimed", title);
        }

        public List<QuestInstance> ExportActiveInstances()
        {
            return new List<QuestInstance>(_activeInstances.Values);
        }

        public List<PlayerProgressionSnapshot> ExportProgressionSnapshots()
        {
            List<PlayerProgressionSnapshot> list = new List<PlayerProgressionSnapshot>();
            foreach (PlayerProgressionRecord rec in _progression.Values)
            {
                PlayerProgressionSnapshot snap = new PlayerProgressionSnapshot
                {
                    PlayerId = rec.PlayerId,
                    Experience = rec.Experience,
                    Level = rec.Level,
                    Currency = rec.Currency,
                    Reputation = rec.Reputation,
                    UnlockedCosmetics = new List<string>(rec.UnlockedCosmetics),
                    ClaimedInstanceIds = new List<string>(rec.ClaimedInstanceIds)
                };

                foreach (KeyValuePair<string, int> kv in rec.Items)
                {
                    snap.Items.Add(new StringIntPair { Key = kv.Key, Value = kv.Value });
                }

                foreach (KeyValuePair<string, long> kv in rec.CompletedQuestTimestamps)
                {
                    snap.CompletedQuests.Add(new StringLongPair { Key = kv.Key, Value = kv.Value });
                }

                list.Add(snap);
            }

            return list;
        }

        public void ImportState(
            List<QuestInstance> activeInstances,
            List<PlayerProgressionSnapshot> progressionSnapshots,
            ulong nextInstanceSeq,
            ulong nextReceiptSeq)
        {
            _activeInstances.Clear();
            _progression.Clear();
            _nextInstanceSeq = nextInstanceSeq > 0 ? nextInstanceSeq : 1;
            _nextReceiptSeq = nextReceiptSeq > 0 ? nextReceiptSeq : 1;

            if (activeInstances != null)
            {
                for (int i = 0; i < activeInstances.Count; i++)
                {
                    QuestInstance inst = activeInstances[i];
                    if (inst != null && !string.IsNullOrEmpty(inst.InstanceId))
                    {
                        _activeInstances[inst.InstanceId] = inst;
                    }
                }
            }

            if (progressionSnapshots != null)
            {
                for (int i = 0; i < progressionSnapshots.Count; i++)
                {
                    PlayerProgressionSnapshot snap = progressionSnapshots[i];
                    if (snap == null) continue;

                    PlayerProgressionRecord rec = new PlayerProgressionRecord
                    {
                        PlayerId = snap.PlayerId,
                        Experience = snap.Experience,
                        Level = snap.Level > 0 ? snap.Level : 1,
                        Currency = snap.Currency,
                        Reputation = snap.Reputation,
                        UnlockedCosmetics = snap.UnlockedCosmetics != null ? new List<string>(snap.UnlockedCosmetics) : new List<string>(),
                        ClaimedInstanceIds = snap.ClaimedInstanceIds != null ? new HashSet<string>(snap.ClaimedInstanceIds) : new HashSet<string>()
                    };

                    if (snap.Items != null)
                    {
                        for (int j = 0; j < snap.Items.Count; j++)
                        {
                            rec.Items[snap.Items[j].Key] = snap.Items[j].Value;
                        }
                    }

                    if (snap.CompletedQuests != null)
                    {
                        for (int j = 0; j < snap.CompletedQuests.Count; j++)
                        {
                            rec.CompletedQuestTimestamps[snap.CompletedQuests[j].Key] = snap.CompletedQuests[j].Value;
                        }
                    }

                    _progression[rec.PlayerId] = rec;
                }
            }
        }

        public ulong NextInstanceSeq { get { return _nextInstanceSeq; } }
        public ulong NextReceiptSeq { get { return _nextReceiptSeq; } }

        private ServerResult CanAcceptQuest(ulong playerId, QuestDefinition def)
        {
            if (FindActiveInstanceForPlayer(playerId, def.QuestId) != null)
            {
                return ServerResult.Fail(NetworkErrorCode.AlreadyExists, "quest.already_active");
            }

            PlayerProgressionRecord prog = GetOrCreateProgression(playerId);
            long lastDone;
            if (prog.CompletedQuestTimestamps.TryGetValue(def.QuestId, out lastDone))
            {
                if (def.Repeatability == QuestRepeatability.Once)
                {
                    return ServerResult.Fail(NetworkErrorCode.Conflict, "quest.already_completed");
                }

                if (def.Repeatability == QuestRepeatability.RepeatableWithCooldown &&
                    def.CooldownSeconds > 0 &&
                    _clock.UnixSeconds - lastDone < def.CooldownSeconds)
                {
                    return ServerResult.Fail(NetworkErrorCode.RateLimited, "quest.on_cooldown");
                }
            }

            QuestPrerequisites pre = def.Prerequisites;
            if (pre != null)
            {
                if (prog.Reputation < pre.MinReputation)
                {
                    return ServerResult.Fail(NetworkErrorCode.Unauthorized, "quest.prerequisites_not_met");
                }

                if (pre.RequireAlliance && _phaseA.Alliances.GetAllianceOfPlayer(playerId) == null)
                {
                    return ServerResult.Fail(NetworkErrorCode.Unauthorized, "quest.requires_alliance");
                }

                if (pre.RequireParty && _phaseA.Parties.GetPartyOfPlayer(playerId) == null)
                {
                    return ServerResult.Fail(NetworkErrorCode.Unauthorized, "quest.requires_party");
                }

                for (int i = 0; i < pre.CompletedQuestIds.Count; i++)
                {
                    if (!prog.CompletedQuestTimestamps.ContainsKey(pre.CompletedQuestIds[i]))
                    {
                        return ServerResult.Fail(NetworkErrorCode.Unauthorized, "quest.prerequisites_not_met");
                    }
                }
            }

            return ServerResult.Ok();
        }

        private void ApplyReward(ulong playerId, PlayerProgressionRecord wallet, QuestRewardDefinition reward)
        {
            if (reward == null || reward.Amount <= 0) return;

            switch (reward.Type)
            {
                case QuestRewardType.Experience:
                    wallet.Experience += reward.Amount;
                    wallet.Level = wallet.CalculateLevelFromXp();
                    break;
                case QuestRewardType.Currency:
                    wallet.Currency += reward.Amount;
                    break;
                case QuestRewardType.Reputation:
                    wallet.Reputation += reward.Amount;
                    PlayerIdentity identity = _phaseA.GetPlayer(playerId);
                    if (identity != null) identity.Reputation += reward.Amount;
                    break;
                case QuestRewardType.Resource:
                case QuestRewardType.CraftingMaterial:
                case QuestRewardType.Equipment:
                    wallet.AddItem(reward.RewardId, reward.Amount);
                    break;
                case QuestRewardType.CosmeticItem:
                    if (!string.IsNullOrEmpty(reward.RewardId) && !wallet.UnlockedCosmetics.Contains(reward.RewardId))
                    {
                        wallet.UnlockedCosmetics.Add(reward.RewardId);
                    }
                    break;
                case QuestRewardType.AllianceContribution:
                    Alliance alliance = _phaseA.Alliances.GetAllianceOfPlayer(playerId);
                    if (alliance != null)
                    {
                        AllianceMember member = alliance.FindMember(playerId);
                        if (member != null) member.ContributionPoints += reward.Amount;
                    }
                    break;
            }
        }

        private bool IsPlayerAuthorized(QuestInstance inst, ulong playerId)
        {
            return inst.AuthorizedParticipantIds.Contains(playerId);
        }

        private bool IsPlayerAuthorizedForProgress(QuestInstance inst, ulong playerId)
        {
            if (inst.ShareScope == QuestShareScope.Individual)
            {
                return inst.OwnerPlayerId == playerId;
            }

            if (inst.ShareScope == QuestShareScope.Party)
            {
                Party party = _phaseA.Parties.GetPartyOfPlayer(playerId);
                return party != null && party.PartyId == inst.ScopeId && inst.AuthorizedParticipantIds.Contains(playerId);
            }

            if (inst.ShareScope == QuestShareScope.Alliance)
            {
                Alliance alliance = _phaseA.Alliances.GetAllianceOfPlayer(playerId);
                return alliance != null && alliance.AllianceId == inst.ScopeId && inst.AuthorizedParticipantIds.Contains(playerId);
            }

            return false;
        }

        private bool AllAuthorizedPlayersClaimed(QuestInstance inst)
        {
            for (int i = 0; i < inst.AuthorizedParticipantIds.Count; i++)
            {
                ulong pid = inst.AuthorizedParticipantIds[i];
                PlayerProgressionRecord rec;
                if (!_progression.TryGetValue(pid, out rec) || !rec.ClaimedInstanceIds.Contains(inst.InstanceId))
                {
                    return false;
                }
            }

            return true;
        }

        private QuestInstance FindActiveInstanceForPlayer(ulong playerId, string questId)
        {
            foreach (QuestInstance inst in _activeInstances.Values)
            {
                if (inst.QuestId == questId &&
                    inst.State != QuestState.Abandoned &&
                    inst.State != QuestState.Failed &&
                    !inst.RewardsClaimed &&
                    IsPlayerAuthorized(inst, playerId))
                {
                    // Skip completed instances that THIS player already claimed
                    PlayerProgressionRecord rec;
                    if (inst.State == QuestState.Completed &&
                        _progression.TryGetValue(playerId, out rec) &&
                        rec.ClaimedInstanceIds.Contains(inst.InstanceId))
                    {
                        continue;
                    }

                    return inst;
                }
            }

            return null;
        }

        private QuestInstance FindCompletedUnclaimedInstanceForPlayer(ulong playerId, string questId)
        {
            foreach (QuestInstance inst in _activeInstances.Values)
            {
                if (inst.QuestId == questId &&
                    inst.State == QuestState.Completed &&
                    !inst.RewardsClaimed &&
                    IsPlayerAuthorized(inst, playerId))
                {
                    return inst;
                }
            }

            return null;
        }

        private static bool AreRequiredObjectivesComplete(QuestDefinition def, QuestInstance inst)
        {
            for (int i = 0; i < def.Objectives.Count; i++)
            {
                QuestObjectiveDefinition objDef = def.Objectives[i];
                if (objDef.Optional) continue;

                QuestObjectiveProgress prog = inst.FindProgress(objDef.ObjectiveId);
                if (prog == null || !prog.IsCompleted)
                {
                    return false;
                }
            }

            return true;
        }

        public void PruneAndExpireTimedQuests()
        {
            long now = _clock.UnixSeconds;
            List<QuestInstance> expired = null;

            foreach (QuestInstance inst in _activeInstances.Values)
            {
                if (inst.ExpiresAtUnixSeconds > 0 &&
                    now >= inst.ExpiresAtUnixSeconds &&
                    (inst.State == QuestState.Accepted || inst.State == QuestState.InProgress))
                {
                    if (expired == null) expired = new List<QuestInstance>();
                    expired.Add(inst);
                }
            }

            if (expired == null) return;

            for (int i = 0; i < expired.Count; i++)
            {
                QuestInstance inst = expired[i];
                inst.State = QuestState.Failed;
                _activeInstances.Remove(inst.InstanceId);

                QuestDefinition def = GetDefinition(inst.QuestId);
                string title = def != null ? _localization.Get(def.TitleKey) : inst.QuestId;
                _transport.BroadcastToPlayers(inst.AuthorizedParticipantIds.ToArray(), new NetworkEnvelope
                {
                    EventKind = NetworkEventKind.QuestUpdated,
                    PayloadKey = "quest.expired",
                    PayloadArgs = new[] { title },
                    ServerUnixSeconds = now
                });
            }
        }
    }
}
