using NUnit.Framework;
using Novent.Gameplay.TripViews;
using UnityEngine;

namespace Novent.Tests.Gameplay.TripViews
{
    public sealed class DeepSchoolTests
    {
        private const float Step = 0.1f;

        private DeepSchools _schools;
        private DeepScene _scene;

        [SetUp]
        public void SetUp()
        {
            var bits = new byte[(BeltGapData.Columns * BeltGapData.Rows + 7) / 8];
            _schools = new DeepSchools(new AmbientSettings().DeepSwimmers);
            _scene = new DeepScene
            {
                Focus = new Vector2(100f, 20f), HalfView = new Vector2(11.5f, 6.5f), Area = 2, Share = 1f, Gaps = new BeltGaps(bits, bits)
            };
        }

        [Test]
        public void Step_LongTrip_NeverShowsMoreThanTheMostAnimals()
        {
            var most = 0;
            for (var time = 0f; time < 120f; time += Step)
            {
                _schools.Step(_scene, Step);
                var count = 0;
                foreach (var school in _schools.Schools)
                {
                    count += school.Count;
                }

                most = Mathf.Max(most, count);
            }

            Assert.That(most, Is.InRange(1, DeepSchools.MostAnimals));
        }

        [Test]
        public void Step_PlayerIsBusy_SendsNoSchool()
        {
            _scene.IsBusy = true;

            Run(30f);

            Assert.That(_schools.Schools, Is.Empty);
        }

        [Test]
        public void Step_FloorWithoutHoles_SendsNoSchoolBehindIt()
        {
            var full = new byte[(BeltGapData.Columns * BeltGapData.Rows + 7) / 8];
            for (var i = 0; i < full.Length; i++)
            {
                full[i] = byte.MaxValue;
            }

            _scene.Gaps = new BeltGaps(full, full);

            Run(10f);

            Assert.That(_schools.Schools, Is.Empty);
        }

        [Test]
        public void Step_PlayerFarAway_RemovesTheSchool()
        {
            Run(3f);
            Assert.That(_schools.Schools, Is.Not.Empty);

            _scene.Focus += new Vector2(500f, 0f);
            _scene.IsBusy = true;
            Run(Step);

            Assert.That(_schools.Schools, Is.Empty);
        }

        [Test]
        public void Scatter_NearASchool_BurstsItApartForAWhile()
        {
            Run(6f);
            var school = _schools.Schools[0];
            var origin = _schools.OriginOf(school, _scene.Focus);
            var before = school.PlaceOf(0, origin);

            _schools.Scatter(before, _scene.Focus, 3.5f);
            school.Step(0.3f);
            var calm = school.Speed * 0.3f;

            Assert.That((school.PlaceOf(0, origin) - before).magnitude, Is.GreaterThan(calm * 1.5f));
        }

        private void Run(float seconds)
        {
            for (var time = 0f; time < seconds; time += Step)
            {
                _schools.Step(_scene, Step);
            }
        }
    }
}
