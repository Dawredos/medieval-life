using MedievalLife.Core.Economy;
using UnityEngine;

namespace MedievalLife.Unity.Config
{
    [CreateAssetMenu(fileName = "ItemDefinition", menuName = "Medieval Life/Ekonomi/Definisi Barang")]
    public sealed class ItemDefinitionSO : ScriptableObject
    {
        public string ItemId;
        public string NameKey;
        public ItemCategory Category = ItemCategory.Resource;
        public int BaseCoinValue = 5;
        public int MaxStack = 99;

        public ItemDefinition ToCoreDefinition()
        {
            return new ItemDefinition
            {
                ItemId = ItemId,
                NameKey = NameKey,
                Category = Category,
                BaseCoinValue = BaseCoinValue,
                MaxStack = MaxStack
            };
        }
    }
}
