using System;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Story;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Autoplay
{
    /// <summary>
    /// Chapter 1 played with the real rules, tables and keys. The output of a test is the day by day
    /// balance report.
    /// </summary>
    public sealed class ChapterAutoplayTests
    {
        [Test]
        public void Chapter_FirstTrip_BringsHomeEnoughForTheMooring()
        {
            Play(1, game => game.Story.HasReached(GameIds.MilestoneMoored));
        }

        // Up to a minute each outside Unity and several in the Editor, so only on request.
        [Explicit("Plays the whole chapter.")]
        [Category("Slow")]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        public void Chapter_PlayedFromTheFirstDay_ReachesTheEnd(int worldSeed)
        {
            Play(worldSeed, game => game.Story.HasFlag(StoryFlags.ChapterEndSeen));
        }

        [Explicit("Flies until the Oxy is gone.")]
        [Category("Slow")]
        [Test]
        public void Trip_OxygenRunsOut_KeepsOneThingAndTheDayGoesOn()
        {
            using var game = new AutoplayGame(1);
            using var bot = new ChapterBot(game) { IsCareless = true };

            bot.PlayUntil(() => bot.Trips == 2);

            TestContext.WriteLine(bot.Report);
            Assert.That(game.Expedition.LastResult.Outcome, Is.EqualTo(TripOutcome.OutOfOxygen));
            Assert.That(game.Storage.Items.Count, Is.LessThanOrEqualTo(2));
            Assert.That(game.Day.Phase, Is.EqualTo(DayPhase.Evening));
        }

        private static void Play(int worldSeed, Func<AutoplayGame, bool> isEnough)
        {
            using var game = new AutoplayGame(worldSeed);
            using var bot = new ChapterBot(game);
            try
            {
                bot.PlayUntil(() => isEnough(game));
            }
            finally
            {
                TestContext.WriteLine(bot.Report);
                TestContext.WriteLine($"Seed {worldSeed}: day {game.Day.Day}, trips {bot.Trips}, "
                    + $"lowest Oxy {bot.LowestOxygen:0}, Tally {game.Storage.Tally}");
            }

            Assert.That(isEnough(game));
        }
    }
}
