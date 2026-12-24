namespace Novent.Gameplay.Shared.Content
{
    /// <summary>RecoilProfile.csv: how firing a tool pushes the shooter back. Its other columns only drive visuals.</summary>
    public sealed class RecoilDef
    {
        public RecoilDef(ITableRow row)
        {
            Id = row.Id;
            PushSpeed = row.Float("PushSpeed");
            MovingFactor = row.Float("MovingFactor", 1f);
            HazardMargin = row.Float("HazardMargin");
        }

        /// <summary>Tool id.</summary>
        public string Id { get; }

        /// <summary>u/s.</summary>
        public float PushSpeed { get; }

        /// <summary>Scales the push while the player is steering.</summary>
        public float MovingFactor { get; }

        /// <summary>No push when it would end this close to a hazard, u.</summary>
        public float HazardMargin { get; }
    }
}
