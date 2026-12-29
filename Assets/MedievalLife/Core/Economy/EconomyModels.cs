using System;
using System.Collections.Generic;

namespace MedievalLife.Core.Economy
{
    public enum ItemCategory : byte
    {
        Resource = 0,
        Material = 1,
        Consumable = 2,
        Equipment = 3,
        Valuable = 4
    }

    [Serializable]
    public sealed class ItemDefinition
    {
        public string ItemId = string.Empty;
        public string NameKey = string.Empty;
        public ItemCategory Category = ItemCategory.Resource;
        public int BaseCoinValue = 5;
        public int MaxStack = 99;
    }

    [Serializable]
    public sealed class TradeOfferItem
    {
        public string ItemId = string.Empty;
        public int Quantity;
    }

    [Serializable]
    public sealed class PlayerTradeSession
    {
        public ulong TradeId;
        public ulong PlayerAId;
        public ulong PlayerBId;
        public int CoinsFromA;
        public int CoinsFromB;
        public List<TradeOfferItem> ItemsFromA = new List<TradeOfferItem>();
        public List<TradeOfferItem> ItemsFromB = new List<TradeOfferItem>();
        public bool AcceptedByA;
        public bool AcceptedByB;
        public bool Completed;
        public bool Cancelled;
    }

    [Serializable]
    public sealed class StorageEntry
    {
        public string ItemId = string.Empty;
        public int Quantity;
    }

    [Serializable]
    public sealed class StorageAuditEntry
    {
        public ulong ActorPlayerId;
        public string ItemId = string.Empty;
        public int Delta; // + deposit, - withdraw
        public long UnixSeconds;
    }

    [Serializable]
    public sealed class AllianceStorageBox
    {
        public ulong AllianceId;
        public List<StorageEntry> Items = new List<StorageEntry>();
        public List<StorageAuditEntry> AuditLog = new List<StorageAuditEntry>();

        public int GetQuantity(string itemId)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i].ItemId == itemId) return Items[i].Quantity;
            }

            return 0;
        }

        public void AddQuantity(string itemId, int delta)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i].ItemId == itemId)
                {
                    Items[i].Quantity += delta;
                    if (Items[i].Quantity <= 0) Items.RemoveAt(i);
                    return;
                }
            }

            if (delta > 0)
            {
                Items.Add(new StorageEntry { ItemId = itemId, Quantity = delta });
            }
        }
    }
}
