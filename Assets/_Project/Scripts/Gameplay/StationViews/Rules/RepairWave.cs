using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>Web 164 room relighting, starting at the opening nearest the hub.</summary>
    public static class RepairWave
    {
        public const float Duration = 1.4f;
        public const float Sweep = 0.85f;

        public static void EmitMachine(VfxPlayer vfx, string roomId, Vector2 machine)
        {
            if (roomId != GameIds.RoomPort)
            {
                vfx.Emit(StationVfxEvents.MachineOn, null, null, machine.ToWorld(0.6f));
            }
        }

        public static Vector2 Center(Vector2[] rim)
        {
            var center = Vector2.zero;
            foreach (var point in rim)
            {
                center += point;
            }
            return center / rim.Length;
        }

        public static Vector2 Door(Vector2[] rim, Vector2 hub)
        {
            var door = Vector2.zero;
            var best = float.PositiveInfinity;
            for (var i = 0; i < rim.Length; i++)
            {
                var midpoint = (rim[i] + rim[(i + 1) % rim.Length]) * 0.5f;
                var distance = (midpoint - hub).sqrMagnitude;
                if (distance < best)
                {
                    door = midpoint;
                    best = distance;
                }
            }
            return door;
        }

        public static float Arrival(float depthShare)
        {
            return Sweep * (1f - Mathf.Sqrt(1f - Mathf.Clamp01(depthShare)));
        }
    }
}
