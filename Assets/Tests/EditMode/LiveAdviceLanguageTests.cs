using System.Collections.Generic;
using CinematicPoker.Engine.Coaching;
using CinematicPoker.Engine.Poker;
using NUnit.Framework;

namespace CinematicPoker.Engine.Tests
{
    [TestFixture]
    public sealed class LiveAdviceLanguageTests
    {
        // Regression: live coach must name made hands (issue — flush not mentioned in advice panel).
        [Test]
        public void HandSummary_NamesFlushOnRiver()
        {
            var hole = new List<Card> { Card.Parse("Ac"), Card.Parse("6c") };
            var board = new List<Card>
            {
                Card.Parse("8h"), Card.Parse("3c"), Card.Parse("4d"), Card.Parse("9c"), Card.Parse("Jc")
            };
            string summary = LiveAdviceLanguage.HandSummary(hole, board);
            Assert.That(summary, Does.Contain("flush"));
            Assert.That(summary, Does.StartWith("You have"));
        }

        [Test]
        public void HandSummary_NamesStraight()
        {
            var hole = new List<Card> { Card.Parse("9h"), Card.Parse("8d") };
            var board = new List<Card>
            {
                Card.Parse("7c"), Card.Parse("6s"), Card.Parse("2d"), Card.Parse("Kh"), Card.Parse("3c")
            };
            string summary = LiveAdviceLanguage.HandSummary(hole, board);
            Assert.That(summary, Does.Contain("straight"));
        }

        [Test]
        public void HandSummary_NamesTrips()
        {
            var hole = new List<Card> { Card.Parse("Kh"), Card.Parse("Kc") };
            var board = new List<Card> { Card.Parse("Kd"), Card.Parse("7s"), Card.Parse("2h") };
            string summary = LiveAdviceLanguage.HandSummary(hole, board);
            Assert.That(summary, Does.Contain("three kings"));
        }

        [Test]
        public void HandSummary_PreflopPocketPair()
        {
            var hole = new List<Card> { Card.Parse("6h"), Card.Parse("6d") };
            string summary = LiveAdviceLanguage.HandSummary(hole, new List<Card>());
            Assert.AreEqual("You have pocket sixes.", summary);
        }

        [Test]
        public void HandSummary_PreflopSuited()
        {
            var hole = new List<Card> { Card.Parse("Ah"), Card.Parse("6h") };
            string summary = LiveAdviceLanguage.HandSummary(hole, null);
            Assert.AreEqual("You hold ace-six suited.", summary);
        }
    }
}