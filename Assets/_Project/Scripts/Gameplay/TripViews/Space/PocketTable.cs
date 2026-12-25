using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Pockets and Belly of the belt's shape file: mouths of the side rooms and the hollow inside The Keel.</summary>
    public sealed class PocketTable
    {
        private const string PassageId = "NG-4";
        private const string OxygenNote = "Oxygen Cache";
        private const string EelNote = "Arc Eel";

        // Thin plates, so their edges never close the mouths of the hull.
        private const float PlateThickness = 0.05f;

        private readonly Dictionary<string, PocketMouth> _mouths = new();

        public PocketTable(string json)
        {
            var root = JObject.Parse(json);
            foreach (var pocket in root["Pockets"] ?? throw new InvalidOperationException("Map file: 'Pockets' is missing."))
            {
                var id = (string)pocket["PocketID"];
                var number = 0;
                foreach (var mouth in pocket["Mouths"])
                {
                    number++;
                    // The marks of a scene count further mouths of a room from 2.
                    _mouths[number == 1 ? id : $"{id}:{number}"] = new PocketMouth(
                        id, Point(mouth["Center"]), Point(mouth["Direction"]).normalized, (float)mouth["Width"], (string)pocket["Reward"]);
                }
            }

            var belly = root["Belly"];
            var corners = new List<Vector2>();
            foreach (var corner in belly["Interior"])
            {
                corners.Add(Point(corner));
            }

            Hollow = new MapOutline(corners);
            var hull = belly["Hull"];
            RoofHeight = (float)hull["Height"];
            KeelFloor = MapSolid.Box(VisualIds.KeelFloor, VisualIds.KeelFloor, Point(hull["Center"]), Point(hull["Size"]), (float)hull["RotationDeg"], PlateThickness);
            KeelRoof = MapSolid.Box(VisualIds.KeelRoof, VisualIds.KeelRoof, KeelFloor.Center, KeelFloor.Size, KeelFloor.RotationDegrees, PlateThickness);
        }

        public MapOutline Hollow { get; }

        /// <summary>Plates as large as the hull, resting on the ground; the walls of the hull hide what lies beside the hollow.</summary>
        public MapSolid KeelFloor { get; }

        public MapSolid KeelRoof { get; }

        public float RoofHeight { get; }

        /// <param name="markId">Of a pocket's mark in the scene; every mouth has one.</param>
        public bool TryGetMouth(string markId, out PocketMouth mouth)
        {
            return _mouths.TryGetValue(markId, out mouth);
        }

        /// <summary>The lamps at a mouth tell what lies inside.</summary>
        public static Color LampColor(in PocketMouth mouth, AmbientSettings settings)
        {
            return mouth.PocketId == PassageId ? settings.MouthPassage
                : mouth.Reward.Contains(OxygenNote) ? settings.MouthOxygen
                : mouth.Reward.Contains(EelNote) ? settings.MouthEel
                : settings.MouthPlain;
        }

        private static Vector2 Point(JToken pair)
        {
            return new Vector2((float)pair[0], (float)pair[1]);
        }
    }
}
