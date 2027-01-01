using UnityEngine;

namespace Novent.UI.Story
{
    /// <summary>
    /// The wordless scene after the braking room is repaired (web 164, ui/man/neo.mjs): what moves when, on a
    /// sheet of SheetWidth x SheetHeight px, y down. The numbers are in BrakeSceneData.
    /// </summary>
    public static partial class BrakeScene
    {
        /// <summary>How the value comes to a key.</summary>
        public enum Ease
        {
            Linear,
            Out,
            Smooth,
            In
        }

        public enum Kind
        {
            Tiled,
            Picture,
            Prop,
            Lamp,
            Glow,
            WindowShade,
            RoomShade,
            Bubble
        }

        public readonly struct Key
        {
            public Key(float second, float value, Ease ease = Ease.Linear)
            {
                Second = second;
                Value = value;
                Ease = ease;
            }

            public float Second { get; }

            public float Value { get; }

            public Ease Ease { get; }
        }

        public sealed class Track
        {
            private readonly Key[] _keys;

            public Track(params Key[] keys)
            {
                _keys = keys;
            }

            public float At(float second)
            {
                for (var i = 1; i < _keys.Length; i++)
                {
                    var from = _keys[i - 1];
                    var to = _keys[i];
                    if (second < to.Second)
                    {
                        return second > from.Second
                            ? from.Value + (to.Value - from.Value) * Apply(to.Ease, (second - from.Second) / (to.Second - from.Second))
                            : from.Value;
                    }
                }
                return _keys[_keys.Length - 1].Value;
            }

            private static float Apply(Ease ease, float u)
            {
                return ease == Ease.Out ? 1f - (1f - u) * (1f - u)
                    : ease == Ease.Smooth ? u * u * (3f - 2f * u)
                    : ease == Ease.In ? u * u : u;
            }
        }

        /// <summary>A place on the sheet of props, px.</summary>
        public readonly struct Cell
        {
            public Cell(float x, float y, float width, float height)
            {
                Area = new Rect(x, y, width, height);
            }

            public Rect Area { get; }
        }

        public sealed class Layer
        {
            public Layer(Kind kind)
            {
                Kind = kind;
            }

            public Kind Kind { get; }

            public string Art;
            public int Width;
            public int Height;
            public float Step;
            public bool IsMirrored;
            public Track X;
            public Track Y;
            public Track Scale;
            public Track Alpha;
            public Cell Cell;
            public Cell LitCell;
            public float LitFrom;
            public float Bob;
            public float BobSeconds;
            public float Inner;
            public float Outer;
            public int Color;
            /// <summary>Of the dock lamp's brightness, for a glow that follows it; 0 = its own Alpha.</summary>
            public float Share;
        }

        /// <summary>The part of the sheet on screen: the width stays, a flatter screen cuts top and bottom.</summary>
        public static Rect View(float second, float aspect)
        {
            var width = 1920f / Zoom.At(second);
            var height = width * aspect;
            var since = second - ShakeFrom;
            var shake = since >= 0f && since < ShakeSeconds ? ShakePixels * Mathf.Pow(1f - since / ShakeSeconds, 2f) : 0f;
            var x = Keep(LookX.At(second) + shake * Mathf.Sin(since / ShakeBeat * Mathf.PI), width, SheetWidth);
            var y = Keep(LookY.At(second) + shake * 0.7f * Mathf.Cos(since / ShakeBeat * Mathf.PI * 1.3f), height, SheetHeight);
            return new Rect(x - width * 0.5f, y - height * 0.5f, width, height);
        }

        private static float Keep(float middle, float size, float sheet)
        {
            return Mathf.Min(Mathf.Max(middle, size * 0.5f), sheet - size * 0.5f);
        }
    }
}
