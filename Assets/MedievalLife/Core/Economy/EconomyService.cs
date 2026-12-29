using System;
using System.Collections.Generic;
using MedievalLife.Core.Alliances;
using MedievalLife.Core.Extensions;
using MedievalLife.Core.Networking;
using MedievalLife.Core.Quests;

namespace MedievalLife.Core.Economy
{
    /// <summary>
    /// Server-authoritative economy implementing:
    /// - Item valuation catalog
    /// - Merchant NPC buy/sell transactions
    /// - Atomic P2P two-party trade escrow (prevents duplication!)
    /// - Permission-gated Alliance shared storage with audit log
    /// </summary>
    public sealed class EconomyService : IAllianceStorageService
    {
        private readonly PhaseARuntime _phaseA;
        private readonly QuestService _quests;
        private readonly IClock _clock;

        private readonly Dictionary<string, ItemDefinition> _items = new Dictionary<string, ItemDefinition>();
        private readonly Dictionary<ulong, PlayerTradeSession> _trades = new Dictionary<ulong, PlayerTradeSession>();
        private readonly List<AllianceStorageBox> _storages = new List<AllianceStorageBox>();
        private ulong _nextTradeId = 1;

        public EconomyService(PhaseARuntime phaseA, QuestService quests)
        {
            _phaseA = phaseA;
            _quests = quests;
            _clock = phaseA.Clock;
            LoadStarterItems();
        }

        public void RegisterItem(ItemDefinition item)
        {
            if (item == null || string.IsNullOrEmpty(item.ItemId)) return;
            _items[item.ItemId] = item;
        }

        public ItemDefinition GetItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            ItemDefinition def;
            return _items.TryGetValue(itemId, out def) ? def : null;
        }

        public ServerResult BuyFromMerchant(ulong playerId, string itemId, int quantity)
        {
            ItemDefinition item = GetItem(itemId);
            if (item == null || quantity <= 0) return ServerResult.Fail(NetworkErrorCode.InvalidInput, "common.error.invalid_input");

            int totalCost = item.BaseCoinValue * quantity;
            PlayerProgressionRecord wallet = _quests.GetOrCreateProgression(playerId);
            if (wallet.Currency < totalCost)
            {
                return ServerResult.Fail(NetworkErrorCode.Conflict, "economy.insufficient_coins");
            }

            wallet.Currency -= totalCost;
            wallet.AddItem(itemId, quantity);
            return ServerResult.Ok("economy.purchase_ok");
        }

        public ServerResult SellToMerchant(ulong playerId, string itemId, int quantity)
        {
            ItemDefinition item = GetItem(itemId);
            if (item == null || quantity <= 0) return ServerResult.Fail(NetworkErrorCode.InvalidInput, "common.error.invalid_input");

            PlayerProgressionRecord wallet = _quests.GetOrCreateProgression(playerId);
            if (wallet.GetItemCount(itemId) < quantity)
            {
                return ServerResult.Fail(NetworkErrorCode.Conflict, "economy.insufficient_items");
            }

            int sellUnitPrice = Math.Max(1, item.BaseCoinValue / 2);
            wallet.Items[itemId] = wallet.GetItemCount(itemId) - quantity;
            wallet.Currency += sellUnitPrice * quantity;
            return ServerResult.Ok("economy.sell_ok");
        }

        public ServerResult<PlayerTradeSession> StartPlayerTrade(ulong initiatorId, ulong targetId)
        {
            if (initiatorId == targetId) return ServerResult<PlayerTradeSession>.Fail(NetworkErrorCode.SelfAction, "common.error.self_action");
            if (_phaseA.GetPlayer(initiatorId) == null || _phaseA.GetPlayer(targetId) == null)
            {
                return ServerResult<PlayerTradeSession>.Fail(NetworkErrorCode.PlayerNotFound, "common.error.player_not_found");
            }

            PlayerTradeSession session = new PlayerTradeSession
            {
                TradeId = _nextTradeId++,
                PlayerAId = initiatorId,
                PlayerBId = targetId
            };
            _trades[session.TradeId] = session;
            return ServerResult<PlayerTradeSession>.Ok(session, "economy.trade_started");
        }

