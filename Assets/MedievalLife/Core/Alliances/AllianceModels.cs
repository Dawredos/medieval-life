using System;
using System.Collections.Generic;

namespace MedievalLife.Core.Alliances
{
    /// <summary>
    /// Configurable hierarchy ordered from lowest (Recruit) to highest (Leader).
    /// Localized labels live in MedievalLifeStringsId (Pemimpin, Perwira, Veteran, Anggota, Rekrut).
    /// </summary>
    public enum AllianceRole : byte
    {
        Recruit = 0,
        Member = 1,
        Veteran = 2,
        Officer = 3,
        Leader = 4
    }

    /// <summary>
    /// Bitflag permissions covering Phase A now and clean hooks for Phases B-E.
    /// </summary>
    [Flags]
    public enum AlliancePermission : uint
    {
        None = 0,
        UseAllianceChat = 1u << 0,
        AccessSharedFacilities = 1u << 1,
        ParticipateInActivities = 1u << 2,
        AccessSharedStorage = 1u << 3,
        BuildInTerritory = 1u << 4,
        InviteMembers = 1u << 5,
        RemoveMembers = 1u << 6,
        ManageRoles = 1u << 7,
        ManageAnnouncements = 1u << 8,
        ManageEmblemAndInfo = 1u << 9,
        ManageDiplomacy = 1u << 10,
        ManageSharedResources = 1u << 11,
        DeclareWar = 1u << 12,
        TransferLeadership = 1u << 13,
        DisbandAlliance = 1u << 14,
        All = 0x7FFFu
    }

    [Serializable]
    public sealed class AllianceEmblem
    {
        public string Tag = string.Empty; // 2-5 alphanumeric chars (e.g. "GARUD")
        public int IconIndex;
        public uint PrimaryColorRgba = 0x8B1E1EFF;
        public uint SecondaryColorRgba = 0xD4AF37FF;
        public int PatternIndex;
    }

    [Serializable]
    public sealed class AllianceRoleConfig
    {
        public AllianceRole Role;
        public string CustomDisplayName = string.Empty; // Optional alliance override; empty uses localized default
        public uint PermissionsMask;

        public AlliancePermission Permissions
        {
            get { return (AlliancePermission)PermissionsMask; }
            set { PermissionsMask = (uint)value; }
        }

        public bool HasPermission(AlliancePermission permission)
        {
            return (PermissionsMask & (uint)permission) == (uint)permission;
        }

        public static List<AllianceRoleConfig> CreateDefaultConfigs()
        {
            return new List<AllianceRoleConfig>(5)
            {
                new AllianceRoleConfig
                {
                    Role = AllianceRole.Leader,
                    PermissionsMask = (uint)AlliancePermission.All
                },
                new AllianceRoleConfig
                {
                    Role = AllianceRole.Officer,
                    PermissionsMask = (uint)(
                        AlliancePermission.UseAllianceChat |
                        AlliancePermission.AccessSharedFacilities |
                        AlliancePermission.ParticipateInActivities |
                        AlliancePermission.AccessSharedStorage |
                        AlliancePermission.BuildInTerritory |
                        AlliancePermission.InviteMembers |
                        AlliancePermission.RemoveMembers |
                        AlliancePermission.ManageAnnouncements)
                },
                new AllianceRoleConfig
                {
                    Role = AllianceRole.Veteran,
                    PermissionsMask = (uint)(
                        AlliancePermission.UseAllianceChat |
                        AlliancePermission.AccessSharedFacilities |
                        AlliancePermission.ParticipateInActivities |
                        AlliancePermission.AccessSharedStorage |
                        AlliancePermission.BuildInTerritory)
                },
                new AllianceRoleConfig
                {
                    Role = AllianceRole.Member,
                    PermissionsMask = (uint)(
                        AlliancePermission.UseAllianceChat |
                        AlliancePermission.AccessSharedFacilities |
                        AlliancePermission.ParticipateInActivities)
                },
                new AllianceRoleConfig
                {
                    Role = AllianceRole.Recruit,
                    PermissionsMask = (uint)(
                        AlliancePermission.UseAllianceChat |
                        AlliancePermission.ParticipateInActivities)
                }
            };
        }

        public static string GetDefaultLocalizationKey(AllianceRole role)
        {
            switch (role)
            {
                case AllianceRole.Leader: return "alliance.role.leader";
                case AllianceRole.Officer: return "alliance.role.officer";
                case AllianceRole.Veteran: return "alliance.role.veteran";
                case AllianceRole.Member: return "alliance.role.member";
                default: return "alliance.role.recruit";
            }
        }
    }

    [Serializable]
    public sealed class AllianceMember
    {
        public ulong PlayerId;
        public AllianceRole Role = AllianceRole.Recruit;
        public long JoinedAtUnixSeconds;
        public int ContributionPoints;
    }

    [Serializable]
    public sealed class AllianceAnnouncement
    {
        public ulong AnnouncementId;
        public ulong AuthorPlayerId;
        public string Content = string.Empty;
        public long CreatedAtUnixSeconds;
    }

    [Serializable]
    public sealed class AllianceInvite
    {
        public ulong InviteId;
        public ulong AllianceId;
        public ulong InvitedByPlayerId;
        public ulong TargetPlayerId;
        public long CreatedAtUnixSeconds;
        public long ExpiresAtUnixSeconds;
    }

    /// <summary>
    /// Persistent social organization with membership, hierarchy, emblem, description,
    /// announcements, and configurable permissions.
    /// </summary>
    [Serializable]
    public sealed class Alliance
    {
        public ulong AllianceId;
        public string Name = string.Empty;
        public string Description = string.Empty;
        public AllianceEmblem Emblem = new AllianceEmblem();
        public ulong LeaderId;
        public long CreatedAtUnixSeconds;

        public List<AllianceRoleConfig> RoleConfigs = new List<AllianceRoleConfig>();
        public List<AllianceMember> Members = new List<AllianceMember>();
        public List<AllianceAnnouncement> Announcements = new List<AllianceAnnouncement>();

        public ulong[] GetMemberIds()
        {
            ulong[] ids = new ulong[Members.Count];
            for (int i = 0; i < Members.Count; i++)
            {
                ids[i] = Members[i].PlayerId;
            }

            return ids;
        }

        public AllianceMember FindMember(ulong playerId)
        {
            for (int i = 0; i < Members.Count; i++)
            {
                if (Members[i].PlayerId == playerId)
                {
                    return Members[i];
                }
            }

            return null;
        }

        public AllianceRoleConfig FindRoleConfig(AllianceRole role)
        {
            for (int i = 0; i < RoleConfigs.Count; i++)
            {
                if (RoleConfigs[i].Role == role)
                {
                    return RoleConfigs[i];
                }
            }

            return null;
        }
    }
}
