using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Visuals;
using Novent.Gameplay.StationViews;
using Novent.Gameplay.Visuals;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.StationViews
{
    public sealed class ResidentRoutineTests
    {
        private const float Step = 0.05f;

        private StationPlan _plan;
        private StationResident _person;
        private float _pick;

        private ResidentRoutine Make(int index, bool isRepaired = true)
        {
            _plan = new StationPlan(new StationLayoutSettings());
            _person = _plan.Residents[index];
            var story = new FakeMilestones();
            story.Reached.Add(_person.Plan.MilestoneId);
            var rooms = new FakeRooms();
            if (!isRepaired)
            {
                rooms.Broken.Add(_person.Plan.RoomId);
            }
            _person.Refresh(rooms, story);
            // The shortest of every time, and the place the test picks.
            return new ResidentRoutine(_person, _plan, (from, to) => from == 0f ? _pick : from);
        }

        private static void Run(ResidentRoutine routine, float seconds, Vector2? player = null, bool isEvening = false)
        {
            for (var time = 0f; time < seconds; time += Step)
            {
                routine.Step(Step, player, isEvening, false, false);
            }
        }

        private static string Clip(ResidentRoutine routine)
        {
            return ModelPose.ClipOf(CharacterSuit.Station, routine.Pose, null, false);
        }

        [Test]
        public void Clip_FollowsWhatTheyAreDoing()
        {
            // Both of them, to each of their three places and two chairs.
            for (var index = 0; index < 2; index++)
            {
                for (var pick = 0; pick < 5; pick++)
                {
                    var routine = Make(index);
                    _pick = pick;
                    Run(routine, 1f);
                    Assert.That(Clip(routine), Is.EqualTo("Work"));

                    var seen = "";
                    var far = 0f;
                    for (var time = 0f; time < 200f && !seen.EndsWith("Work "); time += Step)
                    {
                        routine.Step(Step, null, false, false, false);
                        far = Mathf.Max(far, Vector2.Distance(_person.Position, _person.Home));
                        Assert.That(_plan.Space(_person.SpaceId), Is.Not.Null, "the lamps ask for the space they are in");
                        var clip = Clip(routine);
                        if ((clip != "Work" || seen.Length > 0) && !seen.EndsWith(clip + " "))
                        {
                            seen += clip + " ";
                        }
                    }

                    var who = routine.Id + " " + pick;
                    Assert.That(seen, Is.EqualTo(pick < 3 ? "Walk Rest Walk Work " : "Walk Sit Walk Work "), who);
                    Assert.That(far, Is.GreaterThan(1f), who);
                    Assert.That(Vector2.Distance(_person.Position, _person.Home), Is.LessThan(0.06f), who);
                }
            }
        }

        [Test]
        public void MadeBeforeTheStationIsRead_TheyStartAtTheirPlace()
        {
            _plan = new StationPlan(new StationLayoutSettings());
            _person = _plan.Residents[0];
            var routine = new ResidentRoutine(_person, _plan, (from, to) => from);
            var story = new FakeMilestones();
            story.Reached.Add(_person.Plan.MilestoneId);
            _person.Refresh(new FakeRooms(), story);

            Run(routine, Step);

            Assert.That(_person.Position, Is.EqualTo(_person.Plan.Post));
        }

        [Test]
        public void Talk_StopsThemAndTurnsThemToThePlayer()
        {
            var routine = Make(0);
            var player = _person.Home + new Vector2(1f, 0f);

            routine.Talk(true);
            Run(routine, 5f, player);
            Assert.That(Clip(routine), Is.EqualTo("Stand"));
            Assert.That(Vector2.Angle(routine.Facing, Vector2.right), Is.LessThan(1f));

            routine.EndTalk();
            Run(routine, 2f);
            Assert.That(Clip(routine), Is.EqualTo("Work"));
        }

        [Test]
        public void Head_TurnsToAPlayerNearby_NoFurtherThanItCan()
        {
            var routine = Make(0);

            Run(routine, 1f, _person.Home - routine.Facing);

            Assert.That(Mathf.Abs(routine.HeadTurn), Is.EqualTo(70f).Within(1f));
            Assert.That(Clip(routine), Is.EqualTo("Work"));
        }

        [Test]
        public void Linh_StaysAtHerDeskInTheEvening()
        {
            var routine = Make(1);

            Run(routine, 200f, null, true);

            Assert.That(_person.Position, Is.EqualTo(_person.Home));
        }

        [Test]
        public void WithoutTheirRoomTheyOnlyStand_AndDoNotBlockTheWay()
        {
            var routine = Make(0, false);

            Run(routine, 200f);

            Assert.That(Clip(routine), Is.EqualTo("Stand"));
            Assert.That(_person.Position, Is.EqualTo(_person.Plan.Bunk));
            Assert.That(_person.IsIn(StationRooms.CryoPods));
            Assert.That(_plan.Geometry.IsFree(_person.Position, 0.4f));
        }
    }
}
