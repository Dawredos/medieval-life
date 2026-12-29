using System;
using System.Collections.Generic;
using MedievalLife.Core.Alliances;
using UnityEngine;

namespace MedievalLife.Unity.Config
{
    [Serializable]
    public struct RolePermissionEntry
    {
        public AllianceRole Role;
        public string CustomDisplayName;
        public AlliancePermission Permissions;
    }

    [CreateAssetMenu(fileName = "AllianceRolePreset", menuName = "Medieval Life/Konfigurasi/Preset Pangkat Aliansi")]
    public sealed class AllianceRolePresetSO : ScriptableObject
    {
        [Tooltip("Urutan pangkat dari Rekrut hingga Pemimpin. Nama kosong akan memakai lokalisasi Bahasa Indonesia bawaan.")]
        public List<RolePermissionEntry> Entries = new List<RolePermissionEntry>();

        public void ResetToDefaults()
        {
            Entries.Clear();
            List<AllianceRoleConfig> defaults = AllianceRoleConfig.CreateDefaultConfigs();
            for (int i = 0; i < defaults.Count; i++)
            {
                Entries.Add(new RolePermissionEntry
                {
                    Role = defaults[i].Role,
                    CustomDisplayName = string.Empty,
                    Permissions = defaults[i].Permissions
                });
            }
        }

        public List<AllianceRoleConfig> ToCoreConfigs()
        {
            if (Entries == null || Entries.Count == 0)
            {
                return AllianceRoleConfig.CreateDefaultConfigs();
            }

            List<AllianceRoleConfig> list = new List<AllianceRoleConfig>(Entries.Count);
            for (int i = 0; i < Entries.Count; i++)
            {
                RolePermissionEntry e = Entries[i];
                list.Add(new AllianceRoleConfig
                {
                    Role = e.Role,
                    CustomDisplayName = e.CustomDisplayName ?? string.Empty,
                    PermissionsMask = e.Role == AllianceRole.Leader
                        ? (uint)AlliancePermission.All
                        : (uint)(e.Permissions & ~(AlliancePermission.TransferLeadership | AlliancePermission.DisbandAlliance))
                });
            }

            return list;
        }
    }
}
