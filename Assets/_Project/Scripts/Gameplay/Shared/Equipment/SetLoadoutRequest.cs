using System;

namespace Novent.Gameplay.Shared.Equipment
{
    [Serializable]
    public struct SetLoadoutRequest
    {
        /// <summary>1–3; slot 0 is fixed.</summary>
        public int Slot;

        /// <summary>Empty clears the slot.</summary>
        public string ToolId;
    }
}
