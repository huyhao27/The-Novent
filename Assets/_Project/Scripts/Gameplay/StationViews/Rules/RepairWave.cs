using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>What a room shows when it is repaired around somebody: the machine starts and light runs to the walls.</summary>
    public static class RepairWave
    {
        // Heights in u.
        private const float Machine = 0.6f;
        private const float Floor = 0.05f;
        private const float Wall = 0.1f;

        /// <param name="speed">How fast the light spreads, u/s.</param>
        public static void Emit(VfxPlayer vfx, Vector2 machine, Vector2[] rim, float speed)
        {
            var at = machine.ToWorld(Machine);
            vfx.Emit(StationVfxEvents.MachineOn, null, null, at);

            var wave = VfxArgs.Default;
            wave.Scale = Reach(machine, rim);
            var ground = machine.ToWorld(Floor);
            vfx.Emit(StationVfxEvents.RoomRepaired, null, null, ground, ground, wave);

            for (var i = 0; i < rim.Length; i++)
            {
                var from = rim[i];
                var to = rim[(i + 1) % rim.Length];
                var touch = VfxArgs.Default;
                touch.Delay = Delay(machine, from, to, speed);
                vfx.Emit(StationVfxEvents.RoomWall, null, null, from.ToWorld(Wall), to.ToWorld(Wall), touch);
            }
        }

        /// <summary>Mean distance from the machine to the corners.</summary>
        public static float Reach(Vector2 machine, Vector2[] rim)
        {
            var sum = 0f;
            foreach (var corner in rim)
            {
                sum += Vector2.Distance(corner, machine);
            }
            return sum / rim.Length;
        }

        /// <summary>Seconds until the light is at the middle of a wall.</summary>
        public static float Delay(Vector2 machine, Vector2 from, Vector2 to, float speed)
        {
            return Vector2.Distance((from + to) * 0.5f, machine) / speed;
        }
    }
}
