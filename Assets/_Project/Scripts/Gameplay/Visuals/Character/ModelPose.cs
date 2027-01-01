using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>Which clip a 3D player model plays, and how far the chest turns off the legs (GD-217).</summary>
    public static class ModelPose
    {
        /// <summary>Degrees the chest may turn off the hips, as in the web build.</summary>
        public const float MaxTwist = 80f;

        /// <summary>Only these clips place the tool and the hands on it.</summary>
        public static bool HoldsTool(CharacterSuit suit, CharacterPose pose, string toolId)
        {
            return suit == CharacterSuit.Space && toolId != null && pose != CharacterPose.Dash && pose != CharacterPose.Stunned
                && pose != CharacterPose.Suffocating;
        }

        public static string ClipOf(CharacterSuit suit, CharacterPose pose, string toolId, bool isInUse)
        {
            if (suit == CharacterSuit.Station)
            {
                return pose switch
                {
                    CharacterPose.Walk => "Walk",
                    CharacterPose.Jog => "Run",
                    CharacterPose.Work => "Work",
                    CharacterPose.Rest => "Rest",
                    CharacterPose.Sit => "Sit",
                    _ => "Stand"
                };
            }

            if (HoldsTool(suit, pose, toolId))
            {
                return (isInUse ? "Use_" : "Hold_") + toolId;
            }

            return pose switch
            {
                CharacterPose.Fly => "Fly",
                CharacterPose.Dash => "Dash",
                CharacterPose.Stunned => "Hit",
                CharacterPose.Suffocating => "Suffocate",
                _ => "Float"
            };
        }

        /// <summary>Degrees about the up axis from the hips to the chest.</summary>
        public static float TwistOf(Vector2 hips, Vector2 facing)
        {
            // Vector2 angles run counter-clockwise on the plane, yaw about +y runs the other way.
            return Mathf.Clamp(-Vector2.SignedAngle(hips, facing), -MaxTwist, MaxTwist);
        }
    }
}
