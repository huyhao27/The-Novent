using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.Map.Data
{
    /// <summary>Near, Mid or Far: how far from home a part of the belt is.</summary>
    internal sealed class DepthArea
    {
        public DepthArea(string depth, List<MapOutline> rings)
        {
            Depth = depth;
            Rings = rings;
        }

        public string Depth { get; }

        public List<MapOutline> Rings { get; }
    }
}
