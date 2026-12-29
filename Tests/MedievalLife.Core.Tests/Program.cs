using System;
using System.Collections.Generic;
using System.IO;
using MedievalLife.Core;
using MedievalLife.Core.Alliances;
using MedievalLife.Core.Combat;
using MedievalLife.Core.Diplomacy;
using MedievalLife.Core.Economy;
using MedievalLife.Core.Extensions;
using MedievalLife.Core.Factions;
using MedievalLife.Core.Localization;
using MedievalLife.Core.Networking;
using MedievalLife.Core.NPC;
using MedievalLife.Core.Persistence;
using MedievalLife.Core.Quests;
using MedievalLife.Core.Social.Chat;
using MedievalLife.Core.Social.Friends;
using MedievalLife.Core.Social.Parties;
using MedievalLife.Core.Territory;
using MedievalLife.Core.Warfare;

namespace MedievalLife.Core.Tests
{
    public static class Program
    {
        private static int _passed;
        private static int _failed;

        public static int Main(string[] args)
        {
            Console.WriteLine("=== MEDIEVAL LIFE - Pengujian Fase A (Server-Authoritative) ===");

            Run("1. Lokalisasi Bahasa Indonesia Default & Fallback", TestLocalizationIndonesianDefault);
            Run("2. Batas Maksimal 10 Pemain Konkuren", TestMaxTenPlayers);
            Run("3. Sistem Pertemanan, Blokir, Privasi & Kedaluwarsa", TestFriendSystem);
            Run("4. Pemisahan Tegas Party vs Aliansi", TestPartyDistinctFromAlliance);
            Run("5. Siklus Hidup Party & Disconnect", TestPartyLifecycleAndDisconnect);
            Run("6. Pembuatan Aliansi, Validasi Nama & Lambang", TestAllianceCreationValidation);
            Run("7. Hierarki 5 Role & Izin Terkonfigurasi", TestAllianceRolesAndPermissions);
            Run("8. Undangan Aliansi, Pengumuman, Transfer & Pembubaran", TestAllianceInvitesAnnouncementsAndTransfer);
            Run("9. Chat Party, Aliansi, Proximity & Rate Limiting", TestChatChannelsAndRateLimit);
            Run("10. Persistensi JSON Atomik Lintas Restart Server", TestJsonPersistenceAcrossRestart);
            Run("11. [Fase B] Quest Utama Berurutan & Cegah Duplikat Hadiah", TestPhaseBSequentialAndNoDuplicateReward);
            Run("12. [Fase B] Quest Bertahan Hidup, Side Cooldown & Eksplorasi", TestPhaseBSurvivalSideCooldownAndExploration);
            Run("13. [Fase B] Quest Party & Batas Waktu (Time Limit)", TestPhaseBPartyQuestAndTimeLimit);
            Run("14. [Fase B] Quest Aliansi Kooperatif & Keamanan Klaim Hadiah", TestPhaseBAllianceQuestAndAuthorization);
            Run("15. [Fase B] NPC, Dialog Bercabang, Jarak & Jadwal Hemat CPU", TestPhaseBNpcDialogueAndSchedules);
            Run("16. [Fase B] Persistensi JSON Quest & Progres Lintas Restart", TestPhaseBPersistenceAcrossRestart);
            Run("17. [Fase C] Faksi, Reputasi, Wilayah Anti-Overlap & Upgrade", TestPhaseCFactionsAndTerritory);
            Run("18. [Fase C/D] Diplomasi, Masa Persiapan Perang & Perlindungan Baru/Offline", TestPhaseCDDiplomacyAndProtection);
            Run("19. [Fase D] Pertarungan Server-Authoritative (Stamina, Shield, Dodge, Durability)", TestPhaseDCombatMechanics);
            Run("20. [Fase D] Pertempuran Terorganisasi & Objektif Perang", TestPhaseDOrganizedWarfare);
            Run("21. [Fase E] Perdagangan Merchant, Escrow P2P Atomik & Gudang Aliansi", TestPhaseEEconomyAndStorage);
            Run("22. [Fase A-E] Persistensi JSON Dunia Lengkap Lintas Restart", TestFullWorldPersistenceAcrossRestart);

            Console.WriteLine();
            Console.WriteLine("Hasil Akhir: " + _passed + " LULUS, " + _failed + " GAGAL.");
            return _failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine("[LULUS] " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("[GAGAL] " + name + " -> " + ex.Message);
            }
        }

