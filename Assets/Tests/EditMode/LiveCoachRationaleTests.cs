using CinematicPoker.Engine.Coaching;
using NUnit.Framework;

namespace CinematicPoker.Engine.Tests
{
    [TestFixture]
    public class LiveCoachRationaleTests
    {
        // Thin fold used to say "needs better than 40% but the cards only
        // win 42% — bad price", which contradicted the stats and confused
        // learners who know equity above pot odds is a good price.
        [Test]
        public void ThinFoldDoesNotClaimABadPrice()
        {
            string why = LiveCoachRationale.FacingFold(42, 40, 2);

            Assert.That(why, Does.Contain("barely clears").IgnoreCase);
            Assert.That(why, Does.Contain("too thin").IgnoreCase);
            Assert.That(why, Does.Contain("2 players"));
            Assert.That(why, Does.Not.Contain("bad price").IgnoreCase);
            Assert.That(why, Does.Not.Contain("only win").IgnoreCase);
            Assert.That(why, Does.Not.Contain("needs better").IgnoreCase);
        }

        [Test]
        public void ShortFoldExplainsThePotDoesNotPayBack()
        {
            string why = LiveCoachRationale.FacingFold(29, 38, 1);

            Assert.That(why, Does.Contain("paying you back").IgnoreCase);
            Assert.That(why, Does.Contain("one player").IgnoreCase);
            Assert.That(why, Does.Contain("fold").IgnoreCase);
            Assert.That(why, Does.Not.Contain("barely clears").IgnoreCase);
            Assert.That(why, Does.Not.Contain("%"));
        }

        [Test]
        public void CallNamesTheChipsAndSkipsPercentCompare()
        {
            string why = LiveCoachRationale.FacingCall(22);

            Assert.That(why, Does.Contain("Calling $22"));
            Assert.That(why, Does.Contain("pot covers the price").IgnoreCase);
            Assert.That(why, Does.Not.Contain("%"));
        }

        [Test]
        public void RaiseAndUnopenedLinesStayPractical()
        {
            Assert.That(LiveCoachRationale.FacingRaise(), Does.Contain("Raise for value"));
            Assert.That(LiveCoachRationale.UnopenedBet(70), Does.Contain("bet for value"));
            Assert.That(LiveCoachRationale.UnopenedCheck(45), Does.Contain("free card"));
            Assert.That(LiveCoachRationale.UnopenedCheck(20), Does.Contain("Weak hand"));
            Assert.That(LiveCoachRationale.NoPrice(true), Does.Contain("check"));
        }
    }
}