        public ServerResult SetTradeOffer(ulong actorId, ulong tradeId, int coins, List<TradeOfferItem> items)
        {
            PlayerTradeSession session;
            if (!_trades.TryGetValue(tradeId, out session) || session.Completed || session.Cancelled)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "economy.trade_not_found");
            }

            if (coins < 0) return ServerResult.Fail(NetworkErrorCode.InvalidInput, "common.error.invalid_input");

            bool isA = session.PlayerAId == actorId;
            if (!isA && session.PlayerBId != actorId)
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            // Changing offer resets both accept locks to prevent scamming
            session.AcceptedByA = false;
            session.AcceptedByB = false;

            List<TradeOfferItem> cleanItems = new List<TradeOfferItem>();
            if (items != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i] != null && items[i].Quantity > 0 && !string.IsNullOrEmpty(items[i].ItemId))
                    {
                        cleanItems.Add(new TradeOfferItem { ItemId = items[i].ItemId, Quantity = items[i].Quantity });
                    }
                }
            }

            if (isA)
            {
                session.CoinsFromA = coins;
                session.ItemsFromA = cleanItems;
            }
            else
            {
                session.CoinsFromB = coins;
                session.ItemsFromB = cleanItems;
            }

            return ServerResult.Ok("economy.trade_offer_updated");
        }

        public ServerResult ConfirmTrade(ulong actorId, ulong tradeId)
        {
            PlayerTradeSession session;
            if (!_trades.TryGetValue(tradeId, out session) || session.Completed || session.Cancelled)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "economy.trade_not_found");
            }

            if (session.PlayerAId == actorId) session.AcceptedByA = true;
            else if (session.PlayerBId == actorId) session.AcceptedByB = true;
            else return ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");

            if (!session.AcceptedByA || !session.AcceptedByB)
            {
                return ServerResult.Ok("economy.trade_waiting");
            }

            // Atomic validation of BOTH sides before mutating a single coin or item
            PlayerProgressionRecord wA = _quests.GetOrCreateProgression(session.PlayerAId);
            PlayerProgressionRecord wB = _quests.GetOrCreateProgression(session.PlayerBId);

            if (!ValidateSide(wA, session.CoinsFromA, session.ItemsFromA) ||
                !ValidateSide(wB, session.CoinsFromB, session.ItemsFromB))
            {
                session.AcceptedByA = false;
                session.AcceptedByB = false;
                return ServerResult.Fail(NetworkErrorCode.Conflict, "economy.trade_insufficient");
            }

            // Commit A -> B and B -> A atomically
            wA.Currency -= session.CoinsFromA;
            wB.Currency += session.CoinsFromA;
            wB.Currency -= session.CoinsFromB;
            wA.Currency += session.CoinsFromB;

            TransferItems(wA, wB, session.ItemsFromA);
            TransferItems(wB, wA, session.ItemsFromB);

            session.Completed = true;
            _trades.Remove(tradeId);
            return ServerResult.Ok("economy.trade_completed");
        }

        public ServerResult CancelTrade(ulong actorId, ulong tradeId)
        {
            PlayerTradeSession session;
            if (!_trades.TryGetValue(tradeId, out session) || session.Completed)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "economy.trade_not_found");
            }

            if (session.PlayerAId != actorId && session.PlayerBId != actorId)
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            session.Cancelled = true;
            _trades.Remove(tradeId);
            return ServerResult.Ok("economy.trade_cancelled");
        }

        public ServerResult DepositItem(ulong playerId, ulong allianceId, string itemId, int quantity)
        {
            if (quantity <= 0 || string.IsNullOrEmpty(itemId))
            {
                return ServerResult.Fail(NetworkErrorCode.InvalidInput, "common.error.invalid_input");
            }

            Alliance a = _phaseA.Alliances.GetAllianceOfPlayer(playerId);
            if (a == null || a.AllianceId != allianceId ||
                !_phaseA.Alliances.HasPermission(playerId, AlliancePermission.AccessSharedStorage))
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            PlayerProgressionRecord wallet = _quests.GetOrCreateProgression(playerId);
            if (wallet.GetItemCount(itemId) < quantity)
            {
                return ServerResult.Fail(NetworkErrorCode.Conflict, "economy.insufficient_items");
            }

            wallet.Items[itemId] = wallet.GetItemCount(itemId) - quantity;
            AllianceStorageBox box = GetOrCreateStorage(allianceId);
            box.AddQuantity(itemId, quantity);
            AppendAudit(box, playerId, itemId, quantity);
            return ServerResult.Ok("economy.storage_deposited");
        }

        public ServerResult WithdrawItem(ulong playerId, ulong allianceId, string itemId, int quantity)
        {
            if (quantity <= 0 || string.IsNullOrEmpty(itemId))
            {
                return ServerResult.Fail(NetworkErrorCode.InvalidInput, "common.error.invalid_input");
            }

            Alliance a = _phaseA.Alliances.GetAllianceOfPlayer(playerId);
            if (a == null || a.AllianceId != allianceId ||
                !_phaseA.Alliances.HasPermission(playerId, AlliancePermission.AccessSharedStorage))
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            AllianceStorageBox box = GetOrCreateStorage(allianceId);
            if (box.GetQuantity(itemId) < quantity)
            {
                return ServerResult.Fail(NetworkErrorCode.Conflict, "economy.storage_insufficient");
            }

            box.AddQuantity(itemId, -quantity);
            PlayerProgressionRecord wallet = _quests.GetOrCreateProgression(playerId);
            wallet.AddItem(itemId, quantity);
            AppendAudit(box, playerId, itemId, -quantity);
            return ServerResult.Ok("economy.storage_withdrawn");
        }

        public AllianceStorageBox GetOrCreateStorage(ulong allianceId)
        {
            for (int i = 0; i < _storages.Count; i++)
            {
                if (_storages[i].AllianceId == allianceId) return _storages[i];
            }

            AllianceStorageBox box = new AllianceStorageBox { AllianceId = allianceId };
            _storages.Add(box);
            return box;
        }

        public void LoadStarterItems()
        {
            RegisterItem(new ItemDefinition { ItemId = "res_wood", NameKey = "item.wood", Category = ItemCategory.Resource, BaseCoinValue = 2 });
            RegisterItem(new ItemDefinition { ItemId = "res_stone", NameKey = "item.stone", Category = ItemCategory.Resource, BaseCoinValue = 3 });
            RegisterItem(new ItemDefinition { ItemId = "res_iron_ore", NameKey = "item.iron_ore", Category = ItemCategory.Resource, BaseCoinValue = 8 });
            RegisterItem(new ItemDefinition { ItemId = "res_ration", NameKey = "item.ration", Category = ItemCategory.Consumable, BaseCoinValue = 6 });
            RegisterItem(new ItemDefinition { ItemId = "mat_tempered_ingot", NameKey = "item.tempered_ingot", Category = ItemCategory.Material, BaseCoinValue = 20 });
            RegisterItem(new ItemDefinition { ItemId = "wpn_iron_sword", NameKey = "item.iron_sword", Category = ItemCategory.Equipment, BaseCoinValue = 60, MaxStack = 1 });
        }

        public List<AllianceStorageBox> ExportStorages() { return new List<AllianceStorageBox>(_storages); }

        public void ImportStorages(List<AllianceStorageBox> storages)
        {
            _storages.Clear();
            if (storages != null) _storages.AddRange(storages);
        }

        private void AppendAudit(AllianceStorageBox box, ulong actorId, string itemId, int delta)
        {
            box.AuditLog.Insert(0, new StorageAuditEntry
            {
                ActorPlayerId = actorId,
                ItemId = itemId,
                Delta = delta,
                UnixSeconds = _clock.UnixSeconds
            });
            while (box.AuditLog.Count > 50)
            {
                box.AuditLog.RemoveAt(box.AuditLog.Count - 1);
            }
        }

        private static bool ValidateSide(PlayerProgressionRecord wallet, int coins, List<TradeOfferItem> items)
        {
            if (wallet.Currency < coins) return false;
            Dictionary<string, int> needed = new Dictionary<string, int>();
            for (int i = 0; i < items.Count; i++)
            {
                int prev;
                needed.TryGetValue(items[i].ItemId, out prev);
                needed[items[i].ItemId] = prev + items[i].Quantity;
            }

            foreach (KeyValuePair<string, int> kv in needed)
            {
                if (wallet.GetItemCount(kv.Key) < kv.Value) return false;
            }

            return true;
        }

        private static void TransferItems(PlayerProgressionRecord from, PlayerProgressionRecord to, List<TradeOfferItem> items)
        {
            for (int i = 0; i < items.Count; i++)
            {
                TradeOfferItem it = items[i];
                from.Items[it.ItemId] = from.GetItemCount(it.ItemId) - it.Quantity;
                to.AddItem(it.ItemId, it.Quantity);
            }
        }
    }
}
