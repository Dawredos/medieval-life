using System;
using System.Collections.Generic;
using MedievalLife.Core.Alliances;
using MedievalLife.Core.Extensions;
using MedievalLife.Core.Networking;

namespace MedievalLife.Core.Diplomacy
{
    /// <summary>
    /// Server-authoritative diplomacy, war declaration (with preparation window),
    /// peace proposals, truces, and war history log.
    /// </summary>
    public sealed class DiplomacyService
    {
        private readonly PhaseARuntime _phaseA;
        private readonly DiplomacyConfig _config;
        private readonly IClock _clock;

        private readonly List<AllianceDiplomacyRecord> _records = new List<AllianceDiplomacyRecord>();
        private readonly List<PeaceProposal> _proposals = new List<PeaceProposal>();
        private readonly List<WarHistoryEntry> _warHistory = new List<WarHistoryEntry>();

        private ulong _nextProposalId = 1;
        private ulong _nextHistoryId = 1;

        public DiplomacyConfig Config { get { return _config; } }

        public DiplomacyService(PhaseARuntime phaseA, DiplomacyConfig config = null)
        {
            _phaseA = phaseA;
            _config = config ?? new DiplomacyConfig();
            _clock = phaseA.Clock;
        }

        public DiplomaticRelation GetRelation(ulong allianceA, ulong allianceB)
        {
            if (allianceA == allianceB) return DiplomaticRelation.Friendly;
            AllianceDiplomacyRecord rec = FindRecord(allianceA, allianceB);
            if (rec == null) return DiplomaticRelation.Neutral;

            long now = _clock.UnixSeconds;
            if (rec.Relation == DiplomaticRelation.Truce && now >= rec.TruceUntilUnixSeconds)
            {
                rec.Relation = DiplomaticRelation.Neutral;
                rec.TruceUntilUnixSeconds = 0;
            }

            return rec.Relation;
        }

        public bool IsWarActive(ulong allianceA, ulong allianceB)
        {
            AllianceDiplomacyRecord rec = FindRecord(allianceA, allianceB);
            if (rec == null || rec.Relation != DiplomaticRelation.AtWar) return false;
            return _clock.UnixSeconds >= rec.WarStartsAtUnixSeconds;
        }

        public bool IsInWarPreparation(ulong allianceA, ulong allianceB)
        {
            AllianceDiplomacyRecord rec = FindRecord(allianceA, allianceB);
            if (rec == null || rec.Relation != DiplomaticRelation.AtWar) return false;
            return _clock.UnixSeconds < rec.WarStartsAtUnixSeconds;
        }

        public ServerResult SetRelation(ulong actorPlayerId, ulong targetAllianceId, DiplomaticRelation relation)
        {
            if (relation == DiplomaticRelation.AtWar)
            {
                return DeclareWar(actorPlayerId, targetAllianceId);
            }

            Alliance actorAlliance = _phaseA.Alliances.GetAllianceOfPlayer(actorPlayerId);
            if (actorAlliance == null)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "alliance.not_in_alliance");
            }

            if (!_phaseA.Alliances.HasPermission(actorPlayerId, AlliancePermission.ManageDiplomacy))
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            if (actorAlliance.AllianceId == targetAllianceId)
            {
                return ServerResult.Fail(NetworkErrorCode.SelfAction, "common.error.self_action");
            }

