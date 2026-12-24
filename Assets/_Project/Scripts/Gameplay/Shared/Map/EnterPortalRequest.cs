using System;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>Someone held E through a portal; the crew moves to the other space.</summary>
    [Serializable]
    public struct EnterPortalRequest
    {
        public string PortalId;
    }
}
