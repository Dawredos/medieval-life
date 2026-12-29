using MedievalLife.Core.Combat;
using MedievalLife.Core.Diplomacy;
using MedievalLife.Core.Economy;
using MedievalLife.Core.Factions;
using MedievalLife.Core.Persistence;
using MedievalLife.Core.Territory;
using MedievalLife.Core.Warfare;

namespace MedievalLife.Core
{
    /// <summary>
    /// Complete unified server-authoritative runtime integrating all phases:
    /// - Phase A: Friends, Party (separate from Alliance), Alliances, Roles, Chat
    /// - Phase B: Quest Engine, NPCs, Branching Dialogue, Progression & Rewards
    /// - Phase C: Factions, Reputation, Diplomacy, Territory & Settlements
    /// - Phase D: Combat Mechanics & Organized Warfare
    /// - Phase E: Merchant & P2P Trading, Item Valuation, Alliance Shared Storage
    /// </summary>
    public sealed class MedievalLifeWorldRuntime
    {
        private readonly IPhaseCDEStateStore _worldStore;

        public PhaseARuntime PhaseA { get; private set; }
        public PhaseBRuntime PhaseB { get; private set; }
        public FactionService Factions { get; private set; }
        public DiplomacyService Diplomacy { get; private set; }
        public TerritoryService Territories { get; private set; }
        public CombatService Combat { get; private set; }
        public WarfareService Warfare { get; private set; }
        public EconomyService Economy { get; private set; }

        public MedievalLifeWorldRuntime(
            PhaseARuntime phaseA,
            PhaseBRuntime phaseB,
            IPhaseCDEStateStore worldStore = null,
            DiplomacyConfig diplomacyConfig = null,
            CombatBalanceConfig combatBalance = null)
        {
            PhaseA = phaseA;
            PhaseB = phaseB;
            _worldStore = worldStore;

            Factions = new FactionService();
            Factions.LoadStarterFactions();

            Diplomacy = new DiplomacyService(phaseA, diplomacyConfig);
            Territories = new TerritoryService(phaseA, Diplomacy);
            Combat = new CombatService(phaseA, combatBalance);
            Warfare = new WarfareService(phaseA, Diplomacy, Territories);
            Economy = new EconomyService(phaseA, phaseB.Quests);
        }

        public void SaveAllPersistentState()
        {
            PhaseB.SavePersistentState();
            if (_worldStore == null) return;

            PhaseCDESnapshot snap = new PhaseCDESnapshot
            {
                SchemaVersion = 1,
                SavedAtUnixSeconds = PhaseA.Clock.UnixSeconds,
                FactionRelations = Factions.ExportRelations(),
                FactionReputations = Factions.ExportReputations(),
                DiplomacyRecords = Diplomacy.ExportRecords(),
                WarHistory = Diplomacy.ExportHistory(),
                NextProposalId = Diplomacy.NextProposalId,
                NextHistoryId = Diplomacy.NextHistoryId,
                Settlements = Territories.ExportSettlements(),
                NextSettlementId = Territories.NextSettlementId,
                NextStructureId = Territories.NextStructureId,
                CombatStates = Combat.ExportStates(),
                AllianceStorages = Economy.ExportStorages()
            };
            _worldStore.Save(snap);
        }

        public bool LoadAllPersistentState()
        {
            bool baseLoaded = PhaseB.LoadPersistentState();
            if (_worldStore == null) return baseLoaded;

            PhaseCDESnapshot snap = _worldStore.Load();
            if (snap == null) return baseLoaded;

            Factions.ImportState(snap.FactionRelations, snap.FactionReputations);
            Diplomacy.ImportState(snap.DiplomacyRecords, snap.WarHistory, snap.NextProposalId, snap.NextHistoryId);
            Territories.ImportState(snap.Settlements, snap.NextSettlementId, snap.NextStructureId);
            Combat.ImportStates(snap.CombatStates);
            Economy.ImportStorages(snap.AllianceStorages);
            return true;
        }
    }
}
