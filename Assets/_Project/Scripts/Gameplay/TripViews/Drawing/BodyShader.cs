using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// What only the shader of the cut-out pictures can do to a body: bend it in waves, whiten it and draw a
    /// bright rim round it. Call after SetTint, which starts the renderer's properties anew.
    /// </summary>
    public sealed class BodyShader
    {
        private static readonly int s_wave = Shader.PropertyToID("_Wave");
        private static readonly int s_flash = Shader.PropertyToID("_Flash");

        private readonly MaterialPropertyBlock _block = new();
        private ISpriteView _sprite;
        private MeshRenderer _renderer;
        private bool _isSet;

        /// <param name="wave">Height in u, phase in radians, radians over the width of the picture.</param>
        /// <param name="white">0–1, over the whole picture.</param>
        /// <param name="rim">0–1.</param>
        public void Apply(ISpriteView sprite, Vector3 wave, float white, float rim)
        {
            var isNeeded = wave.x != 0f || white > 0f || rim > 0f;
            if (!isNeeded && !_isSet)
            {
                return;
            }

            if (_sprite != sprite || _renderer == null)
            {
                _sprite = sprite;
                _renderer = sprite.Root.GetComponentInChildren<MeshRenderer>();
            }

            if (_renderer == null)
            {
                return;
            }

            _isSet = isNeeded;
            _renderer.GetPropertyBlock(_block);
            _block.SetVector(s_wave, wave);
            _block.SetVector(s_flash, new Vector4(white, rim, 0f, 0f));
            _renderer.SetPropertyBlock(_block);
        }
    }
}
