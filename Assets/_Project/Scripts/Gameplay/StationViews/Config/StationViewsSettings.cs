using System;
using Novent.Gameplay.Shared.Stage;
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
            new(FurnitureKinds.GasBottle, 158, 164, 186),
            new(FurnitureKinds.AirlockGate, 214, 158, 84),
            new(FurnitureKinds.Shelf, 128, 120, 148),
            new(FurnitureKinds.Crate, 214, 172, 112),
            new(FurnitureKinds.Console, 92, 176, 170),
            new(FurnitureKinds.ShopCounter, 170, 146, 152),
            new(FurnitureKinds.AnchorReel, 222, 122, 72),
            new(FurnitureKinds.Pulley, 200, 150, 96),
            new(FurnitureKinds.Engine, 176, 164, 182),
            new(FurnitureKinds.Fabricator, 188, 168, 176),
            new(FurnitureKinds.CoolingUnit, 98, 172, 196),
            new(FurnitureKinds.DockGate, 116, 106, 136),
            new(FurnitureKinds.Desk, 156, 140, 160),
            new(FurnitureKinds.Server, 112, 118, 152),
            new(FurnitureKinds.DroneBay, 140, 146, 176),
            new(FurnitureKinds.HoloTable, 96, 150, 190),
            new(FurnitureKinds.Stool, 176, 132, 104),
            new(FurnitureKinds.Furnace, 206, 112, 76),
            new(FurnitureKinds.Debris, 112, 102, 124)
        };

        public Color Tape = new(0.96f, 0.56f, 0.2f, 0.9f);

        [Tooltip("Width in u of the warning tape across a broken room's door.")]
        public float TapeWidth = 0.16f;

        [Tooltip("Steam of a leaking pipe.")]
        public Color Steam = new(0.86f, 0.94f, 1f, 0.34f);

        [Tooltip("Size of a puff at the pipe and where it is gone, u, and how high it rises.")]
        public Vector3 SteamPuff = new(0.12f, 0.42f, 0.95f);

        [Tooltip("How fast light runs from a repaired machine to the walls, u/s.")]
        [Min(0.1f)] public float RepairWaveSpeed = 5f;

        [Header("Rooms next door")]
        [Tooltip("Seconds in which one room gives way to the next.")]
        [Min(0f)] public float FadeSeconds = 0.3f;

        [Tooltip("Height in u of the roof of a room behind the one the walker is in, and of one before it.")]
        public Vector2 RoofHeights = new(2f, 0.35f);

        [Tooltip("A room counts as behind when its middle is not further than this towards the camera, u along x + z.")]
        public float RoofSlack = 0.7f;

        public Color Roof = new Color32(38, 34, 58, 255);

        public Color RoofSide = new Color32(28, 25, 44, 255);

        public Color RoofEdge = new Color32(74, 66, 100, 255);

        [Tooltip("What lies around the station.")]
        public Color Outside = new Color32(25, 22, 40, 255);

        [Tooltip("Line around the room to go to: width, dash and gap, u.")]
        public Vector3 HintLine = new(0.073f, 0.29f, 0.18f);

        [Header("Light")]
        public LightSettings Light = new();

        [Header("Signs")]
        [Tooltip("Height in u of a sign over the roof, or over the back wall of the room one is in.")]
        public float SignHeight = 0.7f;

        [Tooltip("Letter height in u of a room's name.")]
        public float SignSize = 0.42f;

        [Tooltip("Letter height in u of the state line and of people's names.")]
        public float NoteSize = 0.3f;

        [Tooltip("Gap in u between the name and the state line.")]
        public float NoteGap = 0.5f;

        [Tooltip("A name keeps this far from the sides of the screen, u.")]
        public float SignMargin = 1.8f;

        [Tooltip("Share of the upper half of the screen under the bar at the top.")]
        [Range(0f, 1f)] public float HudShare = 0.23f;

        [Tooltip("The card of the goal hangs from this share of the right half on, down to CardShare of the upper half.")]
        [Range(0f, 1f)] public float CardStart = 0.4f;

        [Range(0f, 1f)] public float CardShare = 0.42f;

        public Color SignColor = new(0.93f, 0.9f, 1f);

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

        [Header("Camera")]
        [Tooltip("Half the height of the view in u.")]
        public float CameraSize = 5.7f;

        [Tooltip("Half of the picture of the station the view stays in, u on screen from the world origin.")]
        public Vector2 PictureHalf = new(17.4545f, 9.8182f);

        [Tooltip("The view may leave the picture at the top by this share of its height: the buttons lie there.")]
        [Range(0f, 0.3f)] public float TopShare = 0.0926f;

        [Tooltip("Things this far outside the view are still drawn, u.")]
        public float WindowMargin = 1.5f;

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
    }
}
