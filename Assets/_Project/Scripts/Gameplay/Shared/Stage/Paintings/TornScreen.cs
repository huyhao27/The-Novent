using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>
    /// A broken monitor: as often as it goes dark, its picture tears into strips that jump sideways for a
    /// moment. Holds the mesh of the piece, cut into those strips.
    /// </summary>
    public sealed class TornScreen
    {
        public const int Strips = 9;

        private const float Seconds = 0.2f;
        private const float JumpsPerSecond = 15f;
        private const float Reach = 0.24f;

        private readonly Mesh _mesh;
        private readonly Vector3[] _whole = new Vector3[Strips * 4];
        private readonly Vector3[] _torn = new Vector3[Strips * 4];
        private readonly Vector3 _side;
        private readonly float _period;
        private bool _isTorn;

        /// <param name="corners">Upper left, upper right, lower left, lower right.</param>
        /// <param name="period">Seconds from one tear to the next.</param>
        public TornScreen(Mesh mesh, Vector3[] corners, float period)
        {
            _mesh = mesh;
            _period = period;
            _side = corners[1] - corners[0];
            var uv = new Vector2[Strips * 4];
            var triangles = new int[Strips * 6];
            for (var i = 0; i < Strips; i++)
            {
                for (var k = 0; k < 4; k++)
                {
                    var down = (i + k / 2) / (float)Strips;
                    _whole[i * 4 + k] = Vector3.Lerp(corners[k % 2], corners[k % 2 + 2], down);
                    uv[i * 4 + k] = new Vector2(k % 2, 1f - down);
                }

                triangles[i * 6] = i * 4;
                triangles[i * 6 + 1] = triangles[i * 6 + 5] = i * 4 + 1;
                triangles[i * 6 + 2] = triangles[i * 6 + 3] = i * 4 + 2;
                triangles[i * 6 + 4] = i * 4 + 3;
            }

            mesh.Clear();
            mesh.vertices = _whole;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
        }

        public static bool IsTorn(float time, float period)
        {
            return period > 0f && Mathf.Repeat(time, period) < Seconds;
        }

        /// <returns>How far a strip jumps, as a share of the width.</returns>
        public static float OffsetOf(int strip, float time)
        {
            // The usual noise out of a sine, so that every machine sees the same tear.
            var noise = Mathf.Sin((Mathf.Floor(time * JumpsPerSecond) + 1f) * 12.9898f + strip * 78.233f) * 43758.5453f;
            return (noise - Mathf.Floor(noise) - 0.5f) * Reach;
        }

        public void Refresh(float time, bool isMoving)
        {
            var isTorn = isMoving && IsTorn(time, _period);
            if (!isTorn && !_isTorn)
            {
                return;
            }

            _isTorn = isTorn;
            for (var i = 0; i < _torn.Length; i++)
            {
                _torn[i] = isTorn ? _whole[i] + _side * OffsetOf(i / 4, time) : _whole[i];
            }
            _mesh.vertices = _torn;
        }
    }
}
