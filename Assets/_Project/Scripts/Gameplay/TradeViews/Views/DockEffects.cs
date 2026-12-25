using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>Puffs, clamps and dust of a ship coming in and leaving.</summary>
    public static class DockEffects
    {
        // Heights in u.
        private const float Nozzle = 0.3f;
        private const float Hull = 0.35f;

        // Along the dock from the middle of the ship, u.
        private const float NozzleSide = 0.5f;
        private const float ClampFrom = 0.4f;
        private const float ClampTo = 1.1f;

        /// <param name="ship">Middle of the ship.</param>
        /// <param name="outward">Unit direction out of the room.</param>
        public static void Emit(VfxPlayer vfx, DockMoment moment, Vector2 ship, Vector2 outward)
        {
            var along = new Vector2(outward.y, outward.x);
            var dockSide = ship - outward;
            switch (moment)
            {
                case DockMoment.Retro:
                    for (var side = -1; side <= 1; side += 2)
                    {
                        var shift = along * (side * NozzleSide);
                        Emit(vfx, PortVfxEvents.ShipRetro, null, ship - outward * 0.5f + shift, dockSide + shift, Nozzle);
                    }
                    break;
                case DockMoment.Docked:
                    for (var side = -1; side <= 1; side += 2)
                    {
                        Emit(vfx, PortVfxEvents.ShipDocked, PortVfxEvents.Clamp, ship + along * (side * ClampFrom),
                            ship + along * (side * ClampTo), Nozzle);
                    }
                    Emit(vfx, PortVfxEvents.ShipDocked, PortVfxEvents.Settle, dockSide, ship, Hull);
                    break;
                case DockMoment.Leaving:
                    Emit(vfx, PortVfxEvents.ShipLeave, null, ship, dockSide, Hull);
                    break;
            }
        }

        private static void Emit(VfxPlayer vfx, string eventId, string result, Vector2 from, Vector2 to, float height)
        {
            vfx.Emit(eventId, null, result, from.ToWorld(height), to.ToWorld(height), VfxArgs.Default);
        }
    }
}
