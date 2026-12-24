namespace Novent.Gameplay.Shared.Content
{
    /// <summary>PopulationProfile.csv: how a group stays together and warns each other.</summary>
    public sealed class PopulationDef
    {
        public PopulationDef(ITableRow row)
        {
            SeparationDistance = row.Float("SeparationDistance");
            CohesionWeight = row.Float("CohesionWeight");
            AlignmentWeight = row.Float("AlignmentWeight");
            GroupRadius = row.Float("GroupRadius");
            IsGroupAggro = row.Bool("GroupAggroEnabled");
            AlertRadius = row.Float("GroupAlertRadius");
            AlertDelay = row.Float("GroupAlertDelay");
        }

        public float SeparationDistance { get; }

        public float CohesionWeight { get; }

        public float AlignmentWeight { get; }

        public float GroupRadius { get; }

        public bool IsGroupAggro { get; }

        public float AlertRadius { get; }

        /// <summary>The nth nearest member reacts after n × this, seconds.</summary>
        public float AlertDelay { get; }
    }
}
