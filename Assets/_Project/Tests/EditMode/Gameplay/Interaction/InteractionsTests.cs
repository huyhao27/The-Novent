using System;
using System.Collections.Generic;
using NUnit.Framework;
using Novent.Core.Session;
using Novent.Gameplay.Interaction;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using UnityEngine;

namespace Novent.Tests.Gameplay.Interaction
{
    public class InteractionsTests
    {
        private const float Step = 0.02f;

        private sealed class Commands : IPlayerCommands
        {
            public PlayerCommand Value;

            public PlayerCommand Current => Value;

            public void SetOverride(Func<PlayerCommand> source)
            {
            }
        }

        private sealed class Actor : IInteractionActor
        {
            public PlayerId Owner => default;
            public Vector2 Position { get; set; }
            public bool CanInteract { get; set; } = true;
            public bool IsDashing { get; set; }
        }

        private sealed class Provider : IInteractionProvider
        {
            public readonly List<InteractionOption> Offered = new();
            public readonly List<string> Done = new();
            public bool InRange = true;

            public void Collect(IInteractionActor actor, List<InteractionOption> options) => options.AddRange(Offered);

            public bool CanContinue(IInteractionActor actor, in InteractionOption option) => InRange;

            public void Complete(IInteractionActor actor, in InteractionOption option) => Done.Add(option.TargetId);
        }

        private Commands _commands;
        private Actor _actor;
        private Provider _provider;
        private Interactions _interactions;

        [SetUp]
        public void SetUp()
        {
            _commands = new Commands();
            _actor = new Actor();
            _provider = new Provider();
            _interactions = new Interactions(_commands);
            _interactions.AddProvider(_provider);
            _interactions.SetActor(_actor);
            // SetActor locks the keys; one quiet step releases them.
            Run(1);
        }

        private void Offer(
            string id,
            int priority = 0,
            float hold = 0f,
            InteractionButton button = InteractionButton.Interact,
            InteractionInterrupts interrupts = InteractionInterrupts.HeavyHit,
            Verdict? availability = null,
            Vector2 position = default)
        {
            _provider.Offered.Add(new InteractionOption(
                "test", id, position, priority, hold, button, interrupts, availability));
        }

        private void Run(int steps)
        {
            for (var i = 0; i < steps; i++)
            {
                _interactions.Step(Step);
                _commands.Value.InteractPressed = false;
            }
        }

        private void HoldE()
        {
            _commands.Value.InteractHeld = true;
            _commands.Value.InteractPressed = true;
        }

        private void ReleaseAll() => _commands.Value = default;

        [Test]
        public void Step_SeveralOptions_OnePromptPerButtonBestFirst()
        {
            Offer("loot", priority: 300);
            Offer("portal", priority: 800);
            Offer("recall", priority: 900, hold: 1f, button: InteractionButton.Recall);
            Offer("far", priority: 800, position: new Vector2(5f, 0f));

            Run(1);

            Assert.That(_interactions.Prompts.Count, Is.EqualTo(2));
            Assert.That(_interactions.Prompts[0].TargetId, Is.EqualTo("recall"));
            Assert.That(_interactions.Prompts[1].TargetId, Is.EqualTo("portal"));
        }

        [Test]
        public void Step_HoldKeptForItsDuration_CompletesOnce()
        {
            Offer("crate", hold: 1f);
            HoldE();

            Run(49);
            Assert.That(_provider.Done, Is.Empty);
            Assert.That(_interactions.Hold.Value.Progress, Is.EqualTo(0.98f).Within(1e-4f));

            Run(1);
            Assert.That(_provider.Done, Is.EqualTo(new[] { "crate" }));

            Run(100);
            Assert.That(_provider.Done.Count, Is.EqualTo(1), "the key was never released");

            ReleaseAll();
            Run(1);
            HoldE();
            Run(50);
            Assert.That(_provider.Done.Count, Is.EqualTo(2));
        }

