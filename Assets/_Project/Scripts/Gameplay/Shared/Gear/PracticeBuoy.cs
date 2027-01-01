using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Story;
using UnityEngine;

namespace Novent.Gameplay.Shared.Gear
{
    /// <summary>
    /// The still target a new player first shoots at (web 164, GD-209). Only a picture and a hint on this
    /// machine: it is no creature, so bots, the map and the save never see it.
    /// </summary>
    public static class PracticeBuoy
    {
        private const string LearnedKey = "tut.ban";
        // 16 u out along the direction of the flight lesson's rings.
        private const float Distance = 16f;
        private const float FreeRadius = 1.8f;
        private const float StepDegrees = 15f;
        private const int MaxSteps = 4;
        public const float Radius = 0.6f;

        // shortcut: kept per machine, not per world; move to a story flag if a second save needs the lesson again.
        public static bool IsLearned => PlayerPrefs.GetInt(LearnedKey, 0) == 1;

        public static void Learn()
        {
            PlayerPrefs.SetInt(LearnedKey, 1);
        }

        /// <summary>Only until the first shot, and not for who has already delivered the first order.</summary>
        public static bool IsWanted(IStory story)
        {
            return !IsLearned && !story.HasReached(GameIds.MilestoneFirstOrder);
        }

        public static Vector2? Spot(MapScene scene)
        {
            if (scene.Id != SceneIds.Belt)
            {
                return null;
            }
            for (var step = 0; step <= MaxSteps * 2; step++)
            {
                // 0, +15, -15, +30, -30…
                var angle = (step % 2 == 1 ? 1f : -1f) * ((step + 1) / 2) * StepDegrees * Mathf.Deg2Rad;
                var spot = scene.Spawn + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Distance;
                if (scene.Geometry.IsFree(spot, FreeRadius))
                {
                    return spot;
                }
            }
            return null;
        }

        /// <summary>Whether a shot from a point along a unit direction reaches the buoy.</summary>
        public static bool IsHit(Vector2 origin, Vector2 direction, float range, Vector2 buoy)
        {
            var to = buoy - origin;
            var along = Vector2.Dot(to, direction);
            return along > 0f && along <= range + Radius && (to - direction * along).magnitude <= Radius;
        }
    }
}
