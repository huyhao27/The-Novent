using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Where a calm animal drifts: around Home, to a goal it changes now and then.</summary>
    public sealed class CreatureRoaming
    {
        public CreatureRoaming(Vector2 home, Vector2 personalPlace)
        {
            Home = home;
            PersonalPlace = personalPlace;
        }

        public Vector2 Home { get; private set; }

        /// <summary>Null = pick a new one.</summary>
        public Vector2? Goal { get; set; }

        /// <summary>Seconds until it changes its mind.</summary>
        public float GoalSeconds { get; set; }

        /// <summary>−0.5 to 0.5 on both axes: its own offset in the formation.</summary>
        public Vector2 PersonalPlace { get; }

        public void SettleAt(Vector2 home)
        {
            Home = home;
            Goal = null;
        }
    }
}
