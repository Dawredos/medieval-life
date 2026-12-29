using System;
using System.Collections.Generic;
using MedievalLife.Core.Networking;

namespace MedievalLife.Core.Social.Friends
{
    /// <summary>
    /// Server-authoritative friend system with requests, acceptance/rejection, removal,
    /// blocking, and privacy controls.
    /// </summary>
    public sealed class FriendService
    {
        private readonly Dictionary<ulong, PlayerIdentity> _players;
        private readonly Dictionary<ulong, PlayerPrivacySettings> _privacy = new Dictionary<ulong, PlayerPrivacySettings>();
        private readonly Dictionary<ulong, HashSet<ulong>> _friends = new Dictionary<ulong, HashSet<ulong>>();
        private readonly Dictionary<ulong, Dictionary<ulong, long>> _friendSince = new Dictionary<ulong, Dictionary<ulong, long>>();
        private readonly Dictionary<ulong, HashSet<ulong>> _blocked = new Dictionary<ulong, HashSet<ulong>>();
        private readonly Dictionary<ulong, FriendRequest> _requests = new Dictionary<ulong, FriendRequest>();

        private readonly NetworkSessionConfig _config;
        private readonly INetworkTransport _transport;
        private readonly IClock _clock;
        private ulong _nextRequestId = 1;

        public FriendService(
            Dictionary<ulong, PlayerIdentity> players,
            NetworkSessionConfig config,
            INetworkTransport transport,
            IClock clock)
        {
            _players = players;
            _config = config;
            _transport = transport;
            _clock = clock;
        }

        public PlayerPrivacySettings GetPrivacy(ulong playerId)
        {
            PlayerPrivacySettings settings;
            if (!_privacy.TryGetValue(playerId, out settings))
            {
                settings = new PlayerPrivacySettings { PlayerId = playerId };
                _privacy[playerId] = settings;
            }

            return settings;
        }

        public ServerResult UpdatePrivacy(ulong actorId, PlayerPrivacySettings updated)
        {
            if (!_players.ContainsKey(actorId) || updated == null)
            {
                return ServerResult.Fail(NetworkErrorCode.InvalidInput, "common.error.invalid_input");
            }

            PlayerPrivacySettings clone = updated.Clone();
            clone.PlayerId = actorId;
            _privacy[actorId] = clone;
            return ServerResult.Ok("friend.privacy.updated");
        }

        public bool AreFriends(ulong playerA, ulong playerB)
        {
            HashSet<ulong> set;
            return _friends.TryGetValue(playerA, out set) && set.Contains(playerB);
        }

        public bool IsBlocked(ulong blockerId, ulong targetId)
        {
            HashSet<ulong> set;
            return _blocked.TryGetValue(blockerId, out set) && set.Contains(targetId);
        }

        public bool IsBlockedEitherWay(ulong playerA, ulong playerB)
        {
            return IsBlocked(playerA, playerB) || IsBlocked(playerB, playerA);
        }

        public ServerResult<FriendRequest> SendFriendRequest(ulong fromId, ulong toId)
        {
            PruneExpiredRequests();

            PlayerIdentity sender;
            PlayerIdentity target;
            if (!_players.TryGetValue(fromId, out sender) ||
                !_players.TryGetValue(toId, out target))
            {
                return ServerResult<FriendRequest>.Fail(NetworkErrorCode.PlayerNotFound, "common.error.player_not_found");
            }

            if (fromId == toId)
            {
                return ServerResult<FriendRequest>.Fail(NetworkErrorCode.SelfAction, "common.error.self_action");
            }

            if (IsBlockedEitherWay(fromId, toId))
            {
                return ServerResult<FriendRequest>.Fail(NetworkErrorCode.Blocked, "friend.request.blocked");
            }

            if (!GetPrivacy(toId).AllowFriendRequests)
            {
                return ServerResult<FriendRequest>.Fail(NetworkErrorCode.PrivacyBlocked, "friend.request.privacy_disabled");
            }

            if (AreFriends(fromId, toId))
            {
                return ServerResult<FriendRequest>.Fail(NetworkErrorCode.AlreadyExists, "friend.already_friends");
            }

            if (GetFriendCount(fromId) >= _config.MaxFriendsPerPlayer ||
                GetFriendCount(toId) >= _config.MaxFriendsPerPlayer)
            {
                return ServerResult<FriendRequest>.Fail(NetworkErrorCode.LimitReached, "friend.limit_reached");
            }

            foreach (FriendRequest existing in _requests.Values)
            {
                if ((existing.FromPlayerId == fromId && existing.ToPlayerId == toId) ||
                    (existing.FromPlayerId == toId && existing.ToPlayerId == fromId))
                {
                    return ServerResult<FriendRequest>.Fail(NetworkErrorCode.AlreadyExists, "friend.request.already_exists");
                }
            }

            long now = _clock.UnixSeconds;
            FriendRequest req = new FriendRequest
            {
                RequestId = _nextRequestId++,
                FromPlayerId = fromId,
                ToPlayerId = toId,
                CreatedAtUnixSeconds = now,
                ExpiresAtUnixSeconds = now + _config.FriendRequestExpirySeconds
            };
            _requests[req.RequestId] = req;

            _transport.SendToClient(toId, new NetworkEnvelope
            {
                EventKind = NetworkEventKind.FriendRequestReceived,
                TargetPlayerId = toId,
                PayloadKey = "friend.request.sent",
                PayloadArgs = new[] { sender.DisplayName },
                ServerUnixSeconds = now
            });

            return ServerResult<FriendRequest>.Ok(req, "friend.request.sent", target.DisplayName);
        }

