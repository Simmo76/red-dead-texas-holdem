using CinematicPoker.Engine.Coaching;
using CinematicPoker.Engine.Poker;
using NUnit.Framework;

namespace CinematicPoker.Engine.Tests
{
    [TestFixture]
    public class LiveCoachHandNarrationTests
    {
        // Hand #5270 river: A♦5♥ on 4♦2♦K♠K♦9♦ — ace-high flush. The ace is
        // in hand, so no remaining hand makes a higher flush. Full houses
        // and quad kings can still beat it because the board is paired.
        [Test]
        public void Hand5270AceHighFlushIsNotWarnedAboutAHigherFlush()
        {
            var hole = new[] { Card.Parse("Ad"), Card.Parse("5h") };
            var board = new[]
            {
                Card.Parse("4d"), Card.Parse("2d"), Card.Parse("Ks"),
                Card.Parse("Kd"), Card.Parse("9d")
            };

            HandValue hero = HandEvaluator.Evaluate(hole, board);
            Assert.That(hero.Category, Is.EqualTo(HandCategory.Flush));
            Assert.That(LiveCoachHandNarration.IsNutFlush(hole, board, hero), Is.True);
            Assert.That(LiveCoachHandNarration.ApproxHigherFlushPercent(hole, board), Is.EqualTo(0));
            Assert.That(LiveCoachHandNarration.BetterFlushBeats(hole, board, hero), Is.False);

            LiveCoachHandContext quiet = LiveCoachHandNarration.From(hole, board, winPercent: 96);
            Assert.That(quiet.YouHave, Does.Contain("ace-high flush").IgnoreCase);
            Assert.That(quiet.RiskNote, Does.Not.Contain("higher flush").IgnoreCase);

            LiveCoachHandContext loud = LiveCoachHandNarration.From(hole, board, winPercent: 94);
            Assert.That(loud.RiskNote, Does.Contain("nut flush").IgnoreCase);
            Assert.That(loud.RiskNote, Does.Not.Contain("higher flush").IgnoreCase);
            Assert.That(loud.RiskNote, Does.Contain("full house").IgnoreCase);

            CoachLesson lesson = LiveCoachRationale.UnopenedBet(96, boardCards: 5, quiet);
            Assert.That(lesson.Lead, Does.Contain("ace-high flush").IgnoreCase);
            Assert.That(lesson.Detail, Does.Not.Contain("higher flush").IgnoreCase);
        }

        // Ace-high flush that a straight flush can still beat: A♦3♣ on
        // 5♦6♦7♦K♦2♣. 4♦8♦ makes 8-high straight flush.
        [Test]
        public void AceHighFlushStillNamesAStraightFlushWhenOneIsPossible()
        {
            var hole = new[] { Card.Parse("Ad"), Card.Parse("3c") };
            var board = new[]
            {
                Card.Parse("5d"), Card.Parse("6d"), Card.Parse("7d"),
                Card.Parse("Kd"), Card.Parse("2c")
            };

            HandValue hero = HandEvaluator.Evaluate(hole, board);
            Assert.That(hero.Category, Is.EqualTo(HandCategory.Flush));
            Assert.That(LiveCoachHandNarration.IsNutFlush(hole, board, hero), Is.False);
            Assert.That(LiveCoachHandNarration.ApproxHigherFlushPercent(hole, board), Is.EqualTo(0));

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 90);
            Assert.That(hand.YouHave, Does.Contain("ace-high flush").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("straight flush").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Not.Contain("higher flush").IgnoreCase);
        }

