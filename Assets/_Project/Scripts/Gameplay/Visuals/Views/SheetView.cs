using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>Draws one cell of a sheet for the fixed camera, in the same way as BillboardSprite draws a whole picture.</summary>
    public sealed class SheetView : MonoBehaviour, ISheetView
    {
        private static readonly int s_color = Shader.PropertyToID("_Color");

        private IVisualCatalog _catalog;
        private VisualAssets _assets;
        private MeshRenderer _renderer;
        private MeshFilter _filter;
        private MaterialPropertyBlock _block;
        private Sprite _sheet;
        private SheetGrid _grid;
        private (int Column, int Row, bool IsFlipped)? _shown;
        private Color _tint = Color.white;

        public Transform Root => transform;

        public void Setup(IVisualCatalog catalog, VisualAssets assets)
        {
            _catalog = catalog;
            _assets = assets;
            _renderer = VisualAssets.CreateRenderer("Cell", transform, out _filter);
        }

        public bool Bind(string sheetId, SheetGrid grid)
        {
            _shown = null;
            _grid = grid;
            _sheet = _catalog.TryGet(sheetId, VisualStates.Default, out var entry) ? entry.Sprite : null;
            _renderer.enabled = _sheet != null;
            if (_sheet != null)
            {
                PickMaterial();
            }
            return _sheet != null;
        }

        public void Show(int column, int row, bool isFlipped = false)
        {
            if (_sheet == null || _shown == (column, row, isFlipped))
            {
                return;
            }

            _shown = (column, row, isFlipped);
            _filter.sharedMesh = _assets.Cell(_sheet, _grid, column, row, isFlipped);
        }

        public void SetPosition(Vector2 plane, float height = 0f, float nearer = 0f)
        {
            transform.position = IsoView.PushBack(new Vector3(plane.x, height, plane.y), -nearer);
        }

        public void SetTint(Color tint)
        {
            if (_tint == tint)
            {
                return;
            }

            var wasSolid = _tint.a >= 1f;
            _tint = tint;
            if (_sheet != null && wasSolid != tint.a >= 1f)
            {
                PickMaterial();
            }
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

        public void SetVisible(bool isVisible)
        {
            gameObject.SetActive(isVisible);
        }

        public void Release()
        {
            VisualAssets.Destroy(gameObject);
        }

        private void PickMaterial()
        {
            _renderer.sharedMaterial = _tint.a >= 1f ? _assets.Cutout(_sheet.texture) : _assets.Blend(_sheet.texture);
        }
    }
}
