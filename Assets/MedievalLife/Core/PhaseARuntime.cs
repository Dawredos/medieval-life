using System.Collections.Generic;
using MedievalLife.Core.Alliances;
using MedievalLife.Core.Localization;
using MedievalLife.Core.Networking;
using MedievalLife.Core.Persistence;
using MedievalLife.Core.Social.Chat;
using MedievalLife.Core.Social.Friends;
using MedievalLife.Core.Social.Parties;

namespace MedievalLife.Core
{
    /// <summary>
    /// Unified server-authoritative runtime for Phase A (Friends, Party, Alliance, Roles, Chat & Persistence).
    /// Enforces the 10-player concurrent session cap and exposes localized messages (Bahasa Indonesia default).
    /// </summary>
    public sealed class PhaseARuntime
    {
        private readonly Dictionary<ulong, PlayerIdentity> _players = new Dictionary<ulong, PlayerIdentity>();
        private readonly IStateStore _stateStore;

        public NetworkSessionConfig Config { get; private set; }
        public ILocalizationService Localization { get; private set; }
        public INetworkTransport Transport { get; private set; }
        public IClock Clock { get; private set; }

        public FriendService Friends { get; private set; }
        public PartyService Parties { get; private set; }
        public AllianceService Alliances { get; private set; }
        public ChatService Chat { get; private set; }

        public PhaseARuntime(
            NetworkSessionConfig config = null,
            ILocalizationService localization = null,
            INetworkTransport transport = null,
            IStateStore stateStore = null,
            IClock clock = null)
        {
            Config = config ?? new NetworkSessionConfig();
            Config.ClampToHardwareBudget();

            Localization = localization ?? new LocalizationService();
            Transport = transport ?? new LoopbackNetworkTransport();
            Clock = clock ?? new SystemClock();
            _stateStore = stateStore;

            Friends = new FriendService(_players, Config, Transport, Clock);
            Parties = new PartyService(_players, Friends, Config, Transport, Clock);
            Alliances = new AllianceService(_players, Friends, Config, Transport, Clock);
            Chat = new ChatService(_players, Friends, Parties, Alliances, Config, Transport, Clock);
        }

        public int OnlinePlayerCount
        {
            get
            {
                int count = 0;
                foreach (PlayerIdentity p in _players.Values)
                {
                    if (p.IsOnline) count++;
                }

                return count;
            }
        }

        public ServerResult<PlayerIdentity> ConnectPlayer(ulong playerId, string displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName))
            {
                return ServerResult<PlayerIdentity>.Fail(NetworkErrorCode.InvalidInput, "common.error.invalid_input");
            }

            PlayerIdentity identity;
            bool alreadyKnown = _players.TryGetValue(playerId, out identity);
            if ((!alreadyKnown || !identity.IsOnline) && OnlinePlayerCount >= Config.MaxConcurrentPlayers)
            {
                return ServerResult<PlayerIdentity>.Fail(NetworkErrorCode.SessionFull, "common.error.session_full");
            }

            if (!alreadyKnown)
            {
                identity = new PlayerIdentity
                {
                    PlayerId = playerId,
                    DisplayName = displayName.Trim(),
                    Reputation = 0
                };
                _players[playerId] = identity;
            }
            else
            {
                identity.DisplayName = displayName.Trim();
            }

            identity.Status = PlayerPresenceStatus.Online;
            identity.LastSeenUnixSeconds = Clock.UnixSeconds;
            return ServerResult<PlayerIdentity>.Ok(identity);
        }

        public void DisconnectPlayer(ulong playerId)
        {
            PlayerIdentity identity;
            if (_players.TryGetValue(playerId, out identity))
            {
                identity.Status = PlayerPresenceStatus.Offline;
                identity.LastSeenUnixSeconds = Clock.UnixSeconds;
            }

            // Ephemeral party membership ends cleanly on disconnect; persistent alliance stays intact.
            Parties.HandlePlayerDisconnected(playerId);
        }

        public ServerResult SetPlayerStatus(ulong playerId, PlayerPresenceStatus status)
        {
            PlayerIdentity identity;
            if (!_players.TryGetValue(playerId, out identity))
            {
                return ServerResult.Fail(NetworkErrorCode.PlayerNotFound, "common.error.player_not_found");
            }

            identity.Status = status;
            identity.LastSeenUnixSeconds = Clock.UnixSeconds;
            return ServerResult.Ok();
        }

        public void UpdatePlayerPosition(ulong playerId, float x, float y, float z)
        {
            PlayerIdentity identity;
            if (_players.TryGetValue(playerId, out identity))
            {
                identity.PosX = x;
                identity.PosY = y;
                identity.PosZ = z;
            }
        }

        public PlayerIdentity GetPlayer(ulong playerId)
        {
            PlayerIdentity identity;
            return _players.TryGetValue(playerId, out identity) ? identity : null;
        }

        public string Localize(ServerResult result)
        {
            return Localization.Format(result.MessageKey, result.MessageArgs);
        }

        public string Localize<T>(ServerResult<T> result)
        {
            return Localization.Format(result.MessageKey, result.MessageArgs);
        }

        public void SavePersistentState()
        {
            if (_stateStore == null)
            {
                return;
            }

            PhaseASnapshot snapshot = new PhaseASnapshot
            {
                SchemaVersion = 1,
                SavedAtUnixSeconds = Clock.UnixSeconds,
                NextAllianceId = Alliances.NextAllianceId,
                NextInviteId = Alliances.NextInviteId,
                NextAnnouncementId = Alliances.NextAnnouncementId,
                PrivacySettings = Friends.ExportPrivacySettings(),
                FriendRelations = Friends.ExportFriendRecords(),
                Blocks = Friends.ExportBlockRecords(),
                Alliances = Alliances.ExportAlliances()
            };

            foreach (PlayerIdentity p in _players.Values)
            {
                PlayerIdentity copy = p.Clone();
                copy.Status = PlayerPresenceStatus.Offline;
                snapshot.Players.Add(copy);
            }

            _stateStore.Save(snapshot);
        }

        public bool LoadPersistentState()
        {
            if (_stateStore == null)
            {
                return false;
            }

            PhaseASnapshot snapshot = _stateStore.Load();
            if (snapshot == null)
            {
                return false;
            }

            _players.Clear();
            if (snapshot.Players != null)
            {
                for (int i = 0; i < snapshot.Players.Count; i++)
                {
                    PlayerIdentity copy = snapshot.Players[i].Clone();
                    copy.Status = PlayerPresenceStatus.Offline;
                    _players[copy.PlayerId] = copy;
                }
            }

            Friends.ImportState(snapshot.FriendRelations, snapshot.Blocks, snapshot.PrivacySettings);
            Alliances.ImportState(
                snapshot.Alliances,
                snapshot.NextAllianceId,
                snapshot.NextInviteId,
                snapshot.NextAnnouncementId);

            return true;
        }
    }
}
