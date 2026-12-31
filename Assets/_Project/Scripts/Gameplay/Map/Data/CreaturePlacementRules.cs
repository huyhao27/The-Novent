using System.Collections.Generic;

namespace Novent.Gameplay.Map.Data
{
    /// <summary>How Driftlife spreads over the belt: a first group at the airlock, groups along the routes, the rest apart.</summary>
    internal sealed class CreaturePlacementRules
    {
        /// <summary>Room a group needs to every obstacle and to the shore, u.</summary>
        public double ObstacleClearance;

        /// <summary>Species that attack; they stay away from the station.</summary>
        public HashSet<string> Attackers;
        public double AttackerStationDistance;

        /// <summary>Groups that always wait in front of the airlock.</summary>
        public List<(string SpeciesId, int Count)> StationGroups;
        public (double Min, double Max) StationDistance;

        /// <summary>Inside this distance of the airlock at most EmberGroupMax small Driftmoth groups stay.</summary>
        public double EmberRadius;
        public int EmberGroupMax;
        public int EmberGroupSize;

        /// <summary>Near groups thin out from EmberRadius to here, u.</summary>
        public double FullDistance;

        /// <summary>Half of the fan in front of the airlock the station groups stand in, degrees.</summary>
        public double StationFanDegrees;

        public double RouteSpacing;
        public double RouteFillRatio;
        public (double Min, double Max) RouteOffset;

        /// <summary>Distance between free places added when the chunks bring too few.</summary>
        public double MinSpacing;

        /// <summary>Places compared per group; the one farthest from other groups wins.</summary>
        public int SpreadCandidates;
    }
}
