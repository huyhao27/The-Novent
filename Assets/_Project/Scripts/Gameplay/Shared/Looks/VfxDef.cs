using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;
using UnityEngine;

namespace Novent.Gameplay.Shared.Looks
{
    /// <summary>A row of VfxProfile.csv: one layer of one effect.</summary>
    public sealed class VfxDef
    {
        public const int RampSteps = 8;

        private readonly IReadOnlyList<string> _results;

        public VfxDef(ITableRow row) : this(row, null)
        {
        }

        internal VfxDef(ITableRow row, string[] ramp)
        {
            Id = row.Id;
            Event = row.Text("Event");
            SourceId = row.Text("SourceID", null);
            _results = row.List("Result");
            ShapeName = row.Text("Shape");
            Shape = Enum.TryParse<VfxShape>(ShapeName, out var shape) ? shape : VfxShape.Unknown;
            Anchor = Enum.TryParse<VfxAnchor>(row.Text("Anchor"), out var anchor) ? anchor : VfxAnchor.Target;
            Count = row.Int("Count", 1);
            Delay = row.Float("DelaySeconds");
            Life = Mathf.Max(0.01f, row.Float("LifeSeconds", 1f));
            Speed = row.Float("Speed");
            Drag = row.Float("Drag");
            Direction = row.Float("DirectionDeg") * Mathf.Deg2Rad;
            Spread = row.Float("SpreadDeg") * Mathf.Deg2Rad;
            Spin = row.Float("SpinDegPerSec") * Mathf.Deg2Rad;
            Size = row.Float("Size");
            SizeEnd = row.Float("SizeEnd", Size);
            Ramp = HexColor.Ramp(ramp ?? row.List("ColorRamp"), RampSteps);
            IsPlainBlend = row.Text("Blend", "Normal") == "Normal";
            IsAdded = row.Text("Blend") == "Add";
            LightRadius = row.Float("LightRadius");
            IsUnder = row.Text("Layer") == "Under";
        }

        internal VfxDef(string id, string eventId, VfxShape shape, int count, float life, float speed,
            float drag, float spread, float size, float sizeEnd, float light, params string[] colors)
        {
            Id = id;
            Event = eventId;
            _results = Array.Empty<string>();
            Shape = shape;
            ShapeName = shape.ToString();
            Anchor = VfxAnchor.Target;
            Count = count;
            Life = life;
            Speed = speed;
            Drag = drag;
            Direction = shape is VfxShape.Spark or VfxShape.Plate or VfxShape.Puff ? Mathf.PI : 0f;
            Spread = spread * Mathf.Deg2Rad;
            Size = size;
            SizeEnd = sizeEnd;
            LightRadius = light;
            Ramp = HexColor.Ramp(colors, RampSteps);
            IsPlainBlend = true;
        }

        public string Id { get; }

        /// <summary>What happened, "gear:shot".</summary>
        public string Event { get; }

        /// <summary>Tool or creature it belongs to; null = any.</summary>
        public string SourceId { get; }

        public string ShapeName { get; }

        public VfxShape Shape { get; }

        public VfxAnchor Anchor { get; }

        /// <summary>Bits per event, or per second while an effect lasts.</summary>
        public int Count { get; }

        public float Delay { get; }

        public float Life { get; }

        /// <summary>u/s.</summary>
        public float Speed { get; }

        public float Drag { get; }

        /// <summary>Turn away from source-to-goal, radians on the plane.</summary>
        public float Direction { get; }

        public float Spread { get; }

        public float Spin { get; }

        public float Size { get; }

        public float SizeEnd { get; }

        /// <summary>Colour from birth to end in RampSteps steps.</summary>
        public Color[] Ramp { get; }

        public bool IsPlainBlend { get; }

        /// <summary>Drawn as light: without the ink outline of the other shapes.</summary>
        public bool IsAdded { get; }

        public float LightRadius { get; }

        /// <summary>Below people and animals instead of above.</summary>
        public bool IsUnder { get; }

        public bool Matches(string source, string result)
        {
            if (SourceId != null && SourceId != source)
            {
                return false;
            }

            for (var i = 0; i < _results.Count; i++)
            {
                if (_results[i] == result)
                {
                    return true;
                }
            }

            return _results.Count == 0;
        }
    }
}
