using MedievalLife.Core.Combat;
using UnityEngine;

namespace MedievalLife.Unity.Config
{
    [CreateAssetMenu(fileName = "CombatItemStats", menuName = "Medieval Life/Tempur/Stat Perlengkapan")]
    public sealed class CombatItemStatsSO : ScriptableObject
    {
        public string ItemId;
        public EquipmentSlot Slot = EquipmentSlot.MainHand;
        public WeaponKind Kind = WeaponKind.MeleeSword;
        public int BaseDamage = 20;
        public int DefenseRating;
        public float RangeMeters = 2.8f;
        public int StaminaCost = 14;
        public int AttackCooldownMs = 650;
        public int MaxDurability = 100;
        [Range(0f, 0.9f)] public float BlockMitigation = 0.65f;

        public CombatItemStats ToCoreStats()
        {
            return new CombatItemStats
            {
                ItemId = ItemId,
                Slot = Slot,
                Kind = Kind,
                BaseDamage = BaseDamage,
                DefenseRating = DefenseRating,
                RangeMeters = RangeMeters,
                StaminaCost = StaminaCost,
                AttackCooldownMs = AttackCooldownMs,
                MaxDurability = MaxDurability,
                BlockMitigation = BlockMitigation
            };
        }
    }
}