        private static void AssertTrue(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        private static void AssertFalse(bool condition, string message)
        {
            if (condition) throw new Exception(message);
        }

        private static void AssertEqual<T>(T expected, T actual, string message)
        {
            if (!Equals(expected, actual))
            {
                throw new Exception(message + " (harap: " + expected + ", dapat: " + actual + ")");
            }
        }

        private static PhaseARuntime CreateRuntime(out ManualClock clock, out LoopbackNetworkTransport transport, IStateStore store)
        {
            clock = new ManualClock(1767000000L);
            transport = new LoopbackNetworkTransport();
            PhaseARuntime rt = new PhaseARuntime(new NetworkSessionConfig(), new LocalizationService(), transport, store, clock);
            return rt;
        }

        private static void TestLocalizationIndonesianDefault()
        {
            LocalizationService loc = new LocalizationService();
            AssertEqual(LanguageCode.Id, loc.CurrentLanguage, "Bahasa default harus Indonesia");
            AssertEqual("Pemimpin", loc.Get("alliance.role.leader"), "Label role Pemimpin salah");
            AssertEqual("Perwira", loc.Get("alliance.role.officer"), "Label role Perwira salah");
            AssertEqual("Veteran", loc.Get("alliance.role.veteran"), "Label role Veteran salah");
            AssertEqual("Anggota", loc.Get("alliance.role.member"), "Label role Anggota salah");
            AssertEqual("Rekrut", loc.Get("alliance.role.recruit"), "Label role Rekrut salah");
            AssertTrue(loc.Format("alliance.created", "Garuda").Contains("Garuda"), "Format string gagal");
            AssertEqual("Leader", loc.Get("alliance.role.leader", LanguageCode.En), "Fallback EN gagal");
            AssertEqual("Pengumuman", loc.Get("ui.alliance.announcements", LanguageCode.En), "Fallback ke ID gagal");
        }

        private static void TestMaxTenPlayers()
        {
            ManualClock clock;
            LoopbackNetworkTransport transport;
            PhaseARuntime rt = CreateRuntime(out clock, out transport, null);

            for (ulong i = 1; i <= 10; i++)
            {
                ServerResult<PlayerIdentity> res = rt.ConnectPlayer(i, "Ksatria" + i);
                AssertTrue(res.Success, "Pemain " + i + " seharusnya bisa masuk");
            }

            AssertEqual(10, rt.OnlinePlayerCount, "Jumlah pemain online harus 10");
            ServerResult<PlayerIdentity> overflow = rt.ConnectPlayer(11, "Lebih");
            AssertFalse(overflow.Success, "Pemain ke-11 harus ditolak");
            AssertEqual(NetworkErrorCode.SessionFull, overflow.ErrorCode, "Kode error harus SessionFull");

            // Disconnect 1, then 11 can enter
            rt.DisconnectPlayer(5);
            AssertEqual(9, rt.OnlinePlayerCount, "Online harus 9");
            AssertTrue(rt.ConnectPlayer(11, "Pengganti").Success, "Pemain ke-11 seharusnya masuk setelah slot kosong");
        }

        private static void TestFriendSystem()
        {
            ManualClock clock;
            LoopbackNetworkTransport transport;
            PhaseARuntime rt = CreateRuntime(out clock, out transport, null);
            rt.ConnectPlayer(1, "Bima");
            rt.ConnectPlayer(2, "Sari");
            rt.ConnectPlayer(3, "Raka");

            AssertFalse(rt.Friends.SendFriendRequest(1, 1).Success, "Tidak boleh tambah diri sendiri");

            ServerResult<FriendRequest> req = rt.Friends.SendFriendRequest(1, 2);
            AssertTrue(req.Success, "Kirim permintaan teman gagal");
            AssertFalse(rt.Friends.SendFriendRequest(1, 2).Success, "Duplikat permintaan harus ditolak");
            AssertTrue(rt.Friends.AcceptFriendRequest(2, req.Value.RequestId).Success, "Terima teman gagal");
            AssertTrue(rt.Friends.AreFriends(1, 2), "Harus sudah berteman");
            AssertEqual(1, rt.Friends.GetFriendList(1).Count, "Daftar teman Bima harus 1");

            // Block removes friendship and prevents new request
            AssertTrue(rt.Friends.BlockPlayer(2, 1).Success, "Blokir gagal");
            AssertFalse(rt.Friends.AreFriends(1, 2), "Blokir harus memutus pertemanan");
            AssertFalse(rt.Friends.SendFriendRequest(1, 2).Success, "Yang diblokir tidak boleh kirim permintaan");

            // Unblock restores ability to request
            AssertTrue(rt.Friends.UnblockPlayer(2, 1).Success, "Buka blokir gagal");

            // Privacy blocks requests
            rt.Friends.UpdatePrivacy(3, new PlayerPrivacySettings { AllowFriendRequests = false });
            ServerResult<FriendRequest> privRes = rt.Friends.SendFriendRequest(1, 3);
            AssertFalse(privRes.Success, "Privasi harus menolak permintaan");
            AssertEqual(NetworkErrorCode.PrivacyBlocked, privRes.ErrorCode, "Kode error privasi salah");

            // Request expiry via ManualClock
            ServerResult<FriendRequest> req2 = rt.Friends.SendFriendRequest(1, 2);
            AssertTrue(req2.Success, "Permintaan baru gagal");
            clock.AdvanceSeconds(rt.Config.FriendRequestExpirySeconds + 5);
            AssertFalse(rt.Friends.AcceptFriendRequest(2, req2.Value.RequestId).Success, "Permintaan kedaluwarsa harus gagal");
        }

        private static void TestPartyDistinctFromAlliance()
        {
            ManualClock clock;
            LoopbackNetworkTransport transport;
            PhaseARuntime rt = CreateRuntime(out clock, out transport, null);
            rt.ConnectPlayer(1, "Bima");
            rt.ConnectPlayer(2, "Sari");
            rt.ConnectPlayer(3, "Raka");

            AssertTrue(rt.Alliances.CreateAlliance(1, "Garuda Besi", "Penjaga utara", new AllianceEmblem { Tag = "GRD" }).Success, "Buat aliansi gagal");
            AssertTrue(rt.Alliances.CreateAlliance(2, "Elang Emas", "Penjaga selatan", new AllianceEmblem { Tag = "ELG" }).Success, "Buat aliansi 2 gagal");

            // Different alliances AND unallied player 3 can join the SAME temporary party
            ServerResult<PartyInvite> inv2 = rt.Parties.InvitePlayer(1, 2);
            ServerResult<PartyInvite> inv3 = rt.Parties.InvitePlayer(1, 3);
            AssertTrue(inv2.Success && inv3.Success, "Undangan party lintas aliansi gagal");
            AssertTrue(rt.Parties.AcceptInvite(2, inv2.Value.InviteId).Success, "Terima party 2 gagal");
            AssertTrue(rt.Parties.AcceptInvite(3, inv3.Value.InviteId).Success, "Terima party 3 gagal");

            AssertTrue(rt.Parties.AreInSameParty(1, 2), "Harus satu party");
            AssertTrue(rt.Parties.AreInSameParty(1, 3), "Harus satu party dengan pemain tanpa aliansi");
            AssertFalse(rt.Alliances.AreInSameAlliance(1, 2), "Tidak boleh otomatis satu aliansi");
            AssertFalse(rt.Alliances.AreInSameAlliance(1, 3), "Tidak boleh otomatis satu aliansi");
        }

        private static void TestPartyLifecycleAndDisconnect()
        {
            ManualClock clock;
            LoopbackNetworkTransport transport;
            PhaseARuntime rt = CreateRuntime(out clock, out transport, null);
            rt.ConnectPlayer(1, "Bima");
            rt.ConnectPlayer(2, "Sari");
            rt.ConnectPlayer(3, "Raka");

            ServerResult<PartyInvite> inv2 = rt.Parties.InvitePlayer(1, 2);
            ServerResult<PartyInvite> inv3 = rt.Parties.InvitePlayer(1, 3);
            rt.Parties.AcceptInvite(2, inv2.Value.InviteId);
            rt.Parties.AcceptInvite(3, inv3.Value.InviteId);

            AssertFalse(rt.Parties.KickMember(2, 3).Success, "Non-pemimpin party tidak boleh kick");
            AssertTrue(rt.Parties.KickMember(1, 3).Success, "Pemimpin party harus bisa kick");

            // Disconnecting leader transfers leadership to remaining member
            rt.DisconnectPlayer(1);
            Party p = rt.Parties.GetPartyOfPlayer(2);
            AssertTrue(p != null && p.LeaderId == 2, "Kepemimpinan party harus pindah ke Sari saat Bima disconnect");

            AssertTrue(rt.Parties.DisbandParty(2).Success, "Sari harus bisa membubarkan party");
            AssertTrue(rt.Parties.GetPartyOfPlayer(2) == null, "Party harus hilang");
        }

        private static void TestAllianceCreationValidation()
        {
            ManualClock clock;
            LoopbackNetworkTransport transport;
            PhaseARuntime rt = CreateRuntime(out clock, out transport, null);
            rt.ConnectPlayer(1, "Bima");
            rt.ConnectPlayer(2, "Sari");

            AssertFalse(rt.Alliances.CreateAlliance(1, "ab", "", new AllianceEmblem { Tag = "ML" }).Success, "Nama terlalu pendek harus ditolak");
            AssertFalse(rt.Alliances.CreateAlliance(1, "Valid Name", "", new AllianceEmblem { Tag = "X!" }).Success, "Tag tidak valid harus ditolak");

            AssertTrue(rt.Alliances.CreateAlliance(1, "Nusantara", "Aliansi damai", new AllianceEmblem { Tag = "nus" }).Success, "Buat aliansi gagal");
            AssertEqual("NUS", rt.Alliances.GetAllianceOfPlayer(1).Emblem.Tag, "Tag harus uppercase");
            AssertFalse(rt.Alliances.CreateAlliance(2, "nusantara", "", new AllianceEmblem { Tag = "NS2" }).Success, "Nama duplikat case-insensitive harus ditolak");
        }

        private static void TestAllianceRolesAndPermissions()
        {
            ManualClock clock;
            LoopbackNetworkTransport transport;
            PhaseARuntime rt = CreateRuntime(out clock, out transport, null);
            rt.ConnectPlayer(1, "Bima");
            rt.ConnectPlayer(2, "Sari");
            rt.ConnectPlayer(3, "Raka");
            rt.ConnectPlayer(4, "Dian");

            rt.Alliances.CreateAlliance(1, "Bintang Timur", "Timur bersatu", new AllianceEmblem { Tag = "BTM" });
            var inv2 = rt.Alliances.InvitePlayer(1, 2);
            var inv3 = rt.Alliances.InvitePlayer(1, 3);
            rt.Alliances.AcceptInvite(2, inv2.Value.InviteId);
            rt.Alliances.AcceptInvite(3, inv3.Value.InviteId);

            // Both start as Recruit
            AssertEqual(AllianceRole.Recruit, rt.Alliances.GetAllianceOfPlayer(1).FindMember(2).Role, "Anggota baru harus mulai sebagai Rekrut");
            AssertFalse(rt.Alliances.InvitePlayer(2, 4).Success, "Rekrut tidak boleh mengundang");
            AssertFalse(rt.Alliances.PostAnnouncement(2, "Tes").Success, "Rekrut tidak boleh membuat pengumuman");
            AssertFalse(rt.Alliances.HasPermission(2, AlliancePermission.AccessSharedFacilities), "Rekrut default tidak punya akses fasilitas bersama");

            // Promote 2 to Officer, 3 to Veteran
            AssertTrue(rt.Alliances.ChangeMemberRole(1, 2, AllianceRole.Officer).Success, "Promosi Perwira gagal");
            AssertTrue(rt.Alliances.ChangeMemberRole(1, 3, AllianceRole.Veteran).Success, "Promosi Veteran gagal");
            AssertTrue(rt.Alliances.HasPermission(3, AlliancePermission.AccessSharedFacilities), "Veteran harus punya akses fasilitas bersama");

            // Officer can invite & remove lower rank, CANNOT remove Leader
            AssertTrue(rt.Alliances.InvitePlayer(2, 4).Success, "Perwira harus bisa mengundang");
            AssertFalse(rt.Alliances.RemoveMember(2, 1).Success, "Perwira tidak boleh keluarkan Pemimpin");
            AssertTrue(rt.Alliances.RemoveMember(2, 3).Success, "Perwira harus bisa keluarkan Veteran");

            // Configurable permission: block DisbandAlliance escalation to non-leader
            AssertFalse(rt.Alliances.UpdateRolePermissions(1, AllianceRole.Leader, AlliancePermission.None).Success, "Tidak boleh ubah izin Pemimpin");
            AssertTrue(rt.Alliances.UpdateRolePermissions(1, AllianceRole.Officer, AlliancePermission.DisbandAlliance | AlliancePermission.InviteMembers).Success, "Update izin Perwira gagal");
            AssertFalse(rt.Alliances.HasPermission(2, AlliancePermission.DisbandAlliance), "Izin DisbandAlliance tidak boleh diberikan ke non-Pemimpin");
        }

        private static void TestAllianceInvitesAnnouncementsAndTransfer()
        {
            ManualClock clock;
            LoopbackNetworkTransport transport;
            PhaseARuntime rt = CreateRuntime(out clock, out transport, null);
            rt.ConnectPlayer(1, "Bima");
            rt.ConnectPlayer(2, "Sari");

            rt.Alliances.CreateAlliance(1, "Prahara", "Deskripsi awal", new AllianceEmblem { Tag = "PRH" });
            var inv = rt.Alliances.InvitePlayer(1, 2);
            AssertTrue(rt.Alliances.AcceptInvite(2, inv.Value.InviteId).Success, "Terima undangan gagal");

            var ann = rt.Alliances.PostAnnouncement(1, "Pertemuan malam ini.");
            AssertTrue(ann.Success, "Buat pengumuman gagal");
            AssertEqual(1, rt.Alliances.GetAllianceOfPlayer(1).Announcements.Count, "Jumlah pengumuman harus 1");

            // Leader cannot leave before transfer/disband
            AssertFalse(rt.Alliances.LeaveAlliance(1).Success, "Pemimpin tidak boleh keluar langsung");
            AssertTrue(rt.Alliances.TransferLeadership(1, 2).Success, "Transfer kepemimpinan gagal");
            AssertEqual(2UL, rt.Alliances.GetAllianceOfPlayer(1).LeaderId, "Sari harus jadi pemimpin baru");
            AssertTrue(rt.Alliances.LeaveAlliance(1).Success, "Eks-pemimpin sekarang harus bisa keluar");

            // Disband clears alliance cleanly
            AssertTrue(rt.Alliances.DisbandAlliance(2).Success, "Pembubaran gagal");
            AssertTrue(rt.Alliances.GetAllianceOfPlayer(2) == null, "Aliansi harus sudah tiada");
        }

        private static void TestChatChannelsAndRateLimit()
        {
            ManualClock clock;
            LoopbackNetworkTransport transport;
            PhaseARuntime rt = CreateRuntime(out clock, out transport, null);
            rt.ConnectPlayer(1, "Bima");
            rt.ConnectPlayer(2, "Sari");
            rt.ConnectPlayer(3, "Raka");

            rt.UpdatePlayerPosition(1, 0, 0, 0);
            rt.UpdatePlayerPosition(2, 10, 0, 0);  // inside 25m
            rt.UpdatePlayerPosition(3, 100, 0, 0); // outside 25m

            rt.Alliances.CreateAlliance(1, "Lembah Hijau", "", new AllianceEmblem { Tag = "LMH" });
            var inv = rt.Alliances.InvitePlayer(1, 2);
            rt.Alliances.AcceptInvite(2, inv.Value.InviteId);

            AssertTrue(rt.Chat.SendMessage(1, ChatChannel.Alliance, "Halo sekutu!").Success, "Chat aliansi gagal");
            AssertFalse(rt.Chat.SendMessage(1, ChatChannel.Alliance, "Spam cepat").Success, "Rate limit harus aktif");
            AssertFalse(rt.Chat.SendMessage(3, ChatChannel.Alliance, "Menyusup").Success, "Non-anggota tidak boleh chat aliansi");

            clock.AdvanceMilliseconds(600);
            AssertTrue(rt.Chat.SendMessage(1, ChatChannel.Proximity, "Ada orang di dekat?").Success, "Chat sekitar gagal");
            // Check transport inbox: player 2 received proximity, player 3 did not
            bool p2Got = false;
            bool p3Got = false;
            foreach (var env in transport.GetInbox(2))
            {
                if (env.EventKind == NetworkEventKind.ChatMessageReceived && env.PayloadKey == "Ada orang di dekat?") p2Got = true;
            }
            foreach (var env in transport.GetInbox(3))
            {
                if (env.EventKind == NetworkEventKind.ChatMessageReceived && env.PayloadKey == "Ada orang di dekat?") p3Got = true;
            }
            AssertTrue(p2Got, "Pemain dalam radius harus terima chat sekitar");
            AssertFalse(p3Got, "Pemain di luar radius tidak boleh terima chat sekitar");
        }

        private static void TestJsonPersistenceAcrossRestart()
        {
            string tempFile = Path.Combine(Path.GetTempPath(), "medieval_life_phase_a_test_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                JsonFileStateStore store = new JsonFileStateStore(tempFile);
                ManualClock clock;
                LoopbackNetworkTransport transport;
                PhaseARuntime rt = CreateRuntime(out clock, out transport, store);

                rt.ConnectPlayer(1, "Bima");
                rt.ConnectPlayer(2, "Sari");
                var req = rt.Friends.SendFriendRequest(1, 2);
                rt.Friends.AcceptFriendRequest(2, req.Value.RequestId);

                rt.Parties.CreateParty(1); // Ephemeral - should NOT persist
                rt.Alliances.CreateAlliance(1, "Kerajaan Senja", "Benteng Barat", new AllianceEmblem { Tag = "KSJ" });
                var ainv = rt.Alliances.InvitePlayer(1, 2);
                rt.Alliances.AcceptInvite(2, ainv.Value.InviteId);
                rt.Alliances.ChangeMemberRole(1, 2, AllianceRole.Officer);
                rt.Alliances.PostAnnouncement(2, "Kumpulkan kayu di gudang.");
                rt.SavePersistentState();

                // Simulate full server restart
                PhaseARuntime restarted = CreateRuntime(out clock, out transport, store);
                AssertTrue(restarted.LoadPersistentState(), "Load snapshot JSON gagal");
                AssertTrue(restarted.Friends.AreFriends(1, 2), "Pertemanan harus bertahan");
                AssertTrue(restarted.Parties.GetPartyOfPlayer(1) == null, "Party sementara tidak boleh bertahan");

                Alliance restored = restarted.Alliances.GetAllianceOfPlayer(1);
                AssertTrue(restored != null, "Aliansi harus bertahan");
                AssertEqual("Kerajaan Senja", restored.Name, "Nama aliansi salah");
                AssertEqual(AllianceRole.Officer, restored.FindMember(2).Role, "Pangkat Perwira harus bertahan");
                AssertEqual(1, restored.Announcements.Count, "Pengumuman harus bertahan");
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
                if (File.Exists(tempFile + ".bak")) File.Delete(tempFile + ".bak");
            }
        }

        private static PhaseBRuntime CreatePhaseBRuntime(out ManualClock clock, out LoopbackNetworkTransport transport, IStateStore storeA, IPhaseBStateStore storeB)
        {
            PhaseARuntime a = CreateRuntime(out clock, out transport, storeA);
            return new PhaseBRuntime(a, storeB, true);
        }

        private static void TestPhaseBSequentialAndNoDuplicateReward()
        {
            ManualClock clock;
            LoopbackNetworkTransport transport;
            PhaseBRuntime b = CreatePhaseBRuntime(out clock, out transport, null, null);
            b.PhaseA.ConnectPlayer(1, "Bima");

            AssertTrue(b.Quests.AcceptQuest(1, "q_main_ruin").Success, "Terima quest utama gagal");

            // Objective 2 cannot advance before Objective 1
            AssertEqual(0, b.Quests.RecordObjectiveProgress(1, QuestObjectiveType.VisitLocation, "loc_north_ruin", 1), "Urutan objektif harus dijaga");

            // Talk to Aruna triggers Objective 1
            AssertTrue(b.Npcs.InteractWithNpc(1, "npc_aruna").Success, "Interaksi Aruna gagal");
            AssertEqual(1, b.Quests.RecordObjectiveProgress(1, QuestObjectiveType.VisitLocation, "loc_north_ruin", 1), "Objektif 2 gagal");
            AssertEqual(1, b.Quests.RecordObjectiveProgress(1, QuestObjectiveType.CollectItem, "item_ancient_scroll", 1), "Objektif 3 gagal");

            ServerResult<QuestRewardReceipt> r1 = b.Quests.ClaimRewards(1, "q_main_ruin");
            AssertTrue(r1.Success, "Klaim pertama harus berhasil");
            PlayerProgressionRecord prog = b.Quests.GetOrCreateProgression(1);
            AssertEqual(60, prog.Currency, "Koin harus 60");
            AssertEqual(150, prog.Experience, "XP harus 150");
            AssertEqual(2, prog.Level, "Level harus naik ke 2");
            AssertEqual(25, prog.Reputation, "Reputasi harus 25");
            AssertEqual(25, b.PhaseA.GetPlayer(1).Reputation, "Reputasi profil pemain harus sinkron");
            AssertTrue(prog.UnlockedCosmetics.Contains("cloak_mandala_explorer"), "Kosmetik harus terbuka");

            // Duplicate claim & repeat of Once quest blocked
            AssertFalse(b.Quests.ClaimRewards(1, "q_main_ruin").Success, "Klaim duplikat harus ditolak");
            AssertFalse(b.Quests.AcceptQuest(1, "q_main_ruin").Success, "Quest Once tidak boleh diulang");
        }

        private static void TestPhaseBSurvivalSideCooldownAndExploration()
        {
            ManualClock clock;
            LoopbackNetworkTransport transport;
            PhaseBRuntime b = CreatePhaseBRuntime(out clock, out transport, null, null);
            b.PhaseA.ConnectPlayer(1, "Bima");

            // Side quest repeatable with cooldown
            AssertTrue(b.Quests.AcceptQuest(1, "q_side_blacksmith").Success, "Terima quest pandai besi gagal");
            b.Quests.RecordObjectiveProgress(1, QuestObjectiveType.GatherResource, "res_iron_ore", 5);
            b.Quests.RecordObjectiveProgress(1, QuestObjectiveType.DeliverItem, "npc_darmo", 1);
            AssertTrue(b.Quests.ClaimRewards(1, "q_side_blacksmith").Success, "Klaim quest pandai besi gagal");
            AssertEqual(2, b.Quests.GetOrCreateProgression(1).GetItemCount("mat_tempered_ingot"), "Material crafting harus bertambah");

            ServerResult<QuestInstance> cdRes = b.Quests.AcceptQuest(1, "q_side_blacksmith");
            AssertFalse(cdRes.Success, "Cooldown harus mencegah pengulangan cepat");
            AssertEqual(NetworkErrorCode.RateLimited, cdRes.ErrorCode, "Kode cooldown harus RateLimited");

            clock.AdvanceSeconds(3601);
            AssertTrue(b.Quests.AcceptQuest(1, "q_side_blacksmith").Success, "Setelah cooldown habis harus bisa diterima lagi");

            // Exploration & Survival
            AssertTrue(b.Quests.AcceptQuest(1, "q_exp_cave").Success, "Terima quest eksplorasi gagal");
            b.Quests.RecordObjectiveProgress(1, QuestObjectiveType.VisitLocation, "loc_mist_cave", 1);
            AssertTrue(b.Quests.ClaimRewards(1, "q_exp_cave").Success, "Klaim quest eksplorasi gagal");

            AssertTrue(b.Quests.AcceptQuest(1, "q_surv_shelter").Success, "Terima quest survival gagal");
            AssertTrue(b.Quests.AbandonQuest(1, "q_surv_shelter").Success, "Meninggalkan quest gagal");
        }

        private static void TestPhaseBPartyQuestAndTimeLimit()
        {
            ManualClock clock;
            LoopbackNetworkTransport transport;
            PhaseBRuntime b = CreatePhaseBRuntime(out clock, out transport, null, null);
            b.PhaseA.ConnectPlayer(1, "Bima");
            b.PhaseA.ConnectPlayer(2, "Sari");

            // Requires party
            AssertFalse(b.Quests.AcceptQuest(1, "q_war_patrol").Success, "Quest perang harus butuh party");

            var pinv = b.PhaseA.Parties.InvitePlayer(1, 2);
            b.PhaseA.Parties.AcceptInvite(2, pinv.Value.InviteId);

            AssertTrue(b.Quests.AcceptQuest(1, "q_war_patrol").Success, "Terima quest party gagal");
            clock.AdvanceSeconds(905); // exceeds 900s limit
            b.Quests.PruneAndExpireTimedQuests();
            AssertEqual(0, b.Quests.GetActiveQuestsForPlayer(1).Count, "Quest kedaluwarsa harus gagal dan hilang dari aktif");
        }

        private static void TestPhaseBAllianceQuestAndAuthorization()
        {
            ManualClock clock;
            LoopbackNetworkTransport transport;
            PhaseBRuntime b = CreatePhaseBRuntime(out clock, out transport, null, null);
            b.PhaseA.ConnectPlayer(1, "Bima");
            b.PhaseA.ConnectPlayer(2, "Sari");
            b.PhaseA.ConnectPlayer(3, "Penyusup");

            AssertFalse(b.Quests.AcceptQuest(1, "q_ally_timber").Success, "Harus butuh aliansi");

            b.PhaseA.Alliances.CreateAlliance(1, "Garuda Besi", "Aliansi", new AllianceEmblem { Tag = "GRD" });
            var inv2 = b.PhaseA.Alliances.InvitePlayer(1, 2);
            b.PhaseA.Alliances.AcceptInvite(2, inv2.Value.InviteId);

            AssertTrue(b.Quests.AcceptQuest(1, "q_ally_timber").Success, "Terima quest aliansi gagal");
            // Cooperative contributions across players 1 & 2
            b.Quests.RecordObjectiveProgress(3, QuestObjectiveType.GatherResource, "res_timber", 10); // ignored!
            AssertEqual(0, b.Quests.GetActiveQuestsForPlayer(1)[0].FindProgress("obj_ally_wood").CurrentAmount, "Non-anggota tidak boleh menyumbang progres");

            b.Quests.RecordObjectiveProgress(1, QuestObjectiveType.GatherResource, "res_timber", 6);
            b.Quests.RecordObjectiveProgress(2, QuestObjectiveType.GatherResource, "res_timber", 4);
            b.Quests.RecordObjectiveProgress(2, QuestObjectiveType.BuildStructure, "struct_palisade", 2);

            AssertFalse(b.Quests.ClaimRewards(3, "q_ally_timber").Success, "Penyusup tidak boleh klaim hadiah aliansi");
            AssertTrue(b.Quests.ClaimRewards(1, "q_ally_timber").Success, "Pemimpin aliansi gagal klaim");
            AssertFalse(b.Quests.ClaimRewards(1, "q_ally_timber").Success, "Klaim ulang oleh pemain 1 harus ditolak");
            AssertTrue(b.Quests.ClaimRewards(2, "q_ally_timber").Success, "Anggota sah gagal klaim");
            AssertEqual(50, b.PhaseA.Alliances.GetAllianceOfPlayer(1).FindMember(1).ContributionPoints, "Kontribusi aliansi harus bertambah");
        }

        private static void TestPhaseBNpcDialogueAndSchedules()
        {
            ManualClock clock;
            LoopbackNetworkTransport transport;
            PhaseBRuntime b = CreatePhaseBRuntime(out clock, out transport, null, null);
            b.PhaseA.ConnectPlayer(1, "Bima");

            // Schedule test
            b.Npcs.UpdateNpcSchedules(22);
            AssertEqual(NpcActivityState.Resting, b.Npcs.GetNpcState("npc_aruna").Activity, "Jadwal malam harus Resting");
            b.Npcs.UpdateNpcSchedules(10);
            AssertEqual(NpcActivityState.Working, b.Npcs.GetNpcState("npc_aruna").Activity, "Jadwal pagi harus Working");

            // Distance check
            b.PhaseA.UpdatePlayerPosition(1, 50, 0, 50);
            AssertFalse(b.Npcs.InteractWithNpc(1, "npc_aruna").Success, "Terlalu jauh harus ditolak");

            // Dialogue branching -> accept quest
            b.PhaseA.UpdatePlayerPosition(1, 0, 0, 0);
            var start = b.Npcs.InteractWithNpc(1, "npc_aruna");
            AssertTrue(start.Success, "Mulai dialog gagal");
            var ruin = b.Npcs.ChooseDialogueOption(1, "c_main");
            AssertTrue(ruin.Success && ruin.Value.TextKey == "dlg.aruna.ruin", "Cabang dialog gagal");
            var accept = b.Npcs.ChooseDialogueOption(1, "c_accept_main");
            AssertTrue(accept.Success && b.Quests.HasActiveQuest(1, "q_main_ruin"), "Dialog gagal menerima quest");

            // Conditional alliance choice hidden when player has no alliance
            b.PhaseA.UpdatePlayerPosition(1, 25, 0, 0);
            var wiraView = b.Npcs.InteractWithNpc(1, "npc_wira");
            AssertTrue(wiraView.Success, "Interaksi Kapten Wira gagal");
            bool foundAllyChoice = false;
            for (int i = 0; i < wiraView.Value.AvailableChoices.Count; i++)
            {
                if (wiraView.Value.AvailableChoices[i].ChoiceId == "c_ally") foundAllyChoice = true;
            }
            AssertFalse(foundAllyChoice, "Opsi aliansi harus tersembunyi tanpa aliansi");
        }

        private static void TestPhaseBPersistenceAcrossRestart()
        {
            string fileA = Path.Combine(Path.GetTempPath(), "ml_a_" + Guid.NewGuid().ToString("N") + ".json");
            string fileB = Path.Combine(Path.GetTempPath(), "ml_b_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                ManualClock clock;
                LoopbackNetworkTransport transport;
                PhaseBRuntime b = CreatePhaseBRuntime(out clock, out transport, new JsonFileStateStore(fileA), new JsonPhaseBStateStore(fileB));
                b.PhaseA.ConnectPlayer(1, "Bima");
                b.Quests.AcceptQuest(1, "q_surv_shelter");
                b.Quests.RecordObjectiveProgress(1, QuestObjectiveType.GatherResource, "res_wood", 3);
                b.SavePersistentState();

                PhaseBRuntime restarted = CreatePhaseBRuntime(out clock, out transport, new JsonFileStateStore(fileA), new JsonPhaseBStateStore(fileB));
                AssertTrue(restarted.LoadPersistentState(), "Muat ulang Phase B gagal");
                AssertTrue(restarted.Quests.HasActiveQuest(1, "q_surv_shelter"), "Quest aktif harus bertahan");
                AssertEqual(3, restarted.Quests.GetActiveQuestsForPlayer(1)[0].FindProgress("obj_gather_wood").CurrentAmount, "Progres objektif harus bertahan");
            }
            finally
            {
                if (File.Exists(fileA)) File.Delete(fileA);
                if (File.Exists(fileA + ".bak")) File.Delete(fileA + ".bak");
                if (File.Exists(fileB)) File.Delete(fileB);
                if (File.Exists(fileB + ".bak")) File.Delete(fileB + ".bak");
            }
        }

        private static MedievalLifeWorldRuntime CreateWorld(out ManualClock clock, IStateStore sA, IPhaseBStateStore sB, IPhaseCDEStateStore sW)
        {
            LoopbackNetworkTransport transport;
            PhaseBRuntime b = CreatePhaseBRuntime(out clock, out transport, sA, sB);
            return new MedievalLifeWorldRuntime(b.PhaseA, b, sW);
        }

        private static void TestPhaseCFactionsAndTerritory()
        {
            ManualClock clock;
            MedievalLifeWorldRuntime w = CreateWorld(out clock, null, null, null);
            w.PhaseA.ConnectPlayer(1, "Bima");
            w.PhaseA.ConnectPlayer(2, "Sari");
            w.PhaseA.Alliances.CreateAlliance(1, "Garuda Besi", "", new AllianceEmblem { Tag = "GRD" });
            w.PhaseA.Alliances.CreateAlliance(2, "Elang Emas", "", new AllianceEmblem { Tag = "ELG" });

            AssertEqual(5, w.Factions.GetAllFactions().Count, "Harus ada 5 faksi awal");
            AssertEqual(DiplomaticRelation.AtWar, w.Factions.GetFactionRelation("fac_kingdom_mandala", "fac_hostile_kabut"), "Relasi faksi awal salah");
            AssertTrue(w.Factions.ModifyReputation(1, false, "fac_village_damai", 35).Success, "Update reputasi gagal");
            AssertEqual(ReputationStanding.Friendly, FactionService.GetStanding(w.Factions.GetReputation(1, false, "fac_village_damai")), "Tier reputasi harus Friendly");

            var s1 = w.Territories.FoundSettlement(1, "Benteng Utara", 0, 0, 40f);
            AssertTrue(s1.Success, "Pendirian permukiman gagal");
            AssertFalse(w.Territories.FoundSettlement(2, "Tumpang", 30, 0, 40f).Success, "Wilayah bertumpang tindih harus ditolak");
            AssertFalse(w.Territories.ValidateBuildPermission(2, 0, 0).Success, "Orang luar tidak boleh membangun");
            AssertTrue(w.Territories.ValidateBuildPermission(1, 5, 5).Success, "Pemimpin aliansi harus boleh membangun");

            AssertTrue(w.Territories.DepositResources(1, s1.Value.SettlementId, 60, 40, 0).Success, "Setor sumber daya gagal");
            AssertTrue(w.Territories.UpgradeSettlement(1, s1.Value.SettlementId).Success, "Upgrade permukiman gagal");
            AssertEqual(2, s1.Value.Tier, "Tier harus naik ke 2");
            AssertTrue(w.Territories.BuildDefensiveStructure(1, s1.Value.SettlementId, DefensiveStructureType.WatchTower, 10, 10).Success, "Bangun menara gagal");
        }

        private static void TestPhaseCDDiplomacyAndProtection()
        {
            ManualClock clock;
            MedievalLifeWorldRuntime w = CreateWorld(out clock, null, null, null);
            w.PhaseA.ConnectPlayer(1, "Bima");
            w.PhaseA.ConnectPlayer(2, "Sari");
            w.PhaseA.Alliances.CreateAlliance(1, "Garuda", "", new AllianceEmblem { Tag = "GRD" });
            w.PhaseA.Alliances.CreateAlliance(2, "Elang", "", new AllianceEmblem { Tag = "ELG" });
            var sDef = w.Territories.FoundSettlement(2, "Benteng Selatan", 300, 0, 40f);

            // Leader declares war -> enters preparation window
            AssertTrue(w.Diplomacy.DeclareWar(1, 2).Success, "Deklarasi perang gagal");
            AssertTrue(w.Diplomacy.IsInWarPreparation(1, 2), "Harus masuk masa persiapan");
            AssertFalse(w.Diplomacy.IsWarActive(1, 2), "Perang belum aktif saat persiapan");

            // Cannot attack during preparation OR new-settlement shield
            AssertFalse(w.Warfare.StartBattle(1, 2, sDef.Value.SettlementId, WarObjectiveType.CaptureObjective, 600).Success, "Tidak boleh serang saat persiapan");
            clock.AdvanceSeconds(w.Diplomacy.Config.WarPreparationSeconds + 10);
            AssertTrue(w.Diplomacy.IsWarActive(1, 2), "Perang harus aktif setelah persiapan");
            AssertFalse(w.Warfare.StartBattle(1, 2, sDef.Value.SettlementId, WarObjectiveType.CaptureObjective, 600).Success, "Perisai permukiman baru harus melindungi");

            // After shield expires, offline defender protection still applies
            clock.AdvanceSeconds(w.Diplomacy.Config.NewSettlementProtectionSeconds + 10);
            w.PhaseA.DisconnectPlayer(2);
            AssertTrue(w.Territories.IsProtectedFromAttack(sDef.Value), "Pemain offline harus terlindungi");

            // Peace proposal -> truce
            w.PhaseA.ConnectPlayer(2, "Sari");
            var prop = w.Diplomacy.ProposePeace(1, 2, 3600, "Gencatan");
            AssertTrue(prop.Success, "Proposal damai gagal");
            AssertTrue(w.Diplomacy.AcceptPeace(2, prop.Value.ProposalId).Success, "Terima damai gagal");
            AssertEqual(DiplomaticRelation.Truce, w.Diplomacy.GetRelation(1, 2), "Relasi harus Truce");
            AssertFalse(w.Diplomacy.DeclareWar(1, 2).Success, "Tidak boleh deklarasi perang saat Truce");
        }

        private static void TestPhaseDCombatMechanics()
        {
            ManualClock clock;
            MedievalLifeWorldRuntime w = CreateWorld(out clock, null, null, null);
            w.PhaseA.ConnectPlayer(1, "Bima");
            w.PhaseA.ConnectPlayer(2, "Sari");
            w.PhaseA.UpdatePlayerPosition(1, 0, 0, 0);
            w.PhaseA.UpdatePlayerPosition(2, 1.5f, 0, 0);

            AssertTrue(w.Combat.EquipItem(1, "wpn_iron_sword", 100).Success, "Pasang pedang gagal");
            AssertTrue(w.Combat.EquipItem(2, "shd_iron", 100).Success, "Pasang perisai gagal");
            AssertTrue(w.Combat.EquipItem(2, "arm_leather", 100).Success, "Pasang zirah gagal");

            // Dodge avoids hit
            AssertTrue(w.Combat.TryDodge(2).Success, "Dodge gagal");
            var dodged = w.Combat.ResolveAttack(1, 2);
            AssertTrue(dodged.Success && dodged.Value.WasDodged && dodged.Value.FinalDamage == 0, "Serangan harus berhasil dihindari");

            // Wait for dodge & attack cooldown, test shield block
            clock.AdvanceMilliseconds(800);
            AssertTrue(w.Combat.SetBlocking(2, true).Success, "Set block gagal");
            var blocked = w.Combat.ResolveAttack(1, 2);
            AssertTrue(blocked.Success && blocked.Value.WasBlocked, "Serangan harus ditahan perisai");
            AssertTrue(w.Combat.GetOrCreateState(1).GetSlot(EquipmentSlot.MainHand).CurrentDurability < 100, "Durability senjata harus berkurang");

            // Out of range blocked
            clock.AdvanceMilliseconds(800);
            w.PhaseA.UpdatePlayerPosition(2, 20f, 0, 0);
            AssertFalse(w.Combat.ResolveAttack(1, 2).Success, "Luar jangkauan harus ditolak");
        }

        private static void TestPhaseDOrganizedWarfare()
        {
            ManualClock clock;
            MedievalLifeWorldRuntime w = CreateWorld(out clock, null, null, null);
            w.PhaseA.ConnectPlayer(1, "Bima");
            w.PhaseA.ConnectPlayer(2, "Sari");
            w.PhaseA.Alliances.CreateAlliance(1, "Garuda", "", new AllianceEmblem { Tag = "GRD" });
            w.PhaseA.Alliances.CreateAlliance(2, "Elang", "", new AllianceEmblem { Tag = "ELG" });

            w.Diplomacy.DeclareWar(1, 2);
            clock.AdvanceSeconds(w.Diplomacy.Config.WarPreparationSeconds + 10);

            var battle = w.Warfare.StartBattle(1, 2, 0, WarObjectiveType.SecureLocation, 600);
            AssertTrue(battle.Success, "Mulai pertempuran gagal");
            AssertTrue(w.Warfare.AdvanceObjective(1, battle.Value.BattleId, "obj_primary", 100).Success, "Update objektif gagal");
            AssertEqual(BattleState.Ended, battle.Value.State, "Pertempuran harus berakhir saat objektif 100%");
            AssertEqual(1UL, battle.Value.WinnerAllianceId, "Pemenang harus aliansi 1");
            AssertTrue(w.Diplomacy.GetWarHistory().Count > 0, "Riwayat perang harus tercatat");
        }

        private static void TestPhaseEEconomyAndStorage()
        {
            ManualClock clock;
            MedievalLifeWorldRuntime w = CreateWorld(out clock, null, null, null);
            w.PhaseA.ConnectPlayer(1, "Bima");
            w.PhaseA.ConnectPlayer(2, "Sari");
            w.PhaseA.Alliances.CreateAlliance(1, "Garuda", "", new AllianceEmblem { Tag = "GRD" });

            var w1 = w.PhaseB.Quests.GetOrCreateProgression(1);
            var w2 = w.PhaseB.Quests.GetOrCreateProgression(2);
            w1.Currency = 100;

            // Merchant buy & sell
            AssertTrue(w.Economy.BuyFromMerchant(1, "res_iron_ore", 5).Success, "Beli dari merchant gagal");
            AssertEqual(60, w1.Currency, "Sisa koin harus 60");
            AssertTrue(w.Economy.SellToMerchant(1, "res_iron_ore", 1).Success, "Jual ke merchant gagal");
            AssertEqual(64, w1.Currency, "Koin setelah jual harus 64");

            // P2P escrow atomic trade
            w2.Currency = 20;
            var trade = w.Economy.StartPlayerTrade(1, 2);
            AssertTrue(trade.Success, "Mulai trade gagal");
            AssertTrue(w.Economy.SetTradeOffer(1, trade.Value.TradeId, 0, new List<TradeOfferItem> { new TradeOfferItem { ItemId = "res_iron_ore", Quantity = 2 } }).Success, "Offer A gagal");
            AssertTrue(w.Economy.SetTradeOffer(2, trade.Value.TradeId, 15, null).Success, "Offer B gagal");
            AssertTrue(w.Economy.ConfirmTrade(1, trade.Value.TradeId).Success, "Konfirmasi A gagal");
            AssertTrue(w.Economy.ConfirmTrade(2, trade.Value.TradeId).Success, "Konfirmasi B gagal");
            AssertEqual(2, w2.GetItemCount("res_iron_ore"), "Sari harus terima 2 bijih besi");
            AssertEqual(79, w1.Currency, "Bima harus terima 15 koin");

            // Alliance storage permission check & audit log
            AssertTrue(w.Economy.DepositItem(1, 1, "res_iron_ore", 2).Success, "Simpan ke gudang gagal");
            AssertFalse(w.Economy.WithdrawItem(2, 1, "res_iron_ore", 1).Success, "Non-anggota tidak boleh tarik barang");
            AllianceStorageBox box = w.Economy.GetOrCreateStorage(1);
            AssertEqual(2, box.GetQuantity("res_iron_ore"), "Stok gudang harus 2");
            AssertEqual(1, box.AuditLog.Count, "Audit log harus tercatat");
        }

        private static void TestFullWorldPersistenceAcrossRestart()
        {
            string fA = Path.Combine(Path.GetTempPath(), "ml_wa_" + Guid.NewGuid().ToString("N") + ".json");
            string fB = Path.Combine(Path.GetTempPath(), "ml_wb_" + Guid.NewGuid().ToString("N") + ".json");
            string fW = Path.Combine(Path.GetTempPath(), "ml_wc_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                ManualClock clock;
                MedievalLifeWorldRuntime w = CreateWorld(out clock, new JsonFileStateStore(fA), new JsonPhaseBStateStore(fB), new JsonPhaseCDEStateStore(fW));
                w.PhaseA.ConnectPlayer(1, "Bima");
                w.PhaseA.Alliances.CreateAlliance(1, "Nusantara", "Jaya", new AllianceEmblem { Tag = "NUS" });
                w.Factions.ModifyReputation(1, false, "fac_village_damai", 55);
                w.Territories.FoundSettlement(1, "Ibu Kota", 0, 0, 50f);
                w.PhaseB.Quests.GetOrCreateProgression(1).AddItem("res_wood", 10);
                w.Economy.DepositItem(1, 1, "res_wood", 6);
                w.SaveAllPersistentState();

                MedievalLifeWorldRuntime reloaded = CreateWorld(out clock, new JsonFileStateStore(fA), new JsonPhaseBStateStore(fB), new JsonPhaseCDEStateStore(fW));
                AssertTrue(reloaded.LoadAllPersistentState(), "Reload dunia penuh gagal");
                AssertEqual(55, reloaded.Factions.GetReputation(1, false, "fac_village_damai"), "Reputasi faksi harus bertahan");
                AssertEqual(1, reloaded.Territories.GetAllSettlements().Count, "Permukiman harus bertahan");
                AssertEqual(6, reloaded.Economy.GetOrCreateStorage(1).GetQuantity("res_wood"), "Gudang aliansi harus bertahan");
            }
            finally
            {
                if (File.Exists(fA)) File.Delete(fA);
                if (File.Exists(fA + ".bak")) File.Delete(fA + ".bak");
                if (File.Exists(fB)) File.Delete(fB);
                if (File.Exists(fB + ".bak")) File.Delete(fB + ".bak");
                if (File.Exists(fW)) File.Delete(fW);
                if (File.Exists(fW + ".bak")) File.Delete(fW + ".bak");
            }
        }
    }
}
