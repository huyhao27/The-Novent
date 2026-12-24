using System;
using System.Collections.Generic;
using Novent.Core.Rng;
using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.Creatures
{
    /// <summary>One animal's attacks with their cooldowns, and the attack it is doing now.</summary>
    public sealed class AttackKit
    {
        private readonly IReadOnlyList<AttackDef> _attacks;
        private readonly float[] _cooldowns;
        private int _current = -1;

        public AttackKit(IReadOnlyList<AttackDef> attacks)
        {
            _attacks = attacks;
            _cooldowns = attacks.Count == 0 ? Array.Empty<float>() : new float[attacks.Count];
        }

        public AttackRun Run { get; } = new();

        public void CountDown(float deltaTime)
        {
            for (var i = 0; i < _cooldowns.Length; i++)
            {
                _cooldowns[i] = StepTimer.CountDown(_cooldowns[i], deltaTime);
            }
        }

        /// <summary>Starts one of the attacks that are ready at this distance, by SelectionWeight.</summary>
        public bool TryBegin(float distance, CreatureBody body, SeededRandom random)
        {
            var count = 0;
            var first = -1;
            var totalWeight = 0f;
            for (var i = 0; i < _attacks.Count; i++)
            {
                if (IsReady(i, distance))
                {
                    first = count++ == 0 ? i : first;
                    totalWeight += _attacks[i].Weight;
                }
            }
            if (count == 0)
            {
                return false;
            }
            _current = count == 1 ? first : Roll(distance, random.Value01() * totalWeight);
            body.Stop();
            Run.Begin(_attacks[_current], body.Facing);
            return true;
        }

        /// <summary>Finished or broken off: the cooldown starts either way.</summary>
        public void End()
        {
            if (!Run.IsRunning)
            {
                return;
            }
            _cooldowns[_current] = _attacks[_current].CooldownSeconds;
            Run.End();
        }

        private bool IsReady(int index, float distance)
        {
            return _cooldowns[index] <= 0f && distance >= _attacks[index].MinRange && distance <= _attacks[index].MaxRange;
        }

        private int Roll(float distance, float roll)
        {
            var last = -1;
            for (var i = 0; i < _attacks.Count; i++)
            {
                if (!IsReady(i, distance))
                {
                    continue;
                }
                last = i;
                roll -= _attacks[i].Weight;
                if (roll < 0f)
                {
                    break;
                }
            }
            return last;
        }
    }
}
