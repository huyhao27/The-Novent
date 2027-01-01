using System.Collections.Generic;
using Novent.UI.Hints;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.UI
{
    public class HintDirectorTests
    {
        private HintMemory _memory;
        private HintFacts _facts;

        [SetUp]
        public void SetUp()
        {
            _memory = new HintMemory(null);
            _facts = new HintFacts { Place = HintPlace.Flying, IsInBelt = true, TripIndex = 1 };
        }

        [Test]
        public void Tick_TwoHintsFit_ShowsTheEarlierOne()
        {
            var director = Director(Step("a"), Step("b"));

            director.Tick(_facts, 0.1f);

            Assert.That(director.Current.Id, Is.EqualTo("a"));
        }

        [Test]
        public void Tick_PlayerDidIt_IsLearnedForGood()
        {
            var step = Step("pick");
            step.Learned = facts => facts.Picked > 0;
            var director = Director(step);
            director.Tick(_facts, 0.1f);

            _facts.Picked = 1;
            director.Tick(_facts, 0.1f);
            _facts.ClearCounts();
            director.Tick(_facts, 0.1f);

            Assert.That(director.Current, Is.Null);
            Assert.That(_memory.Knows("pick"), Is.True);
        }

        [Test]
        public void Tick_ReadingHint_GoesAwayAfterItsSeconds()
        {
            var step = Step("read");
            step.Seconds = 1f;
            var director = Director(step);

            director.Tick(_facts, 0.6f);
            Assert.That(director.Current, Is.Not.Null);
            director.Tick(_facts, 0.6f);

            Assert.That(director.Current, Is.Null);
            Assert.That(_memory.Knows("read"), Is.True);
        }

        [Test]
        public void Tick_PerTripHint_ComesBackOnTheNextTrip()
        {
            var step = Step("low");
            step.Seconds = 1f;
            step.IsPerTrip = true;
            var director = Director(step);
            director.Tick(_facts, 1f);
            director.Tick(_facts, 0.1f);
            Assert.That(director.Current, Is.Null);

            director.StartTrip();
            director.Tick(_facts, 0.1f);

            Assert.That(director.Current.Id, Is.EqualTo("low"));
            Assert.That(_memory.Knows("low"), Is.False);
        }

        [Test]
        public void Tick_HintAfterAnother_WaitsForIt()
        {
            var second = Step("second");
            second.After = "first";
            var director = Director(second);
            director.Tick(_facts, 0.1f);
            Assert.That(director.Current, Is.Null);

            _memory.Learn("first");
            director.Tick(_facts, 0.1f);

            Assert.That(director.Current.Id, Is.EqualTo("second"));
        }

        [Test]
        public void IsBlinking_NobodyActsForLong_StartsBlinking()
        {
            var director = Director(Step("do"));
            director.Tick(_facts, 5f);
            Assert.That(director.IsBlinking, Is.False);

            director.Tick(_facts, 20f);

            Assert.That(director.IsBlinking, Is.True);
        }

        [Test]
        public void Steps_FirstTrip_LeadsFromTheRingToTheObjective()
        {
            _facts.FirstRing = new Vector2(12f, 0f);
            var director = new HintDirector(_memory, HintSteps.All);

            director.Tick(_facts, 0.1f);
            Assert.That(director.Current.Id, Is.EqualTo("move"));

            _facts.Position = new Vector2(12f, 0f);
            director.Tick(_facts, 0.1f);
            director.Tick(_facts, 0.1f);

            Assert.That(director.Current.Id, Is.EqualTo("objective"));
        }

        [Test]
        public void Tick_ASpokenHint_GoesBeforeAMarkWithoutWords()
        {
            var mark = Step("pick");
            mark.IsSilent = true;
            var director = Director(mark, Step("rim"));

            director.Tick(_facts, 0.1f);

            Assert.That(director.Current.Id, Is.EqualTo("rim"));
        }

        [Test]
        public void Steps_LowOxygen_BeatsEverythingElse()
        {
            _facts.FirstRing = Vector2.one * 30f;
            _facts.IsAttackComing = true;
            _facts.OxygenRatio = 0.2f;
            var director = new HintDirector(_memory, HintSteps.All);

            director.Tick(_facts, 0.1f);

            Assert.That(director.Current.Id, Is.EqualTo("oxygen-low"));
        }

        [Test]
        public void Steps_Ids_AreUniqueAndEveryAfterExists()
        {
            var ids = new HashSet<string>();
            foreach (var step in HintSteps.All)
            {
                Assert.That(ids.Add(step.Id), Is.True, step.Id);
            }
            foreach (var step in HintSteps.All)
            {
                Assert.That(step.After == null || ids.Contains(step.After), Is.True, step.Id);
            }
        }

        private static HintStep Step(string id)
        {
            return new HintStep(id, facts => true);
        }

        private HintDirector Director(params HintStep[] steps)
        {
            return new HintDirector(_memory, steps);
        }
    }
}
