using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Shared.Visuals
{
    /// <summary>
    /// A player's body. Drawn from picture sheets now; a model with an Animator replaces it by
    /// implementing this on its prefab.
    /// </summary>
    public interface ICharacterVisual
    {
        Transform Root { get; }

        void CollectShadowRenderers(List<Renderer> renderers) => Root.GetComponentsInChildren(false, renderers);

        /// <summary>Where the held tool ends: shots and beams start here.</summary>
        Vector3 ToolTip { get; }

        /// <summary>The space suit until told otherwise.</summary>
        void SetSuit(CharacterSuit suit);

        void SetPosition(Vector2 plane, float height = 0f);

        void SetPose(CharacterPose pose);

        /// <param name="phase">Where the walk is, in double steps; one whole number = both legs once.</param>
        void SetStride(float phase);

        /// <summary>Plane direction the body turns to; zero keeps the current one.</summary>
        void SetFacing(Vector2 direction);

        /// <summary>Plane direction the held tool points to; zero keeps the current one.</summary>
        /// <param name="isInUse">Shooting, drilling or holding a beam: the tool is brought up level.</param>
        void SetAim(Vector2 direction, bool isInUse);

        /// <summary>Degrees the head alone turns off the body. Only 3D bodies have a head to turn.</summary>
        void SetHeadTurn(float degrees);

        /// <param name="toolId">Content id of the tool in hand; null = empty.</param>
        void SetHeldTool(string toolId, int level);

        /// <summary>Shows the body faintly through what stands in front of it.</summary>
        void SetSeenThrough(bool isSeenThrough);

        /// <summary>Leaves a picture of the body behind, which fades.</summary>
        void LeaveGhost(Color color);

        /// <summary>1 = solid.</summary>
        void SetAlpha(float alpha);

        void SetVisible(bool isVisible);

        /// <summary>Destroys the character.</summary>
        void Release();
    }
}
