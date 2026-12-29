using System;
using System.Collections.Generic;
using MedievalLife.Core.Alliances;
using MedievalLife.Core.Diplomacy;
using MedievalLife.Core.Extensions;
using MedievalLife.Core.Networking;

namespace MedievalLife.Core.Territory
{
    /// <summary>
    /// Server-authoritative territory claiming, settlement founding, construction/destruction validation,
    /// upgrades, and defensive structure tracking.
    /// </summary>
    public sealed class TerritoryService : ITerritoryAccessService
    {
        private readonly PhaseARuntime _phaseA;
        private readonly DiplomacyService _diplomacy;
        private readonly IClock _clock;

        private readonly List<Settlement> _settlements = new List<Settlement>();
        private ulong _nextSettlementId = 1;
        private ulong _nextStructureId = 1;

        public TerritoryService(PhaseARuntime phaseA, DiplomacyService diplomacy)
        {
            _phaseA = phaseA;
            _diplomacy = diplomacy;
            _clock = phaseA.Clock;
        }

        public ServerResult<Settlement> FoundSettlement(ulong founderId, string name, float x, float z, float radiusMeters)
        {
            Alliance alliance = _phaseA.Alliances.GetAllianceOfPlayer(founderId);
            if (alliance == null)
            {
                return ServerResult<Settlement>.Fail(NetworkErrorCode.NotFound, "alliance.not_in_alliance");
            }

            if (!_phaseA.Alliances.HasPermission(founderId, AlliancePermission.ManageDiplomacy))
            {
                return ServerResult<Settlement>.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            string cleanName = name == null ? string.Empty : name.Trim();
            if (cleanName.Length < 3 || cleanName.Length > 32)
            {
                return ServerResult<Settlement>.Fail(NetworkErrorCode.InvalidInput, "territory.name_invalid");
            }

            float clampedRadius = radiusMeters < 20f ? 20f : (radiusMeters > 100f ? 100f : radiusMeters);

            // Prevent overlapping claims & duplicate settlement names
            for (int i = 0; i < _settlements.Count; i++)
            {
                Settlement existing = _settlements[i];
                if (string.Equals(existing.Name, cleanName, StringComparison.OrdinalIgnoreCase))
                {
                    return ServerResult<Settlement>.Fail(NetworkErrorCode.Conflict, "territory.name_taken");
                }

                float dx = x - existing.CenterX;
                float dz = z - existing.CenterZ;
                float minDist = clampedRadius + existing.RadiusMeters;
                if ((dx * dx + dz * dz) < (minDist * minDist))
                {
                    return ServerResult<Settlement>.Fail(NetworkErrorCode.Conflict, "territory.overlap");
                }
            }

            long now = _clock.UnixSeconds;
            Settlement settlement = new Settlement
            {
                SettlementId = _nextSettlementId++,
                OwnerAllianceId = alliance.AllianceId,
                Name = cleanName,
                CenterX = x,
                CenterZ = z,
                RadiusMeters = clampedRadius,
                Tier = 1,
                FoundedAtUnixSeconds = now,
                ProtectionUntilUnixSeconds = now + _diplomacy.Config.NewSettlementProtectionSeconds
            };
            _settlements.Add(settlement);

            return ServerResult<Settlement>.Ok(settlement, "territory.founded", cleanName);
        }

        public Settlement FindSettlementAt(float x, float z)
        {
            for (int i = 0; i < _settlements.Count; i++)
            {
                if (_settlements[i].ContainsPoint(x, z))
                {
                    return _settlements[i];
                }
            }

            return null;
        }

        public Settlement GetSettlementById(ulong settlementId)
        {
            for (int i = 0; i < _settlements.Count; i++)
            {
                if (_settlements[i].SettlementId == settlementId) return _settlements[i];
            }

            return null;
        }

        public List<Settlement> GetAllSettlements()
        {
            return new List<Settlement>(_settlements);
        }

        public bool IsProtectedFromAttack(Settlement settlement)
        {
            if (settlement == null) return false;
            if (_clock.UnixSeconds < settlement.ProtectionUntilUnixSeconds) return true;
            if (_diplomacy.Config.ProtectOfflineDefenders && !_diplomacy.HasAnyOnlineMember(settlement.OwnerAllianceId))
            {
                return true;
            }

            return false;
        }

        public ServerResult ValidateBuildPermission(ulong playerId, float worldX, float worldZ)
        {
            Settlement settlement = FindSettlementAt(worldX, worldZ);
            if (settlement == null)
            {
                return ServerResult.Ok(); // Unclaimed wilderness
            }

            Alliance alliance = _phaseA.Alliances.GetAllianceOfPlayer(playerId);
            if (alliance == null || alliance.AllianceId != settlement.OwnerAllianceId)
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "territory.build_denied");
            }

            if (!_phaseA.Alliances.HasPermission(playerId, AlliancePermission.BuildInTerritory))
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            return ServerResult.Ok();
        }

