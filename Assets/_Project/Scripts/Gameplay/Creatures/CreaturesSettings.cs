using System;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>
    /// Feel numbers of how Driftlife swim and how the boss room is laid out. Balance (HP, speed, damage,
    /// timing) is in Content/Tables.
    /// </summary>
    [Serializable]
    public sealed class CreaturesSettings
    {
        [field: Header("Spawning")]
        [field: Tooltip("A group is scattered this far around its site, u.")]
        [field: SerializeField, Min(0f)] public float ScatterRadius { get; private set; } = 1.5f;

        [field: Tooltip("Bigger groups scatter farther: this times their SeparationDistance times the square root of their number.")]
        [field: SerializeField, Min(0f)] public float ScatterPerAnimal { get; private set; } = 0.6f;

        [field: Tooltip("Looks first for spots with this much open water around the body, u.")]
        [field: SerializeField, Min(0f)] public float ScatterClearance { get; private set; } = 1f;

        [field: Tooltip("Tries to find such a spot, then as many for one it just fits in, before an animal starts on the site itself.")]
        [field: SerializeField, Min(1)] public int ScatterTries { get; private set; } = 12;

        [field: Header("Swimming")]
        [field: Tooltip("Calm animals farther than this from every player stand still and cost nothing, u.")]
        [field: SerializeField, Min(0f)] public float SleepDistance { get; private set; } = 40f;

        [field: Tooltip("Shortest time before a calm animal picks another place to drift to, s.")]
        [field: SerializeField, Min(0f)] public float WanderMinSeconds { get; private set; } = 2f;

        [field: Tooltip("Longest time, s.")]
        [field: SerializeField, Min(0f)] public float WanderMaxSeconds { get; private set; } = 5f;

        [field: Tooltip("Close enough to a place to have reached it while drifting, u.")]
        [field: SerializeField, Min(0f)] public float WanderArrival { get; private set; } = 0.2f;

        [field: Tooltip("Places other species try, to find one they can swim straight to.")]
        [field: SerializeField, Min(1)] public int WanderChoices { get; private set; } = 2;

        [field: Tooltip("Places a schooling species compares; it takes the one needing the smallest turn, so the school curves instead of snapping back.")]
        [field: SerializeField, Min(1)] public int SchoolWanderChoices { get; private set; } = 4;

        [field: Tooltip("Close enough to its anchor to be home, u.")]
        [field: SerializeField, Min(0f)] public float HomeArrival { get; private set; } = 0.5f;

        [field: SerializeField] public NavigationSettings Navigation { get; private set; } = new();

        [field: Header("Fighting")]
        [field: Tooltip("Stops closing in and circles at this distance while its attacks recharge, u.")]
        [field: SerializeField, Min(0f)] public float StandOffDistance { get; private set; } = 2f;

        [field: Tooltip("Circling speed, u/s.")]
        [field: SerializeField, Min(0f)] public float CirclingSpeed { get; private set; } = 1f;

        [field: Header("On the Tether")]
        [field: Tooltip("A docile animal is reeled in up to this distance from the player; a territorial one stops pulling home this close to its anchor, u.")]
        [field: SerializeField, Min(0f)] public float StruggleStopDistance { get; private set; } = 1f;

        [field: Tooltip("Shortest time between two jerks, s.")]
        [field: SerializeField, Min(0f)] public float JerkMinSeconds { get; private set; } = 0.3f;

        [field: Tooltip("Longest time between two jerks, s.")]
        [field: SerializeField, Min(0f)] public float JerkMaxSeconds { get; private set; } = 0.7f;

        [field: Tooltip("A species that flees jerks up to this far off its line, degrees.")]
        [field: SerializeField, Range(0f, 180f)] public float FleeingTwist { get; private set; } = 80f;

        [field: Tooltip("A species that fights jerks up to this far off its line, degrees.")]
        [field: SerializeField, Range(0f, 180f)] public float FightingTwist { get; private set; } = 50f;

        [field: Header("Capture")]
        [field: Tooltip("At or above this share of HP a catch gets three stars.")]
        [field: SerializeField, Range(0f, 1f)] public float ThreeStarHpShare { get; private set; } = 0.7f;

        [field: Tooltip("At or above this share of HP a catch gets two stars, below it one.")]
        [field: SerializeField, Range(0f, 1f)] public float TwoStarHpShare { get; private set; } = 0.3f;

        [field: Tooltip("Distance forgiven when the host checks a capture, for the time the request took to arrive, u.")]
        [field: SerializeField, Min(0f)] public float CaptureRangeSlack { get; private set; } = 2f;

        [field: Header("Groups and boss")]
        [field: SerializeField] public SchoolingSettings Schooling { get; private set; } = new();

        [field: SerializeField] public BossSettings Boss { get; private set; } = new();
    }
}