        public ServerResult AcceptFriendRequest(ulong actorId, ulong requestId)
        {
            PruneExpiredRequests();

            FriendRequest req;
            if (!_requests.TryGetValue(requestId, out req) || req.ToPlayerId != actorId)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "friend.request.not_found");
            }

            if (IsBlockedEitherWay(req.FromPlayerId, req.ToPlayerId))
            {
                _requests.Remove(requestId);
                return ServerResult.Fail(NetworkErrorCode.Blocked, "friend.request.blocked");
            }

            if (GetFriendCount(req.FromPlayerId) >= _config.MaxFriendsPerPlayer ||
                GetFriendCount(req.ToPlayerId) >= _config.MaxFriendsPerPlayer)
            {
                return ServerResult.Fail(NetworkErrorCode.LimitReached, "friend.limit_reached");
            }

            _requests.Remove(requestId);
            long now = _clock.UnixSeconds;
            AddFriendshipEdge(req.FromPlayerId, req.ToPlayerId, now);

            PlayerIdentity fromPlayer;
            PlayerIdentity toPlayer;
            string fromName = _players.TryGetValue(req.FromPlayerId, out fromPlayer) ? fromPlayer.DisplayName : req.FromPlayerId.ToString();
            string toName = _players.TryGetValue(req.ToPlayerId, out toPlayer) ? toPlayer.DisplayName : req.ToPlayerId.ToString();

            _transport.SendToClient(req.FromPlayerId, new NetworkEnvelope
            {
                EventKind = NetworkEventKind.FriendUpdated,
                TargetPlayerId = req.FromPlayerId,
                PayloadKey = "friend.request.accepted",
                PayloadArgs = new[] { toName },
                ServerUnixSeconds = now
            });

