using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>How space looks at one distance from Ember. Shares are 0–1.</summary>
    public struct SpaceMood
    {
        public Color SkyTop;
        public Color SkyBottom;
        public float Stars;
        public Color NebulaColor;
        public float Nebula;
        public Color DustColor;
        public float DustBack;
        public float DustMid;
        public float DustFront;
        public float Vignette;

        /// <summary>How bright the background stays at night.</summary>
        public float NightFactor;

        /// <summary>Haze in the sky's colour over each background layer.</summary>
        public float FogL2;
        public float FogL3;
        public float FogL4;

        /// <summary>Darkness over solids.</summary>
        public float SceneryDark;

        /// <summary>Darkness over the background, once behind L3 and once behind L2.</summary>
        public float DepthDark;

        public static SpaceMood Lerp(in SpaceMood a, in SpaceMood b, float share)
        {
            return new SpaceMood
            {
                SkyTop = Color.Lerp(a.SkyTop, b.SkyTop, share),
                SkyBottom = Color.Lerp(a.SkyBottom, b.SkyBottom, share),
                Stars = Mathf.Lerp(a.Stars, b.Stars, share),
                NebulaColor = Color.Lerp(a.NebulaColor, b.NebulaColor, share),
                Nebula = Mathf.Lerp(a.Nebula, b.Nebula, share),
                DustColor = Color.Lerp(a.DustColor, b.DustColor, share),
                DustBack = Mathf.Lerp(a.DustBack, b.DustBack, share),
                DustMid = Mathf.Lerp(a.DustMid, b.DustMid, share),
                DustFront = Mathf.Lerp(a.DustFront, b.DustFront, share),
                Vignette = Mathf.Lerp(a.Vignette, b.Vignette, share),
                NightFactor = Mathf.Lerp(a.NightFactor, b.NightFactor, share),
                FogL2 = Mathf.Lerp(a.FogL2, b.FogL2, share),
                FogL3 = Mathf.Lerp(a.FogL3, b.FogL3, share),
                FogL4 = Mathf.Lerp(a.FogL4, b.FogL4, share),
                SceneryDark = Mathf.Lerp(a.SceneryDark, b.SceneryDark, share),
                DepthDark = Mathf.Lerp(a.DepthDark, b.DepthDark, share)
            };
        }
    }
}
