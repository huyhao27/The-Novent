using System;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>Look numbers of the port. Where things stand comes from IPortLayout.</summary>
    [Serializable]
    public sealed class PortViewsSettings
    {
        [Header("Room")]
        [Tooltip("Replaces the floor and walls. Its pivot goes to the middle of the floor; walking still follows the port layout.")]
        public GameObject RoomPrefab;
        [Tooltip("Half of the view height in u; the whole room stays in view.")]
        public float CameraSize = 7.6f;
        [Tooltip("Where the camera looks, from the middle of the floor, u. Lifts the machines above the cards at the bottom left.")]
        public Vector2 CameraShift = new(-0.85f, -0.85f);
        [Tooltip("Height in u of the walls behind the room.")]
        public float FarWallHeight = 1.4f;
        [Tooltip("Height in u of the walls between the camera and the room.")]
        public float NearWallHeight = 0.4f;
        public float WallThickness = 0.3f;
        [Tooltip("Half width in u of the gap in the wall at a dock.")]
        public float DockGap = 1.75f;

        [Header("Ships")]
        [Tooltip("From a dock spot out to the middle of the ship, u.")]
        public float ShipOffset = 2.1f;
        [Tooltip("How far a ship slides while it docks or leaves, u.")]
        public float ShipSlide = 5f;
        [Tooltip("Where the first ship waiting outside is drawn, from the middle of the floor.")]
        public Vector2 QueueStart = new(8.7f, -2.7f);
        public Vector2 QueueStep = new(0.9f, -0.9f);
        public int QueueShown = 3;
        public float QueueScale = 0.6f;
        [Tooltip("Faces of the traders that have one.")]
        public ShipPortrait[] Portraits = { new("TA01", VisualIds.PortraitPrefix + "Tikko") };
        [Tooltip("Portraits are 512 px at 100 px per u.")]
        public float PortraitScale = 0.17f;

        [Header("Cards over things: height in u, then shift to the right on screen")]
        public Vector2 PortraitAt = new(1.9f, -1.15f);
        public Vector2 OrderIconAt = new(2.3f, 0f);
        public float OrderIconScale = 1.3f;
        public float OrderNameHeight = 3.1f;
        public Vector2 PatienceBarAt = new(1.95f, 0f);
        public Vector2 PatienceBarSize = new(1.3f, 0.13f);
        public Vector2 PatienceTextAt = new(1.95f, 1.9f);
        public float ServiceNameHeight = 3.95f;
        public float ServiceBarHeight = 3.55f;
        public float SpeechHeight = 2.6f;
        [Tooltip("Dock state on the floor, from the dock spot up or down the screen, u.")]
        public float DockTextShift = 1.1f;
        [Tooltip("Cards of a dock between the camera and the room go this far to the right, off the floor, u.")]
        public float NearCardShift = 2.6f;

        [Header("Machines")]
        public float MachineTextHeight = 1.9f;
        public float JobIconHeight = 2.75f;
        public Vector2 JobBarSize = new(1f, 0.12f);
        public float JobBarHeight = 2.3f;
        [Tooltip("Heat and waste bars: height in u, shift on screen.")]
        public Vector2 HeatBarAt = new(0.9f, -1.53f);
        public Vector2 WasteBarAt = new(0.6f, 0.85f);
        public Vector2 LevelBarSize = new(0.14f, 1.05f);
        public float SmallMachineTextHeight = 1.4f;
        public float CoolingTextHeight = 1.85f;
        [Tooltip("Below the bin: the fabricator stands right behind it.")]
        public float WasteTextHeight = -0.9f;
        [Tooltip("Top of the counter, u.")]
        public float CounterHeight = 0.55f;
        [Tooltip("Carried product: in front of the body and above the floor, u.")]
        public Vector2 HandOffset = new(0.36f, 0.3f);

        [Header("Marks on the floor")]
        public float DockRingRadius = 0.8f;
        public float DockRingWidth = 0.05f;
        public float PromptRingRadius = 0.7f;
        public float PromptRingWidth = 0.07f;
        [Tooltip("How far in u the prompt ring breathes, and how fast in radians per second.")]
        public Vector2 PromptPulse = new(0.05f, 8f);

        [Header("Services")]
        [Tooltip("Middle of the sign over a ship that asks for something, u above its berth.")]
        public float SignHeight = 1.5f;
        public float SignRadius = 0.39f;
        [Tooltip("Size of the drawing in the sign, share of its radius.")]
        [Range(0.1f, 1f)] public float SignIconShare = 0.54f;
        public float LeakHeight = 0.35f;
        [Tooltip("Mark of a leak: from afar, and where the player can seal it, u.")]
        public Vector2 LeakRadius = new(0.27f, 0.34f);
        public float SealRingRadius = 0.48f;
        [Tooltip("The charge under the player's feet, as the prompt hangs over the head: height of its middle, and size of the bar, u.")]
        public float ChargeHeight = -1.3f;
        public Vector2 ChargeBar = new(3.9f, 0.28f);
        public Vector2 ChargeMargin = new(0.28f, 0.28f);
        public float MarkLine = 0.05f;
        public Color MarkBack = new Color32(26, 20, 64, 235);

        [Header("Painting of the trading hour")]
        [Tooltip("A painted lamp this near to a berth on screen belongs to that dock, u.")]
        public float DockLampReach = 1.5f;
        [Tooltip("Waste in the painted tray: width, height of its bottom, height when full, u.")]
        public Vector3 WastePile = new(0.62f, 0.12f, 0.7f);
        public Color WasteColor = new Color32(154, 143, 74, 255);
        public Color HeatGlow = new Color32(255, 138, 60, 255);
        [Tooltip("Of an overheated fabricator: height of its middle and radius, u.")]
        public Vector2 HeatGlowAt = new(0.7f, 1.1f);
        [Tooltip("Opacity: middle, how far it swings, radians per second.")]
        public Vector3 HeatGlowPulse = new(0.45f, 0.2f, 5f);
        [Range(0f, 1f)] public float HeatGlowSteady = 0.5f;
        [Tooltip("Shadow of a docked ship: radius and height, u.")]
        public Vector2 ShipShadow = new(0.8f, 0.8f);

        [Header("Light and effects")]
        public LightSettings Light = new();
        [Tooltip("Heights in u of the machines, for their shadows: fabricator, cooling unit, waste bin.")]
        public Vector3 MachineHeights = new(1.2f, 0.9f, 0.3f);
        [Tooltip("Seconds between two puffs of a ship slowing down.")]
        [Min(0.02f)] public float RetroSeconds = 0.12f;
        public Color Sky = new Color32(18, 18, 54, 255);
        public Color SkyLow = new Color32(12, 12, 34, 255);
        [Tooltip("How far the surroundings of the painted port fade into the sky at their edges, u.")]
        [Min(0f)] public float EdgeFade = 2.5f;
        public Color Star = new(0.82f, 0.86f, 1f, 0.7f);
        [Tooltip("Largest star, u, and how fast all of them drift, u/s.")]
        public Vector2 StarLook = new(0.055f, 0.03f);
        [Tooltip("Things this far outside the view are still drawn, u.")]
        public float WindowMargin = 1.5f;

        [Header("Text and colours")]
        [Tooltip("Letter height in u.")]
        public float TextSize = 0.3f;
        public Color Text = new(0.94f, 0.91f, 1f);
        public Color Dim = new(0.66f, 0.62f, 0.78f);
        public Color Prompt = new(1f, 0.72f, 0.3f, 0.95f);
        public Color Warning = new(1f, 0.72f, 0.3f);
        public Color Danger = new(1f, 0.42f, 0.36f);
        public Color Progress = new(0.55f, 0.9f, 0.7f);
        [Tooltip("Multiplied over products made from a dead specimen.")]
        public Color DeadTint = new(0.55f, 0.55f, 0.6f);
        [Tooltip("Colour of the patience bar above these shares, best first; below the last it is Danger.")]
        public float CalmShare = 0.5f;
        public float WorriedShare = 0.25f;

        [Tooltip("Used when the player has not chosen one, as in a scene started on its own.")]
        public string CharacterId = VisualIds.CharacterViet;
        public Color CharacterAccent = new(1f, 0.6f, 0.24f);

        public string PortraitOf(string shipTypeId)
        {
            foreach (var portrait in Portraits)
            {
                if (portrait.ShipTypeId == shipTypeId)
                {
                    return portrait.VisualId;
                }
            }
            return null;
        }

        public Color PatienceColor(float share)
        {
            return share > CalmShare ? Progress : share > WorriedShare ? Warning : Danger;
        }
    }
}
