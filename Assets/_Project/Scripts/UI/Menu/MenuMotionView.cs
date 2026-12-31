using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Menu
{
    internal sealed class MenuMotionView
    {
        private readonly struct Piece
        {
            public readonly Rect Source;
            public readonly Vector2 Position;

            public Piece(int x, int y, int width, int height, float left, float top)
            {
                Source = new Rect(x, y, width, height);
                Position = new Vector2(left, top);
            }
        }

        private static readonly Piece[][] s_driftlife =
        {
            new Piece[] { new(762, 248, 112, 87, 1308.5f, 463), new(2, 248, 127, 122, 1360.5f, 441), new(752, 2, 118, 131, 1345.5f, 460) },
            new Piece[] { new(415, 248, 131, 112, 1186, 553.5f), new(256, 248, 157, 116, 1250.5f, 549.5f), new(601, 2, 149, 134, 1218, 562.5f) },
            new Piece[] { new(876, 248, 111, 83, 1312.5f, 662.5f), new(131, 248, 123, 118, 1363, 640.5f), new(872, 2, 117, 123, 1348, 659.5f) },
            new Piece[] { new(342, 372, 72, 62, 1216.5f, 574.8f), new(256, 372, 84, 64, 1248.8f, 572.8f), new(2, 372, 80, 73, 1232.5f, 579.2f) }
        };
        private static readonly Vector2[] s_pivots = { new(1363, 496), new(1250, 599), new(1366, 693) };
        private static readonly Piece[] s_lights =
        {
            new(2, 2, 480, 244, 1210, 790), new(84, 372, 88, 68, 1038, 568), new(174, 372, 80, 68, 1856, 736),
            new(416, 372, 84, 40, 996, 750), new(502, 372, 36, 36, 1056, 608), new(540, 372, 64, 32, 1786, 774),
            new(548, 248, 212, 104, 1016, 690)
        };
        private readonly MenuMotion _motion = new(System.Environment.TickCount);
        private readonly RawImage _core;
        private readonly RectTransform[] _creatures = new RectTransform[5];
        private readonly RectTransform[,] _wings = new RectTransform[5, 2];
        private readonly RawImage[] _lights = new RawImage[s_lights.Length];
        private readonly MenuGlowGraphic _glow;

        public MenuMotionView(RectTransform parent, Sprite sheet)
        {
            if (sheet != null)
            {
                _core = DrawPiece(parent, sheet, new Piece(484, 2, 115, 135, 1082, 328), 4, 1);
                AddCreature(parent, sheet, 0, s_driftlife[3], s_pivots[1], 1, 0.4f);
                AddCreature(parent, sheet, 1, s_driftlife[3], s_pivots[1], -0.75f, 0.4f);
                for (var i = 0; i < s_pivots.Length; i++)
                {
                    AddCreature(parent, sheet, i + 2, s_driftlife[i], s_pivots[i], 1, 0.88f);
                }
            }
            var glass = MenuCanvas.Rect(parent, "Glass and energy", 0, 0, MenuCanvas.Width, MenuCanvas.Height)
                .gameObject.AddComponent<MenuGlowGraphic>();
            glass.Bind(_motion, false);
            if (sheet != null)
            {
                for (var i = 0; i < s_lights.Length; i++)
                {
                    _lights[i] = DrawPiece(parent, sheet, s_lights[i], 0.5f, 0);
                }
            }
            _glow = MenuCanvas.Rect(parent, "Electric sparks", 0, 0, MenuCanvas.Width, MenuCanvas.Height)
                .gameObject.AddComponent<MenuGlowGraphic>();
            _glow.Bind(_motion, true);
            Glass = glass;
            Draw(0, true, true);
        }

        private MenuGlowGraphic Glass { get; }

        public void Draw(float delta, bool isReduced, bool isVisible)
        {
            if (!isVisible || (_motion.IsStill && isReduced && delta > 0))
            {
                return;
            }
            _motion.Step(delta, isReduced);
            if (_core != null)
            {
                _core.color = new Color(1, 1, 1, _motion.CoreAlpha);
                DrawCreature(0, new Vector2(1398, 588), _motion.Drift(0, true));
                DrawCreature(1, new Vector2(1234, 474), _motion.Drift(1, true));
                for (var i = 0; i < s_pivots.Length; i++)
                {
                    DrawCreature(i + 2, s_pivots[i], _motion.Drift(i, false));
                }
                for (var i = 0; i < _lights.Length; i++)
                {
                    _lights[i].color = new Color(1, 1, 1, _motion.LightAlpha(i));
                }
            }
            Glass.SetVerticesDirty();
            _glow.SetVerticesDirty();
        }

        private void DrawCreature(int index, Vector2 position, (Vector2 Offset, float Angle) pose)
        {
            position += pose.Offset;
            _creatures[index].anchoredPosition = new Vector2(position.x, -position.y);
            _wings[index, 0].localRotation = Quaternion.Euler(0, 0, -pose.Angle * Mathf.Rad2Deg);
            _wings[index, 1].localRotation = Quaternion.Euler(0, 0, pose.Angle * Mathf.Rad2Deg);
        }

        private void AddCreature(Transform parent, Sprite sheet, int index, Piece[] pieces, Vector2 pivot, float scale, float alpha)
        {
            var creature = MenuCanvas.Rect(parent, "Driftlife", 0, 0, 0, 0);
            creature.localScale = new Vector3(scale, Mathf.Abs(scale), 1);
            _creatures[index] = creature;
            for (var i = 0; i < pieces.Length; i++)
            {
                var hinge = MenuCanvas.Rect(creature, i == 2 ? "Body" : "Wing", 0, 0, 0, 0);
                var piece = pieces[i];
                var relative = piece.Position - pivot;
                var image = DrawPiece(hinge, sheet, piece, 0.5f, alpha);
                image.rectTransform.anchoredPosition = new Vector2(relative.x, -relative.y);
                if (i < 2)
                {
                    _wings[index, i] = hinge;
                }
            }
        }

        private static RawImage DrawPiece(Transform parent, Sprite sheet, Piece piece, float scale, float alpha)
        {
            var source = piece.Source;
            var rect = MenuCanvas.Rect(parent, "Motion artwork", piece.Position.x, piece.Position.y,
                source.width * scale, source.height * scale);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            var textureRect = sheet.textureRect;
            var width = sheet.texture.width;
            var height = sheet.texture.height;
            image.texture = sheet.texture;
            image.uvRect = new Rect((textureRect.x + textureRect.width * source.x / 1024) / width,
                (textureRect.y + textureRect.height * (1 - source.yMax / 447)) / height,
                textureRect.width * source.width / (1024 * width), textureRect.height * source.height / (447 * height));
            image.color = new Color(1, 1, 1, alpha);
            return image;
        }
    }
}
