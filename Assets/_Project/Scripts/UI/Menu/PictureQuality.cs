namespace Novent.UI.Menu
{
    /// <summary>How much of the picture's extras this machine draws. Serialized: append only.</summary>
    public enum PictureQuality
    {
        /// <summary>For slow machines: little dust, no lights.</summary>
        Light = 0,
        Balanced = 1,
        Best = 2
    }
}
