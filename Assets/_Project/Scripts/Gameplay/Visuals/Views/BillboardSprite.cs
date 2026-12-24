using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>
    /// Draws a sprite for the fixed camera (see BillboardMeshMath). The mesh is already turned to the
    /// camera, so the object itself stays unrotated, also under a turning parent.
    /// </summary>
    public sealed class BillboardSprite : MonoBehaviour
    {
        private static readonly int s_color = Shader.PropertyToID("_Color");

        private MeshRenderer _renderer;
        private MeshFilter _filter;
        private MaterialPropertyBlock _block;

        public void Show(VisualAssets assets, Sprite sprite, bool isFlat, bool isFlipped)
        {
            EnsureRenderer();
            _filter.sharedMesh = assets.Billboard(sprite, isFlat, isFlipped);
            _renderer.sharedMaterial = assets.Cutout(sprite.texture);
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
            if (tint == Color.white)
            {
                _renderer.SetPropertyBlock(null);
                return;
            }
            _block ??= new MaterialPropertyBlock();
            _block.SetColor(s_color, tint);
            _renderer.SetPropertyBlock(_block);
        }

        private void LateUpdate()
        {
            if (transform.rotation != Quaternion.identity)
            {
                transform.rotation = Quaternion.identity;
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
