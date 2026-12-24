using System.Collections.Generic;
using CinematicPoker.Engine.AI;
using CinematicPoker.Engine.Coaching;
using CinematicPoker.Engine.Poker;
using NUnit.Framework;

namespace CinematicPoker.Engine.Tests
{
    [TestFixture]
    public class CoachRoastLintTests
    {
        [Test]
        public void RiverFreeCardCopyFails()
        {
            var advice = Advice("CHECK", "check", 40,
                "Weak hand. Check for free and only put chips in if the next card helps.",
                "See a free card.");
            var facts = Facts(boardCards: 5, category: HandCategory.Straight);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "river-free-card"), Is.Not.Null);
            Assert.That(Id(flags, "river-next-card"), Is.Not.Null);
            Assert.That(Id(flags, "strong-called-weak"), Is.Not.Null);
        }

        [Test]
        public void RiverLaterStreetsAndFutureFlushCopyFails()
        {
            var advice = Advice("CHECK", "check", 27,
                "You have a pair of sixes — under overcards. Weak showdown hand.",
                "Later streets can turn those overcards into a full house. Opponents can still beat you with a club flush if another club comes.");
            var facts = Facts(boardCards: 5, category: HandCategory.Pair);
            facts.BoardFlushSuitCount = 4;
            facts.HasMadeStraightThreat = true;

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "river-later-streets"), Is.Not.Null);
            Assert.That(Id(flags, "river-flush-draw-invented"), Is.Not.Null);
            Assert.That(Id(flags, "unnamed-straight-threat"), Is.Not.Null);
        }

        [Test]
        public void OnePairOnThreeHeartBoardMustNameFlushThreat()
        {
            var advice = Advice("CHECK", "check", 52,
                "You have a pair of sixes — second pair. Decent hand with that pair, but there are higher cards out there — check and take a free card.",
                "There is a higher card out there, the Nine, but only about 20% of random hands already have a Nine or a pocket pair higher than sixes.");
            var facts = Facts(boardCards: 3, category: HandCategory.Pair);
            facts.BoardFlushSuitCount = 3;

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "unnamed-flush-threat"), Is.Not.Null);
        }

        // A♣3♣ on 6♣8♣6♠: board-pair copy that only warns about opponent
        // "possible club flush" must Fail when hero has the draw too.
        [Test]
        public void OnePairWithHeroFlushDrawMustNameHeroDraw()
        {
            var advice = Advice("CHECK", "check", 55,
                "You have only the board's pair of sixes with an ace kicker — not a pair from your hole cards. Decent hand with that pair, but there are higher cards out there — check and take the free card.",
                "There is a higher card out there, the Eight, but only about 30% of random hands already have an Eight or a pocket pair higher than sixes. Watch also for a possible club flush if more clubs come.");
            var facts = Facts(boardCards: 3, category: HandCategory.Pair);
            facts.HasFlushDraw = true;
            facts.BoardFlushSuitCount = 2;

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "unnamed-hero-flush-draw"), Is.Not.Null);
        }

        [Test]
        public void FixedBoardPairAceHighClubFlushDrawCopyDoesNotFail()
        {
            var hole = new[] { Card.Parse("Ac"), Card.Parse("3c") };
            var board = new[]
            {
                Card.Parse("6c"), Card.Parse("8c"), Card.Parse("6s")
            };
            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 55);
            CoachLesson lesson = LiveCoachRationale.UnopenedCheck(
                55, boardCards: 3, HandCategory.Pair, hand);
            var advice = Advice("CHECK", "check", 55, lesson.Lead, lesson.Detail);
            var facts = Facts(boardCards: 3, category: HandCategory.Pair);
            facts.HasFlushDraw = LiveCoachBoard.HasFlushDraw(hole, board);
            facts.BoardFlushSuitCount = LiveCoachBoard.MaxSuitCount(board);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "unnamed-hero-flush-draw"), Is.Null);
            Assert.That(Fails(flags), Is.Empty);
        }

        // Hand #4428: two pair on a four-club river must name the flush.
        [Test]
        public void TwoPairOnFourClubRiverMustNameFlushThreat()
        {
            var advice = Advice("BET $411", "bet", 60,
                "You have two pair, queens and tens. Bet for value — your chance of winning is about 60%. Make them pay off on the river.",
                "Sets and better two-pair combinations still beat you — about 40% of the time you lose from here. You win about 60 times out of 100 on this river.");
            var facts = Facts(boardCards: 5, category: HandCategory.TwoPair);
            facts.BoardFlushSuitCount = 4;

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "unnamed-flush-threat"), Is.Not.Null);
        }

        // Hand #5348: trips on three hearts must name the two-heart flush.
        [Test]
        public void TripsOnThreeHeartBoardMustNameFlushThreat()
        {
            var advice = Advice("CALL $53", "call", 94,
                "You have a set of queens. Calling $53 is worth it — you win often enough that the pot covers the price. Put the chips in.",
                "To break even you need to win about 29 times out of 100; we think you win about 94.");
            var facts = Facts(boardCards: 4, category: HandCategory.ThreeOfAKind, facingBet: true);
            facts.BoardFlushSuitCount = 3;
            facts.HasFlushDraw = true;

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "unnamed-flush-threat"), Is.Not.Null);
            Assert.That(Id(flags, "unnamed-hero-flush-draw"), Is.Not.Null);
        }

        // Hand #5356: ace-high on a four-club river must name the flush.
        [Test]
        public void HighCardOnFourClubRiverMustNameFlushThreat()
        {
            var advice = Advice("CHECK", "check", 18,
                "You have high card only (ace high). Weak showdown hand. Check and hope they check back.",
                "Without a pair you are usually behind — you lose about 82% of the time from here. With about 18% equity you are usually behind. All five board cards are out — there is no later card to wait for.");
            var facts = Facts(boardCards: 5, category: HandCategory.HighCard);
            facts.BoardFlushSuitCount = 4;

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "unnamed-flush-threat"), Is.Not.Null);
        }

        [Test]
        public void FixedRiverAceHighFourClubCopyDoesNotFailTextureRules()
        {
            var hole = new[] { Card.Parse("Kd"), Card.Parse("Js") };
            var board = new[]
            {
                Card.Parse("Qc"), Card.Parse("4c"), Card.Parse("9c"),
                Card.Parse("5h"), Card.Parse("Ac")
            };
            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 18);
            CoachLesson lesson = LiveCoachRationale.UnopenedCheck(
                18, boardCards: 5, HandCategory.HighCard, hand);
            var advice = Advice("CHECK", "check", 18, lesson.Lead, lesson.Detail);
            var facts = Facts(boardCards: 5, category: HandCategory.HighCard);
            facts.BoardFlushSuitCount = LiveCoachBoard.MaxSuitCount(board);
            facts.HasMadeStraightThreat = LiveCoachBoard.HasMadeStraightThreat(board);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "unnamed-flush-threat"), Is.Null);
            Assert.That(Id(flags, "unnamed-straight-threat"), Is.Null);
            Assert.That(Id(flags, "river-flush-draw-invented"), Is.Null);
            Assert.That(Fails(flags), Is.Empty);
        }

        [Test]
        public void FixedTurnSetOfQueensThreeHeartCopyDoesNotFailTextureRules()
        {
            var hole = new[] { Card.Parse("Qh"), Card.Parse("Qd") };
            var board = new[]
            {
                Card.Parse("6h"), Card.Parse("2h"), Card.Parse("Th"),
                Card.Parse("Qc")
            };
            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 94);
            CoachLesson lesson = LiveCoachRationale.FacingCall(53, 94, 29, hand);
            var advice = Advice("CALL $53", "call", 94, lesson.Lead, lesson.Detail);
            var facts = Facts(boardCards: 4, category: HandCategory.ThreeOfAKind, facingBet: true);
            facts.BoardFlushSuitCount = LiveCoachBoard.MaxSuitCount(board);
            facts.HasMadeStraightThreat = LiveCoachBoard.HasMadeStraightThreat(board);
            facts.HasFlushDraw = LiveCoachBoard.HasFlushDraw(hole, board);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "unnamed-flush-threat"), Is.Null);
            Assert.That(Id(flags, "unnamed-hero-flush-draw"), Is.Null);
            Assert.That(Id(flags, "unnamed-straight-threat"), Is.Null);
            Assert.That(Fails(flags), Is.Empty);
        }

        [Test]
        public void FixedRiverTwoPairFourClubCopyDoesNotFailTextureRules()
        {
            var hole = new[] { Card.Parse("Th"), Card.Parse("Qd") };
            var board = new[]
            {
                Card.Parse("4c"), Card.Parse("Qs"), Card.Parse("Tc"),
                Card.Parse("9c"), Card.Parse("3c")
            };
            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 60);
            CoachLesson lesson = LiveCoachRationale.UnopenedBet(60, boardCards: 5, hand);
            var advice = Advice("BET $411", "bet", 60, lesson.Lead, lesson.Detail);
            var facts = Facts(boardCards: 5, category: HandCategory.TwoPair);
            facts.BoardFlushSuitCount = LiveCoachBoard.MaxSuitCount(board);
            facts.HasMadeStraightThreat = LiveCoachBoard.HasMadeStraightThreat(board);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "unnamed-flush-threat"), Is.Null);
            Assert.That(Id(flags, "unnamed-straight-threat"), Is.Null);
            Assert.That(Id(flags, "river-flush-draw-invented"), Is.Null);
            Assert.That(Fails(flags), Is.Empty);
        }

        [Test]
        public void FixedRiverUnderpairCopyDoesNotFailTextureRules()
        {
            var hole = new[] { Card.Parse("6h"), Card.Parse("6s") };
            var board = new[]
            {
                Card.Parse("Qh"), Card.Parse("Kc"), Card.Parse("Jc"),
                Card.Parse("5c"), Card.Parse("7c")
            };
            LiveCoachHandContext hand = LiveCoachHandNarration.From(hole, board, winPercent: 27);
            CoachLesson lesson = LiveCoachRationale.UnopenedCheck(
                27, boardCards: 5, HandCategory.Pair, hand);
            var advice = Advice("CHECK", "check", 27, lesson.Lead, lesson.Detail);
            var facts = Facts(boardCards: 5, category: HandCategory.Pair);
            facts.BoardFlushSuitCount = LiveCoachBoard.MaxSuitCount(board);
            facts.HasMadeStraightThreat = LiveCoachBoard.HasMadeStraightThreat(board);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "river-later-streets"), Is.Null);
            Assert.That(Id(flags, "river-flush-draw-invented"), Is.Null);
            Assert.That(Id(flags, "unnamed-flush-threat"), Is.Null);
            Assert.That(Id(flags, "unnamed-straight-threat"), Is.Null);
            Assert.That(Fails(flags), Is.Empty);
        }

        [Test]
        public void HighEquityCheckDeniedFavouriteFails()
        {
            CoachLesson lesson = LiveCoachRationale.UnopenedCheck(
                45, boardCards: 5, HandCategory.TwoPair);
            var advice = Advice("CHECK", "check", 83, lesson.Lead, lesson.Detail);
            advice.RationaleLead = "Decent showdown hand — check and keep the pot small.";
            advice.RationaleDetail = "Around 83% is okay but not a clear favourite.";
            var facts = Facts(boardCards: 5, category: HandCategory.TwoPair);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "favourite-denied"), Is.Not.Null);
        }

        [Test]
        public void CurrentRiverCheckCopyDoesNotFail()
        {
            var hand = new LiveCoachHandContext(
                "two pair, kings and nines", string.Empty, HandCategory.TwoPair, true);
            CoachLesson lesson = LiveCoachRationale.UnopenedCheck(
                83, boardCards: 5, HandCategory.TwoPair, hand);
            var advice = Advice("CHECK", "check", 83, lesson.Lead, lesson.Detail);
            var facts = Facts(boardCards: 5, category: HandCategory.TwoPair);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Fails(flags), Is.Empty);
        }

        [Test]
        public void UnnamedPostflopMadeHandFails()
        {
            var advice = Advice(
                "BET $45",
                "bet",
                97,
                "This hand wins often enough to bet for value — make them pay to see the next card.",
                "Your 97% equity means you are ahead.");
            var facts = Facts(boardCards: 4, category: HandCategory.Flush);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "unnamed-made-hand"), Is.Not.Null);
        }

        // Hand #5270: the old fallback claimed a higher flush could beat
        // an ace-high flush that no remaining hand can beat.
        [Test]
        public void ImpossibleHigherFlushCopyFails()
        {
            var advice = Advice("RAISE $710", "raise", 96,
                "You have an ace-high flush.",
                "A higher flush can still beat you — that is part of the roughly 4% of the time you lose.");
            var facts = Facts(boardCards: 5, category: HandCategory.Flush);
            facts.HoleCards = new[] { Card.Parse("Ad"), Card.Parse("5h") };
            facts.Board = new[]
            {
                Card.Parse("4d"), Card.Parse("2d"), Card.Parse("Ks"),
                Card.Parse("Kd"), Card.Parse("9d")
            };

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "impossible-higher-flush"), Is.Not.Null);
        }

        [Test]
        public void RealHigherFlushCopyDoesNotFailImpossibleRule()
        {
            var advice = Advice("BET $45", "bet", 97,
                "You have an ace-high flush.",
                "This is not the nut flush — a higher flush still beats you (about 8% of random hands).");
            var facts = Facts(boardCards: 4, category: HandCategory.Flush);
            facts.HoleCards = new[] { Card.Parse("2s"), Card.Parse("Ts") };
            facts.Board = new[]
            {
                Card.Parse("As"), Card.Parse("7h"), Card.Parse("8s"), Card.Parse("9s")
            };

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "impossible-higher-flush"), Is.Null);
        }

        [Test]
        public void ImpossibleHigherStraightCopyFails()
        {
            var advice = Advice("CHECK", "check", 50,
                "You have an ace-high straight.",
                "A higher straight or a flush can still beat you — about 50% of the time you lose from here.");
            var facts = Facts(boardCards: 5, category: HandCategory.Straight);
            facts.HoleCards = new[] { Card.Parse("8d"), Card.Parse("3s") };
            facts.Board = new[]
            {
                Card.Parse("Qs"), Card.Parse("Jh"), Card.Parse("Ad"),
                Card.Parse("Kh"), Card.Parse("Tc")
            };

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "impossible-higher-straight"), Is.Not.Null);
        }

        [Test]
        public void NamedFlushValueBetDoesNotFailUnnamedRule()
        {
            var hand = new LiveCoachHandContext(
                "an ace-high flush",
                "This is not the nut flush — a higher flush still beats you (about 8% of random hands).",
                HandCategory.Flush,
                true);
            CoachLesson lesson = LiveCoachRationale.UnopenedBet(97, boardCards: 4, hand);
            var advice = Advice("BET $45", "bet", 97, lesson.Lead, lesson.Detail);
            var facts = Facts(boardCards: 4, category: HandCategory.Flush);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "unnamed-made-hand"), Is.Null);
            Assert.That(Fails(flags), Is.Empty);
        }

        [Test]
        public void AirCallFails()
        {
            var advice = Advice(
                "CALL $80",
                "call",
                37,
                "You have high card only (jack high). Calling $80 is worth it.",
                "");
            var facts = Facts(boardCards: 4, category: HandCategory.HighCard, isAir: true, facingBet: true);
            facts.PotOddsPercent = 31;
            advice.PotOddsPercent = 31;

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "air-call"), Is.Not.Null);
        }

        [Test]
        public void BoardPairCallFails()
        {
            var advice = Advice(
                "CALL $80",
                "call",
                37,
                "You have a pair of queens — on a paired board. Calling $80 is worth it.",
                "");
            var facts = Facts(
                boardCards: 5,
                category: HandCategory.Pair,
                isPlayingBoardPair: true,
                facingBet: true);
            facts.PotOddsPercent = 31;
            advice.PotOddsPercent = 31;

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "board-pair-call"), Is.Not.Null);
        }

        [Test]
        public void AceKickerBoardPairCallDoesNotFail()
        {
            var advice = Advice(
                "CALL $22",
                "call",
                60,
                "You have a pair of queens — on a paired board. Calling $22 is worth it.",
                "");
            var facts = Facts(
                boardCards: 4,
                category: HandCategory.Pair,
                isPlayingBoardPair: true,
                facingBet: true);
            facts.HasStrongBoardPairKicker = true;
            facts.PotOddsPercent = 22;
            advice.PotOddsPercent = 22;

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "board-pair-call"), Is.Null);
            Assert.That(Id(flags, "unnamed-made-hand"), Is.Null);
            Assert.That(Fails(flags), Is.Empty);
        }

        [Test]
        public void FatPriceBarelyCopyFails()
        {
            CoachLesson lesson = LiveCoachRationale.FacingFold(42, 40, 2);
            var advice = Advice(
                "FOLD",
                "fold",
                60,
                "You have a pair of jacks — on a paired board. " + lesson.Lead,
                lesson.Detail);
            var facts = Facts(
                boardCards: 4,
                facingBet: true,
                isPlayingBoardPair: true,
                category: HandCategory.Pair);
            facts.PotOddsPercent = 22;
            advice.PotOddsPercent = 22;

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "fat-price-barely"), Is.Not.Null);
        }

        [Test]
        public void HighCardValueBetFails()
        {
            var advice = Advice(
                "BET $40",
                "bet",
                52,
                "You have high card only (king high). This hand wins often enough to bet for value.",
                "");
            var facts = Facts(boardCards: 3, category: HandCategory.HighCard);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "high-card-value-bet"), Is.Not.Null);
        }

        [Test]
        public void AceKingCheapFoldFails()
        {
            var advice = Advice("FOLD", "fold", 36, "The pot isn't paying you back.", "");
            var facts = Facts(boardCards: 0, aceKingCheap: true, facingBet: true);
            facts.PotOddsPercent = 40;
            advice.PotOddsPercent = 40;

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "ace-king-cheap-fold"), Is.Not.Null);
        }

        [Test]
        public void CheapPreflopKingTenFoldFails()
        {
            var advice = Advice("FOLD", "fold", 41,
                "Your win chance only barely clears break-even.", "");
            var facts = Facts(boardCards: 0, facingBet: true);
            facts.CheapPreflop = true;
            facts.PotOddsPercent = 40;
            advice.PotOddsPercent = 40;

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "cheap-preflop-fold"), Is.Not.Null);
        }

        [Test]
        public void ValueBetDetailPayOrFoldIsNotAFoldLead()
        {
            var hand = new LiveCoachHandContext(
                "a pair of tens — the highest pair out there", string.Empty, HandCategory.Pair, true);
            CoachLesson lesson = LiveCoachRationale.UnopenedBet(72, boardCards: 3, hand);
            var advice = Advice("BET $22", "bet", 72, lesson.Lead, lesson.Detail);
            var facts = Facts(boardCards: 3, category: HandCategory.Pair);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "fold-copy-on-raise"), Is.Null);
            Assert.That(Id(flags, "strong-called-weak"), Is.Null);
            Assert.That(Id(flags, "unnamed-made-hand"), Is.Null);
            Assert.That(Fails(flags), Is.Empty);
        }

        [Test]
        public void PreflopRaiseIsNotAOnePairUnopenedBetReview()
        {
            var advice = Advice("RAISE TO $20", "raise", 56,
                "This hand wins often enough to bet for value — make them pay to see the next card.",
                "");
            var facts = Facts(boardCards: 0, category: HandCategory.HighCard);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "one-pair-unopened-bet"), Is.Null);
        }

        [Test]
        public void WeakerHandsInValueCopyIsNotAWeakLabel()
        {
            var hand = new LiveCoachHandContext(
                "a nine-high straight", string.Empty, HandCategory.Straight, true);
            CoachLesson lesson = LiveCoachRationale.UnopenedBet(70, boardCards: 5, hand);
            var advice = Advice("BET $98", "bet", 70, lesson.Lead, lesson.Detail);
            var facts = Facts(boardCards: 5, category: HandCategory.Straight);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "strong-called-weak"), Is.Null);
            Assert.That(Id(flags, "unnamed-made-hand"), Is.Null);
            Assert.That(Fails(flags), Is.Empty);
        }

        [Test]
        public void ThinValueRaiseFails()
        {
            var advice = Advice("RAISE TO $80", "raise", 47, "Raise for value.", "");
            var facts = Facts(boardCards: 0, facingBet: true, category: HandCategory.HighCard);
            facts.PotOddsPercent = 31;
            advice.PotOddsPercent = 31;

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "thin-value-raise"), Is.Not.Null);
        }

        [Test]
        public void OnePairRaiseIntoRaiseFails()
        {
            var advice = Advice(
                "RAISE TO $246",
                "raise",
                77,
                "You have a pair of tens — the highest pair out there. Raise for value.",
                "");
            var facts = Facts(
                boardCards: 5,
                category: HandCategory.Pair,
                facingBet: true,
                facingRaise: true);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "one-pair-raise-into-raise"), Is.Not.Null);
        }

        [Test]
        public void ThinFoldCopyDoesNotClaimBadPrice()
        {
            var hand = new LiveCoachHandContext(
                "high card only (jack high)", string.Empty, HandCategory.HighCard, true);
            CoachLesson lesson = LiveCoachRationale.FacingFold(42, 40, 2, hand: hand);
            var advice = Advice("FOLD", "fold", 42, lesson.Lead, lesson.Detail);
            var facts = Facts(boardCards: 3, facingBet: true);
            facts.PotOddsPercent = 40;
            advice.PotOddsPercent = 40;

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "thin-fold-bad-price"), Is.Null);
            Assert.That(Id(flags, "thin-fold"), Is.Not.Null);
            Assert.That(Id(flags, "unnamed-made-hand"), Is.Null);
            Assert.That(Fails(flags), Is.Empty);
        }

        [Test]
        public void AdvisorSmokeOnOpeningDecision()
        {
            var game = TestHelpers.CreateGame(new long[] { 1000, 1000 }, seed: 7);
            game.StartHand();
            DecisionContext ctx = DecisionContext.ForCurrentActor(game, 40);
            LiveCoachAdvice advice = LiveCoachAdvisor.Advise(ctx, new System.Random(1));

            Assert.IsNotNull(advice);
            Assert.That(advice.ActionLabel, Is.Not.Empty);
            Assert.That(advice.RationaleLead, Is.Not.Empty);
            Assert.That(Fails(CoachRoastLint.Check(advice, ctx)), Is.Empty);
        }

        private static LiveCoachAdvice Advice(
            string label, string kind, int win, string lead, string detail)
        {
            return new LiveCoachAdvice
            {
                ActionLabel = label,
                ActionKind = kind,
                WinPercent = win,
                RationaleLead = lead,
                RationaleDetail = detail
            };
        }

        private static CoachRoastFacts Facts(
            int boardCards,
            HandCategory category = HandCategory.HighCard,
            bool isAir = false,
            bool isPlayingBoardPair = false,
            bool aceKingCheap = false,
            bool facingBet = false,
            bool facingRaise = false)
        {
            return new CoachRoastFacts
            {
                BoardCards = boardCards,
                Category = category,
                IsAir = isAir,
                IsPlayingBoardPair = isPlayingBoardPair,
                AceKingCheap = aceKingCheap,
                FacingBet = facingBet,
                FacingRaise = facingRaise
            };
        }

        private static RoastFlag Id(IReadOnlyList<RoastFlag> flags, string id)
        {
            foreach (RoastFlag flag in flags)
                if (flag.Id == id) return flag;
            return null;
        }

        private static System.Collections.Generic.List<RoastFlag> Fails(IReadOnlyList<RoastFlag> flags)
        {
            var list = new System.Collections.Generic.List<RoastFlag>();
            foreach (RoastFlag flag in flags)
                if (flag.Severity == RoastSeverity.Fail) list.Add(flag);
            return list;
        }
    }
}
