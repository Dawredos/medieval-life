using System;
using System.Collections.Generic;

namespace MedievalLife.Core.Combat
{
    public enum EquipmentSlot : byte
    {
        MainHand = 0,
        OffHand = 1,
        Armor = 2
    }

    public enum WeaponKind : byte
    {
        Unarmed = 0,
        MeleeSword = 1,
        MeleeAxe = 2,
        MeleeSpear = 3,
        Shield = 4,
        RangedBow = 5,
        ArmorLeather = 6,
        ArmorIron = 7
    }

    [Serializable]
    public sealed class CombatItemStats
    {
        public string ItemId = string.Empty;
        public EquipmentSlot Slot = EquipmentSlot.MainHand;
        public WeaponKind Kind = WeaponKind.MeleeSword;
        public int BaseDamage = 15;
        public int DefenseRating;
        public float RangeMeters = 2.8f;
        public int StaminaCost = 14;
        public int AttackCooldownMs = 650;
        public int MaxDurability = 100;
        public float BlockMitigation = 0.65f; // Fraction blocked when holding shield
    }

    [Serializable]
    public sealed class EquippedItemInstance
    {
        public string ItemId = string.Empty;
        public EquipmentSlot Slot;
        public int CurrentDurability = 100;
        public int MaxDurability = 100;
    }

    [Serializable]
    public sealed class CombatBalanceConfig
    {
        public int BaseMaxHealth = 100;
        public float BaseMaxStamina = 100f;
        public float StaminaRegenPerSecond = 16f;
        public float DodgeStaminaCost = 22f;
        public long DodgeIframeMs = 450;
        public float BlockStaminaDrainOnHit = 12f;
        public float MinArmorMitigationFactor = 0.25f;
        public float MaxArmorReductionPercent = 0.65f;
    }

    [Serializable]
    public sealed class PlayerCombatState
    {
        public ulong PlayerId;
        public int CurrentHealth = 100;
        public int MaxHealth = 100;
        public float CurrentStamina = 100f;
        public float MaxStamina = 100f;
        public bool IsBlocking;
        public long DodgeActiveUntilMs;
        public long LastAttackMs;
        public long LastStaminaUpdateMs;
        public List<EquippedItemInstance> Equipped = new List<EquippedItemInstance>();

        public EquippedItemInstance GetSlot(EquipmentSlot slot)
        {
            for (int i = 0; i < Equipped.Count; i++)
            {
                if (Equipped[i].Slot == slot) return Equipped[i];
            }

            return null;
        }
    }

    [Serializable]
    public sealed class CombatHitOutcome
    {
        public ulong AttackerId;
        public ulong DefenderId;
        public int FinalDamage;
        public bool WasBlocked;
        public bool WasDodged;
        public bool DefenderDefeated;
        public bool AttackerWeaponBroken;
    }
}
