using Novent.Gameplay.Shared.Map;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Map
{
    /// <summary>
    /// The fog over the ground of a map: one quad turned like the map, one texel per cell. A child of the ground,
    /// so it zooms and moves with it and stays under the marks. The texture changes only when cells open.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MapFogGraphic : MaskableGraphic
    {
        // Web 164 MAU_CANVAS.suong, opaque so nothing under it shows.
        private static readonly Color32 s_fog = new(52, 60, 116, 255);
        private static readonly Color32 s_clear = new(52, 60, 116, 0);

        private readonly Vector2[] _corners = new Vector2[4];
        private Texture2D _texture;
        private FogGrid _grid;
        private MapScene _scene;
        private float _pixelsPerUnit;
        private int _drawn;

        public override Texture mainTexture => _texture != null ? _texture : s_WhiteTexture;

        public static MapFogGraphic Under(Transform ground)
        {
            var cover = new GameObject("Fog", typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<MapFogGraphic>();
            cover.gameObject.layer = ground.gameObject.layer;
            cover.raycastTarget = false;
            cover.transform.SetParent(ground, false);
            return cover;
        }

        /// <summary>Cheap when nothing changed: only newly opened cells are painted.</summary>
        public void Show(FogGrid grid, MapScene scene, MapProjection projection)
        {
            if (grid != _grid || scene != _scene || projection.PixelsPerUnit != _pixelsPerUnit)
            {
                _grid = grid;
                _scene = scene;
                _pixelsPerUnit = projection.PixelsPerUnit;
                _corners[0] = projection.ToMap(new Vector2(grid.MinX, grid.MinZ));
                _corners[1] = projection.ToMap(new Vector2(grid.MinX, grid.MinZ + grid.Height));
                _corners[2] = projection.ToMap(new Vector2(grid.MinX + grid.Width, grid.MinZ + grid.Height));
                _corners[3] = projection.ToMap(new Vector2(grid.MinX + grid.Width, grid.MinZ));
                Fit();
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
                pixels[grid.Opened[_drawn]] = s_clear;
            }
            _texture.Apply(false);
        }

        // The rect holds the whole quad, or a clipping mask would drop the fog while its middle is out of the window.
        private void Fit()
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

        // Fog lies on the ground and on every solid; outside them there is nothing to hide, and the way home stays clear.
        private void Cover()
        {
            if (_texture == null || _texture.width != _grid.Width || _texture.height != _grid.Height)
            {
                Release();
                _texture = new Texture2D(_grid.Width, _grid.Height, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp
                };
            }
            var covered = new bool[_grid.Width * _grid.Height];
            if (_scene.Outline.Count > 0)
            {
                Mark(covered, new MapOutline(_scene.Outline));
            }
            else
            {
                foreach (var zone in _scene.Zones)
                {
                    Mark(covered, new MapOutline(zone.Outline));
                }
            }
            foreach (var solid in _scene.Geometry.Solids)
            {
                if (solid.Height > 0f)
                {
                    Mark(covered, solid.Center, solid.IsCircle ? solid.Radius : solid.Size.magnitude / 2f);
                }
            }
            var home = _scene.ReturnArea;
            var pixels = _texture.GetRawTextureData<Color32>();
            for (var i = 0; i < covered.Length; i++)
            {
                var center = new Vector2(_grid.MinX + i % _grid.Width + 0.5f, _grid.MinZ + i / _grid.Width + 0.5f);
                pixels[i] = covered[i] && !(home.HasValue && home.Value.Contains(center)) ? s_fog : s_clear;
            }
            _texture.Apply(false);
            _drawn = 0;
        }

        private void Mark(bool[] covered, MapOutline outline)
        {
            for (var i = 0; i < covered.Length; i++)
            {
                covered[i] |= outline.Contains(_grid.MinX + i % _grid.Width + 0.5, _grid.MinZ + i / _grid.Width + 0.5);
            }
        }

        private void Mark(bool[] covered, Vector2 center, float reach)
        {
            var toX = Mathf.Min(_grid.Width - 1, Mathf.FloorToInt(center.x + reach) - _grid.MinX);
            var toZ = Mathf.Min(_grid.Height - 1, Mathf.FloorToInt(center.y + reach) - _grid.MinZ);
            for (var z = Mathf.Max(0, Mathf.FloorToInt(center.y - reach) - _grid.MinZ); z <= toZ; z++)
            {
                for (var x = Mathf.Max(0, Mathf.FloorToInt(center.x - reach) - _grid.MinX); x <= toX; x++)
                {
                    covered[z * _grid.Width + x] = true;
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
