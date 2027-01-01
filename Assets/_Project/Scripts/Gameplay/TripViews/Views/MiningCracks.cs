using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Cracks over a rock being mined, cut to its outline (web 164, render/song.mjs taoKheNut).</summary>
    public sealed class MiningCracks : IDisposable
    {
        // u: 160 px of the web build, halved.
        private const float Half = 160f / 108f / 2f;
        private const float FadeSeconds = 0.2f;
        private const float NearerThanRock = 0.01f;

        private readonly TripViewKit _kit;
        private readonly Dictionary<int, Crack> _cracks = new();

        public MiningCracks(TripViewKit kit)
        {
            _kit = kit;
        }

        /// <summary>0 = none yet, else which of the three pictures.</summary>
        public static int StageOf(float mined)
        {
            return mined >= 0.75f ? 3 : mined >= 0.4f ? 2 : mined >= 0.05f ? 1 : 0;
        }

        /// <summary>Draws over the picture of a node; anything without such a picture gets no cracks.</summary>
        public void Draw(int index, MapNode node, string state, Vector2 position, float height, float tilt, float time)
        {
            var max = node.Definition.MaxDurability;
            var stage = node.IsDone || max <= 0f ? 0 : StageOf(1f - node.Durability / max);
            if (stage == 0 || !_kit.TryGetArt(node.Definition.Id, state, out var rock) || rock.Prefab != null
                || !TryGet(stage, out var picture))
            {
                Hide(index);
                return;
            }

            if (!_cracks.TryGetValue(index, out var crack))
            {
                _cracks.Add(index, crack = new Crack(_kit.Root) { Stage = stage, Previous = stage, Since = time });
            }
            else if (crack.Stage != stage)
            {
                crack.Previous = crack.Stage;
                crack.Stage = stage;
                crack.Since = time;
            }

            var isCalm = _kit.Comfort.IsMotionReduced;
            var pulse = isCalm ? 1f : 0.875f + 0.125f * Mathf.Sin(time * 5f);
            var fade = isCalm ? 1f : Mathf.Clamp01((time - crack.Since) / FadeSeconds);
            var sprite = rock.Sprite;
            var turn = Quaternion.AngleAxis(tilt, IsoView.Forward);
            var right = turn * IsoView.Right;
            var up = turn * IsoView.Up;
            var foot = new Vector3(position.x, height, position.y);
            // The middle of the rock picture as seen.
            var middle = (sprite.rect.size * 0.5f - sprite.pivot) / sprite.pixelsPerUnit;
            var center = foot + right * middle.x + up * middle.y - IsoView.Forward * NearerThanRock;

            Vector2 PixelOf(Vector3 corner)
            {
                var offset = corner - foot;
                return sprite.pivot + new Vector2(Vector3.Dot(offset, right), Vector3.Dot(offset, up)) * sprite.pixelsPerUnit;
            }

            Lay(crack.Now, picture, center, right, up, sprite, PixelOf, fade * pulse);
            if (fade < 1f && crack.Previous != stage && TryGet(crack.Previous, out var before))
            {
                Lay(crack.Before, before, center, right, up, sprite, PixelOf, (1f - fade) * pulse);
            }
            else
            {
                crack.Before.Clear();
            }
        }

        public void Hide(int index)
        {
            if (_cracks.TryGetValue(index, out var crack))
            {
                crack.Now.Dispose();
                crack.Before.Dispose();
                _cracks.Remove(index);
            }
        }

        public void Dispose()
        {
            foreach (var crack in _cracks.Values)
            {
                crack.Now.Dispose();
                crack.Before.Dispose();
            }
            _cracks.Clear();
        }

        private static void Lay(PictureMesh mesh, Sprite picture, Vector3 center, Vector3 right, Vector3 up, Sprite rock,
            Func<Vector3, Vector2> pixelOf, float alpha)
        {
            mesh.Clear();
            mesh.AddQuad(center, right * Half, up * Half);
            mesh.Mask(rock, pixelOf);
            mesh.Show(picture, alpha);
        }

        private bool TryGet(int stage, out Sprite sprite)
        {
            sprite = _kit.TryGetArt("VFX_MiningCrack_" + stage, VisualStates.Default, out var entry) ? entry.Sprite : null;
            return sprite != null;
        }

        private sealed class Crack
        {
            public readonly PictureMesh Before;
            public readonly PictureMesh Now;
            public int Stage;
            public int Previous;
            public float Since;

            public Crack(Transform parent)
            {
                Before = new PictureMesh("Mining Crack Fading", parent, DrawOrder.Actors + 1, false);
                Now = new PictureMesh("Mining Crack", parent, DrawOrder.Actors + 1, false);
            }
        }
    }
}
