using Novent.Gameplay.Shared.Looks;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>One streak of dust in the current round the belt, worked out from its cell alone.</summary>
    public readonly struct RimStreak
    {
        private const int SaltsPerStreak = 8;
        // It runs across its own cell and one more before it starts over.
        private const float TravelCells = 2f;
        // Faded in and out over a short part of its way, so nothing pops.
        private const float FadeGain = 3f;
        private const float ShoreFade = 1f;

        private readonly float _keep;
        private readonly float _phase;
        private readonly float _speedShare;
        private readonly float _travel;

        private RimStreak(Vector2 place, float length, float keep, float phase, float speedShare, float travel)
        {
            Place = place;
            Length = length;
            _keep = keep;
            _phase = phase;
            _speedShare = speedShare;
            _travel = travel;
        }

        public Vector2 Place { get; }

        public float Length { get; }

        /// <param name="index">0, or 1 for the second streak of a cell, which only a strong current shows.</param>
        public static RimStreak Of(int column, int row, int index, in StreakNumbers numbers)
        {
            var salt = index * SaltsPerStreak;
            var inCell = new Vector2(StableHash.Share(column, row, salt), StableHash.Share(column, row, salt + 1));
            return new RimStreak(
                (new Vector2(column, row) + inCell) * numbers.CellSize,
                Mathf.Lerp(numbers.MinLength, numbers.MaxLength, StableHash.Share(column, row, salt + 2)),
                StableHash.Share(column, row, salt + 3),
                StableHash.Share(column, row, salt + 4),
                StableHash.Share(column, row, salt + 5),
                numbers.CellSize * TravelCells);
        }

        /// <param name="distance">From the shore, u; 0 or less inside it.</param>
        /// <param name="force">0–1 of the current carrying the player; 0 = not carried.</param>
        /// <param name="calmShare">Share of the streaks at the shore and at the grip line.</param>
        public bool IsShown(int index, float distance, float force, in StreakNumbers numbers, Vector2 calmShare)
        {
            if (distance <= 0f || (index > 0 && _keep > force))
            {
                return false;
            }

            var beyond = distance - numbers.CalmWidth;
            if (beyond > 0f)
            {
                return beyond >= numbers.From && beyond <= numbers.To;
            }

            return index == 0 && _keep <= Mathf.Lerp(calmShare.x, calmShare.y, distance / numbers.CalmWidth);
        }

        /// <summary>Its own pace while nobody is carried, u/s.</summary>
        public float SpeedOf(in StreakNumbers numbers)
        {
            return Mathf.Lerp(numbers.MinSpeed, numbers.MaxSpeed, _speedShare);
        }

        /// <param name="run">u the current has flowed so far.</param>
        /// <param name="along">u from Place in the direction of the flow.</param>
        /// <returns>Strength 0–1.</returns>
        public float At(float run, out float along)
        {
            var share = Mathf.Repeat(run / _travel + _phase, 1f);
            along = (share - 0.5f) * _travel;
            return Mathf.Min(1f, FadeGain * Mathf.Sin(share * Mathf.PI));
        }

        /// <summary>Streaks die where they drift over the shore.</summary>
        public static float ShoreShare(float distance)
        {
            return Mathf.Clamp01(1f + distance / ShoreFade);
        }
    }
}
