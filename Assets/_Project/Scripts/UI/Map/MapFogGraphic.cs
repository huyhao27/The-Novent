using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Map;
using Novent.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Map
{
    /// <summary>
    /// The fog of a map: one quad turned like the map, far larger than the scene so it fills the whole window.
    /// A child of the ground, so it zooms and moves with it and stays under the marks. Outside, the belt is banked
    /// with clouds painted in code; inside a wreck it is plain dark. The texture changes only when cells open.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MapFogGraphic : MaskableGraphic
    {
        private const int CellsPerTexel = 2;
        // u of fog past the grid on every side: more than the window shows at the whole-map scale.
        private const int Pad = 320;
        // u; Station Ember is never under fog.
        private const float HomeRadius = 30f;
        // Every PuffSpacing-th texel that opens clears a disc, which scallops the edge like a cloud.
        private const int PuffSpacing = 3;
        private const float PuffRadius = 3.2f;
        // u, along the screen: size of one cloud of the banks.
        private const float CloudWidth = 26f;
        private const float CloudHeight = 22f;
        private const float CloudRise = 8f;

        private static readonly Color32 s_cloudLow = new(58, 66, 116, 255);
        private static readonly Color32 s_cloudTop = new(76, 86, 142, 255);
        // Web 164 MAU_CANVAS.nenBanDo.
        private static readonly Color32 s_dark = new(14, 16, 48, 255);

        private readonly Vector2[] _corners = new Vector2[4];
        private readonly MapShapes _overShapes = new();
        private MapGraphic _over;
        private Texture2D _texture;
        private FogGrid _grid;
        private MapScene _scene;
        private float _pixelsPerUnit;
        private int _drawn;
        private int _width;
        private int _height;

        public override Texture mainTexture => _texture != null ? _texture : s_WhiteTexture;

        public static MapFogGraphic Under(Transform ground)
        {
            var cover = Child<MapFogGraphic>("Fog", ground);
            cover._over = Child<MapGraphic>("OverFog", cover.transform);
            return cover;
        }

        /// <summary>Cheap when nothing changed: only newly opened cells are painted.</summary>
        public void Show(FogGrid grid, MapScene scene, MapProjection projection, UiTheme theme, bool isWhole)
        {
            if (grid != _grid || scene != _scene || projection.PixelsPerUnit != _pixelsPerUnit)
            {
                _grid = grid;
                _scene = scene;
                _pixelsPerUnit = projection.PixelsPerUnit;
                _width = (grid.Width + 2 * Pad) / CellsPerTexel;
                _height = (grid.Height + 2 * Pad) / CellsPerTexel;
                var min = new Vector2(grid.MinX - Pad, grid.MinZ - Pad);
                var size = new Vector2(_width, _height) * CellsPerTexel;
                _corners[0] = projection.ToMap(min);
                _corners[1] = projection.ToMap(min + new Vector2(0f, size.y));
                _corners[2] = projection.ToMap(min + size);
                _corners[3] = projection.ToMap(min + new Vector2(size.x, 0f));
                Fit(theme, isWhole);
                Cover();
                SetVerticesDirty();
                SetMaterialDirty();
            }
            if (_drawn == grid.Opened.Count)
            {
                return;
            }
            var pixels = _texture.GetRawTextureData<Color32>();
            for (; _drawn < grid.Opened.Count; _drawn++)
            {
                var cell = grid.Opened[_drawn];
                var x = (cell % grid.Width + Pad) / CellsPerTexel;
                var z = (cell / grid.Width + Pad) / CellsPerTexel;
                if (x % PuffSpacing == 0 && z % PuffSpacing == 0)
                {
                    // Nudged, so the puffs do not stand in a ruled line.
                    var nudge = (x * 7 + z * 13) % 5 * 0.25f - 0.5f;
                    Clear(pixels, x, z, PuffRadius + nudge);
                }
                var texel = pixels[z * _width + x];
                texel.a = 0;
                pixels[z * _width + x] = texel;
            }
            _texture.Apply(false);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_grid == null)
            {
                return;
            }
            mesh.AddVert(_corners[0], color, new Vector2(0f, 0f));
            mesh.AddVert(_corners[1], color, new Vector2(0f, 1f));
            mesh.AddVert(_corners[2], color, new Vector2(1f, 1f));
            mesh.AddVert(_corners[3], color, new Vector2(1f, 0f));
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(2, 3, 0);
        }

        protected override void OnDestroy()
        {
            Release();
            base.OnDestroy();
        }

        private static T Child<T>(string name, Transform parent) where T : MaskableGraphic
        {
            var child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<T>();
            child.gameObject.layer = parent.gameObject.layer;
            child.raycastTarget = false;
            child.transform.SetParent(parent, false);
            return child;
        }

        // The rect holds the whole quad, or a clipping mask would drop the fog while its middle is out of the window.
        private void Fit(UiTheme theme, bool isWhole)
        {
            var min = Vector2.Min(Vector2.Min(_corners[0], _corners[1]), Vector2.Min(_corners[2], _corners[3]));
            var max = Vector2.Max(Vector2.Max(_corners[0], _corners[1]), Vector2.Max(_corners[2], _corners[3]));
            var middle = (min + max) / 2f;
            rectTransform.sizeDelta = max - min;
            rectTransform.localPosition = middle;
            for (var i = 0; i < _corners.Length; i++)
            {
                _corners[i] -= middle;
            }
            // Back on the ground's origin, so its points are the map's own; as large again for the clipping mask.
            _over.rectTransform.sizeDelta = (max - min) * 2f;
            _over.rectTransform.localPosition = -middle;
            _overShapes.BuildOverFog(_scene, new MapProjection(_pixelsPerUnit), theme, isWhole);
            _over.Show(_overShapes);
        }

        private void Cover()
        {
            if (_texture == null || _texture.width != _width || _texture.height != _height)
            {
                Release();
                _texture = new Texture2D(_width, _height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            }
            var isOutside = _scene.Outline.Count > 0;
            var pixels = _texture.GetRawTextureData<Color32>();
            for (var i = 0; i < _width * _height; i++)
            {
                pixels[i] = isOutside ? Cloud(Middle(i % _width, i / _width)) : s_dark;
            }
            if (_scene.AirlockPoint.HasValue)
            {
                var home = (_scene.AirlockPoint.Value - new Vector2(_grid.MinX - Pad, _grid.MinZ - Pad)) / CellsPerTexel;
                Clear(pixels, Mathf.FloorToInt(home.x), Mathf.FloorToInt(home.y), HomeRadius / CellsPerTexel);
            }
            _texture.Apply(false);
            _drawn = 0;
        }

        private Vector2 Middle(int x, int z)
        {
            return new Vector2(
                _grid.MinX - Pad + (x + 0.5f) * CellsPerTexel, _grid.MinZ - Pad + (z + 0.5f) * CellsPerTexel);
        }

        // Rows of scalloped banks, level on the screen, each lighter towards its top.
        private static Color32 Cloud(Vector2 plane)
        {
            var screen = IsoView.ToScreen(plane);
            // Wavy rows, and banks of unequal width and height, or they read as fish scales.
            var row = Mathf.Floor((screen.y + 5f * Mathf.Sin(screen.x * 0.053f)) / CloudHeight);
            var shifted = screen.x + row * 11f
                + 7f * Mathf.Sin(screen.x * 0.083f + row * 2.3f) + 4f * Mathf.Sin(screen.x * 0.041f + row * 5.1f);
            var width = CloudWidth + Mathf.Repeat(row, 3f) * 7f;
            var across = Mathf.Repeat(shifted, width) / width * 2f - 1f;
            var rise = CloudRise * (1f + 0.6f * Mathf.Sin(Mathf.Floor(shifted / width) * 2.7f + row * 1.3f));
            var t = Mathf.Repeat(
                (screen.y + 5f * Mathf.Sin(screen.x * 0.053f) - Mathf.Sqrt(1f - across * across) * rise) / CloudHeight, 1f);
            return Color32.Lerp(s_cloudLow, s_cloudTop, t * t);
        }

        // A disc with a soft rim; what is clear stays clear.
        private void Clear(Unity.Collections.NativeArray<Color32> pixels, int centerX, int centerZ, float radius)
        {
            var reach = Mathf.CeilToInt(radius);
            for (var z = Mathf.Max(0, centerZ - reach); z <= Mathf.Min(_height - 1, centerZ + reach); z++)
            {
                for (var x = Mathf.Max(0, centerX - reach); x <= Mathf.Min(_width - 1, centerX + reach); x++)
                {
                    var far = Mathf.Sqrt((x - centerX) * (x - centerX) + (z - centerZ) * (z - centerZ));
                    var alpha = (byte)(Mathf.Clamp01(far - radius + 0.5f) * 255f);
                    var texel = pixels[z * _width + x];
                    if (alpha < texel.a)
                    {
                        texel.a = alpha;
                        pixels[z * _width + x] = texel;
                    }
                }
            }
        }

        private void Release()
        {
            if (_texture == null)
            {
                return;
            }
            if (Application.isPlaying)
            {
                Destroy(_texture);
            }
            else
            {
                DestroyImmediate(_texture);
            }
            _texture = null;
        }
    }
}
