using System.Collections.Generic;
using MedievalLife.Core.Networking;
using MedievalLife.Core.Social.Friends;

namespace MedievalLife.Core.Social.Parties
{
    /// <summary>
    /// Server-authoritative temporary Party system.
    /// Players can invite anyone into a Party without requiring Alliance membership.
    /// </summary>
    public sealed class PartyService
    {
        private readonly Dictionary<ulong, PlayerIdentity> _players;
        private readonly FriendService _friends;
        private readonly NetworkSessionConfig _config;
        private readonly INetworkTransport _transport;
        private readonly IClock _clock;

        private readonly Dictionary<ulong, Party> _parties = new Dictionary<ulong, Party>();
        private readonly Dictionary<ulong, ulong> _playerToParty = new Dictionary<ulong, ulong>();
        private readonly Dictionary<ulong, PartyInvite> _invites = new Dictionary<ulong, PartyInvite>();

        private ulong _nextPartyId = 1;
        private ulong _nextInviteId = 1;

        public PartyService(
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

        public Party GetPartyOfPlayer(ulong playerId)
        {
            ulong partyId;
            Party party;
            if (_playerToParty.TryGetValue(playerId, out partyId) &&
                _parties.TryGetValue(partyId, out party))
            {
                return party;
            }

            return null;
        }

        public bool AreInSameParty(ulong playerA, ulong playerB)
        {
            ulong pA;
            ulong pB;
            return _playerToParty.TryGetValue(playerA, out pA) &&
                   _playerToParty.TryGetValue(playerB, out pB) &&
                   pA == pB;
        }

        public ServerResult<Party> CreateParty(ulong leaderId)
        {
            if (!_players.ContainsKey(leaderId))
            {
                return ServerResult<Party>.Fail(NetworkErrorCode.PlayerNotFound, "common.error.player_not_found");
            }

            if (_playerToParty.ContainsKey(leaderId))
            {
                return ServerResult<Party>.Fail(NetworkErrorCode.AlreadyExists, "party.already_in_party");
            }

            long now = _clock.UnixSeconds;
            Party party = new Party
            {
                PartyId = _nextPartyId++,
                LeaderId = leaderId,
                CreatedAtUnixSeconds = now
            };
            party.Members.Add(new PartyMember
            {
                PlayerId = leaderId,
                Role = PartyRole.Leader,
                JoinedAtUnixSeconds = now
            });

            _parties[party.PartyId] = party;
            _playerToParty[leaderId] = party.PartyId;
            return ServerResult<Party>.Ok(party, "party.created");
        }

        public ServerResult<PartyInvite> InvitePlayer(ulong inviterId, ulong targetId)
        {
            PruneExpiredInvites();

            PlayerIdentity inviter;
            PlayerIdentity target;
            if (!_players.TryGetValue(inviterId, out inviter) ||
                !_players.TryGetValue(targetId, out target))
            {
                return ServerResult<PartyInvite>.Fail(NetworkErrorCode.PlayerNotFound, "common.error.player_not_found");
            }

            if (inviterId == targetId)
            {
                return ServerResult<PartyInvite>.Fail(NetworkErrorCode.SelfAction, "common.error.self_action");
            }

            if (_friends.IsBlockedEitherWay(inviterId, targetId))
            {
                return ServerResult<PartyInvite>.Fail(NetworkErrorCode.Blocked, "common.error.unauthorized");
            }

            if (!_friends.GetPrivacy(targetId).AllowPartyInvites)
            {
                return ServerResult<PartyInvite>.Fail(NetworkErrorCode.PrivacyBlocked, "party.invite.privacy_disabled");
            }

            if (_playerToParty.ContainsKey(targetId))
            {
                return ServerResult<PartyInvite>.Fail(NetworkErrorCode.Conflict, "party.target_in_party");
            }

            // Auto-create party for inviter so inviting a friend works seamlessly in 1 step
            Party party = GetPartyOfPlayer(inviterId);
            if (party == null)
            {
                ServerResult<Party> created = CreateParty(inviterId);
                if (!created.Success)
                {
                    return ServerResult<PartyInvite>.Fail(created.ErrorCode, created.MessageKey);
                }

                party = created.Value;
            }
            else if (party.LeaderId != inviterId)
            {
                return ServerResult<PartyInvite>.Fail(NetworkErrorCode.Unauthorized, "party.not_leader");
            }

            if (party.Members.Count >= _config.MaxPartySize)
            {
                return ServerResult<PartyInvite>.Fail(NetworkErrorCode.LimitReached, "party.full");
            }

            foreach (PartyInvite existing in _invites.Values)
            {
                if (existing.PartyId == party.PartyId && existing.TargetPlayerId == targetId)
                {
                    return ServerResult<PartyInvite>.Ok(existing, "party.invite.sent", target.DisplayName);
                }
            }

            long now = _clock.UnixSeconds;
            PartyInvite invite = new PartyInvite
            {
                InviteId = _nextInviteId++,
                PartyId = party.PartyId,
                InvitedByPlayerId = inviterId,
                TargetPlayerId = targetId,
                CreatedAtUnixSeconds = now,
                ExpiresAtUnixSeconds = now + _config.InviteExpirySeconds
            };
            _invites[invite.InviteId] = invite;

            _transport.SendToClient(targetId, new NetworkEnvelope
            {
                EventKind = NetworkEventKind.PartyInviteReceived,
                TargetPlayerId = targetId,
                PayloadKey = "party.invite.sent",
                PayloadArgs = new[] { inviter.DisplayName },
                ServerUnixSeconds = now
            });

            return ServerResult<PartyInvite>.Ok(invite, "party.invite.sent", target.DisplayName);
        }

        public ServerResult AcceptInvite(ulong targetId, ulong inviteId)
        {
            PruneExpiredInvites();

            PartyInvite invite;
            if (!_invites.TryGetValue(inviteId, out invite) || invite.TargetPlayerId != targetId)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "party.invite.not_found");
            }

