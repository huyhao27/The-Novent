using System;
using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Draws one concept of the trip. TripStage owns the list of them; a new look of a concept is a new
    /// class in that list. Dispose undoes event subscriptions.
    /// </summary>
    public interface ITripView : IDisposable
    {
        /// <summary>The crew arrived in this space.</summary>
        void Enter(MapScene scene);

        /// <summary>Once per frame between Enter and Leave, after the camera moved.</summary>
        void Refresh(in TripFrame frame);

        /// <summary>Gives everything back: the next space or the end of the trip follows.</summary>
        void Leave();
    }
}
