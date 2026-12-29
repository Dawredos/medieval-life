using System;
using System.Collections.Generic;
using MedievalLife.Core.Networking;

namespace MedievalLife.Core.Combat
{
    /// <summary>
    /// Server-authoritative medieval combat engine enforcing stamina, durability,
    /// blocking, dodging (i-frames), armor mitigation, cooldowns, and range validation.
    /// Zero client-authoritative damage calculation.
    /// </summary>
    public sealed class CombatService
    {
        private readonly PhaseARuntime _phaseA;
        private readonly IClock _clock;
        private readonly CombatBalanceConfig _balance;
        private readonly Dictionary<string, CombatItemStats> _itemStats = new Dictionary<string, CombatItemStats>();
        private readonly Dictionary<ulong, PlayerCombatState> _states = new Dictionary<ulong, PlayerCombatState>();

        public CombatBalanceConfig Balance { get { return _balance; } }

        public CombatService(PhaseARuntime phaseA, CombatBalanceConfig balance = null)
        {
            _phaseA = phaseA;
            _clock = phaseA.Clock;
            _balance = balance ?? new CombatBalanceConfig();
            LoadStarterCombatItems();
        }

        public void RegisterItemStats(CombatItemStats stats)
        {
            if (stats == null || string.IsNullOrEmpty(stats.ItemId)) return;
            _itemStats[stats.ItemId] = stats;
        }

        public CombatItemStats GetItemStats(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            CombatItemStats s;
            return _itemStats.TryGetValue(itemId, out s) ? s : null;
        }

        public PlayerCombatState GetOrCreateState(ulong playerId)
        {
            PlayerCombatState st;
            if (!_states.TryGetValue(playerId, out st))
            {
                st = new PlayerCombatState
                {
                    PlayerId = playerId,
                    CurrentHealth = _balance.BaseMaxHealth,
                    MaxHealth = _balance.BaseMaxHealth,
                    CurrentStamina = _balance.BaseMaxStamina,
                    MaxStamina = _balance.BaseMaxStamina,
                    LastStaminaUpdateMs = _clock.UnixMilliseconds
                };
                _states[playerId] = st;
            }

            RegenerateStamina(st);
            return st;
        }

        public ServerResult EquipItem(ulong playerId, string itemId, int currentDurability)
        {
            CombatItemStats stats = GetItemStats(itemId);
            if (stats == null)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "combat.item_not_found");
            }

            PlayerCombatState st = GetOrCreateState(playerId);
            int clampedDur = currentDurability > 0
                ? (currentDurability > stats.MaxDurability ? stats.MaxDurability : currentDurability)
                : stats.MaxDurability;

            EquippedItemInstance existing = st.GetSlot(stats.Slot);
            if (existing != null)
            {
                existing.ItemId = stats.ItemId;
                existing.CurrentDurability = clampedDur;
                existing.MaxDurability = stats.MaxDurability;
            }
            else
            {
                st.Equipped.Add(new EquippedItemInstance
                {
                    ItemId = stats.ItemId,
                    Slot = stats.Slot,
                    CurrentDurability = clampedDur,
                    MaxDurability = stats.MaxDurability
                });
            }

