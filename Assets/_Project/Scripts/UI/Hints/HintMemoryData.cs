using System;
using System.Collections.Generic;

namespace Novent.UI.Hints
{
    /// <summary>Settings section "ui-hints".</summary>
    [Serializable]
    public sealed class HintMemoryData
    {
        public List<string> learned = new();
    }
}
