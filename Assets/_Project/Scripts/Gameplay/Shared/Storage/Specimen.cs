using System;

namespace Novent.Gameplay.Shared.Storage
{
    /// <summary>One caught Driftlife, alive or dead. Stars only matter while alive.</summary>
    [Serializable]
    public struct Specimen
    {
        public string Id;
        public string SpeciesId;
        public int WeightGrams;
        public bool IsLive;

        /// <summary>1–3 from the HP share left at capture; 0 when dead.</summary>
        public int Stars;
    }
}
