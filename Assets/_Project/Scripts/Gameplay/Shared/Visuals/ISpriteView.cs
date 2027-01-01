using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.Shared.Visuals
{
    /// <summary>One thing drawn from the catalog. Owned by whoever created it.</summary>
    public interface ISpriteView
    {
        Transform Root { get; }

        /// <summary>Shows an id in a state; an id without art shows a gray box.</summary>
        void Show(string id, string state);

        bool HasJoints(string id) => false;

        bool ShowJoints(string id, CreatureMood mood, float time, float sinceHit, float phaseOffset,
            bool isReduced, in ViewWindow window) => false;

        /// <summary>Position on the play plane, with an optional height above it.</summary>
        void SetPosition(Vector2 plane, float height = 0f);

        /// <summary>Mirrors the art; pictures face screen right.</summary>
        void SetFlip(bool isFlipped);

        void SetScale(float scale);

        /// <summary>Turns the art on screen around its foot point, degrees counter-clockwise; 0 = upright.</summary>
        void SetTilt(float degrees);

        /// <summary>Multiplied over the art; white = unchanged.</summary>
        void SetTint(Color tint);

        /// <summary>Size of the gray box used when the id has no art.</summary>
        void SetFallbackSize(Vector2 footprint, float height);

        void SetVisible(bool isVisible);

        /// <summary>Destroys the view.</summary>
        void Release();
    }
}
