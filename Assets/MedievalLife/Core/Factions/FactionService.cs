using System;
using System.Collections.Generic;
using MedievalLife.Core.Extensions;
using MedievalLife.Core.Networking;

namespace MedievalLife.Core.Factions
{
    /// <summary>
    /// Server-authoritative world faction catalog, inter-faction relations,
    /// and player/alliance reputation tracking.
    /// </summary>
    public sealed class FactionService
    {
        private readonly Dictionary<string, FactionDefinition> _factions = new Dictionary<string, FactionDefinition>();
        private readonly List<FactionRelationRecord> _relations = new List<FactionRelationRecord>();
        private readonly List<FactionReputationRecord> _reputations = new List<FactionReputationRecord>();

        public void RegisterFaction(FactionDefinition faction)
        {
            if (faction == null || string.IsNullOrEmpty(faction.FactionId)) return;
            _factions[faction.FactionId] = faction;
        }

        public FactionDefinition GetFaction(string factionId)
        {
            if (string.IsNullOrEmpty(factionId)) return null;
            FactionDefinition def;
            return _factions.TryGetValue(factionId, out def) ? def : null;
        }

        public List<FactionDefinition> GetAllFactions()
        {
            return new List<FactionDefinition>(_factions.Values);
        }

        public void SetFactionRelation(string factionA, string factionB, DiplomaticRelation relation)
        {
            if (string.IsNullOrEmpty(factionA) || string.IsNullOrEmpty(factionB) || factionA == factionB) return;

            for (int i = 0; i < _relations.Count; i++)
            {
                FactionRelationRecord r = _relations[i];
                if ((r.FactionA == factionA && r.FactionB == factionB) ||
                    (r.FactionA == factionB && r.FactionB == factionA))
                {
                    r.Relation = relation;
                    return;
                }
            }

            _relations.Add(new FactionRelationRecord
            {
                FactionA = factionA,
                FactionB = factionB,
                Relation = relation
            });
        }

        public DiplomaticRelation GetFactionRelation(string factionA, string factionB)
        {
            if (factionA == factionB) return DiplomaticRelation.Friendly;
            for (int i = 0; i < _relations.Count; i++)
            {
                FactionRelationRecord r = _relations[i];
                if ((r.FactionA == factionA && r.FactionB == factionB) ||
                    (r.FactionA == factionB && r.FactionB == factionA))
                {
                    return r.Relation;
                }
            }

            return DiplomaticRelation.Neutral;
        }

        public int GetReputation(ulong entityId, bool isAlliance, string factionId)
        {
            for (int i = 0; i < _reputations.Count; i++)
            {
                FactionReputationRecord r = _reputations[i];
                if (r.EntityId == entityId && r.IsAlliance == isAlliance && r.FactionId == factionId)
                {
                    return r.Value;
                }
            }

            return 0;
        }

        public ServerResult<int> ModifyReputation(ulong entityId, bool isAlliance, string factionId, int delta)
        {
            if (GetFaction(factionId) == null)
            {
                return ServerResult<int>.Fail(NetworkErrorCode.NotFound, "faction.not_found");
            }

            for (int i = 0; i < _reputations.Count; i++)
            {
                FactionReputationRecord r = _reputations[i];
                if (r.EntityId == entityId && r.IsAlliance == isAlliance && r.FactionId == factionId)
                {
                    r.Value = ClampReputation(r.Value + delta);
                    return ServerResult<int>.Ok(r.Value, "faction.reputation.updated");
                }
            }

            int val = ClampReputation(delta);
            _reputations.Add(new FactionReputationRecord
            {
                EntityId = entityId,
                IsAlliance = isAlliance,
                FactionId = factionId,
                Value = val
            });
            return ServerResult<int>.Ok(val, "faction.reputation.updated");
        }

        public static ReputationStanding GetStanding(int value)
        {
            if (value < -50) return ReputationStanding.Hostile;
            if (value < 0) return ReputationStanding.Wary;
            if (value < 25) return ReputationStanding.Neutral;
            if (value < 60) return ReputationStanding.Friendly;
            if (value < 100) return ReputationStanding.Honored;
            return ReputationStanding.Allied;
        }

