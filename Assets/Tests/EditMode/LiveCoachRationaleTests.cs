using CinematicPoker.Engine.Coaching;
using CinematicPoker.Engine.Poker;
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
            CoachLesson why = LiveCoachRationale.FacingFold(42, 40, 2);

            Assert.That(why.Lead, Does.Contain("barely clears").IgnoreCase);
            Assert.That(why.Lead, Does.Contain("too thin").IgnoreCase);
            Assert.That(why.Lead, Does.Contain("2 players"));
            Assert.That(why.Detail, Does.Contain("cushion").IgnoreCase);
            Assert.That(why.Detail, Does.Contain("40%"));
            Assert.That(why.Detail, Does.Contain("42%"));
            Assert.That(why.Lead + why.Detail, Does.Not.Contain("bad price").IgnoreCase);
            Assert.That(why.Lead, Does.Not.Contain("only win").IgnoreCase);
            Assert.That(why.Lead, Does.Not.Contain("needs better").IgnoreCase);
        }

        [Test]
        public void ShortFoldExplainsThePotDoesNotPayBack()
        {
            CoachLesson why = LiveCoachRationale.FacingFold(29, 38, 1);

            Assert.That(why.Lead, Does.Contain("paying you back").IgnoreCase);
            Assert.That(why.Lead, Does.Contain("one player").IgnoreCase);
            Assert.That(why.Lead, Does.Contain("fold").IgnoreCase);
            Assert.That(why.Detail, Does.Contain("38%"));
            Assert.That(why.Detail, Does.Contain("29%"));
            Assert.That(why.Lead, Does.Not.Contain("barely clears").IgnoreCase);
        }

        [Test]
        public void FatPriceFoldDoesNotSayBarelyBreakEven()
        {
            var shape = new LiveCoachFacingPolicy.RaiseShape(
                HandCategory.Pair, boardPaired: true, boardWet: false, facingRaise: false,
                boardCards: 4);

            CoachLesson why = LiveCoachRationale.FacingFold(60, 22, 1, shape);

            Assert.That(why.Lead + why.Detail, Does.Not.Contain("barely").IgnoreCase);
            Assert.That(why.Lead, Does.Contain("kicker").IgnoreCase);
            Assert.That(why.Detail, Does.Contain("22%"));
            Assert.That(why.Detail, Does.Contain("60%"));
        }

        [Test]
        public void AirFoldNamesTheMissingDrawNotAThinPrice()
        {
            var hole = new[] { Card.Parse("Jd"), Card.Parse("8h") };
            var board = new[]
            {
                Card.Parse("Ks"), Card.Parse("Ad"), Card.Parse("6d"), Card.Parse("4c")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            CoachLesson why = LiveCoachRationale.FacingFold(37, 31, 1, shape);

            Assert.That(why.Lead, Does.Contain("No pair").IgnoreCase);
            Assert.That(why.Lead + why.Detail, Does.Not.Contain("barely").IgnoreCase);
        }

        [Test]
        public void CallLeadNamesChipsAndDetailTeachesPotOdds()
        {
            CoachLesson why = LiveCoachRationale.FacingCall(22, 33, 30);

            Assert.That(why.Lead, Does.Contain("Calling $22"));
            Assert.That(why.Lead, Does.Contain("pot covers the price").IgnoreCase);
            Assert.That(why.Detail, Does.Contain("30 times out of 100"));
            Assert.That(why.Detail, Does.Contain("win about 33"));
            Assert.That(why.Detail, Does.Contain("break even").IgnoreCase);
        }

        [Test]
        public void PostflopCallLeadNamesTheHoldingFirst()
        {
            var hand = new LiveCoachHandContext(
                "a pair of sixes — bottom pair",
                "Queen and Ten are overcards. About 35% of random hands already hold a higher pair.",
                HandCategory.Pair,
                hasBoard: true);

            CoachLesson why = LiveCoachRationale.FacingCall(12, 60, 27, hand);

            Assert.That(why.Lead, Does.StartWith("You have a pair of sixes"));
            Assert.That(why.Lead, Does.Contain("Calling $12"));
            Assert.That(why.Detail, Does.Contain("overcards").IgnoreCase);
            Assert.That(why.Detail, Does.Contain("35%"));
        }

        [Test]
        public void RaiseAndUnopenedLessonsHaveLeadAndDetail()
        {
            CoachLesson raise = LiveCoachRationale.FacingRaise(70, 26);
            Assert.That(raise.Lead, Does.Contain("Raise for value"));
            Assert.That(raise.Detail, Does.Contain("70%"));
            Assert.That(raise.Detail, Does.Contain("26%"));
            Assert.That(raise.Detail, Does.Contain("drawing").IgnoreCase);

            CoachLesson bet = LiveCoachRationale.UnopenedBet(83);
            Assert.That(bet.Lead, Does.Contain("bet for value"));
            Assert.That(bet.Detail, Does.Contain("83 times out of 100"));
            Assert.That(bet.Detail, Does.Contain("Checking would gift").IgnoreCase);

            CoachLesson free = LiveCoachRationale.UnopenedCheck(45);
            Assert.That(free.Lead, Does.Contain("free card"));
            Assert.That(free.Detail, Does.Contain("45%"));

            CoachLesson weak = LiveCoachRationale.UnopenedCheck(20);
            Assert.That(weak.Lead, Does.Contain("Weak hand"));
            Assert.That(weak.Detail, Does.Contain("20%").Or.Contain("win about 20"));

            CoachLesson check = LiveCoachRationale.NoPrice(true);
            Assert.That(check.Lead, Does.Contain("check"));
            Assert.That(check.Detail, Is.Not.Empty);
        }

        // River with a made hand must never invent another card to wait for.
        [Test]
        public void RiverCheckNeverMentionsAFreeCard()
        {
            CoachLesson decent = LiveCoachRationale.UnopenedCheck(48, boardCards: 5);
            Assert.That(decent.Lead + decent.Detail, Does.Not.Contain("free card").IgnoreCase);
            Assert.That(decent.Lead + decent.Detail, Does.Contain("showdown").IgnoreCase);
            Assert.That(decent.Detail, Does.Contain("no next card").IgnoreCase);

            CoachLesson weak = LiveCoachRationale.UnopenedCheck(22, boardCards: 5);
            Assert.That(weak.Lead + weak.Detail, Does.Not.Contain("free card").IgnoreCase);
            Assert.That(weak.Detail, Does.Contain("five board cards").IgnoreCase);

            CoachLesson priced = LiveCoachRationale.NoPrice(true, boardCards: 5);
            Assert.That(priced.Lead + priced.Detail, Does.Not.Contain("free card").IgnoreCase);
            Assert.That(priced.Lead, Does.Contain("showdown").IgnoreCase);
        }

        // Hand #3853: board 2-3-4-5-6 straight, ATo — must not say "weak" or
        // invent a next card while equity sits around a chop (~40%).
        [Test]
        public void RiverStraightCheckDoesNotCallTheHandWeakOrInventACard()
        {
            var hand = new LiveCoachHandContext(
                "a nine-high straight", string.Empty, HandCategory.Straight, true);
            CoachLesson why = LiveCoachRationale.UnopenedCheck(
                40, boardCards: 5, HandCategory.Straight, hand);

            Assert.That(why.Lead, Does.Contain("You have a nine-high straight"));
            Assert.That(why.Lead, Does.Contain("strong made hand").IgnoreCase);
            Assert.That(why.Lead + why.Detail, Does.Not.Contain("Weak").IgnoreCase);
            Assert.That(why.Lead + why.Detail, Does.Not.Contain("free card").IgnoreCase);
            Assert.That(why.Lead + why.Detail, Does.Not.Contain("next card helps").IgnoreCase);
            Assert.That(why.Detail, Does.Contain("five board cards").IgnoreCase);
        }

        // Hand #3887: high-equity flush must not get the choppy "many hands
        // beat you" river-check copy if the action path still checks.
        [Test]
        public void HighEquityRiverFlushCheckDoesNotClaimManyHandsBeatYou()
        {
            var hand = new LiveCoachHandContext(
                "an ace-high flush", string.Empty, HandCategory.Flush, true);
            CoachLesson why = LiveCoachRationale.UnopenedCheck(
                89, boardCards: 5, HandCategory.Flush, hand);

            Assert.That(why.Lead, Does.Contain("flush").IgnoreCase);
            Assert.That(why.Lead + why.Detail, Does.Not.Contain("many hands").IgnoreCase);
            Assert.That(why.Lead + why.Detail, Does.Not.Contain("free card").IgnoreCase);
            Assert.That(why.Lead + why.Detail, Does.Not.Contain("not a clear favourite").IgnoreCase);
            Assert.That(why.Detail, Does.Contain("clear favourite").IgnoreCase);
        }

        // Hand #3981: 83% two pair must never be called "not a clear favourite".
        [Test]
        public void HighEquityRiverCheckNamesAClearFavourite()
        {
            var hand = new LiveCoachHandContext(
                "two pair, aces and eights", string.Empty, HandCategory.TwoPair, true);
            CoachLesson why = LiveCoachRationale.UnopenedCheck(
                83, boardCards: 5, HandCategory.TwoPair, hand);

            Assert.That(why.Lead, Does.Contain("two pair").IgnoreCase);
            Assert.That(why.Lead + why.Detail, Does.Not.Contain("not a clear favourite").IgnoreCase);
            Assert.That(why.Detail, Does.Contain("clear favourite").IgnoreCase);
            Assert.That(why.Detail, Does.Contain("83%"));
            Assert.That(why.Lead + why.Detail, Does.Not.Contain("free card").IgnoreCase);
        }

        [Test]
        public void AceKingCheapPreflopLessonRefusesFoldTeaching()
        {
            CoachLesson raise = LiveCoachRationale.AceKingCheapPreflop(raising: true);
            Assert.That(raise.Lead, Does.Contain("Ace-King").IgnoreCase);
            Assert.That(raise.Lead, Does.Contain("raise").IgnoreCase);
            Assert.That(raise.Lead, Does.Contain("limp-fold").IgnoreCase);
            Assert.That(raise.Detail, Does.Contain("dominates").IgnoreCase);

            CoachLesson call = LiveCoachRationale.AceKingCheapPreflop(raising: false);
            Assert.That(call.Lead, Does.Contain("Ace-King").IgnoreCase);
            Assert.That(call.Lead, Does.Contain("call").IgnoreCase);
        }

        [Test]
        public void CheapPreflopContinueDoesNotTeachAFold()
        {
            CoachLesson why = LiveCoachRationale.CheapPreflopContinue();
            Assert.That(why.Lead, Does.Contain("One big blind").IgnoreCase);
            Assert.That(why.Lead, Does.Contain("call").IgnoreCase);
            Assert.That(why.Lead + why.Detail, Does.Not.Contain("barely").IgnoreCase);
            Assert.That(why.Lead + why.Detail, Does.Not.Contain("too thin").IgnoreCase);
        }
    }
}
