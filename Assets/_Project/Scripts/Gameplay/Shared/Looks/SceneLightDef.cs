using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;
using UnityEngine;

namespace Novent.Gameplay.Shared.Looks
{
    /// <summary>A row of SceneLight.csv: how one place is lit, with the lamps standing in it.</summary>
    public sealed class SceneLightDef
    {
        public SceneLightDef(ITableRow row, IReadOnlyList<LightSourceDef> sources)
        {
            Id = row.Id;
            Ambient = row.Float("Ambient", 1f);
            AmbientColor = HexColor.Parse(row.Text("AmbientColor"), Color.white);
            OutsideAmbient = row.Float("OutsideAmbient", Ambient);
            CornerDark = row.Float("CornerDark");
            HasSun = row.Has("SunDirDeg");
            var sun = row.Float("SunDirDeg") * Mathf.Deg2Rad;
            SunDirection = new Vector2(Mathf.Cos(sun), Mathf.Sin(sun));
            SunShadow = row.Float("SunShadow");
            SunStrength = row.Float("SunStrength");
            SunRadius = row.Float("SunRadius");
            PlayerShadow = row.Float("PlayerShadow");
            ShadowPerHeight = row.Float("ShadowPerHeight", 2.2f);
            DustBeam = row.Float("DustBeam");
            HasAnchor = row.Has("AnchorX") && row.Has("AnchorZ");
            Anchor = new Vector2(row.Float("AnchorX"), row.Float("AnchorZ"));
            Sources = sources;
        }

        public string Id { get; }

        /// <summary>Brightness without any lamp, 0–1.</summary>
        public float Ambient { get; }

        public Color AmbientColor { get; }

        /// <summary>Brightness around a room, 0–1.</summary>
        public float OutsideAmbient { get; }

        /// <summary>How much darker the foot of the walls is, 0–1.</summary>
        public float CornerDark { get; }

        public bool HasSun { get; }

        /// <summary>The way sunlight travels along the plane.</summary>
        public Vector2 SunDirection { get; }

        public float SunShadow { get; }

        public float SunStrength { get; }

        /// <summary>u from the place to where the sun has faded.</summary>
        public float SunRadius { get; }

        public float PlayerShadow { get; }

        /// <summary>u of shadow per u of height.</summary>
        public float ShadowPerHeight { get; }

        /// <summary>How clearly light shows in the dust of the air, 0–1.</summary>
        public float DustBeam { get; }

        public bool HasAnchor { get; }

        /// <summary>Middle of a zone out in the belt.</summary>
        public Vector2 Anchor { get; }

        public IReadOnlyList<LightSourceDef> Sources { get; }
    }
}
