using System;
using System.Collections.Generic;
using NUnit.Framework;
using Novent.Gameplay.Shared.Simulation;
using Runner = Novent.Gameplay.Simulation.Simulation;

namespace Novent.Tests.Gameplay.Simulation
{
    public class SimulationTests
    {
        private sealed class Recorder : ISimulationSystem
        {
            private readonly List<string> _log;
            private readonly string _name;

            public Recorder(List<string> log, string name, int order)
            {
                _log = log;
                _name = name;
                Order = order;
            }

            public int Order { get; }

            public bool IsRunning { get; set; } = true;

            public Action Then { get; set; }

            public void Step(float deltaTime)
            {
                _log.Add(_name);
                Then?.Invoke();
            }
        }

        private readonly List<string> _log = new();

        [SetUp]
        public void SetUp() => _log.Clear();

        [Test]
        public void StepOnce_SystemsAddedOutOfOrder_RunByOrderThenByAddition()
        {
            var simulation = new Runner();
            simulation.Add(new Recorder(_log, "late", 500));
            simulation.Add(new Recorder(_log, "first", 0));
            simulation.Add(new Recorder(_log, "second", 0));

            simulation.StepOnce();

            Assert.That(_log, Is.EqualTo(new[] { "first", "second", "late" }));
            Assert.That(simulation.Tick, Is.EqualTo(1));
        }

        [Test]
        public void Advance_PartialFrames_CarriesTheRemainder()
        {
            var simulation = new Runner();

            Assert.That(simulation.Advance(0.015f), Is.EqualTo(0));
            Assert.That(simulation.InterpolationAlpha, Is.EqualTo(0.75f).Within(1e-4f));
            Assert.That(simulation.Advance(0.015f), Is.EqualTo(1));
            Assert.That(simulation.InterpolationAlpha, Is.EqualTo(0.5f).Within(1e-4f));
        }

        [Test]
        public void Advance_LongHitch_RunsAtMostTheCapAndDropsTheRest()
        {
            var simulation = new Runner();

            Assert.That(simulation.Advance(3f), Is.EqualTo(5));
            Assert.That(simulation.Advance(0f), Is.EqualTo(0));
        }

        [Test]
        public void SetPaused_TwoTokens_ResumesOnlyWhenBothRelease()
        {
            var simulation = new Runner();
            object menu = new(), map = new();
            simulation.SetPaused(menu, true);
            simulation.SetPaused(map, true);
            simulation.SetPaused(menu, false);

            Assert.That(simulation.Advance(1f), Is.EqualTo(0));
            simulation.StepOnce();
            Assert.That(simulation.Tick, Is.EqualTo(0));

            simulation.SetPaused(map, false);
            Assert.That(simulation.Advance(0.02f), Is.EqualTo(1));
        }

        [Test]
        public void Step_SystemRemovesALaterOne_ItDoesNotRun()
        {
            var simulation = new Runner();
            var second = new Recorder(_log, "b", 1);
            var first = new Recorder(_log, "a", 0) { Then = () => simulation.Remove(second) };
            simulation.Add(first);
            simulation.Add(second);

            simulation.StepOnce();

            Assert.That(_log, Is.EqualTo(new[] { "a" }));
        }

        [Test]
        public void Step_SystemAddsAnother_ItRunsFromTheNextStep()
        {
            var simulation = new Runner();
            var added = new Recorder(_log, "new", 0);
            var host = new Recorder(_log, "host", 1) { Then = () => simulation.Add(added) };
            simulation.Add(host);

            simulation.StepOnce();
            Assert.That(_log, Is.EqualTo(new[] { "host" }));

            _log.Clear();
            simulation.StepOnce();
            Assert.That(_log, Is.EqualTo(new[] { "new", "host" }));
        }

        [Test]
        public void StepOnce_SystemNotRunning_IsSkipped()
        {
            var simulation = new Runner();
            simulation.Add(new Recorder(_log, "off", 0) { IsRunning = false });

            simulation.StepOnce();

            Assert.That(_log, Is.Empty);
        }
    }
}
