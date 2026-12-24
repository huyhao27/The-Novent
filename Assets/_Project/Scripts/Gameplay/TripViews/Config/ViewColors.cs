using System;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// One meaning per colour: orange hurts, yellow can be taken, green gives Oxy, cyan leads home,
    /// violet leads into another space.
    /// </summary>
    [Serializable]
    public sealed class ViewColors
    {
        public Color Danger = new Color32(255, 140, 40, 255);
        public Color Pickup = new Color32(240, 210, 60, 255);
        public Color Oxygen = new Color32(90, 230, 140, 255);
        public Color Beacon = new Color32(80, 220, 255, 255);
        public Color Portal = new Color32(180, 120, 255, 255);
        public Color Locked = new Color32(120, 120, 130, 255);
        public Color Quest = new Color32(242, 155, 208, 255);
        public Color Corridor = new Color32(170, 214, 255, 255);
        public Color Buoy = new Color32(255, 217, 160, 255);
        public Color Cable = new Color32(255, 230, 90, 255);
        public Color Gas = new Color32(205, 235, 255, 255);
        public Color Thruster = new Color32(174, 182, 220, 255);
        public Color Dust = new Color32(174, 182, 220, 255);
        public Color Rope = new Color32(255, 210, 127, 255);
        public Color Ink = new Color32(24, 24, 28, 255);
        public Color Shard = new Color32(201, 194, 220, 255);
        public Color Lamp = new Color32(217, 138, 43, 255);
        public Color Valid = Color.white;
        public Color Slipping = new Color32(255, 159, 67, 255);

        [Tooltip("Multiplied over an opened box, a used cache or an unlit beacon.")]
        public Color Spent = new Color(0.55f, 0.55f, 0.62f, 1f);
        [Tooltip("Suit accent by seat, so the crew can tell each other apart.")]
        public Color[] Players =
        {
            new Color32(80, 220, 255, 255),
            new Color32(255, 159, 67, 255),
            new Color32(90, 230, 140, 255),
            new Color32(242, 155, 208, 255)
        };
    }
}
