using System.Text;
using MedievalLife.Core;
using MedievalLife.Core.Alliances;
using MedievalLife.Core.Networking;
using MedievalLife.Core.Social.Chat;
using MedievalLife.Core.Social.Friends;
using MedievalLife.Core.Social.Parties;
using MedievalLife.Unity.Networking;
using UnityEngine;
using UnityEngine.UI;

namespace MedievalLife.Unity.UI
{
    /// <summary>
    /// Functional UI controller wiring Friends, Party (distinct from Alliance), Alliance,
    /// and Chat actions to the server-authoritative PhaseARuntime.
    /// </summary>
    public sealed class SocialHudController : MonoBehaviour
    {
        [Header("Identitas Pemain Lokal")]
        [SerializeField] private ulong _localPlayerId;

        [Header("Referensi UI")]
        [SerializeField] private Text _feedbackText;
        [SerializeField] private Text _partySummaryText;
        [SerializeField] private Text _allianceSummaryText;
        [SerializeField] private Text _friendsSummaryText;
        [SerializeField] private InputField _allianceNameInput;
        [SerializeField] private InputField _allianceTagInput;
        [SerializeField] private InputField _allianceDescInput;
        [SerializeField] private InputField _chatInput;
        [SerializeField] private InputField _announcementInput;

        private readonly StringBuilder _sb = new StringBuilder(512);

        private PhaseARuntime Runtime => MedievalLifeNetworkBootstrap.Instance?.Runtime;

        public void SetLocalPlayer(ulong playerId)
        {
            _localPlayerId = playerId;
            RefreshAllPanels();
        }

        public void OnClickCreateParty()
        {
            if (Runtime == null) return;
            ServerResult<Party> res = Runtime.Parties.CreateParty(_localPlayerId);
            ShowFeedback(Runtime.Localize(res));
            RefreshAllPanels();
        }

        public void OnClickLeaveParty()
        {
            if (Runtime == null) return;
            ServerResult res = Runtime.Parties.LeaveParty(_localPlayerId);
            ShowFeedback(Runtime.Localize(res));
            RefreshAllPanels();
        }

        public void OnClickDisbandParty()
        {
            if (Runtime == null) return;
            ServerResult res = Runtime.Parties.DisbandParty(_localPlayerId);
            ShowFeedback(Runtime.Localize(res));
            RefreshAllPanels();
        }

        public void OnClickCreateAlliance()
        {
            if (Runtime == null) return;
            string name = _allianceNameInput != null ? _allianceNameInput.text : string.Empty;
            string tag = _allianceTagInput != null ? _allianceTagInput.text : "ML";
            string desc = _allianceDescInput != null ? _allianceDescInput.text : string.Empty;

            ServerResult<Alliance> res = Runtime.Alliances.CreateAlliance(
                _localPlayerId,
                name,
                desc,
                new AllianceEmblem { Tag = tag });

            ShowFeedback(Runtime.Localize(res));
            RefreshAllPanels();
        }

        public void OnClickLeaveAlliance()
        {
            if (Runtime == null) return;
            ServerResult res = Runtime.Alliances.LeaveAlliance(_localPlayerId);
            ShowFeedback(Runtime.Localize(res));
            RefreshAllPanels();
        }

        public void OnClickDisbandAlliance()
        {
            if (Runtime == null) return;
            ServerResult res = Runtime.Alliances.DisbandAlliance(_localPlayerId);
            ShowFeedback(Runtime.Localize(res));
            RefreshAllPanels();
        }

        public void OnClickPostAnnouncement()
        {
            if (Runtime == null || _announcementInput == null) return;
            ServerResult<AllianceAnnouncement> res = Runtime.Alliances.PostAnnouncement(_localPlayerId, _announcementInput.text);
            ShowFeedback(Runtime.Localize(res));
            if (res.Success)
            {
                _announcementInput.text = string.Empty;
            }
            RefreshAllPanels();
        }

        public void OnClickSendAllianceChat()
        {
            SendChat(ChatChannel.Alliance);
        }

