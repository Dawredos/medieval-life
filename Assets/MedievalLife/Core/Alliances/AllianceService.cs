using System;
using System.Collections.Generic;
using MedievalLife.Core.Networking;
using MedievalLife.Core.Social.Friends;

namespace MedievalLife.Core.Alliances
{
    /// <summary>
    /// Server-authoritative Alliance system supporting creation, emblem, description,
    /// invitations, role hierarchy, configurable permissions, announcements,
    /// leadership transfer, departure, member removal, and disbandment.
    /// </summary>
    public sealed class AllianceService
    {
        private readonly Dictionary<ulong, PlayerIdentity> _players;
        private readonly FriendService _friends;
        private readonly NetworkSessionConfig _config;
        private readonly INetworkTransport _transport;
        private readonly IClock _clock;

        private readonly Dictionary<ulong, Alliance> _alliances = new Dictionary<ulong, Alliance>();
        private readonly Dictionary<ulong, ulong> _playerToAlliance = new Dictionary<ulong, ulong>();
        private readonly Dictionary<ulong, AllianceInvite> _invites = new Dictionary<ulong, AllianceInvite>();

        private ulong _nextAllianceId = 1;
        private ulong _nextInviteId = 1;
        private ulong _nextAnnouncementId = 1;

        public AllianceService(
            Dictionary<ulong, PlayerIdentity> players,
            FriendService friends,
            NetworkSessionConfig config,
            INetworkTransport transport,
            IClock clock)
        {
            _players = players;
            _friends = friends;
            _config = config;
            _transport = transport;
            _clock = clock;
        }

        public ulong NextAllianceId { get { return _nextAllianceId; } }
        public ulong NextInviteId { get { return _nextInviteId; } }
        public ulong NextAnnouncementId { get { return _nextAnnouncementId; } }

        public Alliance GetAllianceById(ulong allianceId)
        {
            Alliance alliance;
            return _alliances.TryGetValue(allianceId, out alliance) ? alliance : null;
        }

        public Alliance GetAllianceOfPlayer(ulong playerId)
        {
            ulong allianceId;
            Alliance alliance;
            if (_playerToAlliance.TryGetValue(playerId, out allianceId) &&
                _alliances.TryGetValue(allianceId, out alliance))
            {
                return alliance;
            }

            return null;
        }

        public bool AreInSameAlliance(ulong playerA, ulong playerB)
        {
            ulong a;
            ulong b;
            return _playerToAlliance.TryGetValue(playerA, out a) &&
                   _playerToAlliance.TryGetValue(playerB, out b) &&
                   a == b;
        }

        public bool HasPermission(ulong playerId, AlliancePermission permission)
        {
            Alliance alliance = GetAllianceOfPlayer(playerId);
            if (alliance == null)
            {
                return false;
            }

            AllianceMember member = alliance.FindMember(playerId);
            if (member == null)
            {
                return false;
            }

            if (member.Role == AllianceRole.Leader)
            {
                return true;
            }

            AllianceRoleConfig roleConfig = alliance.FindRoleConfig(member.Role);
            return roleConfig != null && roleConfig.HasPermission(permission);
        }

        public ServerResult<Alliance> CreateAlliance(
            ulong founderId,
            string name,
            string description,
            AllianceEmblem emblem)
        {
            if (!_players.ContainsKey(founderId))
            {
                return ServerResult<Alliance>.Fail(NetworkErrorCode.PlayerNotFound, "common.error.player_not_found");
            }

            if (_playerToAlliance.ContainsKey(founderId))
            {
                return ServerResult<Alliance>.Fail(NetworkErrorCode.AlreadyExists, "alliance.already_in_alliance");
            }

            string cleanName = name == null ? string.Empty : name.Trim();
            if (cleanName.Length < 3 || cleanName.Length > 32)
            {
                return ServerResult<Alliance>.Fail(NetworkErrorCode.InvalidInput, "alliance.name_invalid");
            }

            if (IsNameTaken(cleanName))
            {
                return ServerResult<Alliance>.Fail(NetworkErrorCode.Conflict, "alliance.name_taken");
            }

            string cleanDesc = description == null ? string.Empty : description.Trim();
            if (cleanDesc.Length > _config.MaxDescriptionLength)
            {
                return ServerResult<Alliance>.Fail(NetworkErrorCode.InvalidInput, "alliance.description_too_long");
            }

            bool emblemValid;
            AllianceEmblem cleanEmblem = SanitizeEmblem(emblem, out emblemValid);
            if (!emblemValid)
            {
                return ServerResult<Alliance>.Fail(NetworkErrorCode.InvalidInput, "alliance.tag_invalid");
            }

            long now = _clock.UnixSeconds;
            Alliance alliance = new Alliance
            {
                AllianceId = _nextAllianceId++,
                Name = cleanName,
                Description = cleanDesc,
                Emblem = cleanEmblem,
                LeaderId = founderId,
                CreatedAtUnixSeconds = now,
                RoleConfigs = AllianceRoleConfig.CreateDefaultConfigs()
            };

            alliance.Members.Add(new AllianceMember
            {
                PlayerId = founderId,
                Role = AllianceRole.Leader,
                JoinedAtUnixSeconds = now,
                ContributionPoints = 0
            });

            _alliances[alliance.AllianceId] = alliance;
            _playerToAlliance[founderId] = alliance.AllianceId;

            _transport.SendToClient(founderId, new NetworkEnvelope
            {
                EventKind = NetworkEventKind.AllianceUpdated,
                TargetPlayerId = founderId,
                PayloadKey = "alliance.created",
                PayloadArgs = new[] { alliance.Name },
                ServerUnixSeconds = now
            });

            return ServerResult<Alliance>.Ok(alliance, "alliance.created", alliance.Name);
        }

