using System.Text;
using Novent.Core;
using Novent.Gameplay.Shared.Map;
using Unity.Netcode;
using UnityEngine;

namespace Novent.Net
{
    /// <summary>
    /// Gives a joining client the fog the host has opened, once. After that every machine opens cells from the
    /// same synced positions. Lives on the world-state object the launcher spawns on the host.
    /// </summary>
    public sealed class MapFogNet : NetworkBehaviour
    {
        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                return;
            }
            if (!Services.TryGet<IMapFog>(out var fog))
            {
                Debug.LogWarning("MapFogNet: the Map module is not installed; the fog is not synced.");
                return;
            }
            // What this machine opened in a world of its own is not this world's.
            fog.Restore(null);
            AskRpc();
        }

        [Rpc(SendTo.Server)]
        private void AskRpc(RpcParams from = default)
        {
            if (Services.TryGet<IMapFog>(out var fog))
            {
                var data = Encoding.UTF8.GetBytes(JsonUtility.ToJson(fog.Capture()));
                TellRpc(data, RpcTarget.Single(from.Receive.SenderClientId, RpcTargetUse.Temp));
            }
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void TellRpc(byte[] data, RpcParams to)
        {
            if (Services.TryGet<IMapFog>(out var fog))
            {
                fog.Restore(JsonUtility.FromJson<MapFogSaveData>(Encoding.UTF8.GetString(data)));
            }
        }
    }
}
