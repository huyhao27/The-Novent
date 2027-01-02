using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Creatures;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>One attacker's current attack. Reused for every attack, so starting one does not allocate.</summary>
    public sealed class AttackRun
    {
        private readonly List<PlayerId> _struck = new();

        /// <summary>Null when not attacking.</summary>
        public AttackDef Definition { get; private set; }

        public AttackPhase Phase { get; private set; }

        /// <summary>Seconds in the current phase.</summary>
        public float Elapsed { get; set; }

        public Vector2 Direction { get; set; }

        /// <summary>Where a dash started.</summary>
        public Vector2 Origin { get; private set; }

        public float Travelled { get; set; }

        /// <summary>Table value unless the attacker is left open for longer (a missed boss lunge).</summary>
        public float RecoverySeconds { get; set; }

        /// <summary>The last step of a dash ran into something instead of getting on.</summary>
        public bool IsBlocked { get; set; }

        /// <summary>Solids do not protect from it.</summary>
        public bool IgnoresSight { get; private set; }

        public float TelegraphSeconds { get; private set; }

        public bool HasFixedAim { get; private set; }

        public bool IsRunning => Definition != null;

        public bool HasHitAnyone => _struck.Count > 0;

        /// <summary>Half width of a dash, or the reach of the other shapes from the attacker centre; the warning and the hit use the same number.</summary>
        public float Reach(float bodyRadius)
        {
            return Definition.Type switch
            {
                AttackShapes.Dash => Mathf.Max(bodyRadius, Definition.Width / 2f),
                AttackShapes.Area => Definition.Radius,
                AttackShapes.Line => Definition.Length + bodyRadius,
                _ => Definition.Length
            };
        }

        public void Begin(AttackDef definition, Vector2 direction, bool ignoresSight = false, float extraTelegraph = 0f, bool hasFixedAim = false)
        {
            Definition = definition;
            Direction = direction;
            TelegraphSeconds = definition.TelegraphSeconds + extraTelegraph;
            HasFixedAim = hasFixedAim;
            RecoverySeconds = definition.RecoverySeconds;
            IgnoresSight = ignoresSight;
            Travelled = 0f;
            IsBlocked = false;
            _struck.Clear();
            EnterPhase(AttackPhase.Telegraph);
        }

        public void EnterPhase(AttackPhase phase)
        {
            Phase = phase;
            Elapsed = 0f;
        }

        public void Launch(Vector2 origin)
        {
            Origin = origin;
            EnterPhase(AttackPhase.Active);
        }

        public void End()
        {
            Definition = null;
            Phase = AttackPhase.None;
        }

        public bool HasHit(PlayerId player)
        {
            return _struck.Contains(player);
        }

        public void MarkHit(PlayerId player)
        {
            _struck.Add(player);
        }

        /// <summary>What to draw; null when idle or recovering.</summary>
        public AttackView? ToView(CreatureBody body)
        {
            if (Phase != AttackPhase.Telegraph && Phase != AttackPhase.Active)
            {
                return null;
            }
            var isActive = Phase == AttackPhase.Active;
            var isDash = Definition.Type == AttackShapes.Dash;
            var duration = isActive ? Definition.ActiveSeconds : TelegraphSeconds;
            return new AttackView(
                Definition.Type,
                isDash && isActive ? Origin : body.Position,
                Direction,
                Definition.Type == AttackShapes.Line ? Reach(body.Radius) : Definition.Length,
                isDash ? Reach(body.Radius) * 2f : Definition.Width,
                Definition.Radius,
                Definition.Angle,
                duration > 0f ? Mathf.Clamp01(Elapsed / duration) : 1f,
                isActive,
                Definition.Id,
                Elapsed,
                duration);
        }
    }
}
