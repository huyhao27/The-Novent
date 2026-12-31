using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Novent.Gameplay.Shared.Content;
using UnityEngine;

namespace Novent.Gameplay.Shared.Expedition
{
    /// <summary>The round door in the floor of the mooring and the lamps leading to it (GD-208).</summary>
    public sealed class DoorNumbers
    {
        private const string MapFile = "BeltAndCinder";

        public Vector2 Position { get; set; }

        public float OpenRange { get; set; }

        public float CloseRange { get; set; }

        public float OpenSeconds { get; set; }

        public float EnterRadius { get; set; }

        public float EnterHold { get; set; }

        /// <summary>Faster than this flies over the door, u/s.</summary>
        public float EnterMaxSpeed { get; set; }

        /// <summary>The door takes nobody until they have been this far from it.</summary>
        public float RearmRange { get; set; }

        public float LampSpacing { get; set; }

        /// <summary>Speed of the light running towards the door, u/s.</summary>
        public float WaveSpeed { get; set; }

        public float WaveGap { get; set; }

        public static DoorNumbers Load(IContentFiles files)
        {
            var map = JObject.Parse(files.Map(MapFile));
            float Read(string field)
            {
                return (float?)map.SelectToken($"ExtractionProfile[0].{field}")
                    ?? throw new KeyNotFoundException($"{MapFile}.json has no ExtractionProfile.{field}.");
            }

            return new DoorNumbers
            {
                Position = new Vector2(Read("DoorX"), Read("DoorZ")),
                OpenRange = Read("DoorOpenRange"),
                CloseRange = Read("DoorCloseRange"),
                OpenSeconds = Read("DoorOpenSeconds"),
                EnterRadius = Read("DoorEnterRadius"),
                EnterHold = Read("DoorEnterHold"),
                EnterMaxSpeed = Read("DoorEnterMaxSpeed"),
                RearmRange = Read("DoorRearmRange"),
                LampSpacing = Read("GuideLampSpacing"),
                WaveSpeed = Read("GuideWaveSpeed"),
                WaveGap = Read("GuideWaveGap")
            };
        }
    }
}