        // Ace on the board: a ten-high flush is ace-high only because the
        // ace is shared. A king of that suit still makes a higher flush.
        [Test]
        public void AceOnBoardFlushStillWarnsHigherFlush()
        {
            var hole = new[] { Card.Parse("2s"), Card.Parse("Ts") };
            var board = new[]
            {
                Card.Parse("As"), Card.Parse("7h"), Card.Parse("8s"),
                Card.Parse("9s"), Card.Parse("3d")
            };

            HandValue hero = HandEvaluator.Evaluate(hole, board);
            Assert.That(hero.Category, Is.EqualTo(HandCategory.Flush));
            Assert.That(LiveCoachHandNarration.IsNutFlush(hole, board, hero), Is.False);

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 70);
            Assert.That(hand.RiskNote, Does.Contain("higher flush").IgnoreCase);
        }

        // Diamond ace + gutshot used to skip the nut-flush note, which only
        // fired for hearts.
        [Test]
        public void DiamondAceGutshotNamesNutFlushDraw()
        {
            var hole = new[] { Card.Parse("Ad"), Card.Parse("Kd") };
            var board = new[]
            {
                Card.Parse("Qd"), Card.Parse("Td"), Card.Parse("9c")
            };

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 55);
            Assert.That(hand.RiskNote, Does.Contain("nut flush").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("diamond").IgnoreCase);
        }

        // Board Q♠J♥A♦K♥T♣ is the nut straight. Every other hand chops, so
        // the coach must not say a higher straight or a flush can beat it.
        [Test]
        public void BoardBroadwayStraightDoesNotWarnHigherStraightOrFlush()
        {
            var hole = new[] { Card.Parse("8d"), Card.Parse("3s") };
            var board = new[]
            {
                Card.Parse("Qs"), Card.Parse("Jh"), Card.Parse("Ad"),
                Card.Parse("Kh"), Card.Parse("Tc")
            };

            HandValue hero = HandEvaluator.Evaluate(hole, board);
            Assert.That(hero.Category, Is.EqualTo(HandCategory.Straight));
            Assert.That(LiveCoachHandNarration.BetterStraightBeats(hole, board, hero), Is.False);

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 50);
            Assert.That(hand.YouHave, Does.Contain("straight").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("chop").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Not.Contain("can still beat").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Not.Contain("higher straight").IgnoreCase);
        }

        // Ten-high straight on T-9-8-2-3: jack-high is still possible, and a
        // flush is not, so the warning must name the straight only.
        [Test]
        public void VulnerableStraightWarnsHigherStraightWithoutInventingAFlush()
        {
            var hole = new[] { Card.Parse("7h"), Card.Parse("6d") };
            var board = new[]
            {
                Card.Parse("Tc"), Card.Parse("9s"), Card.Parse("8h"),
                Card.Parse("2c"), Card.Parse("3d")
            };

            HandValue hero = HandEvaluator.Evaluate(hole, board);
            Assert.That(hero.Category, Is.EqualTo(HandCategory.Straight));
            Assert.That(LiveCoachHandNarration.BetterStraightBeats(hole, board, hero), Is.True);

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 70);
            Assert.That(hand.RiskNote, Does.Contain("higher straight").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Not.Contain("flush").IgnoreCase);
        }

        // Hand #4125 turn: 2♠ T♠ on A♠ 7♥ 8♠ 9♠ — made flush, not the nuts.
        [Test]
        public void FlushHandNamesFlushAndWarnsHigherFlush()
        {
            var hole = new[] { Card.Parse("2s"), Card.Parse("Ts") };
            var board = new[]
            {
                Card.Parse("As"), Card.Parse("7h"), Card.Parse("8s"), Card.Parse("9s")
            };

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 97);

            Assert.That(hand.YouHave, Does.Contain("flush").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("ace-high").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("higher flush").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Match(@"\d+%"));

            CoachLesson lesson = LiveCoachRationale.UnopenedBet(97, boardCards: 4, hand);
            Assert.That(lesson.Lead, Does.StartWith("You have"));
            Assert.That(lesson.Lead, Does.Contain("flush").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("higher flush").IgnoreCase);
        }

        // Hand #4130 flop: 8♦ 6♦ on 6♣ Q♣ T♥ — called $12, later lost to
        // Jesse's queens full (2♣ Q♥). Coach must name bottom sixes and the
        // full-house crush class up front.
        [Test]
        public void Hand4130BottomPairNamesSixesAndWarnsOvercards()
        {
            var hole = new[] { Card.Parse("8d"), Card.Parse("6d") };
            var board = new[]
            {
                Card.Parse("6c"), Card.Parse("Qc"), Card.Parse("Th")
            };

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 60);

            Assert.That(hand.YouHave, Does.Contain("pair of sixes").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("under overcards").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("higher cards").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("Queen").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("Ten").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("higher pair").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("full house").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Match(@"\d+%"));

            CoachLesson lesson = LiveCoachRationale.FacingCall(12, 60, 27, hand);
            Assert.That(lesson.Lead, Does.Contain("pair of sixes").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("higher cards").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("full house").IgnoreCase);
        }

        // River JJ on Q-Q-K: small value bet names queens+jacks and Queen risk.
        [Test]
        public void RiverQueensAndJacksValueBetNamesPairedBoardRisk()
        {
            var hole = new[] { Card.Parse("Jd"), Card.Parse("Jh") };
            var board = new[]
            {
                Card.Parse("6d"), Card.Parse("Ks"), Card.Parse("Qd"),
                Card.Parse("5h"), Card.Parse("Qs")
            };

            LiveCoachHandContext hand = LiveCoachHandNarration.From(
                hole, board, winPercent: 59, opponents: 2);
            CoachLesson lesson = LiveCoachRationale.UnopenedBet(59, boardCards: 5, hand);

            Assert.That(hand.YouHave, Does.Contain("queens").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("jacks").IgnoreCase);
            Assert.That(lesson.Lead, Does.StartWith("You have two pair"));
            Assert.That(lesson.Lead, Does.Contain("Bet small for value").IgnoreCase);
            Assert.That(lesson.Lead, Does.Not.Contain("equity").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("board is paired").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("queens").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("three queens").IgnoreCase
                .Or.Contain("full house").IgnoreCase);
        }

        // Flop Q♠J♥ on 9♦2♣Q♣ BET: pair of queens, highest pair, win-chance %.
        [Test]
        public void TopPairQueensValueBetNamesHighestPairAndWinChance()
        {
            var hole = new[] { Card.Parse("Qs"), Card.Parse("Jh") };
            var board = new[]
            {
                Card.Parse("9d"), Card.Parse("2c"), Card.Parse("Qc")
            };

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 76);
            CoachLesson lesson = LiveCoachRationale.UnopenedBet(76, boardCards: 3, hand);

            Assert.That(hand.YouHave, Does.Contain("pair of queens").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("highest pair out there").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("two pair").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("Jack").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("three queens").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("overpair").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("set").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("club").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Not.Contain("Better pairs, two pair, and sets are common beaters").IgnoreCase);
            Assert.That(lesson.Lead, Does.StartWith("You have a pair of queens"));
            Assert.That(lesson.Lead, Does.Contain("highest pair out there").IgnoreCase);
            Assert.That(lesson.Lead, Does.Contain("Bet for value").IgnoreCase);
            Assert.That(lesson.Lead, Does.Contain("chance of winning is about 76%").IgnoreCase);
            Assert.That(lesson.Lead + lesson.Detail, Does.Not.Contain("equity").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("two pair").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("Jack").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("76 times").IgnoreCase
                .Or.Contain("win about 76").IgnoreCase);
        }

        // Flop T♦9♠ on J♠8♦3♦ CALL $18: open-ended straight (7 or Q) — not bare "worth it".
        [Test]
        public void TenNineOpenEndedCallNamesPossibleStraight()
        {
            var hole = new[] { Card.Parse("Td"), Card.Parse("9s") };
            var board = new[]
            {
                Card.Parse("Js"), Card.Parse("8d"), Card.Parse("3d")
            };

            Assert.That(LiveCoachBoard.HasOpenEndedStraightDraw(hole, board), Is.True);
            Assert.That(
                LiveCoachBoard.TryOpenEndedCompletingRanks(hole, board, out Rank lo, out Rank hi),
                Is.True);
            Assert.That(lo, Is.EqualTo(Rank.Seven));
            Assert.That(hi, Is.EqualTo(Rank.Queen));

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 43);
            CoachLesson lesson = LiveCoachRationale.FacingCall(18, 43, 27, hand);

            Assert.That(hand.YouHave, Does.Contain("open-ended straight").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("Seven").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("Queen").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("possible straight").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("Seven").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("Queen").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("Two cards are still to come").IgnoreCase);
            Assert.That(lesson.Lead, Does.StartWith("You have"));
            Assert.That(lesson.Lead, Does.Contain("open-ended straight").IgnoreCase);
            Assert.That(lesson.Lead, Does.Contain("priced by those draws").IgnoreCase);
            Assert.That(lesson.Lead, Does.Not.Contain("is worth it").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("possible straight").IgnoreCase);
        }

        // Turn A♥K♦ on Q♥T♣9♥5♥: nut heart flush draw + Jack gutshot — name both.
        [Test]
        public void AceKingFlushAndGutshotCallNamesHeartsAndJack()
        {
            var hole = new[] { Card.Parse("Ah"), Card.Parse("Kd") };
            var board = new[]
            {
                Card.Parse("Qh"), Card.Parse("Tc"), Card.Parse("9h"), Card.Parse("5h")
            };

            Assert.That(LiveCoachBoard.HasFlushDraw(hole, board), Is.True);
            Assert.That(LiveCoachBoard.TryFlushDrawSuit(hole, board, out Suit suit), Is.True);
            Assert.That(suit, Is.EqualTo(Suit.Hearts));
            Assert.That(LiveCoachBoard.HasGutshotStraightDraw(hole, board), Is.True);

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 59);
            CoachLesson lesson = LiveCoachRationale.FacingCall(127, 59, 30, hand);

            Assert.That(hand.YouHave, Does.Contain("flush draw").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("heart").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("inside straight").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("Jack").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("heart").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("nut flush").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("Jack").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("One card is still to come").IgnoreCase);
            Assert.That(lesson.Lead, Does.StartWith("You have"));
            Assert.That(lesson.Lead, Does.Contain("flush draw").IgnoreCase);
            Assert.That(lesson.Lead, Does.Contain("heart").IgnoreCase);
            Assert.That(lesson.Lead, Does.Contain("inside straight").IgnoreCase);
            Assert.That(lesson.Lead, Does.Contain("Jack").IgnoreCase);
            Assert.That(lesson.Lead, Does.Contain("priced by those draws").IgnoreCase);
            Assert.That(lesson.Lead, Does.Not.Contain("is worth it").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("flush").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("heart").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("nut flush").IgnoreCase);
        }

        // A♥K♦ on Q♥T♣9♥ facing a bet: name the Jack gutshot + two cards to come.
        [Test]
        public void AceKingGutshotOnQueenTenNineNamesInsideStraight()
        {
            var hole = new[] { Card.Parse("Ah"), Card.Parse("Kd") };
            var board = new[]
            {
                Card.Parse("Qh"), Card.Parse("Tc"), Card.Parse("9h")
            };

            Assert.That(LiveCoachBoard.HasGutshotStraightDraw(hole, board), Is.True);
            Assert.That(LiveCoachBoard.TryGutshotCompletingRank(hole, board, out Rank need), Is.True);
            Assert.That(need, Is.EqualTo(Rank.Jack));

            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);
            Assert.That(shape.IsAir, Is.False);
            Assert.That(shape.HasGutshotStraightDraw, Is.True);

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 59);
            Assert.That(hand.YouHave, Does.Contain("inside straight").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("Jack").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("Jack").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("Two cards are still to come").IgnoreCase);

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.59,
                potOdds: 0.30,
                tightness: 0.55,
                riskTolerance: 0.45,
                canRaise: true,
                shape);
            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));

            CoachLesson call = LiveCoachRationale.FacingCall(52, 59, 30, hand);
            Assert.That(call.Lead, Does.StartWith("You have"));
            Assert.That(call.Lead, Does.Contain("inside straight").IgnoreCase);
            Assert.That(call.Detail, Does.Contain("Jack").IgnoreCase);
            Assert.That(call.Detail, Does.Contain("Two cards are still to come").IgnoreCase);
            Assert.That(call.Lead + call.Detail, Does.Not.Contain("no real draw").IgnoreCase);
        }

        // Pocket JJ on 6♦K♠Q♦ check: name jacks + two overcards, free card.
        [Test]
        public void PocketJacksUnderKingQueenCheckNamesOvercards()
        {
            var hole = new[] { Card.Parse("Jd"), Card.Parse("Jh") };
            var board = new[]
            {
                Card.Parse("6d"), Card.Parse("Ks"), Card.Parse("Qd")
            };

            LiveCoachHandContext hand = LiveCoachHandNarration.From(
                hole, board, winPercent: 54, opponents: 2);
            CoachLesson lesson = LiveCoachRationale.UnopenedCheck(
                54, boardCards: 3, HandCategory.Pair, hand);

            Assert.That(hand.YouHave, Does.Contain("pair of jacks").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("under overcards").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("2 higher cards").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("King").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("Queen").IgnoreCase);
            Assert.That(lesson.Lead, Does.StartWith("You have a pair of jacks"));
            Assert.That(lesson.Lead, Does.Contain("Decent hand").IgnoreCase);
            Assert.That(lesson.Lead, Does.Contain("higher cards out there").IgnoreCase);
            Assert.That(lesson.Lead, Does.Contain("free card").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("higher cards").IgnoreCase);
        }

        // J♥Q♦ on 3♣J♠A♥ value-bet: name jacks + Ace, and the tight
        // "Ace or pocket QQ+" chance (not vague "or better").
        [Test]
        public void SecondPairJacksUnderAceNamesAceOrOverpairChance()
        {
            var hole = new[] { Card.Parse("Jh"), Card.Parse("Qd") };
            var board = new[]
            {
                Card.Parse("3c"), Card.Parse("Js"), Card.Parse("Ah")
            };

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 79);
            CoachLesson lesson = LiveCoachRationale.UnopenedBet(79, boardCards: 3, hand);

            Assert.That(hand.YouHave, Does.Contain("pair of jacks").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("second pair").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("higher card out there, the Ace").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("only about").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Match(@"only about \d+%"));
            Assert.That(hand.RiskNote, Does.Contain("an Ace").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("pocket pair higher than jacks").IgnoreCase);
            Assert.That(lesson.Lead, Does.StartWith("You have a pair of jacks"));
            Assert.That(lesson.Detail, Does.StartWith("There is a higher card out there, the Ace"));
            Assert.That(lesson.Detail, Does.Contain("win about 79").IgnoreCase
                .Or.Contain("79 times").IgnoreCase);
        }

        // Same hand facing a bet on the turn (A-J-3-6): RAISE TO $414 roast —
        // must name jacks and explain the fat raise in plain English.
        [Test]
        public void SecondPairJacksFacingRaiseExplainsFatValueRaise()
        {
            var hole = new[] { Card.Parse("Jh"), Card.Parse("Qd") };
            var board = new[]
            {
                Card.Parse("3c"), Card.Parse("Js"), Card.Parse("Ah"), Card.Parse("6c")
            };

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 78);
            CoachLesson lesson = LiveCoachRationale.FacingRaise(78, 26, hand);

            Assert.That(lesson.Lead, Does.StartWith("You have a pair of jacks"));
            Assert.That(lesson.Lead, Does.Contain("Raise for value").IgnoreCase);
            Assert.That(lesson.Lead, Does.Contain("overcard").IgnoreCase);
            Assert.That(lesson.Detail, Does.StartWith("There is a higher card out there, the Ace"));
            Assert.That(lesson.Detail, Does.Contain("only about").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("pocket pair higher than jacks").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("26%").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("78%").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("value").IgnoreCase);
        }

        // Learner phrasing: 5♦9♣ on 9♥ K♣ Q♥ A♥ — pair of nines under three
        // overcards, with a plain-English higher-pair percent.
        [Test]
        public void BottomNinesUnderAceKingQueenSpeaksEnglish()
        {
            var hole = new[] { Card.Parse("5d"), Card.Parse("9c") };
            var board = new[]
            {
                Card.Parse("9h"), Card.Parse("Kc"), Card.Parse("Qh"), Card.Parse("Ah")
            };

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 49);
            CoachLesson lesson = LiveCoachRationale.FacingCall(94, 49, 31, hand);

            Assert.That(lesson.Lead, Does.StartWith("You have a pair of nines"));
            Assert.That(lesson.Lead, Does.Contain("big call with a vulnerable pair").IgnoreCase);
            Assert.That(lesson.Lead, Does.Not.Contain("is worth it").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("3 higher cards").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("Ace").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("King").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("Queen").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("higher pair").IgnoreCase);
            Assert.That(lesson.Detail, Does.Match(@"About \d+% of the time your opponent"));
        }

        // River $244 call: 5♦9♣ on 9♥ K♣ Q♥ A♥ 3♦ — skim lead must warn.
        [Test]
        public void RiverBigCallWithBottomNinesWarnsInLead()
        {
            var hole = new[] { Card.Parse("5d"), Card.Parse("9c") };
            var board = new[]
            {
                Card.Parse("9h"), Card.Parse("Kc"), Card.Parse("Qh"),
                Card.Parse("Ah"), Card.Parse("3d")
            };

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 51);
            CoachLesson lesson = LiveCoachRationale.FacingCall(244, 51, 31, hand);

            Assert.That(hand.YouHave, Does.Contain("bottom pair under overcards").IgnoreCase);
            Assert.That(lesson.Lead, Does.Contain("Calling $244"));
            Assert.That(lesson.Lead, Does.Contain("big call with a vulnerable pair").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("3 higher cards").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("higher pair").IgnoreCase);
        }

        // J♥Q♦ on 3♣J♠A♥6♣A♣ calling $740 at 83%: must NOT say "worth it"
        // without naming aces+jacks and trips/boat on the paired aces.
        [Test]
        public void TwoPairAcesAndJacksBigCallWarnsPairedBoard()
        {
            var hole = new[] { Card.Parse("Jh"), Card.Parse("Qd") };
            var board = new[]
            {
                Card.Parse("3c"), Card.Parse("Js"), Card.Parse("Ah"),
                Card.Parse("6c"), Card.Parse("Ac")
            };

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 83);
            CoachLesson lesson = LiveCoachRationale.FacingCall(740, 83, 27, hand);

            Assert.That(hand.YouHave, Does.Contain("two pair").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("aces").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("jacks").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("paired").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("aces").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("three aces").IgnoreCase
                .Or.Contain("full house").IgnoreCase);
            Assert.That(lesson.Lead, Does.StartWith("You have two pair"));
            Assert.That(lesson.Lead, Does.Not.Contain("is worth it").IgnoreCase);
            Assert.That(lesson.Lead, Does.Contain("board is paired").IgnoreCase);
            Assert.That(lesson.Detail, Does.StartWith("The board is paired"));
            Assert.That(lesson.Detail, Does.Contain("full house").IgnoreCase);
        }

        // Hand #4130 river: 8♦ 6♦ on 6♣ Q♣ T♥ 2♦ Q♠ — two pair queens+sixes,
        // still crushed by queens full (Jesse 2♣ Q♥).
        [Test]
        public void Hand4130RiverTwoPairWarnsFullHouseOnPairedQueens()
        {
            var hole = new[] { Card.Parse("8d"), Card.Parse("6d") };
            var board = new[]
            {
                Card.Parse("6c"), Card.Parse("Qc"), Card.Parse("Th"),
                Card.Parse("2d"), Card.Parse("Qs")
            };

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 18);

            Assert.That(hand.YouHave, Does.Contain("two pair").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("queens").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("sixes").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("full house").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Match(@"\d+%"));

            CoachLesson lesson = LiveCoachRationale.FacingCall(65, 18, 30, hand);
            Assert.That(lesson.Lead, Does.Contain("two pair").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("full house").IgnoreCase);
        }

        // User example style: 8♠ 7♦ on 5♠ A♥ 8♦ A♠ — two pair aces and eights.
        [Test]
        public void TwoPairNamesAcesAndEightsAndWarnsOnPairedBoard()
        {
            var hole = new[] { Card.Parse("8s"), Card.Parse("7d") };
            var board = new[]
            {
                Card.Parse("5s"), Card.Parse("Ah"), Card.Parse("8d"), Card.Parse("As")
            };

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 77);

            Assert.That(hand.YouHave, Does.Contain("two pair").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("aces").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("eights").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("full house").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Match(@"\d+%"));

            CoachLesson lesson = LiveCoachRationale.UnopenedBet(77, boardCards: 4, hand);
            Assert.That(lesson.Lead, Does.Contain("two pair").IgnoreCase);
            Assert.That(lesson.Lead, Does.Contain("You have"));
        }

        [Test]
        public void PreflopDoesNotInventABoardHandName()
        {
            var hole = new[] { Card.Parse("As"), Card.Parse("Kd") };
            LiveCoachHandContext hand = LiveCoachHandNarration.From(
                hole, board: null, winPercent: 65);

            Assert.That(hand.HasName, Is.False);
            Assert.That(hand.YouHave, Is.Empty);
        }

        // Hand #4136: A♣7♠ on K♣3♠2♠3♦ — only the board's threes.
        [Test]
        public void Hand4136BoardPairOnlyNamesSharedPairNotAMadePair()
        {
            var hole = new[] { Card.Parse("Ac"), Card.Parse("7s") };
            var board = new[]
            {
                Card.Parse("Kc"), Card.Parse("3s"), Card.Parse("2s"), Card.Parse("3d")
            };

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 35);

            Assert.That(hand.YouHave, Does.Contain("board's pair").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("threes").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("ace kicker").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("not a pair from your hole").IgnoreCase);
        }

        // Flop A♣3♣ on 6♣8♣6♠: board's sixes + ace-high club flush draw — must
        // name *your* draw, not only opponent "possible club flush" texture.
        [Test]
        public void BoardPairWithAceHighClubFlushDrawNamesHeroDrawAndNuts()
        {
            var hole = new[] { Card.Parse("Ac"), Card.Parse("3c") };
            var board = new[]
            {
                Card.Parse("6c"), Card.Parse("8c"), Card.Parse("6s")
            };

            Assert.That(LiveCoachBoard.HasFlushDraw(hole, board), Is.True);
            Assert.That(LiveCoachBoard.TryFlushDrawSuit(hole, board, out Suit suit), Is.True);
            Assert.That(suit, Is.EqualTo(Suit.Clubs));

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 55);
            CoachLesson lesson = LiveCoachRationale.UnopenedCheck(
                55, boardCards: 3, HandCategory.Pair, hand);

            Assert.That(hand.YouHave, Does.Contain("board's pair").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("sixes").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("club flush draw").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("club").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("away from a flush").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("ace-high").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("nut flush").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("Two cards are still to come").IgnoreCase);
            Assert.That(lesson.Lead, Does.Contain("club flush draw").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("ace-high").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("nut flush").IgnoreCase);
        }

        // River K♥A♦ on 8♣K♣T♥3♥J♠: top pair — name Q9 straight, never invent
        // "club flush if another club comes" with five cards out.
        [Test]
        public void RiverTopPairKingsNamesStraightNotFutureClubFlush()
        {
            var hole = new[] { Card.Parse("Kh"), Card.Parse("Ad") };
            var board = new[]
            {
                Card.Parse("8c"), Card.Parse("Kc"), Card.Parse("Th"),
                Card.Parse("3h"), Card.Parse("Js")
            };

            Assert.That(LiveCoachBoard.HasMadeStraightThreat(board), Is.True);
            Assert.That(LiveCoachBoard.MaxSuitCount(board), Is.EqualTo(2));

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 89);
            CoachLesson lesson = LiveCoachRationale.UnopenedBet(89, boardCards: 5, hand);

            Assert.That(hand.YouHave, Does.Contain("pair of kings").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("straight").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Not.Contain("flush if another").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Not.Contain("if more").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("straight").IgnoreCase);
            Assert.That(lesson.Detail, Does.Not.Contain("flush if another").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("no later card").IgnoreCase);
        }

        // Hand #4204 flop: 6♣2♦ on 3♥6♥9♥ — second pair must name three hearts.
        [Test]
        public void Hand4204SecondPairNamesThreeHeartsOutThere()
        {
            var hole = new[] { Card.Parse("6c"), Card.Parse("2d") };
            var board = new[]
            {
                Card.Parse("3h"), Card.Parse("6h"), Card.Parse("9h")
            };

            Assert.That(LiveCoachBoard.IsFlushHeavy(board), Is.True);

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 52);
            CoachLesson lesson = LiveCoachRationale.UnopenedCheck(
                52, boardCards: 3, HandCategory.Pair, hand);

            Assert.That(hand.YouHave, Does.Contain("pair of sixes").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("three hearts").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("flush").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("three hearts").IgnoreCase);
        }

        // Hand #4165 flop: 9♣4♣ on 5♣K♣9♥ — second pair under King still names
        // the possible club flush (overcard copy used to skip texture) and
        // hero's own club flush draw.
        [Test]
        public void Hand4165SecondPairUnderKingNamesPossibleClubFlush()
        {
            var hole = new[] { Card.Parse("9c"), Card.Parse("4c") };
            var board = new[]
            {
                Card.Parse("5c"), Card.Parse("Kc"), Card.Parse("9h")
            };

            Assert.That(LiveCoachBoard.HasFlushDraw(hole, board), Is.True);

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 72);
            CoachLesson lesson = LiveCoachRationale.FacingRaise(72, 26, hand);

            Assert.That(hand.YouHave, Does.Contain("pair of nines").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("club flush draw").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("King").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("club").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("flush").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("away from a flush").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Not.Contain("nut flush").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("flush").IgnoreCase);
            Assert.That(lesson.Lead, Does.Contain("club flush draw").IgnoreCase);
        }

        // Hand #4194 river: 6♥6♠ on Q♥K♣J♣5♣7♣ — no "later streets"; name the
        // four-club flush and makeable straight for the opponent.
        [Test]
        public void Hand4194RiverUnderpairNamesClubFlushAndStraightNotLaterStreets()
        {
            var hole = new[] { Card.Parse("6h"), Card.Parse("6s") };
            var board = new[]
            {
                Card.Parse("Qh"), Card.Parse("Kc"), Card.Parse("Jc"),
                Card.Parse("5c"), Card.Parse("7c")
            };

            Assert.That(LiveCoachBoard.MaxSuitCount(board), Is.EqualTo(4));
            Assert.That(LiveCoachBoard.HasMadeStraightThreat(board), Is.True);

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 27);
            CoachLesson lesson = LiveCoachRationale.UnopenedCheck(
                27, boardCards: 5, HandCategory.Pair, hand);

            Assert.That(hand.YouHave, Does.Contain("pair of sixes").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Not.Contain("Later streets").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("club").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("flush").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("straight").IgnoreCase);
            Assert.That(lesson.Detail, Does.Not.Contain("Later streets").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("flush").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("straight").IgnoreCase);
        }

        // Hand #4428 river: T♥Q♦ on 4♣Q♠T♣9♣3♣ — two pair on a four-club
        // board. Coach used to say only "sets and better two pair" and omit
        // the flush (anyone with a club already has one).
        [Test]
        public void Hand4428RiverTwoPairOnFourClubsNamesClubFlush()
        {
            var hole = new[] { Card.Parse("Th"), Card.Parse("Qd") };
            var board = new[]
            {
                Card.Parse("4c"), Card.Parse("Qs"), Card.Parse("Tc"),
                Card.Parse("9c"), Card.Parse("3c")
            };

            Assert.That(LiveCoachBoard.MaxSuitCount(board), Is.EqualTo(4));

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 60);
            CoachLesson lesson = LiveCoachRationale.UnopenedBet(60, boardCards: 5, hand);

            Assert.That(hand.YouHave, Does.Contain("queens").IgnoreCase);
            Assert.That(hand.YouHave, Does.Contain("tens").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("set").IgnoreCase
                .Or.Contain("Sets").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("club").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("flush").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Not.Contain("if another").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Not.Contain("flush draw").IgnoreCase);
            Assert.That(lesson.Lead, Does.Contain("two pair").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("club").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("flush").IgnoreCase);
        }

        // Hand #5348 turn: Q♥Q♦ on 6♥2♥T♥Q♣ — set of queens, ~94% versus
        // random. Coach called correctly and never said two hearts is a flush.
        [Test]
        public void Hand5348TurnSetOfQueensNamesTwoHeartFlush()
        {
            var hole = new[] { Card.Parse("Qh"), Card.Parse("Qd") };
            var board = new[]
            {
                Card.Parse("6h"), Card.Parse("2h"), Card.Parse("Th"),
                Card.Parse("Qc")
            };

            Assert.That(LiveCoachBoard.MaxSuitCount(board), Is.EqualTo(3));
            Assert.That(HandEvaluator.Evaluate(hole, board).Category,
                Is.EqualTo(HandCategory.ThreeOfAKind));
            Assert.That(LiveCoachBoard.HasFlushDraw(hole, board), Is.True);

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 94);
            CoachLesson lesson = LiveCoachRationale.FacingCall(53, 94, 29, hand);

            Assert.That(hand.YouHave, Does.Contain("set of queens").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("two hearts").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("flush").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("away from a flush").IgnoreCase);
            Assert.That(lesson.Lead, Does.Contain("set of queens").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("two hearts").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("flush").IgnoreCase);
        }

        // Same set on a blank river: still name the made flush if they hold
        // two hearts. Do not invent a later card.
        [Test]
        public void Hand5348RiverSetOfQueensNamesTwoHeartFlushNotADraw()
        {
            var hole = new[] { Card.Parse("Qh"), Card.Parse("Qd") };
            var board = new[]
            {
                Card.Parse("6h"), Card.Parse("2h"), Card.Parse("Th"),
                Card.Parse("Qc"), Card.Parse("3d")
            };

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 95);
            CoachLesson lesson = LiveCoachRationale.UnopenedCheck(
                95, boardCards: 5, HandCategory.ThreeOfAKind, hand);

            Assert.That(hand.RiskNote, Does.Contain("two hearts").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("flush").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Not.Contain("flush draw").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Not.Contain("away from a flush").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("two hearts").IgnoreCase);
            Assert.That(lesson.Detail, Does.Not.Contain("flush if another").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("no next card").IgnoreCase);
        }

        // Hand #5356 flop: K♦J♠ on Q♣4♣9♣. The gutshot note used to skip
        // the three clubs, so a one-club flush draw was never named.
        [Test]
        public void Hand5356FlopGutshotNamesThreeClubFlushThreat()
        {
            var hole = new[] { Card.Parse("Kd"), Card.Parse("Js") };
            var board = new[]
            {
                Card.Parse("Qc"), Card.Parse("4c"), Card.Parse("9c")
            };

            Assert.That(LiveCoachBoard.MaxSuitCount(board), Is.EqualTo(3));
            Assert.That(HandEvaluator.Evaluate(hole, board).Category,
                Is.EqualTo(HandCategory.HighCard));

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 35);
            CoachLesson lesson = LiveCoachRationale.UnopenedCheck(
                35, boardCards: 3, HandCategory.HighCard, hand);

            Assert.That(hand.YouHave, Does.Contain("inside straight").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("Ten").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("three clubs").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("flush draw").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("three clubs").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("flush").IgnoreCase);
        }

        // Hand #5356 river: same king-jack, board Q♣4♣9♣5♥A♣. Four clubs
        // are out, so one club is already a flush — not a draw.
        [Test]
        public void Hand5356RiverAceHighNamesClubFlushNotADraw()
        {
            var hole = new[] { Card.Parse("Kd"), Card.Parse("Js") };
            var board = new[]
            {
                Card.Parse("Qc"), Card.Parse("4c"), Card.Parse("9c"),
                Card.Parse("5h"), Card.Parse("Ac")
            };

            Assert.That(LiveCoachBoard.MaxSuitCount(board), Is.EqualTo(4));

            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 18);
            CoachLesson lesson = LiveCoachRationale.UnopenedCheck(
                18, boardCards: 5, HandCategory.HighCard, hand);

            Assert.That(hand.YouHave, Does.Contain("ace high").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("club").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("flush").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Contain("already has one").IgnoreCase);
            Assert.That(hand.RiskNote, Does.Not.Contain("flush draw").IgnoreCase);
            Assert.That(lesson.Lead, Does.Contain("ace high").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("flush").IgnoreCase);
            Assert.That(lesson.Detail, Does.Not.Contain("flush draw").IgnoreCase);
            Assert.That(lesson.Detail, Does.Contain("no later card").IgnoreCase);
        }
    }
}
