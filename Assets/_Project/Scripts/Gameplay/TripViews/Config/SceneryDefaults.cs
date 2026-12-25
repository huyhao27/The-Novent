using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Where the pack's one-of-a-kind pictures belong. The ids of solids come from Content/Maps.</summary>
    public static class SceneryDefaults
    {
        private const float HullBehind = 14f;
        private const float LampBehind = HullBehind - 1f;
        private const float ShatterlineX = 484f;
        private const float ShatterlineFrom = -42f;
        private const float ShatterlineTo = 144f;
        private const float ShatterlineStep = 12f;

        public static SceneryPiece[] Create()
        {
            var pieces = new List<SceneryPiece>
            {
                Hull("ENV-12", "A", -23f, 30.5f, null),
                Post("ENV-15", "A", 11f, 41.5f, "EMBER-001"),
                Post("ENV-15", "B", 11f, 30.5f, "EMBER-002"),
                Post("ENV-13", "WallN", 0.4f, 38.35f, "EMBER-005"),
                Post("ENV-13", "WallS", 0.4f, 33.65f, "EMBER-006"),
                Hull("ENV-18", "V1", 82f, 70.5f, "CINDER-001"),
                Hull("ENV-18", "V2", 100f, 68.75f, "CINDER-002"),
                Hull("ENV-18", "V3", 118f, 71f, "CINDER-003"),
                Hull("ENV-18", "V4", 100f, 60.5f, "CINDER-004", -0.5f),
                Hull("ENV-18", "V5", 91.5f, 64.2f, "CINDER-005", -1f),
                Hull("ENV-18", "V6", 108.5f, 64.2f, "CINDER-006", -1f),
                Post("ENV-19", "A", 100f, 56f, null),
                Lamp("ENV-20/Beacon", 100f, 68f, 2.5f),
                Lamp("ENV-20/Wall", 87.6f, 66.2f, 2.4f),
                Lamp("ENV-20/Wall", 113.4f, 70.4f, 2.4f),
                Lamp("ENV-20/Wall", 95f, 58.6f, 1.6f)
            };
            var isOdd = false;
            for (var z = ShatterlineFrom; z <= ShatterlineTo; z += ShatterlineStep)
            {
                pieces.Add(Hull("ENV-33", isOdd ? "B" : "A", ShatterlineX, z, null));
                isOdd = !isOdd;
            }
            foreach (var room in s_roomArt)
            {
                pieces.Add(new SceneryPiece { SceneId = SceneIds.Cinder, ArtId = room });
            }
            pieces.Add(new SceneryPiece
            {
                SceneId = SceneIds.Cinder, ArtId = VisualIds.BossPartPrefix + "Core", Position = new Vector2(48f, 6f), SolidId = "CINDER:CORE"
            });
            return pieces.ToArray();
        }

        // Room pictures carry their own place on the map. C1 and C2 have none in the pack yet.
        private static readonly string[] s_roomArt =
        {
            "C3_Floor", "C3_LogStand",
            "C5_Floor", "C5_Rock_1", "C5_Rock_2", "C5_Rock_3", "C5_PowerPost",
            "C6_Floor", "C6_MachineDesk",
            "C7_Floor", "C7_HelmDesk", "C7_Stand_M3", "C7_Chair_1", "C7_Chair_2", "C7_Slot_V1"
        };

        private static SceneryPiece Hull(string id, string state, float x, float z, string solidId, float nearer = 0f)
        {
            return new SceneryPiece
            {
                SceneId = SceneIds.Belt, ArtId = id, State = state, Position = new Vector2(x, z),
                PushBack = HullBehind + nearer, SolidId = solidId
            };
        }

        private static SceneryPiece Post(string id, string state, float x, float z, string solidId)
        {
            return new SceneryPiece
            {
                SceneId = SceneIds.Belt, ArtId = id, State = state, Position = new Vector2(x, z), SolidId = solidId
            };
        }

        private static SceneryPiece Lamp(string id, float x, float z, float height)
        {
            return new SceneryPiece
            {
                SceneId = SceneIds.Belt, ArtId = id, State = "on", Position = new Vector2(x, z),
                Height = height, PushBack = LampBehind - 1f, IsLamp = true
            };
        }
    }
}