        public static string GetStandingKey(ReputationStanding standing)
        {
            switch (standing)
            {
                case ReputationStanding.Hostile: return "faction.standing.hostile";
                case ReputationStanding.Wary: return "faction.standing.wary";
                case ReputationStanding.Friendly: return "faction.standing.friendly";
                case ReputationStanding.Honored: return "faction.standing.honored";
                case ReputationStanding.Allied: return "faction.standing.allied";
                default: return "faction.standing.neutral";
            }
        }

        public void LoadStarterFactions()
        {
            RegisterFaction(new FactionDefinition
            {
                FactionId = "fac_kingdom_mandala",
                NameKey = "faction.mandala.name",
                LoreKey = "faction.mandala.lore",
                Type = FactionType.HumanKingdom,
                EmblemTag = "MND",
                PrimaryColorRgba = 0x1F3A93FF,
                SettlementNameKey = "faction.mandala.settlement",
                SettlementX = -120f,
                SettlementZ = 180f,
                RepresentativeNpcIds = new List<string> { "npc_wira" },
                AvailableQuestIds = new List<string> { "q_main_ruin", "q_war_patrol" }
            });
            RegisterFaction(new FactionDefinition
            {
                FactionId = "fac_village_damai",
                NameKey = "faction.damai.name",
                LoreKey = "faction.damai.lore",
                Type = FactionType.IndependentSettlement,
                EmblemTag = "DMI",
                PrimaryColorRgba = 0x2E7D32FF,
                SettlementNameKey = "faction.damai.settlement",
                SettlementX = 0f,
                SettlementZ = 0f,
                RepresentativeNpcIds = new List<string> { "npc_aruna", "npc_darmo" },
                AvailableQuestIds = new List<string> { "q_surv_shelter", "q_side_blacksmith", "q_exp_cave" }
            });
            RegisterFaction(new FactionDefinition
            {
                FactionId = "fac_merchant_guild",
                NameKey = "faction.merchant.name",
                LoreKey = "faction.merchant.lore",
                Type = FactionType.MerchantOrganization,
                EmblemTag = "SDN",
                PrimaryColorRgba = 0xC99700FF,
                SettlementNameKey = "faction.merchant.settlement",
                SettlementX = -10f,
                SettlementZ = 4f,
                RepresentativeNpcIds = new List<string> { "npc_sekar" }
            });
            RegisterFaction(new FactionDefinition
            {
                FactionId = "fac_mercenary_rajawali",
                NameKey = "faction.mercenary.name",
                LoreKey = "faction.mercenary.lore",
                Type = FactionType.MercenaryGroup,
                EmblemTag = "RJW",
                PrimaryColorRgba = 0x5D4037FF,
                SettlementNameKey = "faction.mercenary.settlement",
                SettlementX = 95f,
                SettlementZ = -40f
            });
            RegisterFaction(new FactionDefinition
            {
                FactionId = "fac_hostile_kabut",
                NameKey = "faction.kabut.name",
                LoreKey = "faction.kabut.lore",
                Type = FactionType.HostileFaction,
                EmblemTag = "KBT",
                PrimaryColorRgba = 0x6A1B1BFF,
                SettlementNameKey = "faction.kabut.settlement",
                SettlementX = 160f,
                SettlementZ = 140f
            });

            SetFactionRelation("fac_kingdom_mandala", "fac_village_damai", DiplomaticRelation.Friendly);
            SetFactionRelation("fac_kingdom_mandala", "fac_merchant_guild", DiplomaticRelation.Friendly);
            SetFactionRelation("fac_kingdom_mandala", "fac_hostile_kabut", DiplomaticRelation.AtWar);
            SetFactionRelation("fac_village_damai", "fac_hostile_kabut", DiplomaticRelation.Hostile);
            SetFactionRelation("fac_mercenary_rajawali", "fac_merchant_guild", DiplomaticRelation.Neutral);
        }

        public List<FactionRelationRecord> ExportRelations()
        {
            return new List<FactionRelationRecord>(_relations);
        }

        public List<FactionReputationRecord> ExportReputations()
        {
            return new List<FactionReputationRecord>(_reputations);
        }

        public void ImportState(List<FactionRelationRecord> relations, List<FactionReputationRecord> reputations)
        {
            if (relations != null && relations.Count > 0)
            {
                _relations.Clear();
                _relations.AddRange(relations);
            }

            _reputations.Clear();
            if (reputations != null)
            {
                _reputations.AddRange(reputations);
            }
        }

        private static int ClampReputation(int value)
        {
            if (value < -150) return -150;
            if (value > 150) return 150;
            return value;
        }
    }
}
