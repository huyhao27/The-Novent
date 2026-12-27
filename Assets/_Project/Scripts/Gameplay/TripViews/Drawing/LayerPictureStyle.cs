namespace Novent.Gameplay.TripViews
{
    /// <summary>How the pictures of a LayerPictures are put on screen.</summary>
    public enum LayerPictureStyle
    {
        /// <summary>As painted; hides what is drawn later behind it.</summary>
        Picture,

        /// <summary>Only its outline, filled with one colour.</summary>
        Shadow,

        /// <summary>Only its outline, added as light.</summary>
        Light
    }
}
