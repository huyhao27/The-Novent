using UnityEngine;

namespace Novent.Gameplay.Shared.StationViews
{
    /// <summary>
    /// Text and bars that hang in the world over rooms, ships and machines. They face the fixed camera
    /// and draw over everything. Get it with Services.Get&lt;IWorldMarkers&gt;().
    /// </summary>
    public interface IWorldMarkers
    {
        /// <param name="size">Height of a capital letter line in u.</param>
        /// <param name="hasPlate">Stands on a navy plate, for names over a bright picture.</param>
        IWorldLabel CreateLabel(Transform parent, float size, bool hasPlate = false,
            TextAnchor anchor = TextAnchor.MiddleCenter);

        /// <param name="size">Width and height on screen in u. A bar taller than wide fills upwards.</param>
        IWorldBar CreateBar(Transform parent, Vector2 size, bool hasGaugeFrame = false);
    }
}
