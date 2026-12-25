namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>Where a painted piece lies. Saved as a number: append only.</summary>
    public enum PaintedLayer
    {
        /// <summary>Around the room, under everything.</summary>
        Outside,
        Floor,

        /// <summary>Stands on its foot and hides what is behind it.</summary>
        Standing,

        /// <summary>Lamps and screens, added after the light.</summary>
        Glow,

        /// <summary>Between the camera and the place.</summary>
        Front,
        L2,
        L3,
        L4
    }
}
