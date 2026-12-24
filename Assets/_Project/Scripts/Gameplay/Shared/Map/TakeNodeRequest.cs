using System;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>Someone picked up a loose item or finished opening a container.</summary>
    [Serializable]
    public struct TakeNodeRequest
    {
        public string NodeId;
    }
}
