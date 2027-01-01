using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>The layers of ShipDamage on one ship, folded onto the floor the way its own picture is.</summary>
    public sealed class ShipDamageView : IDisposable
    {
        private const string SheetId = "PORT_Ship_Damage_Sheet";
        private const float PixelsPerUnit = 108f;
        // As in BillboardMeshMath: keeps the lying part above the floor.
        private const float GroundLift = 0.03f;
        private static readonly int s_texture = Shader.PropertyToID("_MainTex");

        private readonly IVisualCatalog _catalog;
        private readonly Part _behind;
        private readonly Part _body;
        private readonly Part _front;
        private int _repairedShip = -1;
        private float _repairedAt;

        public ShipDamageView(IVisualCatalog catalog, Transform parent)
        {
            _catalog = catalog;
            // Before the light sheet, so the night falls on them as on the ship.
            var order = DrawOrder.LightSheet.SortingOrder - 3;
            _behind = new Part("Ship Damage Behind", parent, order);
            _body = new Part("Ship Body", parent, order + 1);
            _front = new Part("Ship Damage", parent, order + 2);
        }

        public void Hide()
        {
            _behind.Hide();
            _body.Hide();
            _front.Hide();
        }

        /// <summary>True when another body stands in for the ship's own picture.</summary>
        /// <param name="isTurned">The mirrored picture of the side docks.</param>
        public bool Draw(ITradeShip ship, Vector3 foot, bool isTurned, string state, float tilt, float time, bool isCalm)
        {
            Hide();
            if (ship.IsRepaired && _repairedShip != ship.Id)
            {
                _repairedShip = ship.Id;
                _repairedAt = time;
            }
            var look = ShipDamage.Of(ship.TypeId, ship.ProfessionId, ship.ProductId, ship.IsRepaired,
                !isCalm && time % 0.9f < 0.12f, ship.IsRepaired ? time - _repairedAt : 0f);
            if (look.Behind == null && look.Body == null && look.Front == null)
            {
                return false;
            }
            var sheet = Find(SheetId, VisualStates.Default);
            var picture = Find(DockView.ShipIdPrefix + ship.TypeId, state);
            if (sheet == null || picture == null)
            {
                return false;
            }
            var turn = Quaternion.AngleAxis(tilt, IsoView.Forward);
            // A little farther than the hull, which then hides what runs behind it.
            _behind.Show(look.Behind, sheet, picture, IsoView.PushBack(foot, 0.01f), turn, isTurned);
            _body.Show(look.Body, sheet, picture, foot, turn, isTurned);
            _front.Show(look.Front, sheet, picture, IsoView.PushBack(foot, -0.01f), turn, isTurned);
            return look.Body != null;
        }

        public void Dispose()
        {
            _behind.Dispose();
            _body.Dispose();
            _front.Dispose();
        }

        private Sprite Find(string id, string state)
        {
            return _catalog != null && _catalog.TryGet(id, state, out var entry) ? entry.Sprite : null;
        }

        private sealed class Part : IDisposable
        {
            private readonly List<Vector3> _corners = new();
            private readonly List<Vector2> _uvs = new();
            private readonly List<int> _triangles = new();
            private readonly Mesh _mesh;
            private readonly Material _material;
            private readonly MeshRenderer _renderer;

            public Part(string name, Transform parent, int order)
            {
                _mesh = new Mesh { name = name };
                _mesh.MarkDynamic();
                _material = new Material(PictureShader.Get());
                _renderer = PaintedRenderer.Create(name, parent, _mesh);
                _renderer.sharedMaterial = _material;
                _renderer.sortingOrder = order;
                _renderer.enabled = false;
            }

            public void Hide()
            {
                _renderer.enabled = false;
            }

            public void Show(string cellName, Sprite sheet, Sprite ship, Vector3 foot, Quaternion turn, bool isTurned)
            {
                if (cellName == null || !ShipDamage.TryGetCell(cellName, out var cell))
                {
                    return;
                }
                // Px from the foot of the ship, y up.
                var left = cell.Shift.x - ship.pivot.x;
                var top = ship.rect.height - cell.Shift.y - ship.pivot.y;
                var bottom = top - cell.Area.height;
                var right = left + cell.Area.width;
                if (isTurned)
                {
                    (left, right) = (-right, -left);
                }
                var uv = ShipDamage.UvOf(sheet.textureRect, new Vector2(sheet.texture.width, sheet.texture.height), cell);
                var (uLeft, uRight) = isTurned ? (uv.xMax, uv.xMin) : (uv.xMin, uv.xMax);

                _corners.Clear();
                _uvs.Clear();
                _triangles.Clear();
                if (bottom < 0f && top > 0f)
                {
                    var fold = Mathf.Lerp(uv.yMin, uv.yMax, -bottom / (top - bottom));
                    Band(left, right, bottom, 0f, uLeft, uRight, uv.yMin, fold, turn);
                    Band(left, right, 0f, top, uLeft, uRight, fold, uv.yMax, turn);
                }
                else
                {
                    Band(left, right, bottom, top, uLeft, uRight, uv.yMin, uv.yMax, turn);
                }
                _mesh.Clear();
                _mesh.SetVertices(_corners);
                _mesh.SetUVs(0, _uvs);
                _mesh.SetTriangles(_triangles, 0);
                _renderer.transform.position = foot;
                _material.SetTexture(s_texture, sheet.texture);
                _renderer.enabled = true;
            }

            public void Dispose()
            {
                Object.Destroy(_mesh);
                Object.Destroy(_material);
                Object.Destroy(_renderer.gameObject);
            }

            private void Band(float left, float right, float bottom, float top, float uLeft, float uRight,
                float vBottom, float vTop, Quaternion turn)
            {
                var lies = top <= 0f;
                var first = _corners.Count;
                Corner(left, bottom, uLeft, vBottom);
                Corner(left, top, uLeft, vTop);
                Corner(right, top, uRight, vTop);
                Corner(right, bottom, uRight, vBottom);
                _triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });

                void Corner(float x, float y, float u, float v)
                {
                    var side = IsoView.Right * (x / PixelsPerUnit);
                    var along = y / PixelsPerUnit / IsoView.Squash;
                    var point = lies || y < 0f
                        ? side + IsoView.PlaneAway.ToWorld(0f) * along
                        : side + Vector3.up * along;
                    _corners.Add(turn * (point + Vector3.up * GroundLift));
                    _uvs.Add(new Vector2(u, v));
                }
            }
        }
    }
}
