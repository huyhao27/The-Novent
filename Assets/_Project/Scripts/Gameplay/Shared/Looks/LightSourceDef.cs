using System;
using Novent.Gameplay.Shared.Content;
using UnityEngine;

namespace Novent.Gameplay.Shared.Looks
{
    /// <summary>A row of LightSource.csv: one lamp.</summary>
    public sealed class LightSourceDef
    {
        private const string MainNote = "Nguồn chính";

        public LightSourceDef(ITableRow row, LightFlickerDef flicker)
        {
            Id = row.Id;
            Seed = StableHash.Seed(Id);
            Position = new Vector2(row.Float("X"), row.Float("Z"));
            Height = row.Float("Height");
            Radius = row.Float("Radius");
            Color = HexColor.Parse(row.Text("Color"), Color.white);
            Strength = row.Float("Strength");
            ShadowStrength = row.Float("ShadowStrength");
            Desaturate = row.Float("Desaturate");
            Flicker = flicker;
            Follow = row.Text("Follow", null);
            LayerId = row.Text("Layer", null);
            IsMain = ShadowStrength > 0f || row.Text("Note").StartsWith(MainNote, StringComparison.Ordinal);
        }

        public string Id { get; }

        /// <summary>Keeps two lamps of one kind from flickering as one.</summary>
        public int Seed { get; }

        public Vector2 Position { get; }

        public float Height { get; }

        public float Radius { get; }

        public Color Color { get; }

        /// <summary>1 lights a white floor fully; more glares.</summary>
        public float Strength { get; }

        public float ShadowStrength { get; }

        public float Desaturate { get; }

        public LightFlickerDef Flicker { get; }

        /// <summary>The boss part this lamp belongs to; null = none.</summary>
        public string Follow { get; }

        /// <summary>The background layer it is painted on; null = the play plane.</summary>
        public string LayerId { get; }

        /// <summary>The lamp the place is lit by: it never goes out fully.</summary>
        public bool IsMain { get; }
    }
}
