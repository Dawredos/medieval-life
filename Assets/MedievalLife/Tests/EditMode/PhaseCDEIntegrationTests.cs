using System.Collections.Generic;
using MedievalLife.Core;
using MedievalLife.Core.Alliances;
using MedievalLife.Core.Economy;
using MedievalLife.Core.Extensions;
using MedievalLife.Core.Factions;
using MedievalLife.Core.Localization;
using MedievalLife.Core.Networking;
using MedievalLife.Core.Persistence;
using MedievalLife.Core.Territory;
using MedievalLife.Core.Warfare;
using NUnit.Framework;

namespace MedievalLife.Tests
{
    public sealed class PhaseCDEIntegrationTests
    {
        private ManualClock _clock;
        private MedievalLifeWorldRuntime _world;

        [SetUp]
        public void SetUp()
        {
            _clock = new ManualClock();
            PhaseARuntime a = new PhaseARuntime(new NetworkSessionConfig(), new LocalizationService(), new LoopbackNetworkTransport(), new InMemoryStateStore(), _clock);
            PhaseBRuntime b = new PhaseBRuntime(a, new InMemoryPhaseBStateStore(), true);
            _world = new MedievalLifeWorldRuntime(a, b, new InMemoryPhaseCDEStateStore());

            a.ConnectPlayer(1, "Bima");
            a.ConnectPlayer(2, "Sari");
            a.Alliances.CreateAlliance(1, "Garuda Besi", "", new AllianceEmblem { Tag = "GRD" });
            a.Alliances.CreateAlliance(2, "Elang Emas", "", new AllianceEmblem { Tag = "ELG" });
        }

        [Test]
        public void FactionsTerritoryOverlapAndUpgradeWork()
        {
            Assert.GreaterOrEqual(_world.Factions.GetAllFactions().Count, 5);
            Assert.IsTrue(_world.Factions.ModifyReputation(1, false, "fac_village_damai", 40).Success);
            Assert.AreEqual(ReputationStanding.Friendly, FactionService.GetStanding(_world.Factions.GetReputation(1, false, "fac_village_damai")));

            var s1 = _world.Territories.FoundSettlement(1, "Benteng Utara", 0, 0, 40f);
            Assert.IsTrue(s1.Success);
            Assert.IsFalse(_world.Territories.FoundSettlement(2, "Tumpang Tindih", 30, 0, 40f).Success);
            Assert.IsFalse(_world.Territories.ValidateBuildPermission(2, 0, 0).Success);

            Assert.IsTrue(_world.Territories.DepositResources(1, s1.Value.SettlementId, 60, 40, 0).Success);
            Assert.IsTrue(_world.Territories.UpgradeSettlement(1, s1.Value.SettlementId).Success);
            Assert.AreEqual(2, s1.Value.Tier);
        }

        [Test]
        public void DiplomacyWarPreparationProtectionAndCombatWork()
        {
            var sDef = _world.Territories.FoundSettlement(2, "Benteng Selatan", 300, 0, 40f);
            Assert.IsTrue(sDef.Success);

            Assert.IsTrue(_world.Diplomacy.DeclareWar(1, 2).Success);
            Assert.IsFalse(_world.Warfare.StartBattle(1, 2, sDef.Value.SettlementId, WarObjectiveType.CaptureObjective, 600).Success);

            _clock.AdvanceSeconds(_world.Diplomacy.Config.WarPreparationSeconds + 5);
            Assert.IsTrue(_world.Diplomacy.IsWarActive(1, 2));

            // Still protected by new settlement shield
            Assert.IsFalse(_world.Warfare.StartBattle(1, 2, sDef.Value.SettlementId, WarObjectiveType.CaptureObjective, 600).Success);

            _clock.AdvanceSeconds(_world.Diplomacy.Config.NewSettlementProtectionSeconds + 5);
            var battle = _world.Warfare.StartBattle(1, 2, sDef.Value.SettlementId, WarObjectiveType.CaptureObjective, 600);
            Assert.IsTrue(battle.Success);
            Assert.IsTrue(_world.Warfare.AdvanceObjective(1, battle.Value.BattleId, "obj_primary", 100).Success);
            Assert.AreEqual(DiplomaticRelation.Truce, _world.Diplomacy.GetRelation(1, 2));
        }

        [Test]
        public void AtomicTradeAndAllianceStoragePreventDuplication()
        {
            var w1 = _world.PhaseB.Quests.GetOrCreateProgression(1);
            var w2 = _world.PhaseB.Quests.GetOrCreateProgression(2);
            w1.Currency = 100;
            w2.AddItem("res_iron_ore", 5);

            var trade = _world.Economy.StartPlayerTrade(1, 2);
            Assert.IsTrue(trade.Success);
            _world.Economy.SetTradeOffer(1, trade.Value.TradeId, 40, null);
            _world.Economy.SetTradeOffer(2, trade.Value.TradeId, 0, new List<TradeOfferItem> { new TradeOfferItem { ItemId = "res_iron_ore", Quantity = 3 } });

            Assert.IsTrue(_world.Economy.ConfirmTrade(1, trade.Value.TradeId).Success);
            Assert.IsTrue(_world.Economy.ConfirmTrade(2, trade.Value.TradeId).Success);
            Assert.AreEqual(60, w1.Currency);
            Assert.AreEqual(40, w2.Currency);
            Assert.AreEqual(3, w1.GetItemCount("res_iron_ore"));
            Assert.AreEqual(2, w2.GetItemCount("res_iron_ore"));

            Assert.IsTrue(_world.Economy.DepositItem(1, 1, "res_iron_ore", 2).Success);
            Assert.IsFalse(_world.Economy.WithdrawItem(2, 1, "res_iron_ore", 1).Success);
            Assert.AreEqual(2, _world.Economy.GetOrCreateStorage(1).GetQuantity("res_iron_ore"));
        }
    }
}
