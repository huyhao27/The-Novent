using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>Puffs of steam rising from a torn pipe. Driven by time alone, so it keeps no state.</summary>
    public static class SteamPainter
    {
        private const int Puffs = 3;

        // In front of the wall the pipe runs along.
        private const float TowardsCamera = 2f;

        /// <param name="share">0-1, how much of the room is to be seen.</param>
        public static void Draw(ShapeBatch batch, SteamPlan steam, float time, float share, StationViewsSettings settings)
        {
            for (var i = 0; i < Puffs; i++)
            {
                var age = Mathf.Repeat(time / steam.Seconds + (i + 0.5f) / Puffs, 1f);
                var color = settings.Steam;
                color.a *= share * Mathf.Sin(age * Mathf.PI);
                var at = steam.Position.ToWorld(ShapeBatch.GroundHeight + age * settings.SteamPuff.z);
                batch.AddGlow(IsoView.PushBack(at, -TowardsCamera), Mathf.Lerp(settings.SteamPuff.x, settings.SteamPuff.y, age), color);
            }
        }
    }
}
