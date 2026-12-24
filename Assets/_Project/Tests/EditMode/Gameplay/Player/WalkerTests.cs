using System;
using Novent.Core.Session;
using Novent.Gameplay.Player;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Map;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Player
{
    public sealed class WalkerTests
    {
        private const float Close = 0.001f;

        private FakeCommands _commands;
        private FakeInteractions _interactions;
        private Walker _walker;

        [SetUp]
        public void SetUp()
        {
            _commands = new FakeCommands();
            _interactions = new FakeInteractions();
            _walker = new Walker(new PlayerNumbers(), _interactions, () => new OfflineSession(1), _commands);
        }

        [Test]
        public void Step_AnyDirection_WalksFivePointFiveUnitsPerSecond()
        {
            Enter(Vector2.zero);

            Walk(Vector2.one, 50);

            Assert.That(_walker.Position.magnitude, Is.EqualTo(5.5f).Within(Close));
            Assert.That(_walker.Facing.x, Is.EqualTo(_walker.Facing.y).Within(Close));
        }

        [Test]
        public void Step_KeysReleased_StopsAtOnceAndKeepsFacing()
        {
            Enter(Vector2.zero);
            Walk(Vector2.left, 5);
            var position = _walker.Position;

            Walk(Vector2.zero, 5);

            Assert.That(_walker.Position, Is.EqualTo(position));
            Assert.That(_walker.PreviousPosition, Is.EqualTo(position));
            Assert.That(_walker.Velocity, Is.EqualTo(Vector2.zero));
            Assert.That(_walker.Facing, Is.EqualTo(Vector2.left));
        }

        [Test]
        public void Step_DiagonallyIntoACounter_SlidesAlongIt()
        {
            Enter(Vector2.zero, MapSolid.Box("counter", "Counter", new Vector2(2f, 0f), new Vector2(1f, 20f), 0f, 1f));

            Walk(Vector2.one, 50);

            Assert.That(_walker.Position.x, Is.EqualTo(1.1f).Within(0.01f));
            Assert.That(_walker.Position.y, Is.EqualTo(5.5f / Mathf.Sqrt(2f)).Within(0.01f));
            Assert.That(_walker.Velocity.x, Is.EqualTo(0f).Within(0.02f));
        }

        [Test]
        public void Step_ClippingACorner_RoundsIt()
        {
            Enter(new Vector2(0f, 0.7f), MapSolid.Box("crate", "Crate", new Vector2(3f, 0f), Vector2.one, 0f, 1f));

            Walk(Vector2.right, 50);

            Assert.That(_walker.Position.x, Is.EqualTo(5.5f).Within(0.01f));
        }

        [Test]
        public void IsMovementEnabled_False_FreezesAndBlocksInteraction()
        {
            Enter(Vector2.zero);

            _walker.IsMovementEnabled = false;
            Walk(Vector2.right, 10);

            Assert.That(_walker.Position, Is.EqualTo(Vector2.zero));
            Assert.That(_walker.CanInteract, Is.False);
        }

        [Test]
        public void EnterAndLeave_TakeAndGiveBackTheInteractions()
        {
            Enter(Vector2.zero);
            Assert.That(_walker.IsActive, Is.True);
            Assert.That(_interactions.Actor, Is.SameAs(_walker));

            _walker.Leave();

            Assert.That(_walker.IsActive, Is.False);
            Assert.That(_walker.CanInteract, Is.False);
            Assert.That(_interactions.Actor, Is.Null);
        }

        private void Enter(Vector2 position, params MapSolid[] solids)
        {
            _walker.Enter(PlayerRig.Space(solids ?? Array.Empty<MapSolid>()), position, Vector2.up);
        }

        private void Walk(Vector2 move, int steps)
        {
            _commands.Current = new PlayerCommand { Move = move };
            for (var i = 0; i < steps; i++)
            {
                _walker.Step(PlayerRig.Step);
            }
        }
    }
}
