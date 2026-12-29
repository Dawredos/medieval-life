using MedievalLife.Core;
using MedievalLife.Core.Alliances;
using MedievalLife.Core.Localization;
using MedievalLife.Core.Networking;
using MedievalLife.Core.NPC;
using MedievalLife.Core.Persistence;
using MedievalLife.Core.Quests;
using NUnit.Framework;

namespace MedievalLife.Tests
{
    public sealed class PhaseBIntegrationTests
    {
        private ManualClock _clock;
        private PhaseARuntime _phaseA;
        private PhaseBRuntime _phaseB;

        [SetUp]
        public void SetUp()
        {
            _clock = new ManualClock();
            _phaseA = new PhaseARuntime(new NetworkSessionConfig(), new LocalizationService(), new LoopbackNetworkTransport(), new InMemoryStateStore(), _clock);
            _phaseB = new PhaseBRuntime(_phaseA, new InMemoryPhaseBStateStore(), true);
            _phaseA.ConnectPlayer(1, "Bima");
            _phaseA.ConnectPlayer(2, "Sari");
            _phaseA.ConnectPlayer(3, "Raka");
        }

        [Test]
        public void MainStoryQuestRespectsSequentialDependenciesAndPreventsDuplicateReward()
        {
            Assert.IsTrue(_phaseB.Quests.AcceptQuest(1, "q_main_ruin").Success);

            // Out-of-order progress ignored
            Assert.AreEqual(0, _phaseB.Quests.RecordObjectiveProgress(1, QuestObjectiveType.VisitLocation, "loc_north_ruin", 1));

            // Proper order: talk -> visit -> collect
            Assert.IsTrue(_phaseB.Npcs.InteractWithNpc(1, "npc_aruna").Success);
            Assert.AreEqual(1, _phaseB.Quests.RecordObjectiveProgress(1, QuestObjectiveType.VisitLocation, "loc_north_ruin", 1));
            Assert.AreEqual(1, _phaseB.Quests.RecordObjectiveProgress(1, QuestObjectiveType.CollectItem, "item_ancient_scroll", 1));

            var claim1 = _phaseB.Quests.ClaimRewards(1, "q_main_ruin");
            Assert.IsTrue(claim1.Success);
            Assert.AreEqual(60, _phaseB.Quests.GetOrCreateProgression(1).Currency);

            var claim2 = _phaseB.Quests.ClaimRewards(1, "q_main_ruin");
            Assert.IsFalse(claim2.Success);
        }

        [Test]
        public void AllianceQuestBlocksUnauthorizedPlayerRewardClaim()
        {
            _phaseA.Alliances.CreateAlliance(1, "Garuda", "Aliansi", new AllianceEmblem { Tag = "GRD" });
            var inv = _phaseA.Alliances.InvitePlayer(1, 2);
            _phaseA.Alliances.AcceptInvite(2, inv.Value.InviteId);

            Assert.IsTrue(_phaseB.Quests.AcceptQuest(1, "q_ally_timber").Success);
            _phaseB.Quests.RecordObjectiveProgress(1, QuestObjectiveType.GatherResource, "res_timber", 6);
            _phaseB.Quests.RecordObjectiveProgress(2, QuestObjectiveType.GatherResource, "res_timber", 4);
            _phaseB.Quests.RecordObjectiveProgress(2, QuestObjectiveType.BuildStructure, "struct_palisade", 2);

            Assert.IsFalse(_phaseB.Quests.ClaimRewards(3, "q_ally_timber").Success);
            Assert.IsTrue(_phaseB.Quests.ClaimRewards(1, "q_ally_timber").Success);
            Assert.IsTrue(_phaseB.Quests.ClaimRewards(2, "q_ally_timber").Success);
        }

        [Test]
        public void NpcBranchingDialogueAndSchedulesWork()
        {
            _phaseB.Npcs.UpdateNpcSchedules(22);
            Assert.AreEqual(NpcActivityState.Resting, _phaseB.Npcs.GetNpcState("npc_aruna").Activity);

            _phaseB.Npcs.UpdateNpcSchedules(10);
            Assert.AreEqual(NpcActivityState.Working, _phaseB.Npcs.GetNpcState("npc_aruna").Activity);

            var start = _phaseB.Npcs.InteractWithNpc(1, "npc_aruna");
            Assert.IsTrue(start.Success);
            var ruinNode = _phaseB.Npcs.ChooseDialogueOption(1, "c_main");
            Assert.IsTrue(ruinNode.Success);
            var accept = _phaseB.Npcs.ChooseDialogueOption(1, "c_accept_main");
            Assert.IsTrue(accept.Success);
            Assert.IsTrue(_phaseB.Quests.HasActiveQuest(1, "q_main_ruin"));
        }
    }
}
