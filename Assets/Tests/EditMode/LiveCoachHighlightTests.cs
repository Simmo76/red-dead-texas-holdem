using System.Linq;
using CinematicPoker.Engine.AI;
using CinematicPoker.Engine.Coaching;
using CinematicPoker.Engine.Poker;
using NUnit.Framework;

namespace CinematicPoker.Engine.Tests
{
    [TestFixture]
    public class LiveCoachHighlightTests
    {
        // Photographed turn: 4♦ 9♥ with two pair, nines and fours.
        // Why-copy must ring the hole ranks and the named holding.
        [Test]
        public void TwoPairLeadRingsHoleRanksAndHandName()
        {
            var hole = new[] { "4d", "9h" };
            const string hand = "two pair, nines and fours";
            const string lead =
                "You have two pair, nines and fours. Bet for value — your chance of winning is about 90%.";

            var segments = CoachHighlightMarkup.SegmentLive(lead, hole, hand);
            string hot = string.Concat(segments.Where(s => s.Highlight).Select(s => s.Text));

            Assert.That(hot, Does.Contain("two pair").IgnoreCase);
            Assert.That(hot, Does.Contain("nines").IgnoreCase);
            Assert.That(hot, Does.Contain("fours").IgnoreCase);
            Assert.That(segments.Any(s => !s.Highlight && s.Text.Contains("You have")), Is.True);
            Assert.That(hot, Does.Not.Contain("90%"));
        }

        [Test]
        public void ExampleHandLabelDoesNotStealAHoleRank()
        {
            var hole = new[] { "Tc", "3c" };
            var segments = CoachHighlightMarkup.SegmentLive(
                "The extra cushion would dump King-Ten or suited Broadway for a single chip.",
                hole,
                null);
            string hot = string.Concat(segments.Where(s => s.Highlight).Select(s => s.Text));

            Assert.That(hot, Does.Not.Contain("Ten").IgnoreCase);
        }

        [Test]
        public void BoardPairDoesNotGlowTheBoardRank()
        {
            var hole = new[] { "5s", "9h" };
            const string hand =
                "only the board's pair of sevens with a nine kicker — not a pair from your hole cards";
            const string lead = "You have " + hand + ".";
            var segments = CoachHighlightMarkup.SegmentLive(lead, hole, hand);
            string hot = string.Concat(segments.Where(s => s.Highlight).Select(s => s.Text));

            Assert.That(hot, Does.Contain("nine").IgnoreCase);
            Assert.That(hot, Does.Not.Contain("seven").IgnoreCase);
            Assert.That(hot, Does.Not.Contain("pair").IgnoreCase);
        }

        [Test]
        public void HoleRankDoesNotLightAnUnrelatedWord()
        {
            var hole = new[] { "4d", "9h" };
            var segments = CoachHighlightMarkup.SegmentLive(
                "Make them pay to see the next card.",
                hole,
                "two pair, nines and fours");

            Assert.That(segments.All(s => !s.Highlight), Is.True);
        }

        [Test]
        public void AceHighNameStillRingsTheHoleAce()
        {
            var hole = new[] { "Ah", "Kd" };
            var segments = CoachHighlightMarkup.SegmentLive(
                "You have an ace-high flush.",
                hole,
                "an ace-high flush");
            string hot = string.Concat(segments.Where(s => s.Highlight).Select(s => s.Text));

            Assert.That(hot, Does.Contain("ace").IgnoreCase);
        }

        [Test]
        public void SuitedHoleCardsRingTheFlushSuit()
        {
            var hole = new[] { "Ac", "3c" };
            const string hand = "ace-three high with a club flush draw";
            var segments = CoachHighlightMarkup.SegmentLive(
                "You have ace-three high with a club flush draw.",
                hole,
                hand);
            string hot = string.Concat(segments.Where(s => s.Highlight).Select(s => s.Text));

            Assert.That(hot, Does.Contain("club").IgnoreCase);
            Assert.That(hot, Does.Contain("flush draw").IgnoreCase);
            Assert.That(hot, Does.Contain("ace").IgnoreCase);
        }

