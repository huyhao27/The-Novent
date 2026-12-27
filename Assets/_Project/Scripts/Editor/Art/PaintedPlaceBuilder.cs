using System;
using System.Collections.Generic;
using System.IO;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Stage;
using UnityEditor;
using UnityEngine;

namespace Novent.Editor.Art
{
    /// <summary>Turns every paintings.json of the asset repository into a PaintedPlace the game loads by name.</summary>
    public static class PaintedPlaceBuilder
    {
        private const string Table = "paintings.json";
        private const string Output = "Assets/_Project/Resources/Painted/";
        // How the painter calls the picture of a broken monitor.
        private const string ScreenName = "Màn ";
        private const string NoiseName = "nhiễu";

        private const string ShaderName = "Novent/Painting";

        [MenuItem("Novent/Art/Rebuild Painted Places")]
        public static void Rebuild()
        {
            Directory.CreateDirectory(Output);
            AssetDatabase.Refresh();
            var count = 0;
            foreach (var table in Directory.GetFiles(PaintedPlaceImporter.Root, Table, SearchOption.AllDirectories))
            {
                Build(Path.GetFileName(Path.GetDirectoryName(table)), JsonUtility.FromJson<PlaceData>(File.ReadAllText(table)));
                count++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Painted places: {count} rebuilt.");
        }

        private static void Build(string id, PlaceData data)
        {
            var path = $"{Output}{id}.asset";
            var place = AssetDatabase.LoadAssetAtPath<PaintedPlace>(path);
            if (place == null)
            {
                place = ScriptableObject.CreateInstance<PaintedPlace>();
                AssetDatabase.CreateAsset(place, path);
            }

            place.Shader = Shader.Find(ShaderName);
            place.Center = Point(data.center, 0);
            place.Replaces = data.replaces;
            place.Outlines = Array.ConvertAll(data.outlines, outline => new PaintedOutline { Corners = Points(outline.corners) });
            place.Pieces = Array.ConvertAll(data.pieces, piece => Convert(id, piece));
            EditorUtility.SetDirty(place);
        }

        private static PaintedPiece Convert(string id, PieceData data)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(PaintedPlaceImporter.Root + data.file);
            if (texture == null)
            {
                Debug.LogError($"{id}: picture {data.file} is missing.");
            }

            return new PaintedPiece
            {
                Key = PaintedLamps.KeyOf(data.name),
                Texture = texture,
                Layer = Parse<PaintedLayer>(data.layer),
                Corner = IsoView.ToScreen(Point(data.at, 0)) + new Vector2(data.corner[0], -data.corner[1]),
                Size = Point(data.size, 0),
                Foot = Points(data.foot),
                Height = data.height,
                IsWall = data.isWall,
                Show = Parse<PaintedShow>(data.show),
                SharedWith = data.sharedWith,
                DoorId = data.door,
                Item = data.item,
                Frame = data.frame,
                FrameCount = data.frames,
                FrameSeconds = data.frameSeconds,
                BlinkSeconds = data.blinkSeconds,
                IsTornScreen = data.blinkSeconds > 0f && data.name.StartsWith(ScreenName, StringComparison.Ordinal) && data.name.Contains(NoiseName)
            };
        }

        private static T Parse<T>(string value) where T : struct
        {
            return (T)Enum.Parse(typeof(T), value);
        }

        private static Vector2 Point(IReadOnlyList<float> numbers, int index)
        {
            return new Vector2(numbers[index * 2], numbers[index * 2 + 1]);
        }

        private static Vector2[] Points(float[] numbers)
        {
            var points = new Vector2[numbers.Length / 2];
            for (var i = 0; i < points.Length; i++)
            {
                points[i] = Point(numbers, i);
            }

            return points;
        }

        // Names as in the file.
        [Serializable]
        private sealed class PlaceData
        {
            public float[] center;
            public OutlineData[] outlines;
            public string[] replaces;
            public PieceData[] pieces;
        }

        [Serializable]
        private sealed class OutlineData
        {
            public float[] corners;
        }

        [Serializable]
        private sealed class PieceData
        {
            public string name;
            public string file;
            public string layer;
            public float[] at;
            public float[] corner;
            public float[] size;
            public int item;
            public float[] foot;
            public float height;
            public bool isWall;
            public string show;
            public string sharedWith;
            public string door;
            public int frame;
            public int frames;
            public float frameSeconds;
            public float blinkSeconds;
        }
    }
}
