using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Visuals.Creatures;
using NUnit.Framework;
using UnityEditor;

namespace Novent.Tests
{
    public sealed class DriftlifePoseTests
    {
        // Captured from web 164 gocCua(id, 'troi', seconds / DANG[id].troi.giay).
        [TestCase("DL-G01", "canhTruocT", 0, 0.07f, 18.071297f)]
        [TestCase("DL-G01", "canhTruocT", 0, 0.24f, -36.911952f)]
        [TestCase("DL-G01", "canhTruocT", 0, 0.51f, 24.370224f)]
        [TestCase("DL-G02", "duoiDai", 5, 0.07f, 0.801062f)]
        [TestCase("DL-G02", "duoiDai", 5, 0.24f, 2.976000f)]
        [TestCase("DL-G02", "duoiDai", 5, 0.51f, 3.478187f)]
        [TestCase("DL-G04", "duoi", 0, 0.07f, 17.472000f)]
        [TestCase("DL-G04", "duoi", 0, 0.24f, -7.917341f)]
        [TestCase("DL-G04", "duoi", 0, 0.51f, -1.765504f)]
        [TestCase("DL-G05", "thanDai", 2, 0.07f, -17.985543f)]
        [TestCase("DL-G05", "thanDai", 2, 0.24f, -17.324100f)]
        [TestCase("DL-G05", "thanDai", 2, 0.51f, -16.725106f)]
        public void Advance_Drifting_MatchesWebAngle(string id, string part, int channel, float time, float expected)
        {
            var rig = Load(id);
            var pose = new DriftlifePose(rig);

            pose.Advance(CreatureMood.Calm, time, float.PositiveInfinity, 0f, false);

            Assert.That(pose.Read(rig.FindPart(part), channel), Is.EqualTo(expected).Within(0.001f));
        }

        [TestCase("DL-G01", "canhTruocT", 0, 0.55f)]
        [TestCase("DL-G02", "duoiDai", 5, 1.6f)]
        [TestCase("DL-G04", "duoi", 0, 0.7f)]
        [TestCase("DL-G05", "thanDai", 2, 3.2f)]
        public void Advance_LoopSeam_KeepsAngleAndTangent(string id, string part, int channel, float period)
        {
            const float step = 0.0001f;
            var rig = Load(id);
            var pose = new DriftlifePose(rig);
            var index = rig.FindPart(part);

            float Sample(float time)
            {
                pose.Advance(CreatureMood.Calm, time, float.PositiveInfinity, 0f, false);
                return pose.Read(index, channel);
            }

            Assert.That(Sample(period), Is.EqualTo(Sample(0f)).Within(0.001f));
            var seam = Sample(period);
            var before = (3f * seam - 4f * Sample(period - step) + Sample(period - 2f * step)) / (2f * step);
            var after = (-3f * seam + 4f * Sample(period + step) - Sample(period + 2f * step)) / (2f * step);
            Assert.That(before, Is.EqualTo(after).Within(0.25f));
        }

        [Test]
        public void Advance_ChangingAndInterruptingPose_StartsFromDisplayedAngle()
        {
            var rig = Load("DL-G05");
            var pose = new DriftlifePose(rig);
            var strip = rig.FindPart("thanDai");
            pose.Advance(CreatureMood.Calm, 1f, float.PositiveInfinity, 0f, true);
            var drift = pose.Read(strip, 2);

            pose.Advance(CreatureMood.Struggling, 1.01f, float.PositiveInfinity, 0f, true);

            Assert.That(pose.Read(strip, 2), Is.EqualTo(drift));
            Assert.That(pose.Rest, Is.EqualTo(1f));

            pose.Advance(CreatureMood.Struggling, 1.08f, float.PositiveInfinity, 0f, true);
            var interrupted = pose.Read(strip, 2);
            var interruptedRest = pose.Rest;
            Assert.That(interrupted, Is.InRange(drift, 10f));

            pose.Advance(CreatureMood.Telegraphing, 1.09f, float.PositiveInfinity, 0f, true);
            Assert.That(pose.Read(strip, 2), Is.EqualTo(interrupted));
            Assert.That(pose.Rest, Is.EqualTo(interruptedRest));

            pose.Advance(CreatureMood.Telegraphing, 1.3f, float.PositiveInfinity, 0f, true);
            Assert.That(pose.Read(strip, 2), Is.EqualTo(40f));
            Assert.That(pose.Rest, Is.Zero);
        }

        [Test]
        public void Advance_ReducedMotion_HoldsFirstFrameOfTheCurrentPose()
        {
            var rig = Load("DL-G01");
            var pose = new DriftlifePose(rig);
            var wing = rig.FindPart("canhTruocT");

            pose.Advance(CreatureMood.Stasis, 1f, 0.1f, 0.5f, true);
            Assert.That(pose.Read(wing, 0), Is.EqualTo(-34f));
            pose.Advance(CreatureMood.Stasis, 3f, float.PositiveInfinity, 0.5f, true);
            Assert.That(pose.Read(wing, 0), Is.EqualTo(-34f));
            Assert.That(pose.Read(wing, 1), Is.EqualTo(0.42f).Within(0.001f));
        }

        [TestCase("")]
        [TestCase("{ broken")]
        [TestCase("{\"atlas\":\"missing.png\",\"poses\":[]}")]
        public void TryRead_MissingOrInvalidData_ReturnsNoRig(string json)
        {
            Assert.That(DriftlifeRig.TryRead(json, out var rig), Is.False);
            Assert.That(rig, Is.Null);
        }

        private static DriftlifeRig Load(string id)
        {
            var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.TextAsset>($"{DriftlifeRig.DataFolder}/{id}.json");
            Assert.That(asset, Is.Not.Null);
            Assert.That(DriftlifeRig.TryRead(asset.text, out var rig), Is.True);
            return rig;
        }
    }
}