            if (_phaseA.Alliances.GetAllianceById(targetAllianceId) == null)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "alliance.not_found");
            }

            AllianceDiplomacyRecord rec = GetOrCreateRecord(actorAlliance.AllianceId, targetAllianceId);
            if (rec.Relation == DiplomaticRelation.AtWar)
            {
                return ServerResult.Fail(NetworkErrorCode.Conflict, "diplomacy.must_propose_peace");
            }

            rec.Relation = relation;
            rec.UpdatedAtUnixSeconds = _clock.UnixSeconds;
            return ServerResult.Ok("diplomacy.relation_updated");
        }

        public ServerResult DeclareWar(ulong actorPlayerId, ulong targetAllianceId)
        {
            Alliance attacker = _phaseA.Alliances.GetAllianceOfPlayer(actorPlayerId);
            if (attacker == null)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "alliance.not_in_alliance");
            }

            if (!_phaseA.Alliances.HasPermission(actorPlayerId, AlliancePermission.DeclareWar))
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            if (attacker.AllianceId == targetAllianceId)
            {
                return ServerResult.Fail(NetworkErrorCode.SelfAction, "common.error.self_action");
            }

            Alliance defender = _phaseA.Alliances.GetAllianceById(targetAllianceId);
            if (defender == null)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "alliance.not_found");
            }

            long now = _clock.UnixSeconds;
            AllianceDiplomacyRecord rec = GetOrCreateRecord(attacker.AllianceId, defender.AllianceId);
            if (rec.Relation == DiplomaticRelation.Truce && now < rec.TruceUntilUnixSeconds)
            {
                return ServerResult.Fail(NetworkErrorCode.Conflict, "diplomacy.truce_active");
            }

            if (rec.Relation == DiplomaticRelation.AtWar)
            {
                return ServerResult.Fail(NetworkErrorCode.AlreadyExists, "diplomacy.already_at_war");
            }

            rec.Relation = DiplomaticRelation.AtWar;
            rec.UpdatedAtUnixSeconds = now;
            rec.WarStartsAtUnixSeconds = now + _config.WarPreparationSeconds;

            _warHistory.Add(new WarHistoryEntry
            {
                EntryId = _nextHistoryId++,
                AttackerAllianceId = attacker.AllianceId,
                DefenderAllianceId = defender.AllianceId,
                StartedAtUnixSeconds = rec.WarStartsAtUnixSeconds,
                EndedAtUnixSeconds = 0,
                WinnerAllianceId = 0,
                SummaryKey = "war.history.declared"
            });

            BroadcastBoth(attacker, defender, NetworkEventKind.WarDeclared, "diplomacy.war_declared", attacker.Name, defender.Name);
            return ServerResult.Ok("diplomacy.war_declared", attacker.Name, defender.Name);
        }

        public ServerResult<PeaceProposal> ProposePeace(ulong actorPlayerId, ulong targetAllianceId, int truceSeconds, string terms)
        {
            Alliance from = _phaseA.Alliances.GetAllianceOfPlayer(actorPlayerId);
            if (from == null) return ServerResult<PeaceProposal>.Fail(NetworkErrorCode.NotFound, "alliance.not_in_alliance");
            if (!_phaseA.Alliances.HasPermission(actorPlayerId, AlliancePermission.ManageDiplomacy))
            {
                return ServerResult<PeaceProposal>.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            if (GetRelation(from.AllianceId, targetAllianceId) != DiplomaticRelation.AtWar)
            {
                return ServerResult<PeaceProposal>.Fail(NetworkErrorCode.Conflict, "diplomacy.not_at_war");
            }

            long now = _clock.UnixSeconds;
            PeaceProposal proposal = new PeaceProposal
            {
                ProposalId = _nextProposalId++,
                FromAllianceId = from.AllianceId,
                ToAllianceId = targetAllianceId,
                TruceDurationSeconds = truceSeconds > 0 ? truceSeconds : _config.DefaultTruceSeconds,
                Terms = terms ?? string.Empty,
                CreatedAtUnixSeconds = now,
                ExpiresAtUnixSeconds = now + _config.PeaceProposalExpirySeconds
            };
            _proposals.Add(proposal);

            return ServerResult<PeaceProposal>.Ok(proposal, "diplomacy.peace_proposed");
        }

        public ServerResult AcceptPeace(ulong actorPlayerId, ulong proposalId)
        {
            Alliance acceptor = _phaseA.Alliances.GetAllianceOfPlayer(actorPlayerId);
            if (acceptor == null) return ServerResult.Fail(NetworkErrorCode.NotFound, "alliance.not_in_alliance");
            if (!_phaseA.Alliances.HasPermission(actorPlayerId, AlliancePermission.ManageDiplomacy))
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            PeaceProposal prop = null;
            for (int i = 0; i < _proposals.Count; i++)
            {
                if (_proposals[i].ProposalId == proposalId)
                {
                    prop = _proposals[i];
                    break;
                }
            }

            if (prop == null || prop.ToAllianceId != acceptor.AllianceId || _clock.UnixSeconds >= prop.ExpiresAtUnixSeconds)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "diplomacy.proposal_not_found");
            }

            _proposals.Remove(prop);
            long now = _clock.UnixSeconds;
            AllianceDiplomacyRecord rec = GetOrCreateRecord(prop.FromAllianceId, prop.ToAllianceId);
            rec.Relation = DiplomaticRelation.Truce;
            rec.UpdatedAtUnixSeconds = now;
            rec.WarStartsAtUnixSeconds = 0;
            rec.TruceUntilUnixSeconds = now + prop.TruceDurationSeconds;

            CloseOpenWarHistory(prop.FromAllianceId, prop.ToAllianceId, 0, "war.history.peace");
            return ServerResult.Ok("diplomacy.peace_accepted");
        }

        public void RecordWarOutcome(ulong allianceA, ulong allianceB, ulong winnerAllianceId, string summaryKey)
        {
            long now = _clock.UnixSeconds;
            AllianceDiplomacyRecord rec = GetOrCreateRecord(allianceA, allianceB);
            rec.Relation = DiplomaticRelation.Truce;
            rec.UpdatedAtUnixSeconds = now;
            rec.WarStartsAtUnixSeconds = 0;
            rec.TruceUntilUnixSeconds = now + _config.DefaultTruceSeconds;
            CloseOpenWarHistory(allianceA, allianceB, winnerAllianceId, summaryKey);
        }

        public List<WarHistoryEntry> GetWarHistory()
        {
            return new List<WarHistoryEntry>(_warHistory);
        }

        public bool HasAnyOnlineMember(ulong allianceId)
        {
            Alliance alliance = _phaseA.Alliances.GetAllianceById(allianceId);
            if (alliance == null) return false;
            ulong[] ids = alliance.GetMemberIds();
            for (int i = 0; i < ids.Length; i++)
            {
                PlayerIdentity p = _phaseA.GetPlayer(ids[i]);
                if (p != null && p.IsOnline) return true;
            }

            return false;
        }

        public List<AllianceDiplomacyRecord> ExportRecords() { return new List<AllianceDiplomacyRecord>(_records); }
        public List<WarHistoryEntry> ExportHistory() { return new List<WarHistoryEntry>(_warHistory); }
        public ulong NextProposalId { get { return _nextProposalId; } }
        public ulong NextHistoryId { get { return _nextHistoryId; } }

        public void ImportState(
            List<AllianceDiplomacyRecord> records,
            List<WarHistoryEntry> history,
            ulong nextProposalId,
            ulong nextHistoryId)
        {
            _records.Clear();
            _warHistory.Clear();
            if (records != null) _records.AddRange(records);
            if (history != null) _warHistory.AddRange(history);
            _nextProposalId = nextProposalId > 0 ? nextProposalId : 1;
            _nextHistoryId = nextHistoryId > 0 ? nextHistoryId : 1;
        }

        private void CloseOpenWarHistory(ulong a, ulong b, ulong winnerId, string summaryKey)
        {
            long now = _clock.UnixSeconds;
            for (int i = _warHistory.Count - 1; i >= 0; i--)
            {
                WarHistoryEntry e = _warHistory[i];
                bool match = (e.AttackerAllianceId == a && e.DefenderAllianceId == b) ||
                             (e.AttackerAllianceId == b && e.DefenderAllianceId == a);
                if (match && e.EndedAtUnixSeconds == 0)
                {
                    e.EndedAtUnixSeconds = now;
                    e.WinnerAllianceId = winnerId;
                    e.SummaryKey = summaryKey;
                    return;
                }
            }
        }

        private AllianceDiplomacyRecord FindRecord(ulong a, ulong b)
        {
            for (int i = 0; i < _records.Count; i++)
            {
                AllianceDiplomacyRecord r = _records[i];
                if ((r.AllianceA == a && r.AllianceB == b) || (r.AllianceA == b && r.AllianceB == a))
                {
                    return r;
                }
            }

            return null;
        }

        private AllianceDiplomacyRecord GetOrCreateRecord(ulong a, ulong b)
        {
            AllianceDiplomacyRecord existing = FindRecord(a, b);
            if (existing != null) return existing;

            ulong min = a < b ? a : b;
            ulong max = a < b ? b : a;
            AllianceDiplomacyRecord created = new AllianceDiplomacyRecord
            {
                AllianceA = min,
                AllianceB = max,
                Relation = DiplomaticRelation.Neutral,
                UpdatedAtUnixSeconds = _clock.UnixSeconds
            };
            _records.Add(created);
            return created;
        }

        private void BroadcastBoth(Alliance a, Alliance b, NetworkEventKind kind, string key, params string[] args)
        {
            long now = _clock.UnixSeconds;
            NetworkEnvelope env = new NetworkEnvelope
            {
                EventKind = kind,
                PayloadKey = key,
                PayloadArgs = args,
                ServerUnixSeconds = now
            };
            _phaseA.Transport.BroadcastToPlayers(a.GetMemberIds(), env);
            _phaseA.Transport.BroadcastToPlayers(b.GetMemberIds(), env);
        }
    }
}
