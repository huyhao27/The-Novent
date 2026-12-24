using System;

namespace Novent.Gameplay.Shared.Creatures
{
    [Serializable]
    public struct DamageCreatureRequest
    {
        public string CreatureId;
        public string ToolId;
        public float Amount;
    }
}
