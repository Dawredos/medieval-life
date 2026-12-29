using System;
using System.Collections.Generic;
using MedievalLife.Core.Alliances;
using MedievalLife.Core.Diplomacy;
using MedievalLife.Core.Extensions;
using MedievalLife.Core.Networking;
using MedievalLife.Core.Territory;

namespace MedievalLife.Core.Warfare
{
    /// <summary>
    /// Server-authoritative organized warfare system supporting alliance-vs-alliance battles,
    /// objective-based scenarios, settlement protection checks, battle notifications, and war history.
    /// Warfare stays optional so peaceful survival players keep full progression.
    /// </summary>
    public sealed class WarfareService : IWarfareService
    {
        private readonly PhaseARuntime _phaseA;
        private readonly DiplomacyService _diplomacy;
        private readonly TerritoryService _territory;
        private readonly IClock _clock;

        private readonly List<WarBattleSession> _battles = new List<WarBattleSession>();
        private ulong _nextBattleId = 1;

        public WarfareService(PhaseARuntime phaseA, DiplomacyService diplomacy, TerritoryService territory)
        {
            _phaseA = phaseA;
            _diplomacy = diplomacy;
            _territory = territory;
            _clock = phaseA.Clock;
        }

        public ServerResult DeclareWar(ulong actorPlayerId, ulong targetAllianceId)
        {
            return _diplomacy.DeclareWar(actorPlayerId, targetAllianceId);
        }

        public DiplomaticRelation GetRelation(ulong allianceA, ulong allianceB)
        {
            return _diplomacy.GetRelation(allianceA, allianceB);
        }

        public ServerResult<WarBattleSession> StartBattle(
            ulong initiatorId,
            ulong defenderAllianceId,
            ulong targetSettlementId,
            WarObjectiveType objectiveType,
            int durationSeconds)
        {
            Alliance attacker = _phaseA.Alliances.GetAllianceOfPlayer(initiatorId);
            if (attacker == null) return ServerResult<WarBattleSession>.Fail(NetworkErrorCode.NotFound, "alliance.not_in_alliance");
            if (!_phaseA.Alliances.HasPermission(initiatorId, AlliancePermission.DeclareWar))
            {
                return ServerResult<WarBattleSession>.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            if (!_diplomacy.IsWarActive(attacker.AllianceId, defenderAllianceId))
            {
                if (_diplomacy.IsInWarPreparation(attacker.AllianceId, defenderAllianceId))
                {
                    return ServerResult<WarBattleSession>.Fail(NetworkErrorCode.Conflict, "war.still_preparing");
                }

                return ServerResult<WarBattleSession>.Fail(NetworkErrorCode.Conflict, "diplomacy.not_at_war");
            }

            if (targetSettlementId > 0)
            {
                Settlement target = _territory.GetSettlementById(targetSettlementId);
                if (target != null && _territory.IsProtectedFromAttack(target))
                {
                    return ServerResult<WarBattleSession>.Fail(NetworkErrorCode.Conflict, "war.target_protected");
                }
            }

            long now = _clock.UnixSeconds;
            WarBattleSession battle = new WarBattleSession
            {
                BattleId = _nextBattleId++,
                AttackerAllianceId = attacker.AllianceId,
                DefenderAllianceId = defenderAllianceId,
                TargetSettlementId = targetSettlementId,
                State = BattleState.Active,
                StartedAtUnixSeconds = now,
                EndsAtUnixSeconds = now + (durationSeconds > 60 ? durationSeconds : 600)
            };

            battle.Objectives.Add(new WarObjectiveState
            {
                ObjectiveId = "obj_primary",
                Type = objectiveType,
                LabelKey = "war.obj." + objectiveType.ToString().ToLowerInvariant(),
                Progress = 0,
                TargetProgress = 100
            });

            _battles.Add(battle);

            Alliance defender = _phaseA.Alliances.GetAllianceById(defenderAllianceId);
            NetworkEnvelope notify = new NetworkEnvelope
            {
                EventKind = NetworkEventKind.BattleStarted,
                PayloadKey = "war.battle_started",
                PayloadArgs = new[] { attacker.Name, defender != null ? defender.Name : defenderAllianceId.ToString() },
                ServerUnixSeconds = now
            };
            _phaseA.Transport.BroadcastToPlayers(attacker.GetMemberIds(), notify);
            if (defender != null) _phaseA.Transport.BroadcastToPlayers(defender.GetMemberIds(), notify);

            return ServerResult<WarBattleSession>.Ok(battle, "war.battle_started", attacker.Name, defender != null ? defender.Name : defenderAllianceId.ToString());
        }

        public ServerResult AdvanceObjective(ulong actorId, ulong battleId, string objectiveId, int amount)
        {
            WarBattleSession battle = FindBattle(battleId);
            if (battle == null || battle.State != BattleState.Active)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "war.battle_not_found");
            }

