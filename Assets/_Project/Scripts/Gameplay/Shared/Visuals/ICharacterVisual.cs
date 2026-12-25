using UnityEngine;

namespace Novent.Gameplay.Shared.Visuals
{
    /// <summary>
    /// A player's body. The procedural rig implements it now; a model with an Animator replaces it
    /// by implementing this on its prefab.
    /// </summary>
    public interface ICharacterVisual
    {
        Transform Root { get; }

        /// <summary>Where a held tool sits.</summary>
        Transform ToolSocket { get; }

        void SetPosition(Vector2 plane, float height = 0f);

        void SetPose(CharacterPose pose);

        /// <summary>Double steps per second of the walk pose.</summary>
        void SetStepRate(float stepsPerSecond);

        /// <summary>Plane direction the body turns to; zero keeps the current one.</summary>
        void SetFacing(Vector2 direction);

        /// <summary>Plane direction of the aim, used by the aim pose and the held tool.</summary>
        void SetAim(Vector2 direction);

        /// <summary>Content id of the tool in hand; null = empty.</summary>
        void SetHeldTool(string toolId);

        void SetVisible(bool isVisible);

        /// <summary>Destroys the character.</summary>
        void Release();
    }
}
