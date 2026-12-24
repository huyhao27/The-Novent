using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Shared.Storage
{
    /// <summary>Works out whether storage covers a list of inputs, refining missing components from raw material when asked.</summary>
    public interface IMaterialPlanner
    {
        MaterialPlan Plan(IReadOnlyList<ItemAmount> inputs, int count, bool canRefineMissing);
    }
}
