using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>
    /// A picture folded at its pivot: the part above stands on the foot point, the part below lies on
    /// the ground. Both are stretched by the camera pitch, so on screen it is exactly the picture, while
    /// its depth is that of a real object standing there. The z-buffer then orders billboards, solids
    /// and characters by their feet without any sorting code, and nothing sinks under a floor.
    /// </summary>
    public static class BillboardMeshMath
    {
        // Keeps the lying part above ground decals.
        public const float GroundLift = 0.03f;

        // Painted floors lie under the lying part of what stands on them, or the two flicker in stripes.
        public const float FloorLift = 0.005f;

        /// <param name="sizePixels">Size of the picture.</param>
        /// <param name="pivotPixels">Pivot from the bottom left corner; may lie outside the picture.</param>
        /// <param name="uv">Area of the texture holding the picture, 0-1.</param>
        /// <param name="isFlat">Lay the whole picture on the ground (floors).</param>
        /// <param name="isFlipped">Mirror left to right around the pivot.</param>
        public static void Build(MeshData mesh, Vector2 sizePixels, Vector2 pivotPixels, float pixelsPerUnit,
            Rect uv, bool isFlat, bool isFlipped)
        {
            mesh.Clear();
            var left = -pivotPixels.x / pixelsPerUnit;
            var right = (sizePixels.x - pivotPixels.x) / pixelsPerUnit;
            var bottom = -pivotPixels.y / pixelsPerUnit;
            var top = (sizePixels.y - pivotPixels.y) / pixelsPerUnit;
            var uLeft = uv.xMin;
            var uRight = uv.xMax;
            if (isFlipped)
            {
                (left, right) = (-right, -left);
                (uLeft, uRight) = (uRight, uLeft);
            }

            if (!isFlat && bottom < 0f && top > 0f)
            {
                var fold = Mathf.Lerp(uv.yMin, uv.yMax, -bottom / (top - bottom));
                AddBand(mesh, left, right, bottom, 0f, uLeft, uRight, uv.yMin, fold, false);
                AddBand(mesh, left, right, 0f, top, uLeft, uRight, fold, uv.yMax, false);
            }
            else
            {
                AddBand(mesh, left, right, bottom, top, uLeft, uRight, uv.yMin, uv.yMax, isFlat);
            }
        }

        /// <summary>World offset from the pivot of a picture point given in screen units.</summary>
        public static Vector3 Place(float x, float y, bool lies, float lift = GroundLift)
        {
            var side = IsoProjection.Right * x;
            var pitch = IsoProjection.PitchDegrees * Mathf.Deg2Rad;
            if (!lies && y >= 0f)
            {
                return side + Vector3.up * (y / Mathf.Cos(pitch) + lift);
            }
            return side + IsoProjection.Away * (y / Mathf.Sin(pitch)) + Vector3.up * lift;
        }

        private static void AddBand(MeshData mesh, float left, float right, float bottom, float top,
            float uLeft, float uRight, float vBottom, float vTop, bool isFlat)
        {
            var white = new Color32(255, 255, 255, 255);
            // A band above the fold stands up even where it starts at the pivot.
            var lies = isFlat || top <= 0f;
            var lift = isFlat ? FloorLift : GroundLift;
            var first = mesh.AddVertex(Place(left, bottom, lies, lift), new Vector2(uLeft, vBottom), white);
            mesh.AddVertex(Place(left, top, lies, lift), new Vector2(uLeft, vTop), white);
            mesh.AddVertex(Place(right, top, lies, lift), new Vector2(uRight, vTop), white);
            mesh.AddVertex(Place(right, bottom, lies, lift), new Vector2(uRight, vBottom), white);
            mesh.AddQuad(first, first + 1, first + 2, first + 3);
        }
    }
}
