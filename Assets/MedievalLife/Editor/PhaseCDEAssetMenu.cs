using System.Collections.Generic;
using MedievalLife.Core.Combat;
using MedievalLife.Core.Economy;
using MedievalLife.Core.Factions;
using MedievalLife.Unity.Config;
using UnityEditor;
using UnityEngine;

namespace MedievalLife.Editor
{
    public static class PhaseCDEAssetMenu
    {
        [MenuItem("Medieval Life/Buat Aset Starter Faksi, Tempur & Ekonomi (Fase C-E)")]
        public static void CreateStarterPhaseCDEAssets()
        {
            EnsureFolder("Assets/MedievalLife", "Resources");
            EnsureFolder("Assets/MedievalLife/Resources", "Factions");
            EnsureFolder("Assets/MedievalLife/Resources", "CombatItems");
            EnsureFolder("Assets/MedievalLife/Resources", "Items");

            // 1. Factions
            FactionService factionCatalog = new FactionService();
            factionCatalog.LoadStarterFactions();
            List<FactionDefinition> factions = factionCatalog.GetAllFactions();
            for (int i = 0; i < factions.Count; i++)
            {
                FactionDefinition f = factions[i];
                string path = "Assets/MedievalLife/Resources/Factions/" + f.FactionId + ".asset";
                if (AssetDatabase.LoadAssetAtPath<FactionDefinitionSO>(path) != null) continue;

                FactionDefinitionSO asset = ScriptableObject.CreateInstance<FactionDefinitionSO>();
                asset.FactionId = f.FactionId;
                asset.NameKey = f.NameKey;
                asset.LoreKey = f.LoreKey;
                asset.Type = f.Type;
                asset.EmblemTag = f.EmblemTag;
                asset.PrimaryColor = UnpackRgba(f.PrimaryColorRgba);
                asset.SettlementNameKey = f.SettlementNameKey;
                asset.SettlementPositionXZ = new Vector2(f.SettlementX, f.SettlementZ);
                asset.RepresentativeNpcIds = new List<string>(f.RepresentativeNpcIds);
                asset.AvailableQuestIds = new List<string>(f.AvailableQuestIds);
                AssetDatabase.CreateAsset(asset, path);
            }

            // 2. Combat Equipment Stats
            CombatItemStats[] combatItems = new[]
            {
                new CombatItemStats { ItemId = "wpn_iron_sword", Slot = EquipmentSlot.MainHand, Kind = WeaponKind.MeleeSword, BaseDamage = 24, RangeMeters = 2.8f, StaminaCost = 14, AttackCooldownMs = 650, MaxDurability = 120 },
                new CombatItemStats { ItemId = "wpn_war_axe", Slot = EquipmentSlot.MainHand, Kind = WeaponKind.MeleeAxe, BaseDamage = 32, RangeMeters = 2.6f, StaminaCost = 20, AttackCooldownMs = 900, MaxDurability = 100 },
                new CombatItemStats { ItemId = "wpn_spear", Slot = EquipmentSlot.MainHand, Kind = WeaponKind.MeleeSpear, BaseDamage = 22, RangeMeters = 4.0f, StaminaCost = 16, AttackCooldownMs = 750, MaxDurability = 110 },
                new CombatItemStats { ItemId = "wpn_longbow", Slot = EquipmentSlot.MainHand, Kind = WeaponKind.RangedBow, BaseDamage = 20, RangeMeters = 32.0f, StaminaCost = 18, AttackCooldownMs = 950, MaxDurability = 90 },
                new CombatItemStats { ItemId = "shd_wood", Slot = EquipmentSlot.OffHand, Kind = WeaponKind.Shield, BlockMitigation = 0.55f, MaxDurability = 80 },
                new CombatItemStats { ItemId = "shd_iron", Slot = EquipmentSlot.OffHand, Kind = WeaponKind.Shield, BlockMitigation = 0.75f, MaxDurability = 150 },
                new CombatItemStats { ItemId = "arm_leather", Slot = EquipmentSlot.Armor, Kind = WeaponKind.ArmorLeather, DefenseRating = 20, MaxDurability = 100 },
                new CombatItemStats { ItemId = "arm_iron", Slot = EquipmentSlot.Armor, Kind = WeaponKind.ArmorIron, DefenseRating = 45, MaxDurability = 180 }
            };

            for (int i = 0; i < combatItems.Length; i++)
            {
                CombatItemStats c = combatItems[i];
                string path = "Assets/MedievalLife/Resources/CombatItems/" + c.ItemId + ".asset";
                if (AssetDatabase.LoadAssetAtPath<CombatItemStatsSO>(path) != null) continue;

                CombatItemStatsSO asset = ScriptableObject.CreateInstance<CombatItemStatsSO>();
                asset.ItemId = c.ItemId;
                asset.Slot = c.Slot;
                asset.Kind = c.Kind;
                asset.BaseDamage = c.BaseDamage;
                asset.DefenseRating = c.DefenseRating;
                asset.RangeMeters = c.RangeMeters;
                asset.StaminaCost = c.StaminaCost;
                asset.AttackCooldownMs = c.AttackCooldownMs;
                asset.MaxDurability = c.MaxDurability;
                asset.BlockMitigation = c.BlockMitigation;
                AssetDatabase.CreateAsset(asset, path);
            }

            // 3. Economy Items
            ItemDefinition[] ecoItems = new[]
            {
                new ItemDefinition { ItemId = "res_wood", NameKey = "item.wood", Category = ItemCategory.Resource, BaseCoinValue = 2, MaxStack = 99 },
                new ItemDefinition { ItemId = "res_stone", NameKey = "item.stone", Category = ItemCategory.Resource, BaseCoinValue = 3, MaxStack = 99 },
                new ItemDefinition { ItemId = "res_iron_ore", NameKey = "item.iron_ore", Category = ItemCategory.Resource, BaseCoinValue = 8, MaxStack = 99 },
                new ItemDefinition { ItemId = "res_ration", NameKey = "item.ration", Category = ItemCategory.Consumable, BaseCoinValue = 6, MaxStack = 50 },
                new ItemDefinition { ItemId = "mat_tempered_ingot", NameKey = "item.tempered_ingot", Category = ItemCategory.Material, BaseCoinValue = 20, MaxStack = 50 },
                new ItemDefinition { ItemId = "wpn_iron_sword", NameKey = "item.iron_sword", Category = ItemCategory.Equipment, BaseCoinValue = 60, MaxStack = 1 }
            };

            for (int i = 0; i < ecoItems.Length; i++)
            {
                ItemDefinition it = ecoItems[i];
                string path = "Assets/MedievalLife/Resources/Items/" + it.ItemId + ".asset";
                if (AssetDatabase.LoadAssetAtPath<ItemDefinitionSO>(path) != null) continue;

                ItemDefinitionSO asset = ScriptableObject.CreateInstance<ItemDefinitionSO>();
                asset.ItemId = it.ItemId;
                asset.NameKey = it.NameKey;
                asset.Category = it.Category;
                asset.BaseCoinValue = it.BaseCoinValue;
                asset.MaxStack = it.MaxStack;
                AssetDatabase.CreateAsset(asset, path);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Medieval Life] Aset starter Fase C-E berhasil dibuat.");
        }

        [MenuItem("Medieval Life/Setup Lengkap (Fase A-E + Scene Demo)")]
        public static void SetupEverythingOneClick()
        {
            PhaseAAssetMenu.CreateDefaultPresets();
            PhaseBAssetMenu.CreateStarterPhaseBAssets();
            CreateStarterPhaseCDEAssets();
            MedievalLifeSceneBuilder.CreateDemoScene();
            Debug.Log("[Medieval Life] Setup lengkap Fase A-E dan scene demo selesai!");
        }

        private static Color UnpackRgba(uint rgba)
        {
            byte r = (byte)((rgba >> 24) & 0xFF);
            byte g = (byte)((rgba >> 16) & 0xFF);
            byte b = (byte)((rgba >> 8) & 0xFF);
            byte a = (byte)(rgba & 0xFF);
            return new Color32(r, g, b, a);
        }

        private static void EnsureFolder(string parent, string child)
        {
            string full = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
