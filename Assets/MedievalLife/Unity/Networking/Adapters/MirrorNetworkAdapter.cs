using System;
using MedievalLife.Core.Networking;
using UnityEngine;

#if MEDIEVAL_LIFE_MIRROR
using Mirror;
#endif

namespace MedievalLife.Unity.Networking.Adapters
{
    /// <summary>
    /// Concrete adapter for Mirror Networking.
    /// Add scripting define symbol MEDIEVAL_LIFE_MIRROR after importing Mirror.
    /// </summary>
    public sealed class MirrorNetworkAdapter : NgoMirrorAdapterBase
    {
        public event Action<NetworkEnvelope> OnClientEnvelopeReceived;

#if MEDIEVAL_LIFE_MIRROR
        public struct EnvelopeMessage : NetworkMessage
        {
            public string JsonPayload;
        }

        public override bool IsServer
        {
            get { return NetworkServer.active; }
        }

        public override void SendToClient(ulong targetPlayerId, NetworkEnvelope envelope)
        {
            if (!NetworkServer.active) return;

            int connId = (int)targetPlayerId;
            NetworkConnectionToClient conn;
            if (NetworkServer.connections.TryGetValue(connId, out conn) && conn != null)
            {
                conn.Send(new EnvelopeMessage { JsonPayload = JsonUtility.ToJson(envelope) });
            }
        }

        private void OnEnable()
        {
            NetworkClient.RegisterHandler<EnvelopeMessage>(HandleClientEnvelope);
        }

        private void OnDisable()
        {
            NetworkClient.UnregisterHandler<EnvelopeMessage>();
        }

        private void HandleClientEnvelope(EnvelopeMessage msg)
        {
            if (string.IsNullOrEmpty(msg.JsonPayload)) return;
            NetworkEnvelope env = JsonUtility.FromJson<NetworkEnvelope>(msg.JsonPayload);
            if (OnClientEnvelopeReceived != null)
            {
                OnClientEnvelopeReceived(env);
            }
        }
#else
        public override bool IsServer { get { return true; } }

        public override void SendToClient(ulong targetPlayerId, NetworkEnvelope envelope)
        {
            if (OnClientEnvelopeReceived != null)
            {
                OnClientEnvelopeReceived(envelope);
            }
        }
#endif
    }
}