            return ServerResult.Ok("combat.equipped");
        }

        public ServerResult SetBlocking(ulong playerId, bool blocking)
        {
            PlayerCombatState st = GetOrCreateState(playerId);
            if (blocking)
            {
                EquippedItemInstance shield = st.GetSlot(EquipmentSlot.OffHand);
                if (shield == null || shield.CurrentDurability <= 0)
                {
                    return ServerResult.Fail(NetworkErrorCode.Conflict, "combat.no_shield");
                }
            }

            st.IsBlocking = blocking;
            return ServerResult.Ok();
        }

        public ServerResult TryDodge(ulong playerId)
        {
            PlayerCombatState st = GetOrCreateState(playerId);
            if (st.CurrentStamina < _balance.DodgeStaminaCost)
            {
                return ServerResult.Fail(NetworkErrorCode.Conflict, "combat.low_stamina");
            }

            st.CurrentStamina -= _balance.DodgeStaminaCost;
            st.IsBlocking = false;
            st.DodgeActiveUntilMs = _clock.UnixMilliseconds + _balance.DodgeIframeMs;
            return ServerResult.Ok("combat.dodged");
        }

        public ServerResult<CombatHitOutcome> ResolveAttack(ulong attackerId, ulong defenderId)
        {
            PlayerIdentity attacker = _phaseA.GetPlayer(attackerId);
            PlayerIdentity defender = _phaseA.GetPlayer(defenderId);
            if (attacker == null || defender == null)
            {
                return ServerResult<CombatHitOutcome>.Fail(NetworkErrorCode.PlayerNotFound, "common.error.player_not_found");
            }

            if (attackerId == defenderId)
            {
                return ServerResult<CombatHitOutcome>.Fail(NetworkErrorCode.SelfAction, "common.error.self_action");
            }

            PlayerCombatState atkState = GetOrCreateState(attackerId);
            PlayerCombatState defState = GetOrCreateState(defenderId);
            long nowMs = _clock.UnixMilliseconds;

            EquippedItemInstance weaponInst = atkState.GetSlot(EquipmentSlot.MainHand);
            CombatItemStats weaponStats = (weaponInst != null && weaponInst.CurrentDurability > 0)
                ? GetItemStats(weaponInst.ItemId)
                : null;

            int baseDmg = weaponStats != null ? weaponStats.BaseDamage : 6; // Unarmed fallback
            int staminaCost = weaponStats != null ? weaponStats.StaminaCost : 10;
            int cooldownMs = weaponStats != null ? weaponStats.AttackCooldownMs : 550;
            float range = weaponStats != null ? weaponStats.RangeMeters : 2.2f;

            if (nowMs - atkState.LastAttackMs < cooldownMs)
            {
                return ServerResult<CombatHitOutcome>.Fail(NetworkErrorCode.RateLimited, "combat.attack_cooldown");
            }

            if (atkState.CurrentStamina < staminaCost)
            {
                return ServerResult<CombatHitOutcome>.Fail(NetworkErrorCode.Conflict, "combat.low_stamina");
            }

            float dx = attacker.PosX - defender.PosX;
            float dy = attacker.PosY - defender.PosY;
            float dz = attacker.PosZ - defender.PosZ;
            if ((dx * dx + dy * dy + dz * dz) > (range * range))
            {
                return ServerResult<CombatHitOutcome>.Fail(NetworkErrorCode.Conflict, "combat.out_of_range");
            }

            atkState.LastAttackMs = nowMs;
            atkState.CurrentStamina -= staminaCost;

            CombatHitOutcome outcome = new CombatHitOutcome
            {
                AttackerId = attackerId,
                DefenderId = defenderId
            };

            // Dodge check (server-side i-frame window)
            if (nowMs < defState.DodgeActiveUntilMs)
            {
                outcome.WasDodged = true;
                return ServerResult<CombatHitOutcome>.Ok(outcome, "combat.attack_dodged");
            }

            float damage = baseDmg;

            // Armor mitigation
            EquippedItemInstance armorInst = defState.GetSlot(EquipmentSlot.Armor);
            if (armorInst != null && armorInst.CurrentDurability > 0)
            {
                CombatItemStats armorStats = GetItemStats(armorInst.ItemId);
                if (armorStats != null)
                {
                    float reduction = armorStats.DefenseRating / 100f;
                    if (reduction > _balance.MaxArmorReductionPercent) reduction = _balance.MaxArmorReductionPercent;
                    damage *= (1f - reduction);
                    armorInst.CurrentDurability = Math.Max(0, armorInst.CurrentDurability - 1);
                }
            }

            // Shield block check
            EquippedItemInstance shieldInst = defState.GetSlot(EquipmentSlot.OffHand);
            if (defState.IsBlocking && shieldInst != null && shieldInst.CurrentDurability > 0 &&
                defState.CurrentStamina >= _balance.BlockStaminaDrainOnHit)
            {
                CombatItemStats shieldStats = GetItemStats(shieldInst.ItemId);
                float mitigation = shieldStats != null ? shieldStats.BlockMitigation : 0.5f;
                damage *= (1f - mitigation);
                defState.CurrentStamina -= _balance.BlockStaminaDrainOnHit;
                shieldInst.CurrentDurability = Math.Max(0, shieldInst.CurrentDurability - 2);
                outcome.WasBlocked = true;
            }

            // Weapon durability loss
            if (weaponInst != null && weaponInst.CurrentDurability > 0)
            {
                weaponInst.CurrentDurability--;
                if (weaponInst.CurrentDurability == 0)
                {
                    outcome.AttackerWeaponBroken = true;
                }
            }

            int finalDamage = Math.Max(1, (int)Math.Round(damage));
            defState.CurrentHealth = Math.Max(0, defState.CurrentHealth - finalDamage);
            outcome.FinalDamage = finalDamage;
            outcome.DefenderDefeated = defState.CurrentHealth == 0;

            return ServerResult<CombatHitOutcome>.Ok(outcome, outcome.WasBlocked ? "combat.attack_blocked" : "combat.hit");
        }

        public void HealPlayer(ulong playerId, int amount)
        {
            if (amount <= 0) return;
            PlayerCombatState st = GetOrCreateState(playerId);
            st.CurrentHealth = Math.Min(st.MaxHealth, st.CurrentHealth + amount);
        }

        public void LoadStarterCombatItems()
        {
            RegisterItemStats(new CombatItemStats { ItemId = "wpn_iron_sword", Slot = EquipmentSlot.MainHand, Kind = WeaponKind.MeleeSword, BaseDamage = 24, RangeMeters = 2.8f, StaminaCost = 14, AttackCooldownMs = 650, MaxDurability = 120 });
            RegisterItemStats(new CombatItemStats { ItemId = "wpn_war_axe", Slot = EquipmentSlot.MainHand, Kind = WeaponKind.MeleeAxe, BaseDamage = 32, RangeMeters = 2.6f, StaminaCost = 20, AttackCooldownMs = 900, MaxDurability = 100 });
            RegisterItemStats(new CombatItemStats { ItemId = "wpn_spear", Slot = EquipmentSlot.MainHand, Kind = WeaponKind.MeleeSpear, BaseDamage = 22, RangeMeters = 4.0f, StaminaCost = 16, AttackCooldownMs = 750, MaxDurability = 110 });
            RegisterItemStats(new CombatItemStats { ItemId = "wpn_longbow", Slot = EquipmentSlot.MainHand, Kind = WeaponKind.RangedBow, BaseDamage = 20, RangeMeters = 32.0f, StaminaCost = 18, AttackCooldownMs = 950, MaxDurability = 90 });
            RegisterItemStats(new CombatItemStats { ItemId = "shd_wood", Slot = EquipmentSlot.OffHand, Kind = WeaponKind.Shield, BaseDamage = 0, BlockMitigation = 0.55f, MaxDurability = 80 });
            RegisterItemStats(new CombatItemStats { ItemId = "shd_iron", Slot = EquipmentSlot.OffHand, Kind = WeaponKind.Shield, BaseDamage = 0, BlockMitigation = 0.75f, MaxDurability = 150 });
            RegisterItemStats(new CombatItemStats { ItemId = "arm_leather", Slot = EquipmentSlot.Armor, Kind = WeaponKind.ArmorLeather, DefenseRating = 20, MaxDurability = 100 });
            RegisterItemStats(new CombatItemStats { ItemId = "arm_iron", Slot = EquipmentSlot.Armor, Kind = WeaponKind.ArmorIron, DefenseRating = 45, MaxDurability = 180 });
        }

        private void RegenerateStamina(PlayerCombatState st)
        {
            long nowMs = _clock.UnixMilliseconds;
            if (nowMs <= st.LastStaminaUpdateMs) return;
            float elapsedSec = (nowMs - st.LastStaminaUpdateMs) / 1000f;
            st.LastStaminaUpdateMs = nowMs;
            if (!st.IsBlocking)
            {
                st.CurrentStamina = Math.Min(st.MaxStamina, st.CurrentStamina + elapsedSec * _balance.StaminaRegenPerSecond);
            }
        }

        public List<PlayerCombatState> ExportStates() { return new List<PlayerCombatState>(_states.Values); }

        public void ImportStates(List<PlayerCombatState> states)
        {
            _states.Clear();
            if (states == null) return;
            for (int i = 0; i < states.Count; i++)
            {
                if (states[i] != null) _states[states[i].PlayerId] = states[i];
            }
        }
    }
}