            Alliance actorAlliance = _phaseA.Alliances.GetAllianceOfPlayer(actorId);
            if (actorAlliance == null ||
                (actorAlliance.AllianceId != battle.AttackerAllianceId && actorAlliance.AllianceId != battle.DefenderAllianceId))
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            WarObjectiveState obj = null;
            for (int i = 0; i < battle.Objectives.Count; i++)
            {
                if (battle.Objectives[i].ObjectiveId == objectiveId)
                {
                    obj = battle.Objectives[i];
                    break;
                }
            }

            if (obj == null || obj.Completed)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "war.objective_not_found");
            }

            obj.Progress = Math.Min(obj.TargetProgress, obj.Progress + Math.Max(1, amount));
            obj.ControlledByAllianceId = actorAlliance.AllianceId;

            if (actorAlliance.AllianceId == battle.AttackerAllianceId) battle.AttackerScore += amount;
            else battle.DefenderScore += amount;

            if (obj.Progress >= obj.TargetProgress)
            {
                obj.Completed = true;
                ConcludeBattle(battle, actorAlliance.AllianceId);
            }

            return ServerResult.Ok("war.objective_updated");
        }

        public void TickBattles()
        {
            long now = _clock.UnixSeconds;
            for (int i = 0; i < _battles.Count; i++)
            {
                WarBattleSession b = _battles[i];
                if (b.State == BattleState.Active && now >= b.EndsAtUnixSeconds)
                {
                    ulong winner = b.AttackerScore > b.DefenderScore ? b.AttackerAllianceId : b.DefenderAllianceId;
                    ConcludeBattle(b, winner);
                }
            }
        }

        public WarBattleSession FindBattle(ulong battleId)
        {
            for (int i = 0; i < _battles.Count; i++)
            {
                if (_battles[i].BattleId == battleId) return _battles[i];
            }

            return null;
        }

        private void ConcludeBattle(WarBattleSession battle, ulong winnerAllianceId)
        {
            battle.State = BattleState.Ended;
            battle.WinnerAllianceId = winnerAllianceId;
            _diplomacy.RecordWarOutcome(battle.AttackerAllianceId, battle.DefenderAllianceId, winnerAllianceId, "war.history.battle_ended");

            Alliance winner = _phaseA.Alliances.GetAllianceById(winnerAllianceId);
            NetworkEnvelope env = new NetworkEnvelope
            {
                EventKind = NetworkEventKind.BattleEnded,
                PayloadKey = "war.battle_ended",
                PayloadArgs = new[] { winner != null ? winner.Name : winnerAllianceId.ToString() },
                ServerUnixSeconds = _clock.UnixSeconds
            };

            Alliance atk = _phaseA.Alliances.GetAllianceById(battle.AttackerAllianceId);
            Alliance def = _phaseA.Alliances.GetAllianceById(battle.DefenderAllianceId);
            if (atk != null) _phaseA.Transport.BroadcastToPlayers(atk.GetMemberIds(), env);
            if (def != null) _phaseA.Transport.BroadcastToPlayers(def.GetMemberIds(), env);
        }
    }
}