        public void OnClickSendPartyChat()
        {
            SendChat(ChatChannel.Party);
        }

        public void RefreshAllPanels()
        {
            if (Runtime == null) return;
            RefreshFriendsSummary();
            RefreshPartySummary();
            RefreshAllianceSummary();
        }

        private void SendChat(ChatChannel channel)
        {
            if (Runtime == null || _chatInput == null) return;
            ServerResult<ChatMessage> res = Runtime.Chat.SendMessage(_localPlayerId, channel, _chatInput.text);
            ShowFeedback(Runtime.Localize(res));
            if (res.Success)
            {
                _chatInput.text = string.Empty;
            }
        }

        private void RefreshFriendsSummary()
        {
            if (_friendsSummaryText == null) return;
            var list = Runtime.Friends.GetFriendList(_localPlayerId);
            _sb.Length = 0;
            _sb.Append("Daftar Teman (").Append(list.Count).AppendLine("):");
            for (int i = 0; i < list.Count; i++)
            {
                FriendEntryView f = list[i];
                string statusText = f.IsOnline ? Runtime.Localization.Get("status.online") : Runtime.Localization.Get("status.offline");
                _sb.Append("- ").Append(f.DisplayName).Append(" [").Append(statusText).AppendLine("]");
            }

            _friendsSummaryText.text = _sb.ToString();
        }

        private void RefreshPartySummary()
        {
            if (_partySummaryText == null) return;
            Party party = Runtime.Parties.GetPartyOfPlayer(_localPlayerId);
            if (party == null)
            {
                _partySummaryText.text = Runtime.Localization.Get("party.not_in_party") + "\n" +
                                         Runtime.Localization.Get("party.notice.no_alliance_required");
                return;
            }

            _sb.Length = 0;
            _sb.Append("Party #").Append(party.PartyId).Append(" (").Append(party.Members.Count).AppendLine(" anggota):");
            for (int i = 0; i < party.Members.Count; i++)
            {
                PartyMember m = party.Members[i];
                PlayerIdentity p = Runtime.GetPlayer(m.PlayerId);
                string role = m.Role == PartyRole.Leader ? "Pemimpin" : "Anggota";
                _sb.Append("- ").Append(p != null ? p.DisplayName : m.PlayerId.ToString())
                   .Append(" (").Append(role).AppendLine(")");
            }

            _partySummaryText.text = _sb.ToString();
        }

        private void RefreshAllianceSummary()
        {
            if (_allianceSummaryText == null) return;
            Alliance alliance = Runtime.Alliances.GetAllianceOfPlayer(_localPlayerId);
            if (alliance == null)
            {
                _allianceSummaryText.text = Runtime.Localization.Get("alliance.not_in_alliance");
                return;
            }

            _sb.Length = 0;
            _sb.Append("[").Append(alliance.Emblem.Tag).Append("] ").AppendLine(alliance.Name);
            if (!string.IsNullOrEmpty(alliance.Description))
            {
                _sb.AppendLine(alliance.Description);
            }

            _sb.Append("Anggota (").Append(alliance.Members.Count).AppendLine("):");
            for (int i = 0; i < alliance.Members.Count; i++)
            {
                AllianceMember m = alliance.Members[i];
                PlayerIdentity p = Runtime.GetPlayer(m.PlayerId);
                string roleLabel = Runtime.Localization.Get(AllianceRoleConfig.GetDefaultLocalizationKey(m.Role));
                _sb.Append("- ").Append(p != null ? p.DisplayName : m.PlayerId.ToString())
                   .Append(" [").Append(roleLabel).AppendLine("]");
            }

            if (alliance.Announcements.Count > 0)
            {
                _sb.AppendLine("Pengumuman Terbaru:");
                _sb.Append("- ").AppendLine(alliance.Announcements[0].Content);
            }

            _allianceSummaryText.text = _sb.ToString();
        }

        private void ShowFeedback(string message)
        {
            if (_feedbackText != null)
            {
                _feedbackText.text = message;
            }
        }
    }
}