            if (_playerToParty.ContainsKey(targetId))
            {
                return ServerResult.Fail(NetworkErrorCode.Conflict, "party.already_in_party");
            }

            Party party;
            if (!_parties.TryGetValue(invite.PartyId, out party))
            {
                _invites.Remove(inviteId);
                return ServerResult.Fail(NetworkErrorCode.NotFound, "party.invite.not_found");
            }

            if (party.Members.Count >= _config.MaxPartySize)
            {
                return ServerResult.Fail(NetworkErrorCode.LimitReached, "party.full");
            }

            _invites.Remove(inviteId);
            long now = _clock.UnixSeconds;
            party.Members.Add(new PartyMember
            {
                PlayerId = targetId,
                Role = PartyRole.Member,
                JoinedAtUnixSeconds = now
            });
            _playerToParty[targetId] = party.PartyId;

            _transport.BroadcastToPlayers(party.GetMemberIds(), new NetworkEnvelope
            {
                EventKind = NetworkEventKind.PartyUpdated,
                PayloadKey = "party.invite.accepted",
                ServerUnixSeconds = now
            });

            return ServerResult.Ok("party.invite.accepted");
        }

        public ServerResult RejectInvite(ulong targetId, ulong inviteId)
        {
            PruneExpiredInvites();

            PartyInvite invite;
            if (!_invites.TryGetValue(inviteId, out invite) || invite.TargetPlayerId != targetId)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "party.invite.not_found");
            }

            _invites.Remove(inviteId);
            return ServerResult.Ok("party.invite.rejected");
        }

        public ServerResult LeaveParty(ulong actorId)
        {
            Party party = GetPartyOfPlayer(actorId);
            if (party == null)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "party.not_in_party");
            }

            RemoveMemberInternal(party, actorId);
            return ServerResult.Ok("party.left");
        }

        public ServerResult KickMember(ulong leaderId, ulong targetId)
        {
            Party party = GetPartyOfPlayer(leaderId);
            if (party == null)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "party.not_in_party");
            }

            if (party.LeaderId != leaderId)
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "party.not_leader");
            }

            if (leaderId == targetId)
            {
                return ServerResult.Fail(NetworkErrorCode.SelfAction, "common.error.self_action");
            }

            ulong targetPartyId;
            if (!_playerToParty.TryGetValue(targetId, out targetPartyId) || targetPartyId != party.PartyId)
            {
                return ServerResult.Fail(NetworkErrorCode.PlayerNotFound, "common.error.player_not_found");
            }

            RemoveMemberInternal(party, targetId);
            PlayerIdentity target;
            string targetName = _players.TryGetValue(targetId, out target) ? target.DisplayName : targetId.ToString();
            return ServerResult.Ok("party.member_removed", targetName);
        }

        public ServerResult TransferLeadership(ulong leaderId, ulong newLeaderId)
        {
            Party party = GetPartyOfPlayer(leaderId);
            if (party == null)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "party.not_in_party");
            }

            if (party.LeaderId != leaderId)
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "party.not_leader");
            }

            ulong targetPartyId;
            if (!_playerToParty.TryGetValue(newLeaderId, out targetPartyId) || targetPartyId != party.PartyId)
            {
                return ServerResult.Fail(NetworkErrorCode.PlayerNotFound, "common.error.player_not_found");
            }

            SetLeaderInternal(party, newLeaderId);
            PlayerIdentity target;
            string name = _players.TryGetValue(newLeaderId, out target) ? target.DisplayName : newLeaderId.ToString();
            return ServerResult.Ok("party.leader_transferred", name);
        }

        public ServerResult DisbandParty(ulong leaderId)
        {
            Party party = GetPartyOfPlayer(leaderId);
            if (party == null)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "party.not_in_party");
            }

            if (party.LeaderId != leaderId)
            {
                return ServerResult.Fail(NetworkErrorCode.Unauthorized, "party.not_leader");
            }

            ulong[] recipients = party.GetMemberIds();
            for (int i = 0; i < recipients.Length; i++)
            {
                _playerToParty.Remove(recipients[i]);
            }

            _parties.Remove(party.PartyId);
            _transport.BroadcastToPlayers(recipients, new NetworkEnvelope
            {
                EventKind = NetworkEventKind.PartyDisbanded,
                PayloadKey = "party.disbanded",
                ServerUnixSeconds = _clock.UnixSeconds
            });

            return ServerResult.Ok("party.disbanded");
        }

        public void HandlePlayerDisconnected(ulong playerId)
        {
            // Cleanly leave ephemeral party on disconnect so leadership stays valid
            if (_playerToParty.ContainsKey(playerId))
            {
                LeaveParty(playerId);
            }
        }

        private void RemoveMemberInternal(Party party, ulong memberId)
        {
            _playerToParty.Remove(memberId);
            for (int i = party.Members.Count - 1; i >= 0; i--)
            {
                if (party.Members[i].PlayerId == memberId)
                {
                    party.Members.RemoveAt(i);
                    break;
                }
            }

            if (party.Members.Count == 0)
            {
                _parties.Remove(party.PartyId);
                return;
            }

            if (party.LeaderId == memberId)
            {
                SetLeaderInternal(party, party.Members[0].PlayerId);
            }

            _transport.BroadcastToPlayers(party.GetMemberIds(), new NetworkEnvelope
            {
                EventKind = NetworkEventKind.PartyUpdated,
                PayloadKey = "party.left",
                ServerUnixSeconds = _clock.UnixSeconds
            });
        }

        private void SetLeaderInternal(Party party, ulong newLeaderId)
        {
            party.LeaderId = newLeaderId;
            for (int i = 0; i < party.Members.Count; i++)
            {
                party.Members[i].Role = party.Members[i].PlayerId == newLeaderId ? PartyRole.Leader : PartyRole.Member;
            }

            _transport.BroadcastToPlayers(party.GetMemberIds(), new NetworkEnvelope
            {
                EventKind = NetworkEventKind.PartyUpdated,
                PayloadKey = "party.leader_transferred",
                ServerUnixSeconds = _clock.UnixSeconds
            });
        }

        private void PruneExpiredInvites()
        {
            long now = _clock.UnixSeconds;
            List<ulong> expired = null;
            foreach (KeyValuePair<ulong, PartyInvite> pair in _invites)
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
