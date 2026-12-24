using UnityEngine;

namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>Where things stand in the port room, in its own plane coordinates.</summary>
    public interface IPortLayout
    {
        Rect Floor { get; }

        Vector2 Fabricator { get; }

        int CounterSlots { get; }

        Vector2 Counter(int slot);

        Vector2 Stash { get; }

        Vector2 Cooling { get; }

        Vector2 Waste { get; }

        int DockCount { get; }

        Vector2 Dock(int index);

        float InteractRange { get; }
    }
}
