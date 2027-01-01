using System;
using System.Collections.Generic;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Player;

namespace Novent.Gameplay.Gear.Interaction
{
    /// <summary>
    /// Breathing from a carried Oxy bottle. Any hit or a dash breaks the hold and the bottle is kept;
    /// a finished one is spent even when only part of it fits (nguoi-choi.md 2.2).
    /// </summary>
    public sealed class BottleInteraction : IInteractionProvider
    {
        private const string Table = "OxygenConsumable";
        private const float MinUseful = 1e-3f;

        private readonly GearSystem _gear;
        private readonly IContentDatabase _content;
        private readonly IRequestChannel _requests;

        public BottleInteraction(GearSystem gear, IContentDatabase content, IRequestChannel requests)
        {
            _gear = gear ?? throw new ArgumentNullException(nameof(gear));
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
        }

        public void Collect(IInteractionActor actor, List<InteractionOption> options)
        {
            var cargo = _gear.Cargo;
            if (cargo == null || cargo.Bottles <= 0 || actor.IsDashing || !(actor is IFlyer flyer)
                || flyer.Oxygen <= 0f || flyer.Oxygen > flyer.MaxOxygen - MinUseful)
            {
                return;
            }
            if (!_content.TryNumber(Table, GameIds.OxygenBottle, "UseHoldDuration", out var seconds))
            {
                seconds = _gear.Settings.BottleHoldSeconds;
            }
            options.Add(new InteractionOption(
                InteractionKinds.Bottle, GameIds.OxygenBottle, actor.Position, 0, seconds, InteractionButton.Bottle,
                InteractionInterrupts.AnyHit | InteractionInterrupts.Dash,
                flyer.BottleRestoreLeft > MinUseful ? Verdict.Ok : GearText.BottleLimit));
        }

        public bool CanContinue(IInteractionActor actor, in InteractionOption option)
        {
            return _gear.Cargo != null && _gear.Cargo.Bottles > 0;
        }

        public void Complete(IInteractionActor actor, in InteractionOption option)
        {
            if (!(actor is IFlyer flyer))
            {
                return;
            }
            _requests.Send(new UseBottleRequest());
            if (!flyer.UsesHostOxygen)
            {
                flyer.RestoreOxygen(_content.Number(Table, GameIds.OxygenBottle, "RestoreAmount"));
            }
        }
    }
}
