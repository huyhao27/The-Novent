using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Looks;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>SpaceMood.csv: the further from Ember, the darker, the emptier and the dustier.</summary>
    public sealed class SpaceMoodTable
    {
        private const float Percent = 0.01f;

        private readonly (float Distance, SpaceMood Mood)[] _rows;

        public SpaceMoodTable(IReadOnlyList<ITableRow> rows)
        {
            if (rows.Count == 0)
            {
                throw new InvalidOperationException("Table 'SpaceMood' has no rows.");
            }

            _rows = new (float, SpaceMood)[rows.Count];
            for (var i = 0; i < rows.Count; i++)
            {
                _rows[i] = (rows[i].Float("Distance"), Read(rows[i]));
            }

            Array.Sort(_rows, (a, b) => a.Distance.CompareTo(b.Distance));
        }

        /// <param name="distance">From Ember's airlock, u.</param>
        public SpaceMood At(float distance)
        {
            var next = 0;
            while (next < _rows.Length && _rows[next].Distance < distance)
            {
                next++;
            }

            if (next == 0)
            {
                return _rows[0].Mood;
            }

            if (next == _rows.Length)
            {
                return _rows[next - 1].Mood;
            }

            var share = Mathf.InverseLerp(_rows[next - 1].Distance, _rows[next].Distance, distance);
            return SpaceMood.Lerp(_rows[next - 1].Mood, _rows[next].Mood, share);
        }

        private static SpaceMood Read(ITableRow row)
        {
            return new SpaceMood
            {
                SkyTop = HexColor.Parse(row.Text("SkyTop"), Color.black),
                SkyBottom = HexColor.Parse(row.Text("SkyBottom"), Color.black),
                Stars = row.Float("StarPercent") * Percent,
                NebulaColor = HexColor.Parse(row.Text("NebulaColor"), Color.black),
                Nebula = row.Float("NebulaPercent") * Percent,
                DustColor = HexColor.Parse(row.Text("DustColor"), Color.white),
                DustBack = row.Float("DustBackPercent") * Percent,
                DustMid = row.Float("DustMidPercent") * Percent,
                DustFront = row.Float("DustFrontPercent") * Percent,
                Vignette = row.Float("VignettePercent") * Percent,
                NightFactor = row.Float("NightFactor", 1f),
                FogL2 = row.Float("FogL2Percent") * Percent,
                FogL3 = row.Float("FogL3Percent") * Percent,
                FogL4 = row.Float("FogL4Percent") * Percent,
                SceneryDark = row.Float("SceneryDarkPercent") * Percent,
                DepthDark = row.Float("DepthDarkPercent") * Percent
            };
        }
    }
}
