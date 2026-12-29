using System;
using System.Collections.Generic;
using MedievalLife.Core.Alliances;
using MedievalLife.Core.Networking;
using MedievalLife.Core.Social.Friends;
using MedievalLife.Core.Social.Parties;

namespace MedievalLife.Core.Social.Chat
{
    /// <summary>
    /// Server-validated chat service for Party, Alliance, Proximity foundation, and System messages.
    /// Uses bounded per-scope history buffers and anti-spam rate limiting for Android 4 GB RAM safety.
    /// </summary>
    public sealed class ChatService
    {
        private readonly Dictionary<ulong, PlayerIdentity> _players;
        private readonly FriendService _friends;
        private readonly PartyService _parties;
        private readonly AllianceService _alliances;
        private readonly NetworkSessionConfig _config;
        private readonly INetworkTransport _transport;
        private readonly IClock _clock;

        private readonly Dictionary<string, Queue<ChatMessage>> _history = new Dictionary<string, Queue<ChatMessage>>();
        private readonly Dictionary<ulong, long> _lastSentMs = new Dictionary<ulong, long>();
        private ulong _nextMessageId = 1;

        public ChatService(
            Dictionary<ulong, PlayerIdentity> players,
            FriendService friends,
            PartyService parties,
            AllianceService alliances,
            NetworkSessionConfig config,
            INetworkTransport transport,
            IClock clock)
        {
            _players = players;
            _friends = friends;
            _parties = parties;
            _alliances = alliances;
            _config = config;
            _transport = transport;
            _clock = clock;
        }

        public ServerResult<ChatMessage> SendMessage(ulong senderId, ChatChannel channel, string content)
        {
            PlayerIdentity sender;
            if (!_players.TryGetValue(senderId, out sender))
            {
                return ServerResult<ChatMessage>.Fail(NetworkErrorCode.PlayerNotFound, "common.error.player_not_found");
            }

            if (channel == ChatChannel.System)
            {
                return ServerResult<ChatMessage>.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
            }

            string trimmed = content == null ? string.Empty : content.Trim();
            if (trimmed.Length == 0)
            {
                return ServerResult<ChatMessage>.Fail(NetworkErrorCode.InvalidInput, "chat.empty");
            }

            if (trimmed.Length > _config.MaxChatMessageLength)
            {
                return ServerResult<ChatMessage>.Fail(NetworkErrorCode.InvalidInput, "chat.too_long");
            }

            long nowMs = _clock.UnixMilliseconds;
            long prevMs;
            if (_lastSentMs.TryGetValue(senderId, out prevMs) &&
                nowMs - prevMs < _config.ChatMinIntervalMs)
            {
                return ServerResult<ChatMessage>.Fail(NetworkErrorCode.RateLimited, "common.error.rate_limited");
            }

            ulong scopeId = 0;
            List<ulong> recipients = new List<ulong>(10);

            if (channel == ChatChannel.Party)
            {
                Party party = _parties.GetPartyOfPlayer(senderId);
                if (party == null)
                {
                    return ServerResult<ChatMessage>.Fail(NetworkErrorCode.Unauthorized, "chat.not_member");
                }

                scopeId = party.PartyId;
                ulong[] memberIds = party.GetMemberIds();
                for (int i = 0; i < memberIds.Length; i++)
                {
                    if (memberIds[i] == senderId || !_friends.IsBlocked(memberIds[i], senderId))
                    {
                        recipients.Add(memberIds[i]);
                    }
                }
            }
            else if (channel == ChatChannel.Alliance)
            {
                Alliance alliance = _alliances.GetAllianceOfPlayer(senderId);
                if (alliance == null)
                {
                    return ServerResult<ChatMessage>.Fail(NetworkErrorCode.Unauthorized, "chat.not_member");
                }

                if (!_alliances.HasPermission(senderId, AlliancePermission.UseAllianceChat))
                {
                    return ServerResult<ChatMessage>.Fail(NetworkErrorCode.Unauthorized, "common.error.unauthorized");
                }

                scopeId = alliance.AllianceId;
                ulong[] memberIds = alliance.GetMemberIds();
                for (int i = 0; i < memberIds.Length; i++)
                {
                    if (memberIds[i] == senderId || !_friends.IsBlocked(memberIds[i], senderId))
                    {
                        recipients.Add(memberIds[i]);
                    }
                }
            }
            else if (channel == ChatChannel.Proximity)
            {
                if (!_friends.GetPrivacy(senderId).AllowProximityChat)
                {
                    return ServerResult<ChatMessage>.Fail(NetworkErrorCode.PrivacyBlocked, "chat.muted");
                }

                float maxDistSq = _config.ProximityChatRadiusMeters * _config.ProximityChatRadiusMeters;
                foreach (PlayerIdentity candidate in _players.Values)
                {
                    if (!candidate.IsOnline) continue;
                    if (!_friends.GetPrivacy(candidate.PlayerId).AllowProximityChat) continue;
                    if (candidate.PlayerId != senderId && _friends.IsBlocked(candidate.PlayerId, senderId)) continue;

                    float dx = candidate.PosX - sender.PosX;
                    float dy = candidate.PosY - sender.PosY;
                    float dz = candidate.PosZ - sender.PosZ;
                    float distSq = dx * dx + dy * dy + dz * dz;
                    if (distSq <= maxDistSq)
                    {
                        recipients.Add(candidate.PlayerId);
                    }
                }
            }

            _lastSentMs[senderId] = nowMs;
            ChatMessage message = new ChatMessage
            {
                MessageId = _nextMessageId++,
                Channel = channel,
                ScopeId = scopeId,
                SenderId = senderId,
                SenderName = sender.DisplayName,
                Content = trimmed,
                SentAtUnixSeconds = _clock.UnixSeconds
            };

            RecordMessage(channel, scopeId, message);

            _transport.BroadcastToPlayers(recipients.ToArray(), new NetworkEnvelope
            {
                EventKind = NetworkEventKind.ChatMessageReceived,
                PayloadKey = message.Content,
                PayloadArgs = new[] { sender.DisplayName, channel.ToString() },
                ServerUnixSeconds = message.SentAtUnixSeconds
            });

            return ServerResult<ChatMessage>.Ok(message, "chat.sent");
        }

        public List<ChatMessage> GetHistory(ChatChannel channel, ulong scopeId)
        {
            string key = BuildScopeKey(channel, scopeId);
            Queue<ChatMessage> queue;
            if (_history.TryGetValue(key, out queue))
            {
                return new List<ChatMessage>(queue);
            }

            return new List<ChatMessage>();
        }

        private void RecordMessage(ChatChannel channel, ulong scopeId, ChatMessage message)
        {
            string key = BuildScopeKey(channel, scopeId);
            Queue<ChatMessage> queue;
            if (!_history.TryGetValue(key, out queue))
            {
                queue = new Queue<ChatMessage>(_config.MaxChatHistoryPerChannel);
                _history[key] = queue;
            }

            while (queue.Count >= _config.MaxChatHistoryPerChannel)
            {
                queue.Dequeue();
            }

            queue.Enqueue(message);
        }

        private static string BuildScopeKey(ChatChannel channel, ulong scopeId)
        {
            return ((int)channel) + ":" + scopeId;
        }
    }
}
