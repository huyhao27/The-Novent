using UnityEngine;
using Novent.Gameplay.Visuals.Creatures;

namespace Novent.Gameplay.Visuals
{
    /// <summary>
    /// Draws a sprite for the fixed camera (see BillboardMeshMath). The mesh is already turned to the
    /// camera, so the object only ever turns by its tilt, also under a turning parent.
    /// </summary>
    public sealed class BillboardSprite : MonoBehaviour
    {
        private static readonly int s_color = Shader.PropertyToID("_Color");
        private static readonly int s_mainTex = Shader.PropertyToID("_MainTex");
        private static readonly int s_jointed = Shader.PropertyToID("_Jointed");

        private MeshRenderer _renderer;
        private MeshFilter _filter;
        private MaterialPropertyBlock _block;
        private Quaternion _rotation = Quaternion.identity;
        private RenderTexture _composite;

        public void Show(VisualAssets assets, Sprite sprite, bool isFlat, bool isFlipped)
        {
            EnsureRenderer();
            _composite = null;
            _filter.sharedMesh = assets.Billboard(sprite, isFlat, isFlipped);
            _renderer.sharedMaterial = assets.Cutout(sprite.texture);
            _renderer.enabled = true;
        }

        internal void ShowJoints(VisualAssets assets, DriftlifePicture picture, bool isFlipped)
        {
            EnsureRenderer();
            _composite = picture.Texture;
            _filter.sharedMesh = isFlipped ? picture.Flipped : picture.Normal;
            _renderer.sharedMaterial = assets.Cutout(null);
            _renderer.enabled = true;
        }

        public void Clear()
        {
            if (_renderer != null)
            {
                _renderer.enabled = false;
            }
        }

        public void SetTint(Color tint)
        {
            EnsureRenderer();
            // A property block takes the renderer out of the SRP batch, so only tinted ones carry it.
            if (tint == Color.white && _composite == null)
            {
                _renderer.SetPropertyBlock(null);
                return;
            }
            _block ??= new MaterialPropertyBlock();
            _block.Clear();
            _block.SetColor(s_color, tint);
            if (_composite != null)
            {
                _block.SetTexture(s_mainTex, _composite);
                _block.SetFloat(s_jointed, 1f);
            }
            _renderer.SetPropertyBlock(_block);
        }

        public void SetTilt(float degrees)
        {
            _rotation = TiltRotation(degrees);
            transform.rotation = _rotation;
        }

        /// <summary>Turning around the view axis keeps every point at its depth, so the sorting stays right.</summary>
        public static Quaternion TiltRotation(float degrees)
        {
            return degrees == 0f
                ? Quaternion.identity
                : Quaternion.AngleAxis(degrees, Quaternion.Euler(IsoProjection.PitchDegrees, IsoProjection.YawDegrees, 0f) * Vector3.forward);
        }

        private void LateUpdate()
        {
            if (transform.rotation != _rotation)
            {
                transform.rotation = _rotation;
            }
        }

        private void EnsureRenderer()
        {
            if (_renderer == null)
            {
                _renderer = VisualAssets.CreateRenderer("Billboard", transform, out _filter);
            }
        }

    }
}
