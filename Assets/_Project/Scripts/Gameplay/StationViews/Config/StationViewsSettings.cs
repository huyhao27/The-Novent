using System;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>Look numbers of the station gray-box. Colours are picked from the painted station.</summary>
    [Serializable]
    public sealed class StationViewsSettings
    {
        public BlockStyle[] Styles =
        {
            new(FurnitureKinds.Floor, 255, 255, 255, VisualIds.PortFloor),
            new(FurnitureKinds.Corridor, 225, 205, 225, VisualIds.PortFloor),
            new(FurnitureKinds.Wall, 255, 250, 255, VisualIds.PortWall),
            new(FurnitureKinds.CryoPod, 150, 150, 178),
            new(FurnitureKinds.CryoPodOpen, 232, 214, 190),
            new(FurnitureKinds.Locker, 168, 158, 178),
            new(FurnitureKinds.Bench, 142, 128, 156),
            new(FurnitureKinds.Workbench, 184, 160, 158),
            new(FurnitureKinds.Toolbox, 224, 124, 58),
            new(FurnitureKinds.GasBottle, 158, 164, 186),
            new(FurnitureKinds.AirlockGate, 214, 158, 84),
            new(FurnitureKinds.Shelf, 128, 120, 148),
            new(FurnitureKinds.Crate, 214, 172, 112),
            new(FurnitureKinds.Console, 92, 176, 170),
            new(FurnitureKinds.ShopCounter, 170, 146, 152),
            new(FurnitureKinds.AnchorReel, 222, 122, 72),
            new(FurnitureKinds.Bollard, 200, 192, 206),
            new(FurnitureKinds.Engine, 176, 164, 182),
            new(FurnitureKinds.FuelCell, 74, 84, 142),
            new(FurnitureKinds.Fabricator, 188, 168, 176),
            new(FurnitureKinds.CoolingUnit, 98, 172, 196),
            new(FurnitureKinds.DockGate, 116, 106, 136),
            new(FurnitureKinds.Lamp, 255, 206, 120),
            new(FurnitureKinds.Debris, 112, 102, 124)
        };

        [Tooltip("Multiplied over every block of a broken room: its lights are off.")]
        public Color BrokenLight = new(0.5f, 0.5f, 0.68f);

        [Tooltip("Glow on the floor of a working room; alpha is its strength.")]
        public Color LampGlow = new(1f, 0.74f, 0.4f, 0.16f);

        [Tooltip("Radius of that glow as a share of the room's shorter side.")]
        [Range(0f, 0.5f)] public float LampGlowShare = 0.4f;

        public Color Tape = new(0.96f, 0.56f, 0.2f, 0.9f);

        [Tooltip("Width in u of the warning tape across a broken room's door.")]
        public float TapeWidth = 0.16f;

        public Color Spark = new(1f, 0.92f, 0.6f, 0.95f);

        [Tooltip("Largest spark radius in u.")]
        public float SparkRadius = 0.22f;

        [Tooltip("Spark bursts per second.")]
        public float SparkRate = 1.6f;

        [Tooltip("Share of a burst during which the spark shows.")]
        [Range(0f, 1f)] public float SparkShare = 0.22f;

        [Tooltip("Height in u of a room sign over the floor.")]
        public float SignHeight = 3.1f;

        [Tooltip("Letter height in u of a room's name.")]
        public float SignSize = 0.42f;

        [Tooltip("Letter height in u of the state line and of people's names.")]
        public float NoteSize = 0.3f;

        [Tooltip("Gap in u between the name and the state line.")]
        public float NoteGap = 0.5f;

        public Color SignColor = new(0.93f, 0.9f, 1f);

        [Tooltip("Sign of a room the walker is not in.")]
        public Color FarSignColor = new(0.72f, 0.68f, 0.84f, 0.8f);

        public Color HintColor = new(1f, 0.72f, 0.3f);

        [Tooltip("One per RoomState: Working, Broken, Repairable, Locked.")]
        public Color[] StateColors =
        {
            new(0.62f, 0.9f, 0.72f), new(1f, 0.56f, 0.46f), new(0.6f, 0.95f, 0.66f), new(0.76f, 0.72f, 0.86f)
        };

        [Tooltip("Ring under the spot of the current prompt.")]
        public Color SpotColor = new(1f, 0.72f, 0.3f, 0.9f);

        [Tooltip("Radius in u of that ring.")]
        public float SpotRadius = 0.45f;

        [Tooltip("Line width in u of that ring.")]
        public float SpotRingWidth = 0.06f;

        [Tooltip("How far in u the ring breathes, and how fast in radians per second.")]
        public Vector2 SpotPulse = new(0.05f, 8f);

        [Tooltip("Bob of the arrow over the room to go to: height in u, radians per second.")]
        public Vector2 HintBob = new(0.12f, 4f);

        [Tooltip("Used when the player has not chosen one, as in a scene started on its own.")]
        public string CharacterId = VisualIds.CharacterViet;

        public Color CharacterAccent = new(1f, 0.6f, 0.24f);

        [Tooltip("Half the height of the view in u.")]
        public float CameraSize = 6.5f;

        public PhaseTint[] PhaseTints =
        {
            new(DayPhase.Morning, 1f, 0.95f, 0.85f, 0f),
            new(DayPhase.Afternoon, 1f, 0.7f, 0.35f, 0.06f),
            new(DayPhase.Evening, 0.16f, 0.12f, 0.42f, 0.18f),
            new(DayPhase.Sleep, 0.06f, 0.05f, 0.25f, 0.34f)
        };

        public BlockStyle StyleOf(string kind)
        {
            foreach (var style in Styles)
            {
                if (style.Kind == kind)
                {
                    return style;
                }
            }
            return null;
        }

        public Color TintOf(DayPhase phase)
        {
            foreach (var tint in PhaseTints)
            {
                if (tint.Phase == phase)
                {
                    return tint.Tint;
                }
            }
            return Color.clear;
        }
    }
}
