using System.Collections.Generic;
using System.Text;
using MedievalLife.Core;
using MedievalLife.Core.Combat;
using MedievalLife.Core.Economy;
using MedievalLife.Core.Factions;
using MedievalLife.Core.Territory;
using MedievalLife.Unity.Networking;
using UnityEngine;
using UnityEngine.UI;

namespace MedievalLife.Unity.UI
{
    /// <summary>
    /// Functional UI controller for Factions, Territory/Settlements, Combat status,
    /// Merchant trading, and Alliance Shared Storage (all Bahasa Indonesia default).
    /// </summary>
    public sealed class WorldSystemsHudController : MonoBehaviour
    {
        [SerializeField] private ulong _localPlayerId;
        [SerializeField] private Text _factionSummaryText;
        [SerializeField] private Text _settlementSummaryText;
        [SerializeField] private Text _combatSummaryText;
        [SerializeField] private Text _storageSummaryText;
        [SerializeField] private Text _feedbackText;

        private readonly StringBuilder _sb = new StringBuilder(512);
        private MedievalLifeWorldRuntime World => MedievalLifeNetworkBootstrap.Instance?.World;
        private PhaseARuntime PhaseA => MedievalLifeNetworkBootstrap.Instance?.Runtime;

        public void SetLocalPlayer(ulong playerId)
        {
            _localPlayerId = playerId;
            RefreshAll();
        }

        public void RefreshAll()
        {
            if (World == null || PhaseA == null) return;
            RefreshFactions();
            RefreshSettlements();
            RefreshCombat();
            RefreshStorage();
        }

        public void OnClickBuyFromMerchant(string itemId, int qty)
        {
            if (World == null || PhaseA == null) return;
            var res = World.Economy.BuyFromMerchant(_localPlayerId, itemId, qty);
            ShowFeedback(PhaseA.Localize(res));
            RefreshAll();
        }

        public void OnClickDepositToStorage(string itemId, int qty)
        {
            if (World == null || PhaseA == null) return;
            var alliance = PhaseA.Alliances.GetAllianceOfPlayer(_localPlayerId);
            if (alliance == null)
            {
                ShowFeedback(PhaseA.Localization.Get("alliance.not_in_alliance"));
                return;
            }

            var res = World.Economy.DepositItem(_localPlayerId, alliance.AllianceId, itemId, qty);
            ShowFeedback(PhaseA.Localize(res));
            RefreshStorage();
        }

        private void RefreshFactions()
        {
            if (_factionSummaryText == null) return;
            List<FactionDefinition> factions = World.Factions.GetAllFactions();
            _sb.Length = 0;
            _sb.AppendLine("Faksi Dunia:");
            for (int i = 0; i < factions.Count; i++)
            {
                FactionDefinition f = factions[i];
                int rep = World.Factions.GetReputation(_localPlayerId, false, f.FactionId);
                string standing = PhaseA.Localization.Get(FactionService.GetStandingKey(FactionService.GetStanding(rep)));
                _sb.Append("- [").Append(f.EmblemTag).Append("] ")
                   .Append(PhaseA.Localization.Get(f.NameKey))
                   .Append(" (").Append(standing).Append(": ").Append(rep).AppendLine(")");
            }

            _factionSummaryText.text = _sb.ToString();
        }

        private void RefreshSettlements()
        {
            if (_settlementSummaryText == null) return;
            List<Settlement> list = World.Territories.GetAllSettlements();
            _sb.Length = 0;
            _sb.Append("Permukiman (").Append(list.Count).AppendLine("):");
            for (int i = 0; i < list.Count; i++)
            {
                Settlement s = list[i];
                _sb.Append("- ").Append(s.Name).Append(" (Tingkat ").Append(s.Tier)
                   .Append(", Radius ").Append(s.RadiusMeters.ToString("0")).AppendLine("m)");
            }

            _settlementSummaryText.text = _sb.ToString();
        }

        private void RefreshCombat()
        {
            if (_combatSummaryText == null) return;
            PlayerCombatState st = World.Combat.GetOrCreateState(_localPlayerId);
            _combatSummaryText.text =
                "HP: " + st.CurrentHealth + "/" + st.MaxHealth +
                " | Stamina: " + st.CurrentStamina.ToString("0") + "/" + st.MaxStamina.ToString("0");
        }

        private void RefreshStorage()
        {
            if (_storageSummaryText == null) return;
            var alliance = PhaseA.Alliances.GetAllianceOfPlayer(_localPlayerId);
            if (alliance == null)
            {
                _storageSummaryText.text = PhaseA.Localization.Get("alliance.not_in_alliance");
                return;
            }

            AllianceStorageBox box = World.Economy.GetOrCreateStorage(alliance.AllianceId);
            _sb.Length = 0;
            _sb.AppendLine("Gudang Aliansi:");
            for (int i = 0; i < box.Items.Count; i++)
            {
                _sb.Append("- ").Append(box.Items[i].ItemId).Append(": ").AppendLine(box.Items[i].Quantity.ToString());
            }

            _storageSummaryText.text = _sb.ToString();
        }

        private void ShowFeedback(string message)
        {
            if (_feedbackText != null) _feedbackText.text = message;
        }
    }
}
