using System;
using System.Collections.Generic;
using Novent.Core.Requests;
using Novent.Gameplay.Gear.Tools;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Interaction;
using UnityEngine;

namespace Novent.Gameplay.Gear.Interaction
{
    /// <summary>Taking a small creature by hand while the Stasis Gun holds it still.</summary>
    public sealed class HandCaptureInteraction : IInteractionProvider
    {
        private readonly GearSystem _gear;
        private readonly IContentDatabase _content;
        private readonly IRequestChannel _requests;

        public HandCaptureInteraction(GearSystem gear, IContentDatabase content, IRequestChannel requests)
        {
            _gear = gear ?? throw new ArgumentNullException(nameof(gear));
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
        }

        public void Collect(IInteractionActor actor, List<InteractionOption> options)
        {
            if (!_gear.IsRunning)
            {
                return;
            }
            ICreature best = null;
            var bestDistance = float.MaxValue;
            var seconds = 0f;
            var creatures = _gear.Creatures.Active;
            for (var i = 0; i < creatures.Count; i++)
            {
                if (IsInReach(actor, creatures[i], out var capture, out var distance) && distance < bestDistance)
                {
                    best = creatures[i];
                    bestDistance = distance;
                    seconds = capture.HandSeconds;
                }
            }
            if (best != null)
            {
                options.Add(new InteractionOption(
                    InteractionKinds.HandCapture, best.Id, best.Position, InteractionPriority.HandCapture, seconds));
            }
        }

        public bool CanContinue(IInteractionActor actor, in InteractionOption option)
        {
            return _gear.IsRunning
                && _gear.Creatures.TryGet(option.TargetId, out var creature)
                && IsInReach(actor, creature, out _, out _);
        }

        public void Complete(IInteractionActor actor, in InteractionOption option)
        {
            _requests.Send(new CaptureCreatureRequest { CreatureId = option.TargetId });
        }

        private bool IsInReach(IInteractionActor actor, ICreature creature, out CaptureDef capture, out float distance)
        {
            distance = Vector2.Distance(actor.Position, creature.Position);
            return CaptureRules.TryGetHandCapture(_content, creature, out capture) && distance <= capture.HandRange;
        }
    }
}