        [Test]
        public void AdvisorMarksTheDealtHoleCards()
        {
            var game = TestHelpers.CreateGame(new long[] { 1000, 1000 }, seed: 7);
            game.StartHand();
            DecisionContext ctx = DecisionContext.ForCurrentActor(game, 40);
            LiveCoachAdvice advice = LiveCoachAdvisor.Advise(ctx, new System.Random(1));

            Assert.IsNotNull(advice);
            // A fresh deal is preflop: the lesson is about both hole cards.
            if (ctx.Board == null || ctx.Board.Count < 3)
            {
                Assert.That(advice.HighlightCodes, Has.Count.EqualTo(2));
                Assert.That(
                    advice.HighlightCodes,
                    Is.EquivalentTo(ctx.HoleCards.Select(BestFiveCards.Code)));
            }
        }

        // Photographed river: Q♠ 2♠ on 6♥ T♣ A♣ T♦ A♦. The coach names
        // two pair, aces and tens — those four board cards, not the six.
        [Test]
        public void BoardTwoPairRingsTheAcesAndTens()
        {
            var hole = Cards("Qs", "2s");
            var board = Cards("6h", "Tc", "Ac", "Td", "Ad");
            var codes = LiveCoachBoardHighlights.Codes(hole, board, "two pair, aces and tens");

            Assert.That(codes, Is.EquivalentTo(new[] { "Tc", "Ac", "Td", "Ad" }));
            Assert.That(
                LiveCoachBoardHighlights.HoleCodes(hole, board, "two pair, aces and tens"),
                Is.Empty);
        }

        [Test]
        public void BoardTenJoinsAHolePairOfTens()
        {
            var hole = Cards("7s", "Th");
            var board = Cards("6c", "2d", "Ts");
            var codes = LiveCoachBoardHighlights.Codes(hole, board, "a pair of tens — top pair");

            Assert.That(codes, Is.EquivalentTo(new[] { "Ts" }));
            Assert.That(
                LiveCoachBoardHighlights.HoleCodes(hole, board, "a pair of tens — top pair"),
                Is.EquivalentTo(new[] { "Th" }));
        }

        [Test]
        public void BoardOnlyPairStaysOffTheHighlightList()
        {
            var hole = Cards("5s", "9h");
            var board = Cards("7c", "7d", "2h");
            var codes = LiveCoachBoardHighlights.Codes(
                hole,
                board,
                "only the board's pair of sevens with a nine kicker — not a pair from your hole cards");

            Assert.That(codes, Is.Empty);
            Assert.That(
                LiveCoachBoardHighlights.HoleCodes(
                    hole,
                    board,
                    "only the board's pair of sevens with a nine kicker — not a pair from your hole cards"),
                Is.EquivalentTo(new[] { "9h" }));
        }

        [Test]
        public void FlushDrawRingsTheBoardCardsOfThatSuit()
        {
            var hole = Cards("Ac", "3c");
            var board = Cards("6c", "8c", "6s");
            var codes = LiveCoachBoardHighlights.Codes(
                hole,
                board,
                "only the board's pair of sixes with an ace kicker — not a pair from your hole cards with a club flush draw");

            Assert.That(codes, Is.EquivalentTo(new[] { "6c", "8c" }));
            Assert.That(codes, Does.Not.Contain("6s"));
            Assert.That(
                LiveCoachBoardHighlights.HoleCodes(
                    hole,
                    board,
                    "only the board's pair of sixes with an ace kicker — not a pair from your hole cards with a club flush draw"),
                Is.EquivalentTo(new[] { "Ac", "3c" }));
        }

        [Test]
        public void PreflopLeavesTheBoardHighlightEmpty()
        {
            var codes = LiveCoachBoardHighlights.Codes(Cards("Ah", "Kd"), Cards(), null);
            Assert.That(codes, Is.Empty);
        }

        [Test]
        public void BoardRanksNamedByTheLessonGlowInTheCopy()
        {
            var hole = new[] { "Qs", "2s" };
            var board = new[] { "Tc", "Ac", "Td", "Ad" };
            const string hand = "two pair, aces and tens";
            var segments = CoachHighlightMarkup.SegmentLive(
                "You have two pair, aces and tens.",
                hole,
                hand,
                board);
            string hot = string.Concat(segments.Where(s => s.Highlight).Select(s => s.Text));

            Assert.That(hot, Does.Contain("two pair").IgnoreCase);
            Assert.That(hot, Does.Contain("aces").IgnoreCase);
            Assert.That(hot, Does.Contain("tens").IgnoreCase);
        }

        private static Card[] Cards(params string[] codes)
        {
            var cards = new Card[codes.Length];
            for (int i = 0; i < codes.Length; i++)
                cards[i] = Card.Parse(codes[i]);
            return cards;
        }
    }
}
