using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.DevTools;
using Novent.Gameplay.Shared.Common;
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
        private sealed class FakeDay : IDayCycleAuthority
        {
            public int Day { get; private set; } = 1;
            public DayPhase Phase { get; private set; }

            public Verdict CheckSkip() => Verdict.Ok;

            public Verdict CheckSleep() => Verdict.Ok;

            public void CompletePhase() => throw new NotSupportedException();

            public void CompleteSleep() => throw new NotSupportedException();

            public void Set(int day, DayPhase phase)
            {
                Day = day;
                Phase = phase;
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
            for (var i = 0; i < 4; i++)
            {
                _requests.Send(new DevCheatRequest { Cheat = DevCheat.NextPhase });
                phases.Add(_day.Phase);
            }

            Assert.That(phases, Is.EqualTo(new[]
            {
                DayPhase.Afternoon, DayPhase.Evening, DayPhase.Sleep, DayPhase.Morning
            }));
            Assert.That(_day.Day, Is.EqualTo(2));
        }

        [Test]
        public void NextDay_StartsNextMorning()
        {
            _day.Set(3, DayPhase.Evening);

            _requests.Send(new DevCheatRequest { Cheat = DevCheat.NextDay });

            Assert.That(_day.Day, Is.EqualTo(4));
            Assert.That(_day.Phase, Is.EqualTo(DayPhase.Morning));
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
