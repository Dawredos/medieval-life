using MedievalLife.Core;
using MedievalLife.Core.Alliances;
using MedievalLife.Core.Localization;
using MedievalLife.Core.Networking;
using MedievalLife.Core.Persistence;
using MedievalLife.Core.Social.Chat;
using MedievalLife.Core.Social.Friends;
using NUnit.Framework;

namespace MedievalLife.Tests
{
    public sealed class PhaseAIntegrationTests
    {
        private ManualClock _clock;
        private LoopbackNetworkTransport _transport;
        private InMemoryStateStore _store;
        private PhaseARuntime _runtime;

        [SetUp]
        public void SetUp()
        {
            _clock = new ManualClock();
            _transport = new LoopbackNetworkTransport();
            _store = new InMemoryStateStore();
            _runtime = new PhaseARuntime(new NetworkSessionConfig(), new LocalizationService(), _transport, _store, _clock);

            _runtime.ConnectPlayer(1, "Bima");
            _runtime.ConnectPlayer(2, "Sari");
            _runtime.ConnectPlayer(3, "Raka");
            _runtime.ConnectPlayer(4, "Dian");
        }

        [Test]
        public void DefaultsToIndonesianLanguage()
        {
            Assert.AreEqual(LanguageCode.Id, _runtime.Localization.CurrentLanguage);
            Assert.AreEqual("Pemimpin", _runtime.Localization.Get("alliance.role.leader"));
            Assert.AreEqual("Perwira", _runtime.Localization.Get("alliance.role.officer"));
            Assert.AreEqual("Rekrut", _runtime.Localization.Get("alliance.role.recruit"));
        }

        [Test]
        public void EnforcesMaxTenConcurrentPlayers()
        {
            for (ulong id = 5; id <= 10; id++)
            {
                Assert.IsTrue(_runtime.ConnectPlayer(id, "Pemain" + id).Success);
            }

            ServerResult<PlayerIdentity> overflow = _runtime.ConnectPlayer(11, "Kelebihan");
            Assert.IsFalse(overflow.Success);
            Assert.AreEqual(NetworkErrorCode.SessionFull, overflow.ErrorCode);
        }

        [Test]
        public void PartyIsIndependentFromAlliance()
        {
            var allianceRes = _runtime.Alliances.CreateAlliance(1, "Garuda Besi", "Aliansi Utara", new AllianceEmblem { Tag = "GRD" });
            Assert.IsTrue(allianceRes.Success);

            // Player 2 is NOT in the alliance, yet can join Player 1's party.
            var inviteRes = _runtime.Parties.InvitePlayer(1, 2);
            Assert.IsTrue(inviteRes.Success);
            Assert.IsTrue(_runtime.Parties.AcceptInvite(2, inviteRes.Value.InviteId).Success);

            Assert.IsTrue(_runtime.Parties.AreInSameParty(1, 2));
            Assert.IsFalse(_runtime.Alliances.AreInSameAlliance(1, 2));
        }

        [Test]
        public void FriendRequestBlockAndPrivacyWork()
        {
            var req = _runtime.Friends.SendFriendRequest(1, 2);
            Assert.IsTrue(req.Success);
            Assert.IsTrue(_runtime.Friends.AcceptFriendRequest(2, req.Value.RequestId).Success);
            Assert.IsTrue(_runtime.Friends.AreFriends(1, 2));

            Assert.IsTrue(_runtime.Friends.BlockPlayer(2, 1).Success);
            Assert.IsFalse(_runtime.Friends.AreFriends(1, 2));
            Assert.IsFalse(_runtime.Friends.SendFriendRequest(1, 2).Success);

            _runtime.Friends.UpdatePrivacy(3, new PlayerPrivacySettings { AllowFriendRequests = false });
            var blockedByPrivacy = _runtime.Friends.SendFriendRequest(1, 3);
            Assert.IsFalse(blockedByPrivacy.Success);
            Assert.AreEqual(NetworkErrorCode.PrivacyBlocked, blockedByPrivacy.ErrorCode);
        }

        [Test]
        public void AllianceRolesPermissionsAnnouncementsAndPersistence()
        {
            var created = _runtime.Alliances.CreateAlliance(1, "Kesatria Senja", "Penjaga gerbang timur", new AllianceEmblem { Tag = "KSJ" });
            Assert.IsTrue(created.Success);

            var inv2 = _runtime.Alliances.InvitePlayer(1, 2);
            var inv3 = _runtime.Alliances.InvitePlayer(1, 3);
            Assert.IsTrue(_runtime.Alliances.AcceptInvite(2, inv2.Value.InviteId).Success);
            Assert.IsTrue(_runtime.Alliances.AcceptInvite(3, inv3.Value.InviteId).Success);

            // Recruit cannot invite or kick
            Assert.IsFalse(_runtime.Alliances.InvitePlayer(2, 4).Success);
            Assert.IsFalse(_runtime.Alliances.RemoveMember(2, 3).Success);

            // Promote player 2 to Officer
            Assert.IsTrue(_runtime.Alliances.ChangeMemberRole(1, 2, AllianceRole.Officer).Success);
            Assert.IsTrue(_runtime.Alliances.PostAnnouncement(2, "Pertemuan malam ini di balai desa.").Success);

            // Officer cannot kick Leader
            Assert.IsFalse(_runtime.Alliances.RemoveMember(2, 1).Success);

            // Save & reload into a fresh server runtime
            _runtime.SavePersistentState();
            PhaseARuntime reloaded = new PhaseARuntime(new NetworkSessionConfig(), new LocalizationService(), new LoopbackNetworkTransport(), _store, _clock);
            Assert.IsTrue(reloaded.LoadPersistentState());

            Alliance restored = reloaded.Alliances.GetAllianceOfPlayer(1);
            Assert.IsNotNull(restored);
            Assert.AreEqual("Kesatria Senja", restored.Name);
            Assert.AreEqual(3, restored.Members.Count);
            Assert.AreEqual(1, restored.Announcements.Count);

            // Chat check
            _clock.AdvanceSeconds(1);
            var chatRes = _runtime.Chat.SendMessage(2, ChatChannel.Alliance, "Siap siaga!");
            Assert.IsTrue(chatRes.Success);
        }
    }
}
