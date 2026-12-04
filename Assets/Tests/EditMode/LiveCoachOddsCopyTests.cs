using CinematicPoker.Engine.Coaching;
using NUnit.Framework;

namespace CinematicPoker.Engine.Tests
{
    [TestFixture]
    public class LiveCoachOddsCopyTests
    {
        [Test]
        public void WinsInTen_RoundsHeroChance()
        {
            Assert.AreEqual(3, LiveCoachOddsCopy.WinsInTenRounded(0.28));
            Assert.AreEqual("3 IN 10", LiveCoachOddsCopy.WinsInTenDisplay(0.28));
        }

        [Test]
        public void WinsInTenNeeded_CeilsBreakEvenSoShortSpotsReadClearly()
        {
            // 28% win vs 31% break-even: both round to 3, but need ceil separates them.
            Assert.AreEqual(4, LiveCoachOddsCopy.WinsInTenNeeded(0.31));
            Assert.AreEqual(3, LiveCoachOddsCopy.WinsInTenRounded(0.28));
        }

        [Test]
        public void FoldRationale_UsesChipsNotPercentJargon()
        {
            string text = LiveCoachOddsCopy.FoldFacingBetRationale(0.28, 120, 40, 0.31);
            Assert.That(text, Does.Contain("Pay $40"));
            Assert.That(text, Does.Contain("$120"));
            Assert.That(text, Does.Contain("about 3"));
            Assert.That(text, Does.Contain("need 4"));
            Assert.That(text, Does.Not.Contain("%"));
        }
    }
}