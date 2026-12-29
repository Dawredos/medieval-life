using System;
using MedievalLife.Core.Networking;
using UnityEngine;

#if MEDIEVAL_LIFE_NGO
using Unity.Netcode;
#endif

namespace MedievalLife.Unity.Networking.Adapters
{
    /// <summary>
    /// Concrete adapter for Unity Netcode for GameObjects (NGO).
    /// Add scripting define symbol MEDIEVAL_LIFE_NGO after installing com.unity.netcode.gameobjects.
    /// </summary>
    public sealed class NetcodeForGameObjectsAdapter : NgoMirrorAdapterBase
    {
        public event Action<NetworkEnvelope> OnClientEnvelopeReceived;

#if MEDIEVAL_LIFE_NGO
        public override bool IsServer
        {
            get { return NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer; }
        }

        public override void SendToClient(ulong targetPlayerId, NetworkEnvelope envelope)
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;

            byte[] payload = SerializeEnvelope(envelope);
            if (payload == null) return;

            using (var writer = new FastBufferWriter(payload.Length + 4, Unity.Collections.Allocator.Temp))
            {
                writer.WriteValueSafe(payload);
                NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(
                    "MedievalLifeEnvelope",
                    targetPlayerId,
                    writer,
                    NetworkDelivery.ReliableSequenced);
            }
        }

        private void OnEnable()
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.CustomMessagingManager != null)
            {
                NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(
                    "MedievalLifeEnvelope",
                    HandleNamedMessage);
            }
        }

        private void OnDisable()
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.CustomMessagingManager != null)
            {
                NetworkManager.Singleton.CustomMessagingManager.UnregisterNamedMessageHandler("MedievalLifeEnvelope");
            }
        }

        private void HandleNamedMessage(ulong senderClientId, FastBufferReader reader)
        {
            byte[] payload;
            reader.ReadValueSafe(out payload);
            NetworkEnvelope? env = DeserializeEnvelope(payload);
            if (env.HasValue && OnClientEnvelopeReceived != null)
            {
                OnClientEnvelopeReceived(env.Value);
            }
        }
#else
        public override bool IsServer { get { return true; } }

        public override void SendToClient(ulong targetPlayerId, NetworkEnvelope envelope)
        {
            // Fallback local delivery before MEDIEVAL_LIFE_NGO is enabled
            if (OnClientEnvelopeReceived != null)
            {
                OnClientEnvelopeReceived(envelope);
            }
        }
#endif

        public static byte[] SerializeEnvelope(NetworkEnvelope envelope)
        {
            try
            {
                string json = JsonUtility.ToJson(envelope);
                return System.Text.Encoding.UTF8.GetBytes(json);
            }
            catch
            {
                return null;
            }
        }

        public static NetworkEnvelope? DeserializeEnvelope(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return null;
            try
            {
                string json = System.Text.Encoding.UTF8.GetString(bytes);
                return JsonUtility.FromJson<NetworkEnvelope>(json);
            }
            catch
            {
                return null;
            }
        }
    }
}
