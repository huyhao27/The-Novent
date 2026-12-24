using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.Expedition
{
    /// <summary>Recall beacon rules from the map file's extraction profile.</summary>
    public sealed class RecallNumbers
    {
        private const string MapFile = "BeltAndCinder";

        /// <summary>How near a beacon a recall can start, u.</summary>
        public float StartRange { get; set; }

        /// <summary>Beyond this the hold breaks, u.</summary>
        public float CancelRange { get; set; }

        public float HoldSeconds { get; set; }

        public static RecallNumbers Load(IContentFiles files)
        {
            var map = JObject.Parse(files.Map(MapFile));
            return new RecallNumbers
            {
                StartRange = Read(map, "RecallActivationRange"),
                CancelRange = Read(map, "RecallCancelRange"),
                HoldSeconds = Read(map, "RecallHoldDuration")
            };
        }

        private static float Read(JObject map, string field)
        {
            return (float?)map.SelectToken($"ExtractionProfile[0].{field}")
                ?? throw new KeyNotFoundException($"{MapFile}.json has no ExtractionProfile.{field}.");
        }
    }
}
