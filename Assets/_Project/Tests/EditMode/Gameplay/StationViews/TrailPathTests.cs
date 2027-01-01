using System.Collections.Generic;
using Novent.Gameplay.StationViews;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.StationViews
{
    public sealed class TrailPathTests
    {
        [Test]
        public void Lay_SpacesMarksFromTheFeetAndStopsShortOfTheTarget()
        {
            var marks = new List<TrailPath.Mark>();

            TrailPath.Lay(new[] { Vector2.zero, new Vector2(3f, 0f), new Vector2(3f, 3f) }, marks);

            Assert.That(marks.Count, Is.EqualTo(5));
            Assert.That(marks[0].Position.x, Is.EqualTo(0.8f).Within(0.001f));
            Assert.That(marks[0].Heading, Is.EqualTo(Vector2.right));
            Assert.That(marks[4].Along, Is.EqualTo(4.4f).Within(0.001f));
            Assert.That(marks[4].Position.y, Is.EqualTo(1.4f).Within(0.001f));

            TrailPath.Lay(new[] { Vector2.zero, new Vector2(1.5f, 0f) }, marks);
            Assert.That(marks, Is.Empty);
        }

        [Test]
        public void Alpha_WaveRunsUnlessCalm()
        {
            Assert.That(TrailPath.Alpha(3f, 1f, false), Is.EqualTo(1f).Within(0.001f));
            Assert.That(TrailPath.Alpha(1f, 1f, false), Is.EqualTo(0.55f).Within(0.001f));
            Assert.That(TrailPath.Alpha(1f, 1f, true), Is.EqualTo(0.8f));
        }
    }
}
