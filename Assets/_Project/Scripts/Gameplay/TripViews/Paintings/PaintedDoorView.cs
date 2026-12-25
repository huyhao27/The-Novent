using System;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The picture of a closed door while it slides: each half moves into the wall and is cut off there.</summary>
    public sealed class PaintedDoorView : IDisposable
    {
        private const float SlideSeconds = 0.4f;
        private const float Bottom = -1f;
        private const float Top = 4f;

        private static readonly int s_texture = Shader.PropertyToID("_MainTex");

        private readonly string _room;
        private readonly PaintedPiece _piece;
        private readonly MapSolid _door;
        private readonly Mesh _mesh;
        private readonly Material _material;
        private readonly MeshRenderer _renderer;
        private readonly Vector3[] _corners = new Vector3[8];
        private readonly Vector2[] _uvs = new Vector2[8];
        private float _open;

        public PaintedDoorView(string room, PaintedPiece piece, MapSolid door, Shader shader, Transform parent)
        {
            _room = room;
            _piece = piece;
            _door = door;
            _open = door.OpenShare;
            _mesh = new Mesh { name = "Door" };
            _mesh.MarkDynamic();
            _material = PaintedRenderer.CreateMaterial(shader, BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, true, false, DrawOrder.PaintedQueue);
            _material.SetTexture(s_texture, piece.Texture);
            _renderer = PaintedRenderer.Create("Door " + door.Id, parent, _mesh);
            _renderer.sharedMaterial = _material;
            _renderer.sortingOrder = DrawOrder.Standing;
            _renderer.enabled = false;
        }

        public void Refresh(PaintedRooms rooms, float deltaTime)
        {
            // A door without a socket opens at once in the rules and still slides here.
            _open = Mathf.MoveTowards(_open, _door.OpenShare, deltaTime / SlideSeconds);
            _renderer.enabled = _open > 0f && _open < 1f && rooms.IsPlaceShown(_room, _piece);
            if (_renderer.enabled)
            {
                Build();
            }
        }

        public void Hide()
        {
            _renderer.enabled = false;
            _open = _door.OpenShare;
        }

        public void Dispose()
        {
            Object.Destroy(_mesh);
            Object.Destroy(_material);
            Object.Destroy(_renderer.gameObject);
        }

        private void Build()
        {
            var axis = DoorLeaves.Axis(_door);
            var reach = DoorLeaves.Reach(_door);
            for (var i = 0; i < _corners.Length; i++)
            {
                var side = i < 4 ? -1f : 1f;
                var shift = side * _open * reach;
                var along = i % 2 == 0 ? shift : side * reach;
                var height = i / 2 % 2 == 0 ? Bottom : Top;
                var place = _door.Center + axis * along;
                _corners[i] = new Vector3(place.x, height, place.y);
                var offset = IsoView.ToScreen(place - axis * shift, height) - _piece.Corner;
                _uvs[i] = new Vector2(offset.x / _piece.Size.x, 1f + offset.y / _piece.Size.y);
            }

            _mesh.Clear();
            _mesh.vertices = _corners;
            _mesh.uv = _uvs;
            _mesh.triangles = s_triangles;
            _mesh.RecalculateBounds();
        }

        private static readonly int[] s_triangles = { 0, 1, 2, 2, 1, 3, 4, 5, 6, 6, 5, 7 };
    }
}
