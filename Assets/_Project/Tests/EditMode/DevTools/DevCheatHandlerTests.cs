using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.DevTools;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Events;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Novent.Tests.DevTools
{
    public class DevCheatHandlerTests
    {
        private sealed class FakeDay : ISyncedDayCycle
        {
            public int Day { get; private set; } = 1;
            public DayPhase Phase { get; private set; }
            public int TripsTaken { get; private set; }
            public bool IsTripActive { get; private set; }
            public bool CanStartTrip => false;

            public void ApplySynced(int day, DayPhase phase, int tripsTaken, bool isTripActive)
            {
                Day = day;
                Phase = phase;
                TripsTaken = tripsTaken;
                IsTripActive = isTripActive;
            }

            public void Restore(int day, DayPhase phase, int tripsTaken, bool isTripActive)
            {
                ApplySynced(day, phase, tripsTaken, isTripActive);
            }
        }

        private RequestChannel _requests;
        private FakeDay _day;
        private DevCheatHandler _handler;

        [SetUp]
        public void SetUp()
        {
            _requests = new RequestChannel(() => PlayerId.Local);
            _day = new FakeDay();
            _handler = new DevCheatHandler(_requests, () => _day);
        }

        [TearDown]
        public void TearDown()
        {
            _handler.Dispose();
            EventBusRegistry.ClearAll();
        }

        [Test]
        public void NextPhase_WalksThroughTheDayAndWrapsToNextDay()
        {
            var phases = new List<DayPhase>();
            for (var i = 0; i < 5; i++)
            {
                _requests.Send(new DevCheatRequest { Cheat = DevCheat.NextPhase });
                phases.Add(_day.Phase);
            }

            Assert.That(phases, Is.EqualTo(new[]
            {
                DayPhase.Trip1, DayPhase.Trip2, DayPhase.Trade, DayPhase.EndOfDay, DayPhase.Preparation
            }));
            Assert.That(_day.Day, Is.EqualTo(2));
        }

        [Test]
        public void NextDay_StartsNextDayAtPreparation()
        {
            _day.ApplySynced(3, DayPhase.Trade, 2, false);

            _requests.Send(new DevCheatRequest { Cheat = DevCheat.NextDay });

            Assert.That(_day.Day, Is.EqualTo(4));
            Assert.That(_day.Phase, Is.EqualTo(DayPhase.Preparation));
            Assert.That(_day.TripsTaken, Is.Zero);
        }

        [Test]
        public void AddItem_IsHandedToOwningModuleWithSender()
        {
            DevCheatEvent? received = null;
            EventBus<DevCheatEvent>.Subscribe(e => received = e);

            _handler.Handle(new PlayerId(3), new DevCheatRequest { Cheat = DevCheat.AddItem, ItemId = "x", Amount = 5 });

            Assert.That(received?.Player, Is.EqualTo(new PlayerId(3)));
            Assert.That(received?.Request.Amount, Is.EqualTo(5));
        }

        [Test]
        public void ModuleCheat_WithNoListener_Warns()
        {
            LogAssert.Expect(LogType.Warning, new Regex("no installed module"));

            _requests.Send(new DevCheatRequest { Cheat = DevCheat.AddTally });
        }
    }
}