            return ServerResult.Ok("friend.request.accepted", fromName);
        }

        public ServerResult RejectFriendRequest(ulong actorId, ulong requestId)
        {
            PruneExpiredRequests();

            FriendRequest req;
            if (!_requests.TryGetValue(requestId, out req) || req.ToPlayerId != actorId)
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "friend.request.not_found");
            }

            _requests.Remove(requestId);
            return ServerResult.Ok("friend.request.rejected");
        }

        public ServerResult RemoveFriend(ulong actorId, ulong targetId)
        {
            if (!AreFriends(actorId, targetId))
            {
                return ServerResult.Fail(NetworkErrorCode.NotFound, "friend.not_friend");
            }

            RemoveFriendshipEdge(actorId, targetId);
            PlayerIdentity target;
            string targetName = _players.TryGetValue(targetId, out target) ? target.DisplayName : targetId.ToString();

            long now = _clock.UnixSeconds;
            PlayerIdentity actor;
            string actorName = _players.TryGetValue(actorId, out actor) ? actor.DisplayName : actorId.ToString();
            _transport.SendToClient(targetId, new NetworkEnvelope
            {
                EventKind = NetworkEventKind.FriendUpdated,
                TargetPlayerId = targetId,
                PayloadKey = "friend.removed",
                PayloadArgs = new[] { actorName },
                ServerUnixSeconds = now
            });

            return ServerResult.Ok("friend.removed", targetName);
        }

        public ServerResult BlockPlayer(ulong actorId, ulong targetId)
        {
            PlayerIdentity target;
            if (!_players.ContainsKey(actorId) || !_players.TryGetValue(targetId, out target))
            {
                return ServerResult.Fail(NetworkErrorCode.PlayerNotFound, "common.error.player_not_found");
            }

            if (actorId == targetId)
            {
                return ServerResult.Fail(NetworkErrorCode.SelfAction, "common.error.self_action");
            }

            HashSet<ulong> set;
            if (!_blocked.TryGetValue(actorId, out set))
            {
                set = new HashSet<ulong>();
                _blocked[actorId] = set;
            }

            set.Add(targetId);
            RemoveFriendshipEdge(actorId, targetId);

            List<ulong> toRemove = new List<ulong>();
            foreach (KeyValuePair<ulong, FriendRequest> pair in _requests)
            {
                if ((pair.Value.FromPlayerId == actorId && pair.Value.ToPlayerId == targetId) ||
                    (pair.Value.FromPlayerId == targetId && pair.Value.ToPlayerId == actorId))
                {
                    toRemove.Add(pair.Key);
                }
            }

            for (int i = 0; i < toRemove.Count; i++)
            {
                _requests.Remove(toRemove[i]);
            }

            return ServerResult.Ok("friend.blocked", target.DisplayName);
        }

        public ServerResult UnblockPlayer(ulong actorId, ulong targetId)
        {
            HashSet<ulong> set;
            if (_blocked.TryGetValue(actorId, out set))
            {
                set.Remove(targetId);
            }

            PlayerIdentity target;
            string targetName = _players.TryGetValue(targetId, out target) ? target.DisplayName : targetId.ToString();
            return ServerResult.Ok("friend.unblocked", targetName);
        }

        public List<FriendEntryView> GetFriendList(ulong actorId)
        {
            List<FriendEntryView> result = new List<FriendEntryView>();
            HashSet<ulong> set;
            if (!_friends.TryGetValue(actorId, out set))
            {
                return result;
            }

            foreach (ulong friendId in set)
            {
                PlayerIdentity identity;
                if (!_players.TryGetValue(friendId, out identity))
                {
                    continue;
                }

                PlayerPrivacySettings friendPrivacy = GetPrivacy(friendId);
                bool showOnline = friendPrivacy.ShareOnlineStatusWithFriends && identity.IsOnline;
                long since = 0;
                Dictionary<ulong, long> sinceMap;
                if (_friendSince.TryGetValue(actorId, out sinceMap))
                {
                    sinceMap.TryGetValue(friendId, out since);
                }

                result.Add(new FriendEntryView
                {
                    PlayerId = friendId,
                    DisplayName = identity.DisplayName,
                    Reputation = friendPrivacy.ShowReputationPublicly ? identity.Reputation : 0,
                    Status = showOnline ? (byte)identity.Status : (byte)PlayerPresenceStatus.Offline,
                    IsOnline = showOnline,
                    FriendsSinceUnixSeconds = since
                });
            }

            return result;
        }

        public List<FriendRequest> GetPendingRequestsFor(ulong playerId)
        {
            PruneExpiredRequests();
            List<FriendRequest> result = new List<FriendRequest>();
            foreach (FriendRequest req in _requests.Values)
            {
                if (req.ToPlayerId == playerId)
                {
                    result.Add(req);
                }
            }

            return result;
        }

        public int GetFriendCount(ulong playerId)
        {
            HashSet<ulong> set;
            return _friends.TryGetValue(playerId, out set) ? set.Count : 0;
        }

        public List<FriendRelationRecord> ExportFriendRecords()
        {
            List<FriendRelationRecord> records = new List<FriendRelationRecord>();
            HashSet<string> seen = new HashSet<string>();
            foreach (KeyValuePair<ulong, HashSet<ulong>> pair in _friends)
            {
                foreach (ulong other in pair.Value)
                {
                    ulong a = pair.Key < other ? pair.Key : other;
                    ulong b = pair.Key < other ? other : pair.Key;
                    string key = a + ":" + b;
                    if (!seen.Add(key))
                    {
                        continue;
                    }

                    long since = 0;
                    Dictionary<ulong, long> sinceMap;
                    if (_friendSince.TryGetValue(a, out sinceMap))
                    {
                        sinceMap.TryGetValue(b, out since);
                    }

                    records.Add(new FriendRelationRecord
                    {
                        PlayerA = a,
                        PlayerB = b,
                        FriendsSinceUnixSeconds = since
                    });
                }
            }

            return records;
        }

        public List<BlockRecord> ExportBlockRecords()
        {
            List<BlockRecord> records = new List<BlockRecord>();
            long now = _clock.UnixSeconds;
            foreach (KeyValuePair<ulong, HashSet<ulong>> pair in _blocked)
            {
                foreach (ulong blockedId in pair.Value)
                {
                    records.Add(new BlockRecord
                    {
                        BlockerId = pair.Key,
                        BlockedId = blockedId,
                        BlockedAtUnixSeconds = now
                    });
                }
            }

            return records;
        }

        public List<PlayerPrivacySettings> ExportPrivacySettings()
        {
            List<PlayerPrivacySettings> list = new List<PlayerPrivacySettings>();
            foreach (PlayerPrivacySettings item in _privacy.Values)
            {
                list.Add(item.Clone());
            }

            return list;
        }

        public void ImportState(
            List<FriendRelationRecord> friendRecords,
            List<BlockRecord> blockRecords,
            List<PlayerPrivacySettings> privacyRecords)
        {
            _friends.Clear();
            _friendSince.Clear();
            _blocked.Clear();
            _privacy.Clear();

            if (friendRecords != null)
            {
                for (int i = 0; i < friendRecords.Count; i++)
                {
                    FriendRelationRecord rec = friendRecords[i];
                    AddFriendshipEdge(rec.PlayerA, rec.PlayerB, rec.FriendsSinceUnixSeconds);
                }
            }

            if (blockRecords != null)
            {
                for (int i = 0; i < blockRecords.Count; i++)
                {
                    BlockRecord rec = blockRecords[i];
                    HashSet<ulong> set;
                    if (!_blocked.TryGetValue(rec.BlockerId, out set))
                    {
                        set = new HashSet<ulong>();
                        _blocked[rec.BlockerId] = set;
                    }

                    set.Add(rec.BlockedId);
                }
            }

            if (privacyRecords != null)
            {
                for (int i = 0; i < privacyRecords.Count; i++)
                {
                    PlayerPrivacySettings item = privacyRecords[i];
                    _privacy[item.PlayerId] = item.Clone();
                }
            }
        }

        private void AddFriendshipEdge(ulong a, ulong b, long unixSeconds)
        {
            HashSet<ulong> setA;
            if (!_friends.TryGetValue(a, out setA))
            {
                setA = new HashSet<ulong>();
                _friends[a] = setA;
            }

            HashSet<ulong> setB;
            if (!_friends.TryGetValue(b, out setB))
            {
                setB = new HashSet<ulong>();
                _friends[b] = setB;
            }

            setA.Add(b);
            setB.Add(a);

            Dictionary<ulong, long> mapA;
            if (!_friendSince.TryGetValue(a, out mapA))
            {
                mapA = new Dictionary<ulong, long>();
                _friendSince[a] = mapA;
            }

            Dictionary<ulong, long> mapB;
            if (!_friendSince.TryGetValue(b, out mapB))
            {
                mapB = new Dictionary<ulong, long>();
                _friendSince[b] = mapB;
            }

            mapA[b] = unixSeconds;
            mapB[a] = unixSeconds;
        }

        private void RemoveFriendshipEdge(ulong a, ulong b)
        {
            HashSet<ulong> setA;
            HashSet<ulong> setB;
            if (_friends.TryGetValue(a, out setA)) setA.Remove(b);
            if (_friends.TryGetValue(b, out setB)) setB.Remove(a);
            Dictionary<ulong, long> mapA;
            Dictionary<ulong, long> mapB;
            if (_friendSince.TryGetValue(a, out mapA)) mapA.Remove(b);
            if (_friendSince.TryGetValue(b, out mapB)) mapB.Remove(a);
        }

        private void PruneExpiredRequests()
        {
            long now = _clock.UnixSeconds;
            List<ulong> expired = null;
            foreach (KeyValuePair<ulong, FriendRequest> pair in _requests)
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
                    _requests.Remove(expired[i]);
                }
            }
        }
    }
}
