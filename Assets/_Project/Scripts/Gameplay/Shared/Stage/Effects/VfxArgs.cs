using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>What an effect needs beyond its table row. Start from Default.</summary>
    public struct VfxArgs
    {
        public static readonly VfxArgs Default = new VfxArgs { Strength = 1f, Scale = 1f, Share = 1f, Stretch = 1f };

        /// <summary>Opacity and light, 0–1.</summary>
        public float Strength;

        /// <summary>Times the size of a Wave, so its Size can be a share of an attack's radius.</summary>
        public float Scale;

        /// <summary>Seconds on top of the row's own delay.</summary>
        public float Delay;

        /// <summary>Added upward speed, u/s; negative falls.</summary>
        public float Rise;

        /// <summary>Tells the bolts of one discharge apart.</summary>
        public int Branch;

        /// <summary>The source is the local player's tool tip and moves with it.</summary>
        public bool FollowsMuzzle;

        /// <summary>The goal belongs to the local player's body and moves with it.</summary>
        public bool FollowsChest;

        /// <summary>Radius of the body or length of the cut, u.</summary>
        public float Radius;

        /// <summary>How tight a line is, 0–1.</summary>
        public float Tension;

        /// <summary>How far a line has come apart, 0–1.</summary>
        public float Slack;

        /// <summary>What is left of the thing, 0–1.</summary>
        public float Share;

        /// <summary>Seconds since it began.</summary>
        public float Age;

        /// <summary>Length of a jet, times its usual one.</summary>
        public float Stretch;

        /// <summary>How many times a jet's puffs have gone round.</summary>
        public float Turns;

        /// <summary>The way a jet pointed a moment ago, on the plane: its tail still goes there.</summary>
        public Vector2 Lag;

        /// <summary>Points of a Mark on the plane; read at once, so the buffer may be reused.</summary>
        public Vector2[] Points;
        public int PointCount;

        /// <summary>A Mark that starts thin and ends thick.</summary>
        public bool IsTapered;
    }
}
