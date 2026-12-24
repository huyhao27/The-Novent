using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;

namespace Novent.Gameplay.Gear.Tools
{
    /// <summary>
    /// One tool on a belt for one trip. A new tool is a class with these rules, its line in ToolRegistry
    /// and its rows in the tables.
    /// </summary>
    public interface ITool
    {
        string Id { get; }

        /// <summary>u.</summary>
        float Range { get; }

        /// <summary>Share of the wait left before the next shot; 0 = ready.</summary>
        float CooldownRatio { get; }

        /// <summary>-1 = unlimited.</summary>
        int Ammo { get; }

        /// <summary>-1 = unlimited.</summary>
        int AmmoCapacity { get; }

        ToolBeam Beam { get; }

        /// <summary>Reads the table row of the tool's current level again. Ammo stays as it is.</summary>
        void Refresh();

        void Step(in ToolStep step);

        /// <summary>Lets go of everything because the space changed or the trip ended.</summary>
        void Release();

        /// <summary>A hit landed on the owner.</summary>
        void HandleHit(in FlyerHit hit);

        /// <summary>Whether using the tool on this creature now does what the tool is for.</summary>
        Verdict Check(ICreature creature);

        Verdict Check(MapNode node);
    }
}
