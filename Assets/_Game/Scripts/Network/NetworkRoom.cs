using Unity.Netcode;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>Keeps everyone's copy of the room equal to the host's, and passes on who is ready.</summary>
    public class NetworkRoom : NetworkBehaviour
    {
        const float HeartbeatSeconds = 0.5f;

        NetworkSession session;
        float untilHeartbeat;

        /// <summary>How long this device has heard nothing from the host.</summary>
        public float SilentSeconds { get; private set; }

        public override void OnNetworkSpawn()
        {
            session = NetworkManager.GetComponent<NetworkSession>();
            session.Link = this;
            if (IsServer) session.Room.Changed += SendToAll;
            else AskForRoomRpc();
        }

        public override void OnNetworkDespawn()
        {
            if (session == null) return;
            session.Room.Changed -= SendToAll;
            if (session.Link == this) session.Link = null;
        }

        public void SetReady(bool ready)
        {
            if (IsServer) session.Room.SetReady(NetworkManager.LocalClientId, ready);
            else ReadyRpc(ready);
        }

        void SendToAll()
        {
            if (session.Room.State != RoomState.Closed) RoomRpc(session.Room.ToSnapshot(), RpcTarget.NotServer);
        }

        void Update()
        {
            if (!IsSpawned) return;
            if (!IsServer)
            {
                SilentSeconds += Time.unscaledDeltaTime;
                return;
            }
            untilHeartbeat -= Time.unscaledDeltaTime;
            if (untilHeartbeat > 0f) return;
            untilHeartbeat = HeartbeatSeconds;
            HeartbeatRpc();
        }

        [Rpc(SendTo.NotServer, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Server)]
        void HeartbeatRpc() => SilentSeconds = 0f;

        [Rpc(SendTo.Server)]
        void AskForRoomRpc(RpcParams info = default)
        {
            RoomRpc(session.Room.ToSnapshot(), RpcTarget.Single(info.Receive.SenderClientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void RoomRpc(RoomSnapshot snapshot, RpcParams target)
        {
            SilentSeconds = 0f;
            session.Room.Show(snapshot, NetworkManager.LocalClientId);
        }

        [Rpc(SendTo.Server)]
        void ReadyRpc(bool ready, RpcParams info = default) => session.Room.SetReady(info.Receive.SenderClientId, ready);
    }
}
