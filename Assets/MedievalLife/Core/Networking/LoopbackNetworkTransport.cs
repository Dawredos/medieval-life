using System.Collections.Generic;

namespace MedievalLife.Core.Networking
{
    /// <summary>
    /// In-memory server-authoritative transport for offline testing and unit/integration verification.
    /// </summary>
    public sealed class LoopbackNetworkTransport : INetworkTransport
    {
        private readonly Dictionary<ulong, List<NetworkEnvelope>> _inboxes = new Dictionary<ulong, List<NetworkEnvelope>>();

        public bool IsServer { get { return true; } }

        public void SendToClient(ulong targetPlayerId, NetworkEnvelope envelope)
        {
            List<NetworkEnvelope> list;
            if (!_inboxes.TryGetValue(targetPlayerId, out list))
            {
                list = new List<NetworkEnvelope>();
                _inboxes[targetPlayerId] = list;
            }

            envelope.TargetPlayerId = targetPlayerId;
            list.Add(envelope);
        }

        public void BroadcastToPlayers(ulong[] targetPlayerIds, NetworkEnvelope envelope)
        {
            if (targetPlayerIds == null)
            {
                return;
            }

            for (int i = 0; i < targetPlayerIds.Length; i++)
            {
                SendToClient(targetPlayerIds[i], envelope);
            }
        }

        public IReadOnlyList<NetworkEnvelope> GetInbox(ulong playerId)
        {
            List<NetworkEnvelope> list;
            if (_inboxes.TryGetValue(playerId, out list))
            {
                return list;
            }

            return new NetworkEnvelope[0];
        }

        public void Clear()
        {
            _inboxes.Clear();
        }
    }
}
