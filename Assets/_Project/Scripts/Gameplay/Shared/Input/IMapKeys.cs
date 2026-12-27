namespace Novent.Gameplay.Shared.Input
{
    /// <summary>
    /// Keys of the open world map. The player keeps flying under it, so these keys work beside the
    /// flight controls; while the map is open the wheel, the arrows and the click no longer reach them.
    /// </summary>
    public interface IMapKeys
    {
        bool IsMapOpen { get; }

        /// <summary>+ and - as steps this frame, repeated while held.</summary>
        int ZoomSteps { get; }

        /// <summary>Show the whole map again.</summary>
        bool IsWholePressed { get; }

        /// <summary>+1 or -1 for the next or previous landmark, repeated while held; 0 = none.</summary>
        int LandmarkSteps { get; }

        bool IsDragHeld { get; }

        void SetMapOpen(bool isOpen);
    }
}