        [Test]
        public void Step_KeyReleasedOrOutOfRange_HoldStartsOver()
        {
            Offer("crate", hold: 1f);
            HoldE();
            Run(30);

            _provider.InRange = false;
            Run(1);
            _provider.InRange = true;
            Run(30);
            Assert.That(_provider.Done, Is.Empty);

            ReleaseAll();
            Run(1);
            Assert.That(_interactions.Hold, Is.Null);
        }

        [Test]
        public void Step_BlockedOptionOnTop_NothingStartsForThatKey()
        {
            Offer("portal", priority: 800, hold: 1f, availability: Verdict.No("locked"));
            Offer("loot", priority: 300);
            HoldE();

            Run(60);

            Assert.That(_provider.Done, Is.Empty);
            Assert.That(_interactions.Hold, Is.Null);
            Assert.That(_interactions.Prompts[0].Availability.IsOk, Is.False);
        }

        [Test]
        public void Step_PressOption_CompletesOnPressOnly()
        {
            Offer("loose");
            HoldE();

            Run(10);

            Assert.That(_provider.Done, Is.EqualTo(new[] { "loose" }));
        }

        [Test]
        public void Step_EPressedDuringRecall_CancelsItUntilRecallIsReleased()
        {
            Offer("beacon", hold: 1f, button: InteractionButton.Recall);
            _commands.Value.RecallHeld = true;
            Run(30);

            HoldE();
            Run(80);

            Assert.That(_interactions.Hold, Is.Null);
            Assert.That(_provider.Done, Is.Empty);

            ReleaseAll();
            Run(1);
            _commands.Value.RecallHeld = true;
            Run(50);
            Assert.That(_provider.Done, Is.EqualTo(new[] { "beacon" }));
        }

        [Test]
        public void Step_SecondKeyDuringAHold_WaitsItsTurn()
        {
            Offer("beacon", hold: 1f, button: InteractionButton.Recall);
            Offer("bottle", hold: 0.5f, button: InteractionButton.Bottle);
            _commands.Value.RecallHeld = true;
            _commands.Value.BottleHeld = true;

            Run(25);

            Assert.That(_interactions.Hold.Value.Option.TargetId, Is.EqualTo("beacon"));
            Assert.That(_provider.Done, Is.Empty);
        }

        [TestCase(InteractionInterrupts.HeavyHit, InteractionInterrupts.AnyHit, false)]
        [TestCase(InteractionInterrupts.HeavyHit, InteractionInterrupts.HeavyHit, true)]
        [TestCase(InteractionInterrupts.AnyHit, InteractionInterrupts.HeavyHit, true)]
        [TestCase(InteractionInterrupts.None, InteractionInterrupts.HeavyHit, false)]
        public void Interrupt_ByCause_BreaksOnlyMatchingHolds(
            InteractionInterrupts breaks, InteractionInterrupts cause, bool isBroken)
        {
            Offer("crate", hold: 1f, interrupts: breaks);
            HoldE();
            Run(10);

            _interactions.Interrupt(cause);

            Assert.That(_interactions.Hold == null, Is.EqualTo(isBroken));
        }

        [Test]
        public void Step_Dashing_BreaksAndBlocksHoldsThatDashInterrupts()
        {
            Offer("bottle", hold: 1f, interrupts: InteractionInterrupts.Dash);
            HoldE();
            Run(10);

            _actor.IsDashing = true;
            Run(10);

            Assert.That(_interactions.Hold, Is.Null);
        }

        [Test]
        public void Step_ActorCannotInteract_DropsTheHoldAndStartsNothing()
        {
            Offer("crate", hold: 1f);
            HoldE();
            Run(10);

            _actor.CanInteract = false;
            Run(60);

            Assert.That(_interactions.Hold, Is.Null);
            Assert.That(_provider.Done, Is.Empty);
        }

        [Test]
        public void Cancel_KeyStillHeld_NeedsReleaseBeforeTheNextHold()
        {
            Offer("crate", hold: 1f);
            HoldE();
            Run(10);

            _interactions.Cancel();
            Run(60);
            Assert.That(_interactions.Hold, Is.Null);

            ReleaseAll();
            Run(1);
            HoldE();
            Run(1);
            Assert.That(_interactions.Hold, Is.Not.Null);
        }
    }
}
