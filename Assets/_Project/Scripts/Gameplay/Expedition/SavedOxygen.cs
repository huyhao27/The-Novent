using System;

namespace Novent.Gameplay.Expedition
{
    [Serializable]
    public sealed class SavedOxygen
    {
        public string Profile;
        public bool HasAmount;
        public float Amount;
    }
}
