using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using Novent.Gameplay.StationViews;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Novent.Tests.Gameplay.StationViews
{
    /// <summary>Doors in place over the real paintings. Only calls what the views had before U-112b.</summary>
    public sealed class StationPaintingsTests
    {
        private const string Hub = "HUB-repaired";
        private const string Workshop = "KH05-repaired";

        private GameObject _root;
        private StationCanvas _canvas;
        private StationRoomViews _rooms;
        private StationDoors _doors;
        private Vector2 _door;
        private Vector2 _away;

        [SetUp]
        public void SetUp()
        {
            var plan = new StationPlan(new StationLayoutSettings());
            var settings = new StationViewsSettings();
            var factory = new Factory();
            _root = new GameObject("Station Paintings Test");
            _doors = new StationDoors(plan, StationRig.Content);
            _door = _doors.PositionOf(GameIds.RoomWorkshop);
            _away = _door + (plan.Space(StationLayoutSettings.Hub).Plan.Center - _door).normalized * 3f;
            _canvas = new StationCanvas(_root.transform, Shader.Find("Novent/Shape Decal"), StationRig.Content);
            _rooms = new StationRoomViews(plan, new StationBlocks(factory, factory, settings), factory, settings,
                _root.transform, _doors);
            _rooms.Step(null, _away, 0f, false);
            _rooms.Refresh(new FakeRooms(), new FakeMilestones());
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void Paintings_WithDoorsInPlace_StayOn()
        {
            Assert.That(StationRig.Content.Number("StationMovement", "c1", "DoorInPlace"), Is.EqualTo(1f));

            Walk(_away, 0f);

            Assert.That(AlphaOf(Hub), Is.EqualTo(1f));
            Assert.That(AlphaOf(Workshop), Is.Zero);
        }

        [Test]
        public void Paintings_NearADoor_ShowBothRooms()
        {
            Walk(_away, 0f);
            Walk(_door, 1f);

            Assert.That(AlphaOf(Hub), Is.EqualTo(1f));
            Assert.That(AlphaOf(Workshop), Is.EqualTo(1f));
        }

        [Test]
        public void Paintings_TurningBackHalfway_ReverseFromWhereTheyAre()
        {
            var seconds = StationRig.Content.Number("StationMovement", "c1", "DoorFadeSeconds");
            Walk(_away, 0f);
            Walk(_door, seconds);
            Walk(_away, seconds / 2f);
            Assert.That(AlphaOf(Workshop), Is.EqualTo(0.5f).Within(0.001f));

            Walk(_door, seconds / 4f);

            Assert.That(AlphaOf(Workshop), Is.EqualTo(0.75f).Within(0.001f));
        }

        private void Walk(Vector2 position, float seconds)
        {
            _rooms.Step(null, position, seconds, false);
            _rooms.Draw(_canvas, new ViewWindow(position, new Vector2(10f, 6f), 1f), 0f, 0f);
        }

        /// <summary>The strongest floor of a painting; 0 when it is not drawn.</summary>
        private float AlphaOf(string place)
        {
            var alpha = 0f;
            var block = new MaterialPropertyBlock();
            foreach (Transform child in _root.transform)
            {
                if (child.name != place || !child.gameObject.activeSelf)
                {
                    continue;
                }

                var painted = Resources.Load<PaintedPlace>("Painted/" + place);
                for (var i = 0; i < painted.Pieces.Length; i++)
                {
                    var renderer = child.GetChild(i).GetComponent<MeshRenderer>();
                    if (painted.Pieces[i].Layer == PaintedLayer.Floor && renderer.enabled)
                    {
                        renderer.GetPropertyBlock(block);
                        alpha = Mathf.Max(alpha, block.GetColor("_Color").a);
                    }
                }
            }

            return alpha;
        }

        private sealed class Factory : IVisualFactory, IVisualCatalog, IShapeDecal
        {
            public bool TryGet(string id, string state, out VisualEntry entry)
            {
                entry = null;
                return false;
            }

            public GameObject CreateSolids(IReadOnlyList<MapSolid> solids, Transform parent) => Solid(parent);

            public GameObject CreateSolid(MapSolid solid, Transform parent) => Solid(parent);

            public ISpriteView CreateSprite(Transform parent) => null;

            public ISheetView CreateSheet(Transform parent) => null;

            public IShapeDecal CreateDecal(Transform parent) => this;

            public ICharacterVisual CreateCharacter(Transform parent, string characterId, Color accent) => null;

            public void ShowDisc(Vector2 center, float radius, Color color)
            {
            }

            public void ShowRing(Vector2 center, float radius, float width, Color color)
            {
            }

            public void ShowStrip(Vector2 from, Vector2 to, float width, Color color)
            {
            }

            public void ShowCone(Vector2 origin, Vector2 direction, float radius, float angleDegrees, Color color)
            {
            }

            public void Hide()
            {
            }

            public void Release()
            {
            }

            private static GameObject Solid(Transform parent)
            {
                var item = new GameObject("Solid", typeof(MeshFilter), typeof(MeshRenderer));
                item.transform.SetParent(parent, false);
                item.GetComponent<MeshFilter>().sharedMesh = new Mesh();
                return item;
            }
        }
    }
}