        public ServerResult ValidateDestroyPermission(ulong playerId, float worldX, float worldZ)
        {
            Settlement settlement = FindSettlementAt(worldX, worldZ);
            if (settlement == null)
            {
                return ServerResult.Ok();
            }

            Alliance alliance = _phaseA.Alliances.GetAllianceOfPlayer(playerId);
            if (alliance != null && alliance.AllianceId == settlement.OwnerAllianceId)
            {
                return _phaseA.Alliances.HasPermission(playerId, AlliancePermission.BuildInTerritory)
                    ? ServerResult.Ok()
                    : ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            // Outsiders may only damage structures during an active war if settlement is unprotected
            if (alliance != null &&
                _diplomacy.IsWarActive(alliance.AllianceId, settlement.OwnerAllianceId) &&
                !IsProtectedFromAttack(settlement))
            {
                return ServerResult.Ok();
            }

            return ServerResult.Fail(NetworkErrorCode.Unauthorized, "territory.destroy_denied");
        }

        public ServerResult DepositResources(ulong actorId, ulong settlementId, int wood, int stone, int iron)
        {
            Settlement s = GetSettlementById(settlementId);
            if (s == null) return ServerResult.Fail(NetworkErrorCode.NotFound, "territory.not_found");
            if (wood < 0 || stone < 0 || iron < 0) return ServerResult.Fail(NetworkErrorCode.InvalidInput, "common.error.invalid_input");

            Alliance a = _phaseA.Alliances.GetAllianceOfPlayer(actorId);
            if (a == null || a.AllianceId != s.OwnerAllianceId)
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            s.WoodReserve += wood;
            s.StoneReserve += stone;
            s.IronReserve += iron;
            return ServerResult.Ok("territory.resources_deposited");
        }

        public ServerResult UpgradeSettlement(ulong actorId, ulong settlementId)
        {
            Settlement s = GetSettlementById(settlementId);
            if (s == null) return ServerResult.Fail(NetworkErrorCode.NotFound, "territory.not_found");

            Alliance a = _phaseA.Alliances.GetAllianceOfPlayer(actorId);
            if (a == null || a.AllianceId != s.OwnerAllianceId ||
                !_phaseA.Alliances.HasPermission(actorId, AlliancePermission.ManageSharedResources))
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            if (s.Tier >= 5) return ServerResult.Fail(NetworkErrorCode.LimitReached, "territory.max_tier");

            int reqWood = s.Tier * 50;
            int reqStone = s.Tier * 30;
            if (s.WoodReserve < reqWood || s.StoneReserve < reqStone)
            {
                return ServerResult.Fail(NetworkErrorCode.Conflict, "territory.insufficient_resources");
            }

            s.WoodReserve -= reqWood;
            s.StoneReserve -= reqStone;
            s.Tier++;
            s.RadiusMeters = s.RadiusMeters + 10f <= 120f ? s.RadiusMeters + 10f : 120f;
            return ServerResult.Ok("territory.upgraded", s.Name, s.Tier.ToString());
        }

        public ServerResult<DefensiveStructure> BuildDefensiveStructure(ulong actorId, ulong settlementId, DefensiveStructureType type, float x, float z)
        {
            Settlement s = GetSettlementById(settlementId);
            if (s == null) return ServerResult<DefensiveStructure>.Fail(NetworkErrorCode.NotFound, "territory.not_found");
            if (!s.ContainsPoint(x, z)) return ServerResult<DefensiveStructure>.Fail(NetworkErrorCode.InvalidInput, "territory.outside_boundary");

            ServerResult perm = ValidateBuildPermission(actorId, x, z);
            if (!perm.Success) return ServerResult<DefensiveStructure>.Fail(perm.ErrorCode, perm.MessageKey);

            int maxHp = type == DefensiveStructureType.StoneWall ? 500 :
                        type == DefensiveStructureType.FortifiedGate ? 400 :
                        type == DefensiveStructureType.WatchTower ? 350 : 250;

            DefensiveStructure st = new DefensiveStructure
            {
                StructureId = _nextStructureId++,
                Type = type,
                PosX = x,
                PosZ = z,
                CurrentHp = maxHp,
                MaxHp = maxHp
            };
            s.Structures.Add(st);
            return ServerResult<DefensiveStructure>.Ok(st, "territory.structure_built");
        }

        public List<Settlement> ExportSettlements() { return new List<Settlement>(_settlements); }
        public ulong NextSettlementId { get { return _nextSettlementId; } }
        public ulong NextStructureId { get { return _nextStructureId; } }

        public void ImportState(List<Settlement> settlements, ulong nextSettlementId, ulong nextStructureId)
        {
            _settlements.Clear();
            if (settlements != null) _settlements.AddRange(settlements);
            _nextSettlementId = nextSettlementId > 0 ? nextSettlementId : 1;
            _nextStructureId = nextStructureId > 0 ? nextStructureId : 1;
        }
    }
}
