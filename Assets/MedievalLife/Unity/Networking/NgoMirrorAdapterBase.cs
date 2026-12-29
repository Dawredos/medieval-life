using MedievalLife.Core.Networking;
using UnityEngine;

namespace MedievalLife.Unity.Networking
{
    /// <summary>
    /// Base adapter connecting PhaseARuntime to either Unity Netcode for GameObjects (NGO)
    /// or Mirror Networking. Subclass this inside your chosen networking assembly to route
    /// ClientRpc/TargetRpc messages without modifying Core gameplay code.
    /// </summary>
    public abstract class NgoMirrorAdapterBase : MonoBehaviour, INetworkTransport
    {
        public abstract bool IsServer { get; }
        public abstract void SendToClient(ulong targetPlayerId, NetworkEnvelope envelope);

        public virtual void BroadcastToPlayers(ulong[] targetPlayerIds, NetworkEnvelope envelope)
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
    }
}