        public ServerResult UpdateAllianceInfo(ulong actorId, string newDescription, AllianceEmblem newEmblem)
        {
            Alliance alliance = GetAllianceOfPlayer(actorId);
            if (alliance == null)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "alliance.not_in_alliance");
            }

            if (!HasPermission(actorId, AlliancePermission.ManageEmblemAndInfo))
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            if (newDescription != null)
            {
                string trimmed = newDescription.Trim();
                if (trimmed.Length > _config.MaxDescriptionLength)
                {
                    return ServerResult.Fail(NetworkErrorCode.InvalidInput, "alliance.description_too_long");
                }

                alliance.Description = trimmed;
            }

            if (newEmblem != null)
            {
                bool valid;
                AllianceEmblem sanitized = SanitizeEmblem(newEmblem, out valid);
                if (!valid)
                {
                    return ServerResult.Fail(NetworkErrorCode.InvalidInput, "alliance.tag_invalid");
                }

                alliance.Emblem = sanitized;
            }

            BroadcastAllianceUpdate(alliance, "alliance.updated");
            return ServerResult.Ok("alliance.updated");
        }

        public ServerResult<AllianceInvite> InvitePlayer(ulong inviterId, ulong targetId)
        {
            PruneExpiredInvites();

            Alliance alliance = GetAllianceOfPlayer(inviterId);
            if (alliance == null)
            {
                return ServerResult<AllianceInvite>.Fail(NetworkErrorCode.NotFound, "alliance.not_in_alliance");
            }

            if (!HasPermission(inviterId, AlliancePermission.InviteMembers))
            {
                return ServerResult<AllianceInvite>.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            PlayerIdentity target;
            if (!_players.TryGetValue(targetId, out target))
            {
                return ServerResult<AllianceInvite>.Fail(NetworkErrorCode.PlayerNotFound, "common.error.player_not_found");
            }

            if (inviterId == targetId)
            {
                return ServerResult<AllianceInvite>.Fail(NetworkErrorCode.SelfAction, "common.error.self_action");
            }

            if (_friends.IsBlockedEitherWay(inviterId, targetId))
            {
                return ServerResult<AllianceInvite>.Fail(NetworkErrorCode.Blocked, "common.error.unauthorized");
            }

            if (!_friends.GetPrivacy(targetId).AllowAllianceInvites)
            {
                return ServerResult<AllianceInvite>.Fail(NetworkErrorCode.PrivacyBlocked, "alliance.invite.privacy_disabled");
            }

            if (_playerToAlliance.ContainsKey(targetId))
            {
                return ServerResult<AllianceInvite>.Fail(NetworkErrorCode.Conflict, "alliance.target_in_alliance");
            }

            if (alliance.Members.Count >= _config.MaxAllianceMembers)
            {
                return ServerResult<AllianceInvite>.Fail(NetworkErrorCode.LimitReached, "alliance.full");
            }

            foreach (AllianceInvite existing in _invites.Values)
            {
                if (existing.AllianceId == alliance.AllianceId && existing.TargetPlayerId == targetId)
                {
                    return ServerResult<AllianceInvite>.Fail(NetworkErrorCode.AlreadyExists, "alliance.invite.already_exists");
                }
            }

            long now = _clock.UnixSeconds;
            AllianceInvite invite = new AllianceInvite
            {
                InviteId = _nextInviteId++,
                AllianceId = alliance.AllianceId,
                InvitedByPlayerId = inviterId,
                TargetPlayerId = targetId,
                CreatedAtUnixSeconds = now,
                ExpiresAtUnixSeconds = now + _config.InviteExpirySeconds
            };
            _invites[invite.InviteId] = invite;

            _transport.SendToClient(targetId, new NetworkEnvelope
            {
                EventKind = NetworkEventKind.AllianceInviteReceived,
                TargetPlayerId = targetId,
                PayloadKey = "alliance.invite.sent",
                PayloadArgs = new[] { alliance.Name },
                ServerUnixSeconds = now
            });

            return ServerResult<AllianceInvite>.Ok(invite, "alliance.invite.sent", target.DisplayName);
        }

        public ServerResult AcceptInvite(ulong targetId, ulong inviteId)
        {
            PruneExpiredInvites();

            AllianceInvite invite;
            if (!_invites.TryGetValue(inviteId, out invite) || invite.TargetPlayerId != targetId)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "alliance.invite.not_found");
            }

            if (_playerToAlliance.ContainsKey(targetId))
            {
                return ServerResult.Fail(NetworkErrorCode.Conflict, "alliance.already_in_alliance");
            }

            Alliance alliance;
            if (!_alliances.TryGetValue(invite.AllianceId, out alliance))
            {
                _invites.Remove(inviteId);
                return ServerResult.Fail(NetworkErrorCode.NotFound, "alliance.not_found");
            }

            if (alliance.Members.Count >= _config.MaxAllianceMembers)
            {
                return ServerResult.Fail(NetworkErrorCode.LimitReached, "alliance.full");
            }

            _invites.Remove(inviteId);
            // Cancel any other pending invites for this player so they cannot join twice
            RemoveAllInvitesForTarget(targetId);

            long now = _clock.UnixSeconds;
            alliance.Members.Add(new AllianceMember
            {
                PlayerId = targetId,
                Role = AllianceRole.Recruit,
                JoinedAtUnixSeconds = now,
                ContributionPoints = 0
            });
            _playerToAlliance[targetId] = alliance.AllianceId;

            BroadcastAllianceUpdate(alliance, "alliance.invite.accepted", alliance.Name);
            return ServerResult.Ok("alliance.invite.accepted", alliance.Name);
        }

        public ServerResult RejectInvite(ulong targetId, ulong inviteId)
        {
            PruneExpiredInvites();

            AllianceInvite invite;
            if (!_invites.TryGetValue(inviteId, out invite) || invite.TargetPlayerId != targetId)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "alliance.invite.not_found");
            }

            _invites.Remove(inviteId);
            return ServerResult.Ok("alliance.invite.rejected");
        }

        public ServerResult CancelInvite(ulong actorId, ulong inviteId)
        {
            PruneExpiredInvites();

            AllianceInvite invite;
            if (!_invites.TryGetValue(inviteId, out invite))
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "alliance.invite.not_found");
            }

            Alliance alliance = GetAllianceOfPlayer(actorId);
            if (alliance == null || alliance.AllianceId != invite.AllianceId)
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            if (!HasPermission(actorId, AlliancePermission.InviteMembers))
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            _invites.Remove(inviteId);
            return ServerResult.Ok("alliance.invite.cancelled");
        }

        public ServerResult LeaveAlliance(ulong actorId)
        {
            Alliance alliance = GetAllianceOfPlayer(actorId);
            if (alliance == null)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "alliance.not_in_alliance");
            }

            if (alliance.LeaderId == actorId)
            {
                return ServerResult.Fail(NetworkErrorCode.Conflict, "alliance.leader_must_transfer");
            }

            RemoveMemberInternal(alliance, actorId);
            BroadcastAllianceUpdate(alliance, "alliance.left");
            return ServerResult.Ok("alliance.left");
        }

        public ServerResult RemoveMember(ulong actorId, ulong targetId)
        {
            Alliance alliance = GetAllianceOfPlayer(actorId);
            if (alliance == null)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "alliance.not_in_alliance");
            }

            if (actorId == targetId)
            {
                return ServerResult.Fail(NetworkErrorCode.SelfAction, "common.error.self_action");
            }

            if (!HasPermission(actorId, AlliancePermission.RemoveMembers))
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            AllianceMember actor = alliance.FindMember(actorId);
            AllianceMember target = alliance.FindMember(targetId);
            if (actor == null || target == null)
            {
                return ServerResult.Fail(NetworkErrorCode.PlayerNotFound, "common.error.player_not_found");
            }

            if (target.Role >= actor.Role)
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "alliance.cannot_remove_higher_role");
            }

            RemoveMemberInternal(alliance, targetId);
            PlayerIdentity identity;
            string targetName = _players.TryGetValue(targetId, out identity) ? identity.DisplayName : targetId.ToString();
            BroadcastAllianceUpdate(alliance, "alliance.member_removed", targetName);
            return ServerResult.Ok("alliance.member_removed", targetName);
        }

        public ServerResult ChangeMemberRole(ulong actorId, ulong targetId, AllianceRole newRole)
        {
            Alliance alliance = GetAllianceOfPlayer(actorId);
            if (alliance == null)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "alliance.not_in_alliance");
            }

            if (newRole == AllianceRole.Leader)
            {
                return ServerResult.Fail(NetworkErrorCode.InvalidInput, "alliance.cannot_change_role");
            }

            if (!HasPermission(actorId, AlliancePermission.ManageRoles))
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            AllianceMember actor = alliance.FindMember(actorId);
            AllianceMember target = alliance.FindMember(targetId);
            if (actor == null || target == null)
            {
                return ServerResult.Fail(NetworkErrorCode.PlayerNotFound, "common.error.player_not_found");
            }

            if (target.Role >= actor.Role || newRole >= actor.Role)
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "alliance.cannot_change_role");
            }

            target.Role = newRole;
            PlayerIdentity identity;
            string targetName = _players.TryGetValue(targetId, out identity) ? identity.DisplayName : targetId.ToString();
            BroadcastAllianceUpdate(alliance, "alliance.role_changed", targetName, newRole.ToString());
            return ServerResult.Ok("alliance.role_changed", targetName, newRole.ToString());
        }

        public ServerResult UpdateRolePermissions(
            ulong actorId,
            AllianceRole role,
            AlliancePermission newPermissions,
            string customDisplayName = null)
        {
            Alliance alliance = GetAllianceOfPlayer(actorId);
            if (alliance == null)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "alliance.not_in_alliance");
            }

            if (role == AllianceRole.Leader)
            {
                return ServerResult.Fail(NetworkErrorCode.Conflict, "alliance.cannot_edit_leader_permissions");
            }

            if (!HasPermission(actorId, AlliancePermission.ManageRoles))
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            AllianceRoleConfig roleConfig = alliance.FindRoleConfig(role);
            if (roleConfig == null)
            {
                roleConfig = new AllianceRoleConfig { Role = role };
                alliance.RoleConfigs.Add(roleConfig);
            }

            // Never allow granting TransferLeadership or DisbandAlliance to non-leader roles
            AlliancePermission safeMask = newPermissions & ~(AlliancePermission.TransferLeadership | AlliancePermission.DisbandAlliance);
            roleConfig.Permissions = safeMask;

            if (customDisplayName != null)
            {
                string trimmed = customDisplayName.Trim();
                roleConfig.CustomDisplayName = trimmed.Length <= 24 ? trimmed : trimmed.Substring(0, 24);
            }

            BroadcastAllianceUpdate(alliance, "alliance.permissions_updated", role.ToString());
            return ServerResult.Ok("alliance.permissions_updated", role.ToString());
        }

        public ServerResult TransferLeadership(ulong currentLeaderId, ulong newLeaderId)
        {
            Alliance alliance = GetAllianceOfPlayer(currentLeaderId);
            if (alliance == null)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "alliance.not_in_alliance");
            }

            if (alliance.LeaderId != currentLeaderId)
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            if (currentLeaderId == newLeaderId)
            {
                return ServerResult.Fail(NetworkErrorCode.SelfAction, "common.error.self_action");
            }

            AllianceMember oldLeader = alliance.FindMember(currentLeaderId);
            AllianceMember newLeader = alliance.FindMember(newLeaderId);
            if (oldLeader == null || newLeader == null)
            {
                return ServerResult.Fail(NetworkErrorCode.PlayerNotFound, "common.error.player_not_found");
            }

            oldLeader.Role = AllianceRole.Officer;
            newLeader.Role = AllianceRole.Leader;
            alliance.LeaderId = newLeaderId;

            PlayerIdentity identity;
            string targetName = _players.TryGetValue(newLeaderId, out identity) ? identity.DisplayName : newLeaderId.ToString();
            BroadcastAllianceUpdate(alliance, "alliance.leader_transferred", targetName);
            return ServerResult.Ok("alliance.leader_transferred", targetName);
        }

        public ServerResult DisbandAlliance(ulong leaderId)
        {
            Alliance alliance = GetAllianceOfPlayer(leaderId);
            if (alliance == null)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "alliance.not_in_alliance");
            }

            if (alliance.LeaderId != leaderId || !HasPermission(leaderId, AlliancePermission.DisbandAlliance))
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            ulong[] recipients = alliance.GetMemberIds();
            for (int i = 0; i < recipients.Length; i++)
            {
                _playerToAlliance.Remove(recipients[i]);
            }

            List<ulong> staleInvites = new List<ulong>();
            foreach (KeyValuePair<ulong, AllianceInvite> pair in _invites)
            {
                if (pair.Value.AllianceId == alliance.AllianceId)
                {
                    staleInvites.Add(pair.Key);
                }
            }

            for (int i = 0; i < staleInvites.Count; i++)
            {
                _invites.Remove(staleInvites[i]);
            }

            string allianceName = alliance.Name;
            _alliances.Remove(alliance.AllianceId);

            _transport.BroadcastToPlayers(recipients, new NetworkEnvelope
            {
                EventKind = NetworkEventKind.AllianceDisbanded,
                PayloadKey = "alliance.disbanded",
                PayloadArgs = new[] { allianceName },
                ServerUnixSeconds = _clock.UnixSeconds
            });

            return ServerResult.Ok("alliance.disbanded", allianceName);
        }

        public ServerResult<AllianceAnnouncement> PostAnnouncement(ulong authorId, string content)
        {
            Alliance alliance = GetAllianceOfPlayer(authorId);
            if (alliance == null)
            {
                return ServerResult<AllianceAnnouncement>.Fail(NetworkErrorCode.NotFound, "alliance.not_in_alliance");
            }

            if (!HasPermission(authorId, AlliancePermission.ManageAnnouncements))
            {
                return ServerResult<AllianceAnnouncement>.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            string trimmed = content == null ? string.Empty : content.Trim();
            if (trimmed.Length == 0)
            {
                return ServerResult<AllianceAnnouncement>.Fail(NetworkErrorCode.InvalidInput, "common.error.invalid_input");
            }

            if (trimmed.Length > _config.MaxAnnouncementLength)
            {
                return ServerResult<AllianceAnnouncement>.Fail(NetworkErrorCode.InvalidInput, "alliance.announcement.too_long");
            }

            AllianceAnnouncement announcement = new AllianceAnnouncement
            {
                AnnouncementId = _nextAnnouncementId++,
                AuthorPlayerId = authorId,
                Content = trimmed,
                CreatedAtUnixSeconds = _clock.UnixSeconds
            };

            alliance.Announcements.Insert(0, announcement);
            while (alliance.Announcements.Count > _config.MaxAllianceAnnouncements)
            {
                alliance.Announcements.RemoveAt(alliance.Announcements.Count - 1);
            }

            _transport.BroadcastToPlayers(alliance.GetMemberIds(), new NetworkEnvelope
            {
                EventKind = NetworkEventKind.AllianceAnnouncementAdded,
                PayloadKey = "alliance.announcement.posted",
                PayloadArgs = new[] { trimmed },
                ServerUnixSeconds = announcement.CreatedAtUnixSeconds
            });

            return ServerResult<AllianceAnnouncement>.Ok(announcement, "alliance.announcement.posted");
        }

        public ServerResult RemoveAnnouncement(ulong actorId, ulong announcementId)
        {
            Alliance alliance = GetAllianceOfPlayer(actorId);
            if (alliance == null)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "alliance.not_in_alliance");
            }

            if (!HasPermission(actorId, AlliancePermission.ManageAnnouncements))
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            for (int i = 0; i < alliance.Announcements.Count; i++)
            {
                if (alliance.Announcements[i].AnnouncementId == announcementId)
                {
                    alliance.Announcements.RemoveAt(i);
                    BroadcastAllianceUpdate(alliance, "alliance.announcement.removed");
                    return ServerResult.Ok("alliance.announcement.removed");
                }
            }

            return ServerResult.Fail(NetworkErrorCode.NotFound, "alliance.announcement.not_found");
        }

        public List<Alliance> ExportAlliances()
        {
            return new List<Alliance>(_alliances.Values);
        }

        public void ImportState(
            List<Alliance> alliances,
            ulong nextAllianceId,
            ulong nextInviteId,
            ulong nextAnnouncementId)
        {
            _alliances.Clear();
            _playerToAlliance.Clear();
            _invites.Clear();

            _nextAllianceId = nextAllianceId > 0 ? nextAllianceId : 1;
            _nextInviteId = nextInviteId > 0 ? nextInviteId : 1;
            _nextAnnouncementId = nextAnnouncementId > 0 ? nextAnnouncementId : 1;

            if (alliances == null)
            {
                return;
            }

            for (int i = 0; i < alliances.Count; i++)
            {
                Alliance alliance = alliances[i];
                if (alliance == null) continue;

                if (alliance.RoleConfigs == null || alliance.RoleConfigs.Count == 0)
                {
                    alliance.RoleConfigs = AllianceRoleConfig.CreateDefaultConfigs();
                }

                _alliances[alliance.AllianceId] = alliance;
                if (alliance.AllianceId >= _nextAllianceId)
                {
                    _nextAllianceId = alliance.AllianceId + 1;
                }

                for (int m = 0; m < alliance.Members.Count; m++)
                {
                    _playerToAlliance[alliance.Members[m].PlayerId] = alliance.AllianceId;
                }

                for (int a = 0; a < alliance.Announcements.Count; a++)
                {
                    if (alliance.Announcements[a].AnnouncementId >= _nextAnnouncementId)
                    {
                        _nextAnnouncementId = alliance.Announcements[a].AnnouncementId + 1;
                    }
                }
            }
        }

        private bool IsNameTaken(string name)
        {
            foreach (Alliance alliance in _alliances.Values)
            {
                if (string.Equals(alliance.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private void RemoveMemberInternal(Alliance alliance, ulong playerId)
        {
            _playerToAlliance.Remove(playerId);
            for (int i = alliance.Members.Count - 1; i >= 0; i--)
            {
                if (alliance.Members[i].PlayerId == playerId)
                {
                    alliance.Members.RemoveAt(i);
                    break;
                }
            }
        }

        private void RemoveAllInvitesForTarget(ulong targetId)
        {
            List<ulong> toRemove = new List<ulong>();
            foreach (KeyValuePair<ulong, AllianceInvite> pair in _invites)
            {
                if (pair.Value.TargetPlayerId == targetId)
                {
                    toRemove.Add(pair.Key);
                }
            }

            for (int i = 0; i < toRemove.Count; i++)
            {
                _invites.Remove(toRemove[i]);
            }
        }

        private void BroadcastAllianceUpdate(Alliance alliance, string messageKey, params string[] args)
        {
            _transport.BroadcastToPlayers(alliance.GetMemberIds(), new NetworkEnvelope
            {
                EventKind = NetworkEventKind.AllianceUpdated,
                PayloadKey = messageKey,
                PayloadArgs = args,
                ServerUnixSeconds = _clock.UnixSeconds
            });
        }

        private static AllianceEmblem SanitizeEmblem(AllianceEmblem input, out bool valid)
        {
            valid = true;
            if (input == null)
            {
                return new AllianceEmblem { Tag = "ML" };
            }

            string tag = input.Tag == null ? string.Empty : input.Tag.Trim().ToUpperInvariant();
            if (tag.Length < 2 || tag.Length > 5)
            {
                valid = false;
                return null;
            }

            for (int i = 0; i < tag.Length; i++)
            {
                char c = tag[i];
                bool isAlnum = (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
                if (!isAlnum)
                {
                    valid = false;
                    return null;
                }
            }

            return new AllianceEmblem
            {
                Tag = tag,
                IconIndex = input.IconIndex < 0 ? 0 : input.IconIndex,
                PrimaryColorRgba = input.PrimaryColorRgba,
                SecondaryColorRgba = input.SecondaryColorRgba,
                PatternIndex = input.PatternIndex < 0 ? 0 : input.PatternIndex
            };
        }

        private void PruneExpiredInvites()
        {
            long now = _clock.UnixSeconds;
            List<ulong> expired = null;
            foreach (KeyValuePair<ulong, AllianceInvite> pair in _invites)
            {
                if (now >= pair.Value.ExpiresAtUnixSeconds)
                {
                    if (expired == null) expired = new List<ulong>();
                    expired.Add(pair.Key);
                }
            }

            if (expired != null)
            {
                for (int i = 0; i < expired.Count; i++)
                {
                    _invites.Remove(expired[i]);
                }
            }
        }
    }
}
