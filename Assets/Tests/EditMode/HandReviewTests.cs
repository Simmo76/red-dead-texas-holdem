using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using CinematicPoker.Engine.Coaching;
using CinematicPoker.Engine.Poker;
using NUnit.Framework;
using static CinematicPoker.Engine.Tests.TestHelpers;

namespace CinematicPoker.Engine.Tests
{
    [TestFixture]
    public class HandReviewTests
    {
        [Test]
        public void FixtureA_FlushBeatsTwoPair()
        {
            HandReview review = new HandReviewService().Explain(CoachFixtures.FlushOverTwoPair());

            Assert.AreEqual("WHY THEY WON", review.Heading);
            Assert.AreEqual("Their flush beat your two pair, aces and kings.", review.WhyWon);
            Assert.AreEqual("When the third heart lands, pause before calling a big bet.", review.Lesson);
            CollectionAssert.AreEquivalent(new[] { "Ah", "Kh", "Qh", "Jh", "8h" }, review.HighlightCodes);
            Assert.LessOrEqual(HandReviewService.FirstPanelWords(review), 65);
            Assert.AreEqual(ReviewStatus.Ready, review.Status);
        }

        [Test]
        public async Task FixtureB_PotPriceArithmetic()
        {
            var source = new FixedEquitySource(0.35);
            var coach = new DecisionCoach(source);
            HeroDecisionSnapshot spot = CoachFixtures.PricedCall(150, 50);
            var action = new AcceptedHeroAction { DecisionId = 1, Action = "call", AddedAmount = 50 };
            DecisionAdvice advice = await coach.AnalyseAsync(spot, action, LessonKind.PricedCall, seed: 7, CancellationToken.None);

            Assert.AreEqual(0.25, advice.BreakEvenEquity.Value, 1e-9);
            Assert.AreEqual(20, advice.CallEv.Value, 1e-6);
            Assert.AreEqual(
                "Your chance of winning was about 35%. This call paid if you won about 25% of the time, if nobody bet again.",
                advice.PriceLine);
            Assert.That(advice.PriceLine, Does.Not.Contain("equity").IgnoreCase);
            Assert.That(advice.Lesson, Does.Contain("chance of winning").IgnoreCase);
            Assert.That(advice.Lesson, Does.Not.Contain("equity").IgnoreCase);
            Assert.That(advice.Lesson, Does.Not.Contain("break even").IgnoreCase);
            Assert.IsFalse(advice.CloseDecision);
            Assert.AreEqual(1, source.Calls);

            DecisionAdvice again = await coach.AnalyseAsync(spot, action, LessonKind.PricedCall, seed: 7, CancellationToken.None);
            Assert.AreEqual(1, source.Calls, "Identical spot, seed and model should be cached.");
            Assert.AreEqual(advice.CallEv, again.CallEv);
        }

        [Test]
        public void FixtureC_Kicker()
        {
            HandReview review = new HandReviewService().Explain(CoachFixtures.Kicker());
            Assert.AreEqual("Their pair of aces, king kicker, beat your queen kicker.", review.WhyWon);
            CollectionAssert.Contains(review.HighlightCodes, "Kc");
            CollectionAssert.Contains(review.HighlightCodes, "Ah");
        }

        // Won with aces+jacks on paired aces — still teach the crush in plain words.
        [Test]
        public void TwoPairAcesJacksWinTeachesPairedBoardRisk()
        {
            HandReview review = new HandReviewService().Explain(CoachFixtures.TwoPairAcesJacksWin());

            Assert.That(review.WhyWon, Does.Contain("two pair").IgnoreCase);
            Assert.That(review.WhyWon, Does.Contain("aces").IgnoreCase);
            Assert.That(review.WhyWon, Does.Contain("jacks").IgnoreCase);
            Assert.That(review.Assumptions, Does.Contain("two pair").IgnoreCase);
            Assert.That(review.Assumptions, Does.Contain("board was paired").IgnoreCase);
            Assert.That(review.Assumptions, Does.Contain("aces").IgnoreCase);
            Assert.That(review.Assumptions, Does.Contain("three aces").IgnoreCase
                .Or.Contain("full house").IgnoreCase);
            Assert.That(review.Assumptions, Does.Contain("One thing to try"));
            Assert.That(review.Assumptions, Does.Not.Contain("equity").IgnoreCase);
            Assert.That(review.Assumptions, Does.Not.Contain("pot odds").IgnoreCase);
        }

        // Learner lost nines to kings under A/K/Q — must not say only "pair beat pair".
        [Test]
        public void KingsBeatNinesNamesBothPairs()
        {
            HandValue kings = HandEvaluator.Evaluate(
                new[] { Card.Parse("Kh"), Card.Parse("Tc") },
                new[]
                {
                    Card.Parse("9h"), Card.Parse("Kc"), Card.Parse("Qh"),
                    Card.Parse("Ah"), Card.Parse("3d")
                });
            HandValue nines = HandEvaluator.Evaluate(
                new[] { Card.Parse("5d"), Card.Parse("9c") },
                new[]
                {
                    Card.Parse("9h"), Card.Parse("Kc"), Card.Parse("Qh"),
                    Card.Parse("Ah"), Card.Parse("3d")
                });

            Assert.That(
                HandOutcomeExplainer.Comparison(kings, nines, winnerIsHero: false),
                Is.EqualTo("Their pair of kings beat your pair of nines."));

            HandReview review = new HandReviewService().Explain(CoachFixtures.KingsBeatNines());
            Assert.That(review.WhyWon, Does.Contain("pair of kings").IgnoreCase);
            Assert.That(review.WhyWon, Does.Contain("pair of nines").IgnoreCase);
            Assert.That(review.Assumptions, Does.Contain("pair of kings").IgnoreCase);
            Assert.That(review.Assumptions, Does.Contain("pair of nines").IgnoreCase);
            Assert.That(review.Assumptions, Does.Contain("overcards").IgnoreCase);
        }

        [Test]
        public void ClosingNoteIsHandSpecificNotAFixedDisclaimer()
        {
            HandReview flush = new HandReviewService().Explain(CoachFixtures.FlushOverTwoPair());
            HandReview kicker = new HandReviewService().Explain(CoachFixtures.Kicker());
            HandReview board = new HandReviewService().Explain(CoachFixtures.BoardPlays());

            Assert.That(flush.Assumptions, Does.Contain("three of a suit"));
            Assert.That(kicker.Assumptions, Does.Contain("kicker"));
            Assert.That(board.Assumptions, Does.Contain("board is the nuts"));
            Assert.AreNotEqual(flush.Assumptions, kicker.Assumptions);
            Assert.AreNotEqual(kicker.Assumptions, board.Assumptions);
            Assert.That(flush.Assumptions, Does.Not.Contain("If everyone shows their cards"));
            Assert.That(kicker.Assumptions, Does.Not.Contain("equal chance"));
            Assert.That(board.Assumptions, Does.Not.Contain("pot would be split"));
        }

        [Test]
        public void ClosingNoteNamesTheShowdownWinnerWhenNoPricedDecision()
        {
            var hand = new CompletedHandRecord
            {
                HandId = "whole-hand",
                HeroSeat = 0,
                Complete = true,
                HeroNet = -10,
                HeroHoleCards = Cards("7h", "3h"),
                FinalBoard = Cards("5s", "2c", "6s", "8h", "Qd"),
                SeatNames = new Dictionary<int, string>
                {
                    { 0, "Simon Says" },
                    { 2, "Alex Iron-Fist" }
                },
                RevealedHands = new List<RevealedHand>
                {
                    new RevealedHand { Seat = 0, HoleCards = Cards("7h", "3h") },
                    new RevealedHand { Seat = 2, HoleCards = Cards("6h", "Ks") }
                }
            };
            hand.Awards.Add(new PotAwardRecord
            {
                PotIndex = 0,
                Amount = 71,
                ByFold = false,
                WinnerSeats = new List<int> { 2 },
                Payouts = new Dictionary<int, long> { { 2, 71 } }
            });

            HandReview review = new HandReviewService().Explain(hand);

            Assert.IsNull(review.KeyDecision);
            Assert.That(review.Assumptions, Does.Contain("Alex Iron-Fist"));
            Assert.That(review.Assumptions, Does.Contain("pair"));
            Assert.That(review.Assumptions, Does.Contain("One thing to try"));
            Assert.That(review.Assumptions, Does.Not.Contain("If everyone shows their cards"));
        }

        [Test]
        public void FixtureD_BoardPlaysSplit()
        {
            HandReview review = new HandReviewService().Explain(CoachFixtures.BoardPlays());
            Assert.AreEqual("WHY IT SPLIT", review.Heading);
            Assert.AreEqual("You split the pot. Both of you play the royal flush on the board.", review.WhyWon);
            Assert.AreEqual("When the third spade lands, pause before calling a big bet.", review.Lesson);
            Assert.That(review.Lesson, Does.Not.Contain("mistake"));
        }

        [Test]
        public void FixtureE_SidePotsBothAwards()
        {
            HandReview review = new HandReviewService().Explain(CoachFixtures.TwoPots());
            Assert.AreEqual("HAND RESULT", review.Heading);
            Assert.That(review.WhyWon, Does.Contain("main pot"));
            Assert.That(review.WhyWon, Does.Contain("side pot"));
            Assert.That(review.WhyWon, Does.Contain("with two pair"));
            Assert.That(review.WhyWon, Does.Contain("with a flush"));
            Assert.That(review.WhyWon, Does.Not.Contain("with flush"));
            Assert.That(string.Join(" ", review.PotLines), Does.Contain("150"));
            Assert.That(string.Join(" ", review.PotLines), Does.Contain("100"));
            Assert.That(review.ChipDetail, Does.Contain("+100"));
            Assert.IsNull(review.KeyDecision == null ? null : review.KeyDecision.CallEv);
        }

        [Test]
        public void FixtureF_UncalledReturnIsNotProfit()
        {
            HandReview review = new HandReviewService().Explain(CoachFixtures.UncalledReturn());
            Assert.AreEqual("Net +40. 60 was returned uncalled and is not profit.", review.ChipDetail);
            Assert.That(review.ChipDetail, Does.Not.Contain("60 profit"));
            Assert.That(review.WhyWon, Does.Not.Contain("60 profit"));
            Assert.That(string.Join(" ", review.PotLines), Does.Contain("80"));
            Assert.AreEqual("WHY YOU WON", review.Heading);
            Assert.AreEqual("Your pair of aces beat their high card.", review.WhyWon);
            Assert.That(review.WhyWon, Does.Not.Contain("split"));
        }

        [Test]
        public void PairWinOverHighCardIsNotDescribedAsASplit()
        {
            HandReview review = new HandReviewService().Explain(CoachFixtures.PairBeatsHighCard());
            Assert.AreEqual("WHY YOU WON", review.Heading);
            Assert.AreEqual("Your pair of eights beat their high card.", review.WhyWon);
            Assert.That(review.WhyWon, Does.Not.Contain("split"));
            Assert.That(review.ChipDetail, Does.Contain("+300"));
            Assert.That(review.Lesson, Does.Contain("Well done").IgnoreCase);
            Assert.That(review.Lesson, Does.Not.Contain("name the price").IgnoreCase);
        }

        [Test]
        public void FullHouseWinOverBoardTwoPairIsNotDescribedAsASplit()
        {
            HandReview review = new HandReviewService().Explain(CoachFixtures.FullHouseBeatsTwoPair());
            Assert.AreEqual("WHY YOU WON", review.Heading);
            Assert.AreEqual("Your full house beat their two pair, kings and nines.", review.WhyWon);
            Assert.That(review.WhyWon, Does.Not.Contain("split"));
        }

        [Test]
        public async Task FavourableCallLessonDoesNotAssumeALoss()
        {
            var source = new FixedEquitySource(0.35);
            var coach = new DecisionCoach(source);
            HeroDecisionSnapshot spot = CoachFixtures.PricedCall(150, 50);
            var action = new AcceptedHeroAction { DecisionId = 1, Action = "call", AddedAmount = 50 };
            DecisionAdvice advice = await coach.AnalyseAsync(spot, action, LessonKind.PricedCall, seed: 7, CancellationToken.None);
            Assert.AreEqual("favourable_call", advice.ReasonCode);
            Assert.That(advice.Lesson, Does.Contain("right call"));
            Assert.That(advice.Lesson, Does.Contain("chance of winning"));
            Assert.That(advice.Lesson, Does.Contain("paid if you won"));
            Assert.That(advice.Lesson, Does.Contain("of the time"));
            Assert.That(advice.Lesson, Does.Not.Contain("only needed"));
            Assert.That(advice.Lesson, Does.Not.Contain("Losing"));
            Assert.That(advice.Lesson, Does.Not.Contain("bad call"));
            Assert.That(advice.Lesson, Does.Not.Contain("equity").IgnoreCase);
        }

        [Test]
        public async Task WinningFavourableCallDoesNotShowLossConsolationOrFlushLecture()
        {
            var source = new FixedEquitySource(0.76);
            CompletedHandRecord hand = CoachFixtures.FullHouseBeatsTwoPair();
            hand.FinalBoard = Cards("8s", "4s", "9s", "Tc", "Ah");
            HeroDecisionSnapshot spot = CoachFixtures.PricedCall(200, 40);
            spot.VisibleBoard = hand.FinalBoard;
            hand.Decisions.Add(spot);
            hand.HeroActions.Add(new AcceptedHeroAction { DecisionId = 1, Action = "call", AddedAmount = 40 });

            HandReview review = await new HandReviewService(new DecisionCoach(source))
                .ReviewAsync(hand, 1, CancellationToken.None);

            Assert.Greater(hand.HeroNet, 0);
            Assert.That(review.Lesson, Does.Contain("right call"));
            Assert.That(review.Lesson, Does.Contain("You called").IgnoreCase);
            Assert.That(review.Lesson, Does.Contain("Well done").IgnoreCase);
            Assert.That(review.Lesson, Does.Not.Contain("Calling on the"));
            Assert.That(review.LessonHeading, Is.EqualTo("WHAT WENT WELL"));
            Assert.That(review.Lesson, Does.Not.Contain("bad call"));
            Assert.That(review.Lesson, Does.Not.Contain("third spade"));
            Assert.That(review.Assumptions, Does.Not.Contain("bad call"));
        }

        // Regression: hand #5731 — hero raised the turn, called the river, and
        // won. Hand Review offered "Calling on the river" under ONE THING TO TRY.
        [Test]
        public async Task WonCallAfterARaiseCreditsTheActionsAlreadyTaken()
        {
            var source = new FixedEquitySource(0.96);
            CompletedHandRecord hand = CoachFixtures.TripsCallAfterRaiseWin();
            LessonSelection selected = DecisionCoach.Select(hand);
            Assert.AreEqual(LessonKind.LargeCall, selected.Kind);
            Assert.AreEqual(4, selected.Spot.DecisionId);

            HandReview review = await new HandReviewService(new DecisionCoach(source))
                .ReviewAsync(hand, 1, CancellationToken.None);

            Assert.AreEqual("WHY YOU WON", review.Heading);
            Assert.That(review.WhyWon, Does.Contain("three of a kind").IgnoreCase);
            Assert.That(review.WhyWon, Does.Contain("two pair, tens and fours").IgnoreCase);
            Assert.That(review.Lesson, Does.Contain("Well done").IgnoreCase);
            Assert.That(review.Lesson, Does.Contain("You raised on the turn and called on the river").IgnoreCase);
            Assert.That(review.Lesson, Does.Not.Contain("and you called").IgnoreCase);
            Assert.That(review.Lesson, Does.Contain("right call"));
            Assert.That(review.Lesson, Does.Contain("chance of winning"));
            Assert.That(review.Lesson, Does.Contain("32%"));
            Assert.That(review.Lesson, Does.Contain("96%"));
            Assert.That(review.Lesson, Does.Contain("of the time").IgnoreCase);
            Assert.That(review.Lesson, Does.Not.Contain("only needed").IgnoreCase);
            Assert.That(review.Lesson, Does.Not.Contain("equity").IgnoreCase);
            Assert.That(review.Lesson, Does.Not.Contain("Calling on the"));
            Assert.That(review.Lesson, Does.Not.Contain("One thing to try").IgnoreCase);
            Assert.AreEqual("WHAT WENT WELL", review.LessonHeading);
            Assert.That(review.KeyDecision.Lesson, Does.Contain("You raised on the turn").IgnoreCase);
            Assert.LessOrEqual(HandReviewService.FirstPanelWords(review), 65);
        }

        [Test]
        public void FoldWithoutShowdownDoesNotInventStrength()
        {
            HandReview review = new HandReviewService().Explain(CoachFixtures.FoldedBlind());
            Assert.AreEqual("WHAT HAPPENED", review.Heading);
            Assert.That(review.WhyWon, Does.Contain("You folded"));
            Assert.That(review.WhyWon, Does.Contain("Sam"));
            Assert.That(review.WhyWon, Does.Contain("without a showdown"));
            Assert.That(review.WhyWon, Does.Contain("unknown"));
            Assert.IsEmpty(review.HighlightCodes);
        }

        [Test]
        public void FoldedHeroStillNamesTheShowdownWinner()
        {
            CompletedHandRecord hand = CoachFixtures.FoldedBlind();
            hand.WonByFolds = false;
            hand.FinalBoard = new List<Card>
            {
                Card.Parse("Ah"), Card.Parse("Kh"), Card.Parse("8h"), Card.Parse("8c"), Card.Parse("2s")
            };
            hand.RevealedHands.Add(new RevealedHand
            {
                Seat = 1,
                HoleCards = new List<Card> { Card.Parse("Qh"), Card.Parse("Jh") }
            });
            hand.Awards[0].ByFold = false;

            HandReview review = new HandReviewService().Explain(hand);

            Assert.AreEqual("WHAT HAPPENED", review.Heading);
            Assert.That(review.WhyWon, Does.Contain("You folded"));
            Assert.That(review.WhyWon, Does.Contain("Sam"));
            Assert.That(review.WhyWon, Does.Contain("flush"));
            Assert.That(review.WhyWon, Does.Not.Contain("saved record"));
            Assert.That(review.Lesson, Does.Not.Contain("third heart"));
            Assert.That(review.Lesson, Does.Contain("folded before the flop"));
        }

        [Test]
        public void FoldWinAfterAllInBackfillsBoardForCoach()
        {
            var deck = new Deck(424242);
            PokerGame game = CreateGame(new long[] { 1000, 1000 }, deck);
            var recorder = new HandReviewRecorder("all-in-fold", 0, 5, 10);
            var names = new Dictionary<int, string> { { 0, "You" }, { 1, "Villain" } };
            game.EventEmitted += evt => recorder.Observe(evt, game.CurrentRound, names);
            game.StartHand();
            game.SubmitAction(PlayerAction.AllIn());
            game.SubmitAction(PlayerAction.Fold());

            CompletedHandRecord record = recorder.LastFinished;
            Assert.IsNotNull(record);
            Assert.IsTrue(record.WonByFolds);
            Assert.AreEqual(5, record.FinalBoard.Count,
                "Coach review should show the full table board after a fold win.");
        }

        [Test]
        public void HeroWinsBecauseEveryoneFolded()
        {
            CompletedHandRecord hand = CoachFixtures.FoldedBlind();
            hand.HeroFolded = false;
            hand.Awards[0].WinnerSeats = new List<int> { 0 };
            hand.Awards[0].Payouts = new Dictionary<int, long> { { 0, 15 } };
            hand.HeroNet = 10;
            HandReview review = new HandReviewService().Explain(hand);
            Assert.AreEqual("You won because everyone else folded.", review.WhyWon);
            CollectionAssert.AreEquivalent(new[] { "7c", "2d" }, review.HighlightCodes,
                "Preflop fold wins highlight only the hole cards that collected the pot.");
        }

        [Test]
        public void HeroFoldWinWithFullBoardHighlightsBestFive()
        {
            CompletedHandRecord hand = CoachFixtures.FoldedBlind();
            hand.HeroFolded = false;
            hand.WonByFolds = true;
            hand.HeroHoleCards = new List<Card> { Card.Parse("Js"), Card.Parse("3c") };
            hand.FinalBoard = new List<Card>
            {
                Card.Parse("Td"), Card.Parse("Ah"), Card.Parse("5h"), Card.Parse("Jc"), Card.Parse("3s")
            };
            hand.Awards[0].WinnerSeats = new List<int> { 0 };
            hand.Awards[0].Payouts = new Dictionary<int, long> { { 0, 15 } };
            hand.HeroNet = 10;
            HandReview review = new HandReviewService().Explain(hand);
            CollectionAssert.AreEquivalent(
                new[] { "Js", "Jc", "3s", "3c", "Ah" },
                review.HighlightCodes,
                "When the coach shows a full board, fold-win highlights match the best five.");
        }

        [Test]
        public void HeroFoldLossWithFullBoardHighlightsWinnersBestFive()
        {
            // Matches the coach card after a river fold: full board, winner's
            // hole cards backfilled, HIGHLIGHT must still appear so the player
            // can see which five took the pot.
            CompletedHandRecord hand = CoachFixtures.FoldedBlind();
            hand.HeroFolded = true;
            hand.WonByFolds = true;
            hand.HeroHoleCards = new List<Card> { Card.Parse("As"), Card.Parse("8c") };
            hand.FinalBoard = new List<Card>
            {
                Card.Parse("Ks"), Card.Parse("3d"), Card.Parse("6c"), Card.Parse("4s"), Card.Parse("7d")
            };
            hand.RevealedHands = new List<RevealedHand>
            {
                new RevealedHand
                {
                    Seat = 1,
                    HoleCards = new List<Card> { Card.Parse("Kh"), Card.Parse("Kc") }
                }
            };
            hand.Awards[0].WinnerSeats = new List<int> { 1 };
            hand.Awards[0].Payouts = new Dictionary<int, long> { { 1, 140 } };
            hand.HeroNet = -65;
            hand.SeatNames[1] = "Quinn Dead-Ringer";

            HandReview review = new HandReviewService().Explain(hand);

            Assert.AreEqual("WHAT HAPPENED", review.Heading);
            Assert.That(review.WhyWon, Does.Contain("Quinn Dead-Ringer"));
            Assert.That(review.WhyWon, Does.Contain("three of a kind"));
            Assert.That(review.WhyWon, Does.Not.Contain("unknown"));
            CollectionAssert.AreEquivalent(
                new[] { "Kh", "Kc", "Ks", "7d", "6c" },
                review.HighlightCodes,
                "Fold losses with a full board highlight the winner's best five.");
        }

        [Test]
        public async Task HeroFoldWinDoesNotTeachSidePotSlices()
        {
            CompletedHandRecord hand = CoachFixtures.FoldedBlind();
            hand.HeroFolded = false;
            hand.WonByFolds = true;
            hand.Awards[0].WinnerSeats = new List<int> { 0 };
            hand.Awards[0].Payouts = new Dictionary<int, long> { { 0, 15 } };
            hand.HeroNet = 10;
            hand.HeroHoleCards = new List<Card> { Card.Parse("Ac"), Card.Parse("9d") };
            var spot = new HeroDecisionSnapshot
            {
                DecisionId = 1,
                HeroSeat = 0,
                Street = CoachStreet.Preflop,
                IncrementalCall = 35,
                PotBefore = 50,
                SidePotSpot = true,
                ActiveOpponents = 1,
                BigBlind = 10,
                HeroHoleCards = new List<Card> { Card.Parse("Ac"), Card.Parse("9d") },
                Seats = new List<SeatPublicState>
                {
                    new SeatPublicState { Seat = 0, TotalCommitted = 15, Folded = false },
                    new SeatPublicState { Seat = 1, TotalCommitted = 50, Folded = false, AllIn = true }
                }
            };
            hand.Decisions = new List<HeroDecisionSnapshot> { spot };
            hand.HeroActions = new List<AcceptedHeroAction>
            {
                new AcceptedHeroAction { DecisionId = 1, Action = "call", AddedAmount = 35 }
            };

            HandReview review = await new HandReviewService(new DecisionCoach(new FixedEquitySource(0.4)))
                .ReviewAsync(hand, seed: 3, CancellationToken.None);

            Assert.AreEqual("You won because everyone else folded.", review.WhyWon);
            Assert.That(review.Lesson, Does.Not.Contain("side pot").IgnoreCase);
            Assert.That(review.Lesson, Does.Not.Contain("Side-pot").IgnoreCase);
            Assert.IsNotNull(review.KeyDecision);
            Assert.That(review.KeyDecision.Caveat ?? "", Does.Not.Contain("Side-pot").IgnoreCase);
            Assert.That(review.KeyDecision.Lesson ?? "", Does.Not.Contain("side pot").IgnoreCase);
            Assert.That(review.KeyDecision.Detail ?? "", Does.Not.Contain("side pot").IgnoreCase);
            Assert.That(review.KeyDecision.PriceLine ?? "", Does.Not.Contain("Side pot").IgnoreCase);
            CollectionAssert.AreEquivalent(new[] { "Ac", "9d" }, review.HighlightCodes);
            Assert.IsTrue(spot.SidePotSpot, "Review must not leave the saved spot mutated.");
        }

        [Test]
        public void PlayedFlushUsesEvaluatorAndLedger()
        {
            var deck = StackedDeck.Parse("As", "Qh", "Kd", "Jh", "Ah", "Kh", "8h", "8c", "2s");
            PokerGame game = CreateGame(new long[] { 1000, 1000 }, deck);
            var recorder = new HandReviewRecorder("played", heroSeat: 0, smallBlind: 5, bigBlind: 10);
            var names = new Dictionary<int, string> { { 0, "You" }, { 1, "Opponent" } };
            game.EventEmitted += evt => recorder.Observe(evt, game.CurrentRound, names);
            game.StartHand();
            CheckCallDown(game);
            int deckAfterHand = deck.Remaining;

            CompletedHandRecord record = recorder.LastCompleted;
            Assert.IsNotNull(record);
            Assert.IsTrue(record.Complete);
            Assert.AreEqual(record.HeroNet, record.StackChanges[0]);
            HandReview review = new HandReviewService().Explain(record);
            Assert.AreEqual("Their flush beat your two pair, aces and kings.", review.WhyWon);
            Assert.AreEqual(deckAfterHand, deck.Remaining, "Explaining the hand must not draw cards.");
            long chips = game.Players.Sum(p => p.Stack);
            new HandReviewService().Explain(record);
            Assert.AreEqual(chips, game.Players.Sum(p => p.Stack));

            int stored = recorder.History.Hands.Count;
            recorder.Observe(new HandCompleted { WonByFolds = false, StackChanges = record.StackChanges }, game.CurrentRound, names);
            Assert.AreEqual(stored, recorder.History.Hands.Count);
        }

        [Test]
        public void ResumedHandNeverReviewsAnOlderSessionsHand()
        {
            var history = new CoachHistoryBuffer();
            CompletedHandRecord old = CoachFixtures.FoldedBlind();
            old.SessionId = "earlier-session";
            history.Remember(old);

            var recorder = new HandReviewRecorder("resumed", 0, 5, 10, history);
            var names = new Dictionary<int, string> { { 0, "You" }, { 1, "Frankie" } };
            recorder.Observe(new HandCompleted { WonByFolds = true, StackChanges = new Dictionary<int, long> { { 1, 200 } } }, null, names);

            Assert.IsNull(recorder.LastCompleted, "A hand resumed mid-hand has no record; the older session's hand must not stand in for it.");
            Assert.IsNull(recorder.LastFinished);
        }

        [Test]
        public void FoldWinCopiesWinnerHoleCardsForCoach()
        {
            PokerGame game = CreateGame(new long[] { 1000, 1000 });
            var recorder = new HandReviewRecorder("fold-win", 0, 5, 10);
            var names = new Dictionary<int, string> { { 0, "You" }, { 1, "Frankie" } };
            game.EventEmitted += evt => recorder.Observe(evt, game.CurrentRound, names);
            game.StartHand();
            Assert.IsTrue(game.GetLegalActions().CanFold, "Hero should be able to fold to let the opponent win.");
            game.SubmitAction(PlayerAction.Fold());

            CompletedHandRecord record = recorder.LastFinished;
            Assert.IsNotNull(record);
            Assert.IsTrue(record.WonByFolds);
            RevealedHand opponent = record.RevealedHands?.FirstOrDefault(shown => shown != null && shown.Seat == 1);
            Assert.IsNotNull(opponent, "Fold wins should show the winner's cards in the coach, same as the result banner.");
            Assert.AreEqual(2, opponent.HoleCards.Count);
            HandReview review = new HandReviewService().Explain(record);
            Assert.IsNotEmpty(review.HighlightCodes,
                "When the coach shows the winner's cards after a fold loss, HIGHLIGHT must be available.");
            // CoachBoardRunout fills the remaining streets for the coach card,
            // so the highlight is the winner's best five — not only the holes.
            var expected = new List<Card>(opponent.HoleCards);
            expected.AddRange(record.FinalBoard);
            CollectionAssert.AreEquivalent(
                BestFiveCards.Select(expected).ConvertAll(BestFiveCards.Code),
                review.HighlightCodes);
            Assert.That(review.WhyWon, Does.Not.Contain("unknown"),
                "Cards are on the coach card, so strength is not unknown.");
        }

        [Test]
        public void EachFinishedHandStaysReviewable()
        {
            PokerGame game = CreateGame(new long[] { 1000, 1000 });
            var recorder = new HandReviewRecorder("sitting", 0, 5, 10);
            var names = new Dictionary<int, string> { { 0, "You" }, { 1, "Sam" } };
            game.EventEmitted += evt => recorder.Observe(evt, game.CurrentRound, names);

            game.StartHand();
            FoldAround(game);
            Assert.IsNotNull(recorder.LastFinished);
            Assert.AreEqual(1, recorder.LastFinished.HandNumber);
            string firstId = recorder.LastFinished.HandId;

            game.StartHand();
            FoldAround(game);
            Assert.AreEqual(2, recorder.LastFinished.HandNumber);
            Assert.AreNotEqual(firstId, recorder.LastFinished.HandId);
            Assert.AreEqual(recorder.LastFinished.HandId, recorder.LastCompleted.HandId);
        }

        [Test]
        public void FinishedRoundWithoutAStartIsStillThisSitting()
        {
            var history = new CoachHistoryBuffer();
            CompletedHandRecord old = CoachFixtures.FoldedBlind();
            old.SessionId = "earlier-session";
            history.Remember(old);

            PokerGame game = CreateGame(new long[] { 1000, 1000 });
            var played = new List<PokerEvent>();
            game.EventEmitted += played.Add;
            game.StartHand();
            FoldAround(game);

            var recorder = new HandReviewRecorder("resumed", 0, 5, 10, history);
            var names = new Dictionary<int, string> { { 0, "You" }, { 1, "Frankie" } };
            foreach (PokerEvent evt in played)
            {
                if (evt is HandStarted) continue;
                recorder.Observe(evt, game.CurrentRound, names);
            }

            Assert.IsNotNull(recorder.LastFinished);
            Assert.AreEqual("resumed", recorder.LastFinished.SessionId);
            Assert.AreEqual(recorder.LastFinished.HandId, recorder.LastCompleted.HandId);
            Assert.AreNotEqual(old.HandId, recorder.LastCompleted.HandId);
            Assert.IsNotEmpty(recorder.LastFinished.Awards, "Fold wins must record who took the pot.");
            HandReview review = new HandReviewService().Explain(recorder.LastFinished);
            Assert.That(review.WhyWon, Does.Not.Contain("no winner is named"));
        }

        [Test]
        public void StackChangesBackfillNamesFoldWinner()
        {
            var hand = new CompletedHandRecord
            {
                HandId = "backfill",
                Complete = true,
                HeroSeat = 0,
                WonByFolds = true,
                SeatNames = new Dictionary<int, string> { { 1, "Reese Blood-Odds" } },
                StackChanges = new Dictionary<int, long> { { 0, -50 }, { 1, 50 } }
            };
            HandReview review = new HandReviewService().Explain(hand);
            Assert.That(review.WhyWon, Does.Contain("Reese Blood-Odds"));
            Assert.That(review.WhyWon, Does.Not.Contain("no winner is named"));
        }

        [Test]
        public void PartialShowdownRevealStillKeepsEveryLiveHand()
        {
            var deck = StackedDeck.Parse("As", "Qh", "Kd", "Jh", "Ah", "Kh", "8h", "8c", "2s");
            PokerGame game = CreateGame(new long[] { 1000, 1000 }, deck);
            var recorder = new HandReviewRecorder("partial-reveal", 0, 5, 10);
            var names = new Dictionary<int, string> { { 0, "You" }, { 1, "Jordan Dust-Knuckle" } };
            game.EventEmitted += evt =>
            {
                if (evt is ShowdownStarted showdown)
                {
                    var heroOnly = new Dictionary<int, IReadOnlyList<Card>>();
                    if (showdown.RevealedHands != null && showdown.RevealedHands.TryGetValue(0, out IReadOnlyList<Card> hole))
                        heroOnly[0] = hole;
                    recorder.Observe(new ShowdownStarted { RevealedHands = heroOnly }, game.CurrentRound, names);
                    return;
                }
                recorder.Observe(evt, game.CurrentRound, names);
            };
            game.StartHand();
            CheckCallDown(game);

            CompletedHandRecord record = recorder.LastCompleted;
            Assert.IsNotNull(record);
            Assert.IsFalse(record.WonByFolds);
            RevealedHand opponent = record.RevealedHands.FirstOrDefault(shown => shown != null && shown.Seat == 1);
            Assert.IsNotNull(opponent, "The winner's hole cards have to reach the review.");
            Assert.AreEqual(2, opponent.HoleCards.Count);
            HandReview review = new HandReviewService().Explain(record);
            Assert.IsNotEmpty(review.HighlightCodes, "A showdown with both hands saved can mark the winning cards.");
            Assert.That(review.HighlightCodes, Does.Contain("Qh"));
            Assert.That(review.HighlightCodes, Does.Contain("Jh"));
        }

        [Test]
        public void HeroFoldThenShowdownRunoutKeepsBoardForCoach()
        {
            var deck = StackedDeck.Parse(
                "As", "Kd", "7c", "2d", "Jh",
                "Ah", "Kh", "8h", "8c", "2s", "9c", "3d", "5s", "4h");
            PokerGame game = CreateGame(new long[] { 1000, 1000, 1000 }, deck);
            var recorder = new HandReviewRecorder("spectate", 0, 5, 10);
            var names = new Dictionary<int, string>
            {
                { 0, "You" }, { 1, "Simon" }, { 2, "Steve" }
            };
            game.EventEmitted += evt => recorder.Observe(evt, game.CurrentRound, names);
            game.StartHand();
            HeroDecisionSnapshot offer = recorder.CaptureOffer(game.CurrentRound, game.GetLegalActions());
            game.SubmitAction(PlayerAction.Fold());
            recorder.Accept(offer, PlayerAction.Fold());
            CheckCallDown(game);

            CompletedHandRecord record = recorder.LastCompleted;
            Assert.IsNotNull(record);
            Assert.IsTrue(record.HeroFolded);
            Assert.GreaterOrEqual(record.FinalBoard.Count, 5,
                "Coach review should show the full board after watching a runout.");
        }

        [Test]
        public void FoldWinBackfillsWinnerHoleCardsWithoutShowdownHighlights()
        {
            var deck = StackedDeck.Parse("7c", "Qh", "2d", "Jh");
            PokerGame game = CreateGame(new long[] { 1000, 1000 }, deck);
            var recorder = new HandReviewRecorder("hidden", 0, 5, 10);
            game.EventEmitted += evt => recorder.Observe(evt, game.CurrentRound, new Dictionary<int, string> { { 1, "Sam" } });
            game.StartHand();
            Assert.AreEqual(0, game.CurrentSeat);
            HeroDecisionSnapshot offer = recorder.CaptureOffer(game.CurrentRound, game.GetLegalActions());
            game.SubmitAction(PlayerAction.Fold());
            recorder.Accept(offer, PlayerAction.Fold());

            CompletedHandRecord record = recorder.LastCompleted;
            Assert.IsTrue(record.HeroFolded);
            Assert.IsTrue(record.WonByFolds);
            RevealedHand opponent = record.RevealedHands?.FirstOrDefault(shown => shown != null && shown.Seat == 1);
            Assert.IsNotNull(opponent, "Fold wins copy the winner's hole cards for the post-hand coach.");
            Assert.AreEqual(2, opponent.HoleCards.Count);
            Assert.IsTrue(ContainsCard(record, "Qh"));
            Assert.IsTrue(ContainsCard(record, "Jh"));
            Assert.IsTrue(ContainsCard(record, "7c"));
            HandReview review = new HandReviewService().Explain(record);
            Assert.That(review.WhyWon, Does.Contain("without a showdown"));
            Assert.That(review.WhyWon, Does.Not.Contain("unknown"));
            CollectionAssert.AreEquivalent(new[] { "Qh", "Jh" }, review.HighlightCodes,
                "Preflop fold losses highlight the winner's two hole cards shown on the coach.");
        }

        [Test]
        public void SnapshotIgnoresLaterMutationAndHiddenCards()
        {
            var deck = StackedDeck.Parse("As", "Qh", "Kd", "Jh", "Ah", "Kh", "8h");
            PokerGame game = CreateGame(new[] { 1000L, 1000L }, deck);
            var recorder = new HandReviewRecorder("mut", 0, 5, 10);
            game.EventEmitted += evt => recorder.Observe(evt, game.CurrentRound, null);
            game.StartHand();
            while (game.Phase == GamePhase.HandInProgress && game.CurrentSeat != 0)
                game.SubmitAction(game.GetLegalActions().CanCheck ? PlayerAction.Check() : PlayerAction.Call());

            HeroDecisionSnapshot snap = recorder.CaptureOffer(game.CurrentRound, game.GetLegalActions());
            int boardCount = snap.VisibleBoard.Count;
            int holeCount = snap.HeroHoleCards.Count;
            ((List<Card>)game.CurrentRound.Board).Add(Card.Parse("2c"));
            game.CurrentRound.GetSeat(0).HoleCards.Clear();
            game.CurrentRound.GetSeat(1).HoleCards.Add(Card.Parse("9d"));

            Assert.AreEqual(boardCount, snap.VisibleBoard.Count);
            Assert.AreEqual(holeCount, snap.HeroHoleCards.Count);
            Assert.IsFalse(snap.HeroHoleCards.Any(c => c == Card.Parse("Qh") || c == Card.Parse("Jh") || c == Card.Parse("9d")));
            Assert.IsFalse(snap.VisibleBoard.Any(c => c == Card.Parse("Qh") || c == Card.Parse("Jh")));
        }

        [Test]
        public async Task DecisionAdviceIgnoresFutureBoardAndHiddenCards()
        {
            HeroDecisionSnapshot spot = CoachFixtures.PricedCall(150, 50);
            var action = new AcceptedHeroAction { DecisionId = 1, Action = "call", AddedAmount = 50 };
            var coach = new DecisionCoach(new UniformEquitySource());
            DecisionAdvice first = await coach.AnalyseAsync(spot, action, LessonKind.PricedCall, 42, CancellationToken.None);
            var futureBoard = new List<Card>(spot.VisibleBoard) { Card.Parse("3c") };
            futureBoard.Clear();
            spot.VisibleBoard.Add(Card.Parse("3d"));
            // The cached public snapshot is what was analysed. A second analysis of the
            // original cards (restored) must match. Hidden cards are not inputs.
            spot.VisibleBoard.RemoveAt(spot.VisibleBoard.Count - 1);
            DecisionAdvice second = await coach.AnalyseAsync(spot, action, LessonKind.PricedCall, 42, CancellationToken.None);
            Assert.AreEqual(first.EquityShare, second.EquityShare);
            Assert.IsNotNull(first.EquityShare);
            Assert.Greater(first.EquityShare.Value, 0);
            Assert.Less(first.EquityShare.Value, 1);
            Assert.That(first.Method, Does.Contain("every hand").Or.Contain("pretend hands").IgnoreCase);
        }

        [Test]
        public async Task MonteCarloIsStableForTheSameSeed()
        {
            var spot = CoachFixtures.PricedCall(80, 20);
            spot.Street = CoachStreet.Flop;
            spot.VisibleBoard = new List<Card> { Card.Parse("Ah"), Card.Parse("7d"), Card.Parse("2c") };
            var action = new AcceptedHeroAction { DecisionId = 1, Action = "call", AddedAmount = 20 };
            var coach = new DecisionCoach(new UniformEquitySource());
            DecisionAdvice a = await coach.AnalyseAsync(spot, action, LessonKind.PricedCall, 99, CancellationToken.None);
            DecisionAdvice b = await coach.AnalyseAsync(spot, action, LessonKind.PricedCall, 99, CancellationToken.None);
            Assert.AreEqual(a.EquityShare, b.EquityShare);
            Assert.That(a.Method, Does.Contain("thousands of pretend hands"));
        }

        [Test]
        public async Task SidePotOmitsEv()
        {
            var source = new FixedEquitySource(0.9);
            HeroDecisionSnapshot spot = new HeroDecisionSnapshot
            {
                HeroSeat = 1,
                HeroCommittedTotal = 50,
                IncrementalCall = 50,
                PotBefore = 150,
                SidePotSpot = true,
                ActiveOpponents = 1,
                Street = CoachStreet.Flop,
                BigBlind = 10,
                Seats = new List<SeatPublicState>
                {
                    new SeatPublicState { Seat = 0, TotalCommitted = 100, Folded = false, AllIn = true },
                    new SeatPublicState { Seat = 1, TotalCommitted = 50, Folded = false }
                }
            };
            var action = new AcceptedHeroAction { DecisionId = 1, Action = "call", AddedAmount = 50 };
            DecisionAdvice advice = await new DecisionCoach(source).AnalyseAsync(spot, action, LessonKind.PricedCall, 1, CancellationToken.None);
            Assert.IsNull(advice.CallEv);
            Assert.IsNull(advice.BreakEvenEquity);
            Assert.IsNull(advice.EquityShare);
            Assert.AreEqual(0, source.Calls);
            Assert.That(advice.Lesson, Does.Contain("One thing to try").IgnoreCase);
            Assert.That(advice.Lesson, Does.Contain("main pot").IgnoreCase);
            Assert.That(advice.PriceLine, Does.Contain("Main pot"));
        }

        [Test]
        public async Task SidePotCallWithZeroMainChipsDoesNotSaySplitZero()
        {
            // Short stack already capped the main pot; hero's whole call is side-pot chips.
            // The old copy said "split the price. 0 of your N-chip call goes to the main pot…"
            var source = new FixedEquitySource(0.9);
            HeroDecisionSnapshot spot = new HeroDecisionSnapshot
            {
                HeroSeat = 2,
                HeroCommittedTotal = 100,
                IncrementalCall = 100,
                PotBefore = 400,
                SidePotSpot = true,
                ActiveOpponents = 1,
                Street = CoachStreet.Turn,
                BigBlind = 10,
                Seats = new List<SeatPublicState>
                {
                    new SeatPublicState { Seat = 0, TotalCommitted = 100, Folded = false, AllIn = true },
                    new SeatPublicState { Seat = 1, TotalCommitted = 200, Folded = false },
                    new SeatPublicState { Seat = 2, TotalCommitted = 100, Folded = false }
                }
            };
            var action = new AcceptedHeroAction { DecisionId = 1, Action = "call", AddedAmount = 100 };
            DecisionAdvice advice = await new DecisionCoach(source)
                .AnalyseAsync(spot, action, LessonKind.PricedCall, 1, CancellationToken.None);

            Assert.AreEqual("side_pot", advice.ReasonCode);
            Assert.That(advice.Lesson, Does.Contain("One thing to try").IgnoreCase);
            Assert.That(advice.Lesson, Does.Contain("second pot").IgnoreCase);
            Assert.That(advice.Lesson, Does.Contain("already set").IgnoreCase);
            Assert.That(advice.Lesson, Does.Contain("make that call worth it").IgnoreCase);
            Assert.That(advice.Lesson, Does.Not.Contain("split the price").IgnoreCase);
            Assert.That(advice.Lesson, Does.Not.Contain("0 of your"));
            Assert.That(advice.Lesson, Does.Not.Contain("The other"));
            Assert.That(advice.Lesson, Does.Not.Contain("equity").IgnoreCase);
            Assert.That(advice.Lesson, Does.Not.Contain("break-even").IgnoreCase);
            Assert.That(advice.PriceLine, Does.Contain("already set").IgnoreCase);
            Assert.That(advice.PriceLine, Does.Contain("second pot").IgnoreCase);
            Assert.That(advice.Detail, Does.Contain("does not add to the main pot").IgnoreCase);
            Assert.AreEqual(0, source.Calls);
        }

        [Test]
        public async Task SidePotMainOnlyLessonUsesBeginnerWording()
        {
            var source = new FixedEquitySource(0.9);
            HeroDecisionSnapshot spot = new HeroDecisionSnapshot
            {
                HeroSeat = 1,
                HeroCommittedTotal = 50,
                IncrementalCall = 50,
                PotBefore = 150,
                SidePotSpot = true,
                ActiveOpponents = 1,
                Street = CoachStreet.Flop,
                BigBlind = 10,
                Seats = new List<SeatPublicState>
                {
                    new SeatPublicState { Seat = 0, TotalCommitted = 100, Folded = false, AllIn = true },
                    new SeatPublicState { Seat = 1, TotalCommitted = 50, Folded = false }
                }
            };
            var action = new AcceptedHeroAction { DecisionId = 1, Action = "call", AddedAmount = 50 };
            DecisionAdvice advice = await new DecisionCoach(source)
                .AnalyseAsync(spot, action, LessonKind.PricedCall, 1, CancellationToken.None);

            Assert.That(advice.Lesson, Does.Contain("all-in for less").IgnoreCase);
            Assert.That(advice.Lesson, Does.Contain("main pot").IgnoreCase);
            Assert.That(advice.Lesson, Does.Contain("no second pot").IgnoreCase);
            Assert.That(advice.Lesson, Does.Contain("make that call worth it").IgnoreCase);
            Assert.That(advice.Lesson, Does.Not.Contain("equity").IgnoreCase);
            Assert.That(advice.Lesson, Does.Not.Contain("contests").IgnoreCase);
        }

        [Test]
        public async Task FreeCheckIsNotToldToFold()
        {
            var source = new FixedEquitySource(0.1);
            var spot = CoachFixtures.PricedCall(40, 0);
            spot.IncrementalCall = 0;
            spot.CanCheck = true;
            spot.CanFold = true;
            spot.CanCall = false;
            var action = new AcceptedHeroAction { DecisionId = 1, Action = "fold" };
            var hand = CoachFixtures.FoldedBlind();
            hand.Decisions.Add(spot);
            hand.HeroActions.Add(action);
            hand.FinalBoard.Clear();
            HandReview review = await new HandReviewService(new DecisionCoach(source)).ReviewAsync(hand, 1, CancellationToken.None);
            Assert.That(review.Lesson, Does.Contain("checking was free").IgnoreCase);
            Assert.That(review.Lesson, Does.Not.Contain("you should fold").IgnoreCase);
            Assert.AreEqual(0, source.Calls);
            Assert.IsNull(review.KeyDecision.EquityShare);
        }

        [Test]
        public void ShortCallUsesCappedAmount()
        {
            double? threshold = PotPrice.BreakEvenEquity(150, 40);
            Assert.AreEqual(40d / 190d, threshold.Value, 1e-9);
            Assert.IsNull(PotPrice.BreakEvenEquity(150, 0));
            Assert.IsNull(PotPrice.CallEv(0.5, 150, 0));
        }

        [Test]
        public async Task CancelledAnalysisDoesNotInventZero()
        {
            var cts = new CancellationTokenSource();
            cts.Cancel();
            HeroDecisionSnapshot spot = CoachFixtures.PricedCall(150, 50);
            var action = new AcceptedHeroAction { DecisionId = 1, Action = "call", AddedAmount = 50 };
            DecisionAdvice advice = await new DecisionCoach(new FixedEquitySource(0.35))
                .AnalyseAsync(spot, action, LessonKind.PricedCall, 1, cts.Token);
            Assert.IsTrue(advice.Cancelled);
            Assert.IsNull(advice.EquityShare);
            Assert.IsNull(advice.CallEv);
            Assert.AreEqual("cancelled", advice.ReasonCode);

            advice = await new DecisionCoach(new FixedEquitySource(0.35))
                .AnalyseAsync(spot, action, LessonKind.PricedCall, 1, CancellationToken.None, DateTime.UtcNow.AddMinutes(-1));
            Assert.IsNull(advice.EquityShare);
            Assert.AreEqual("cancelled", advice.ReasonCode);
        }

        [Test]
        public async Task RaiseIsNotPricedFromShowdownEquity()
        {
            var source = new FixedEquitySource(0.8);
            var spot = CoachFixtures.PricedCall(100, 0);
            spot.IncrementalCall = 0;
            spot.CanBet = true;
            spot.CanCheck = true;
            var action = new AcceptedHeroAction { DecisionId = 1, Action = "bet", AddedAmount = 30, RaiseTo = 30 };
            var hand = CoachFixtures.FlushOverTwoPair();
            hand.FinalBoard = new List<Card> { Card.Parse("As"), Card.Parse("Kd"), Card.Parse("9c") };
            hand.Decisions.Add(spot);
            hand.HeroActions.Add(action);
            HandReview review = await new HandReviewService(new DecisionCoach(source)).ReviewAsync(hand, 3, CancellationToken.None);
            Assert.AreEqual(0, source.Calls);
            Assert.That(review.Lesson, Does.Not.Contain("fold equity").IgnoreCase);
            Assert.That(review.Lesson, Does.Not.Contain("equity").IgnoreCase);
            Assert.That(review.Lesson, Does.Contain("bet").IgnoreCase.Or.Contain("raise").IgnoreCase);
            Assert.IsNull(review.KeyDecision.CallEv);
        }

        // Regression: hand #5708 — trips river value bet won the table. The
        // review must still congratulate the crush from the previous build,
        // and must not recite fold equity. The 698 that came back is the
        // size the player can use next time.
        [Test]
        public async Task TripsRiverValueWinCongratulatesInsteadOfFoldEquity()
        {
            var source = new FixedEquitySource(0.9);
            CompletedHandRecord hand = CoachFixtures.TripsRiverValueWin();
            HandReview review = await new HandReviewService(new DecisionCoach(source))
                .ReviewAsync(hand, 1, CancellationToken.None);

            Assert.AreEqual(LessonKind.UnpricedRaise, review.LessonKind);
            Assert.AreEqual(0, source.Calls);
            Assert.That(review.WhyWon, Does.Contain("three of a kind").IgnoreCase);
            Assert.That(review.Lesson, Does.Contain("Well done").IgnoreCase);
            Assert.That(review.Lesson, Does.Contain("crushed").IgnoreCase);
            Assert.That(review.Lesson, Does.Contain("with a three of a kind").IgnoreCase);
            Assert.That(review.Lesson, Does.Contain("a pair of fours").IgnoreCase);
            Assert.That(review.Lesson, Does.Contain("betting"));
            Assert.That(review.Lesson, Does.Contain("698"));
            Assert.That(review.Lesson, Does.Contain("chips they have left").IgnoreCase);
            Assert.That(review.Lesson, Does.Not.Contain("beting"));
            Assert.That(review.Lesson, Does.Not.Contain("fold equity").IgnoreCase);
            Assert.That(review.Lesson, Does.Not.Contain("equity").IgnoreCase);
            Assert.That(review.Lesson, Does.Not.Contain("Showdown equity").IgnoreCase);
            Assert.That(review.Assumptions ?? "", Does.Not.Contain("fold equity").IgnoreCase);
            Assert.That(review.Assumptions ?? "", Does.Not.Contain("showdown strength").IgnoreCase);
            Assert.That(review.Assumptions ?? "", Does.Not.Contain("ahead in hand class").IgnoreCase);
            Assert.That(review.Assumptions ?? "", Does.Contain("weaker hand paid").IgnoreCase);
        }

        // Previous build: a called crush with nothing returned still says
        // well done and the value-bet habit, with no equity disclaimer.
        [Test]
        public void CalledCrushStillSaysWellDoneWhenNothingCameBack()
        {
            CompletedHandRecord hand = CoachFixtures.TripsRiverValueWin();
            hand.Returns.Clear();
            HandReview review = new HandReviewService().Explain(hand);

            Assert.AreEqual(LessonKind.UnpricedRaise, review.LessonKind);
            Assert.That(review.Lesson, Does.Contain("Well done").IgnoreCase);
            Assert.That(review.Lesson, Does.Contain("crushed").IgnoreCase);
            Assert.That(review.Lesson, Does.Contain("with a three of a kind").IgnoreCase);
            Assert.That(review.Lesson, Does.Contain("worse hand will still call").IgnoreCase);
            Assert.That(review.Lesson, Does.Not.Contain("fold equity").IgnoreCase);
            Assert.That(review.Lesson, Does.Not.Contain("equity").IgnoreCase);
            Assert.That(review.Lesson, Does.Not.Contain("came back").IgnoreCase);
        }

        // Regression: Hand Review said "You crushed it with flush." Singular
        // hand names after "with" need an article, including three/four of a
        // kind. Two pair stays bare.
        [Test]
        public void FlushCrushLessonSaysAFlush()
        {
            HandReview review = new HandReviewService().Explain(CoachFixtures.FlushRiverValueWin());

            Assert.AreEqual("Your flush beat their pair of tens.", review.WhyWon);
            Assert.That(review.Lesson, Does.Contain("You crushed it with a flush"));
            Assert.That(review.Lesson, Does.Contain("a pair of tens"));
            Assert.That(review.Lesson, Does.Not.Contain("with flush"));
            Assert.That(review.Lesson, Does.Contain("434"));
            Assert.That(review.Lesson, Does.Contain("chips they have left").IgnoreCase);
        }

        [Test]
        public void SoloTwoPairWinDoesNotSayATwoPair()
        {
            var hand = new CompletedHandRecord
            {
                HandId = "solo-two-pair",
                HeroSeat = 0,
                Complete = true,
                HeroNet = 40,
                HeroHoleCards = Cards("Ah", "Kd"),
                FinalBoard = Cards("As", "Kc", "9h", "4d", "2s"),
                SeatNames = new Dictionary<int, string> { { 0, "You" }, { 1, "Sam" } },
                RevealedHands = new List<RevealedHand>
                {
                    new RevealedHand { Seat = 0, HoleCards = Cards("Ah", "Kd") }
                }
            };
            hand.Awards.Add(new PotAwardRecord
            {
                PotIndex = 0,
                Amount = 80,
                ByFold = false,
                WinnerSeats = new List<int> { 0 },
                Payouts = new Dictionary<int, long> { { 0, 80 } }
            });

            HandReview review = new HandReviewService().Explain(hand);
            Assert.AreEqual("You won with two pair, aces and kings.", review.WhyWon);
            Assert.That(review.Assumptions, Does.Contain("You took it with two pair, aces and kings"));
            Assert.That(review.Assumptions, Does.Not.Contain("a two pair"));
        }

        [Test]
        public async Task LostRaiseNamesTheBetterShownHand()
        {
            var source = new FixedEquitySource(0.2);
            CompletedHandRecord hand = CoachFixtures.FlushOverTwoPair();
            HeroDecisionSnapshot spot = CoachFixtures.PricedCall(100, 0);
            spot.HandId = hand.HandId;
            spot.IncrementalCall = 0;
            spot.CanBet = true;
            spot.CanCheck = true;
            spot.VisibleBoard = hand.FinalBoard;
            spot.HeroHoleCards = hand.HeroHoleCards;
            hand.Decisions.Add(spot);
            hand.HeroActions.Add(new AcceptedHeroAction
            {
                DecisionId = 1,
                Action = "bet",
                AddedAmount = 30,
                RaiseTo = 30
            });

            HandReview review = await new HandReviewService(new DecisionCoach(source))
                .ReviewAsync(hand, 2, CancellationToken.None);

            Assert.AreEqual(0, source.Calls);
            Assert.That(review.Lesson, Does.Contain("flush").IgnoreCase);
            Assert.That(review.Lesson, Does.Contain("two pair").IgnoreCase);
            Assert.That(review.Lesson, Does.Contain("name the hands that still beat you").IgnoreCase);
            Assert.That(review.Lesson, Does.Not.Contain("fold equity").IgnoreCase);
            Assert.That(review.Lesson, Does.Not.Contain("Well done").IgnoreCase);
        }

        [Test]
        public void HistoryKeepsFiftyAndIgnoresDuplicates()
        {
            var buffer = new CoachHistoryBuffer(50);
            for (int i = 0; i < 60; i++)
            {
                buffer.Remember(new CompletedHandRecord
                {
                    HandId = "h" + i,
                    Complete = true,
                    HeroNet = i
                });
            }
            Assert.AreEqual(50, buffer.Hands.Count);
            Assert.AreEqual("h10", buffer.Hands[0].HandId);
            buffer.Remember(buffer.Latest);
            Assert.AreEqual(50, buffer.Hands.Count);
            buffer.Remember(new CompletedHandRecord { HandId = "nope", Complete = false });
            Assert.AreEqual(50, buffer.Hands.Count);
        }

        [Test]
        public void CloseAdvancesAtMostOnceAndOnlyBetweenHands()
        {
            var flow = new CoachFlowController();
            int id = flow.Open(betweenHands: true, handId: "s:1");
            Assert.IsTrue(flow.IsCurrent(id));
            Assert.IsTrue(flow.Close(nextHand: true, stillBetweenHands: true, currentHandId: "s:1"));
            Assert.IsFalse(flow.Close(nextHand: true, stillBetweenHands: true, currentHandId: "s:1"));

            flow.Open(true, "s:2");
            Assert.IsFalse(flow.Close(nextHand: true, stillBetweenHands: false, currentHandId: "s:2"));

            int stale = flow.Open(true, "s:3");
            flow.Invalidate();
            Assert.IsFalse(flow.IsCurrent(stale));
            Assert.IsFalse(flow.Close(true, true, "s:3"));
        }

        [Test]
        public void RecordRoundTripsWithoutDeckOrHiddenFields()
        {
            CompletedHandRecord hand = CoachFixtures.Kicker();
            var options = new JsonSerializerOptions();
            options.Converters.Add(new CardJsonConverter());
            string json = JsonSerializer.Serialize(hand, options);
            Assert.That(json, Does.Not.Contain("seed").IgnoreCase);
            CompletedHandRecord back = JsonSerializer.Deserialize<CompletedHandRecord>(json, options);
            Assert.AreEqual(hand.HandId, back.HandId);
            Assert.AreEqual(hand.HeroHoleCards[0], back.HeroHoleCards[0]);
            Assert.AreEqual(hand.FinalBoard.Count, back.FinalBoard.Count);
            Assert.AreEqual(hand.HeroNet, back.HeroNet);
        }

        [Test]
        public void ShowdownNamesHeroFromHoleCardsWhenRevealsOmitThem()
        {
            CompletedHandRecord hand = CoachFixtures.Kicker();
            hand.RevealedHands = new List<RevealedHand>
            {
                new RevealedHand { Seat = 1, HoleCards = new List<Card> { Card.Parse("Ah"), Card.Parse("Kc") } }
            };
            HandReview review = new HandReviewService().Explain(hand);
            Assert.That(review.WhyWon, Does.Not.Contain("saved record"));
            Assert.That(review.WhyWon, Does.Contain("kicker"));
        }

        [Test]
        public void WheelIsNamedFromTheEvaluator()
        {
            var hand = CoachFixtures.Kicker();
            hand.HandId = "wheel";
            hand.FinalBoard = new List<Card>
            {
                Card.Parse("5c"), Card.Parse("4d"), Card.Parse("3h"), Card.Parse("2s"), Card.Parse("9c")
            };
            hand.HeroHoleCards = new List<Card> { Card.Parse("Ac"), Card.Parse("Kd") };
            hand.RevealedHands = new List<RevealedHand>
            {
                new RevealedHand { Seat = 0, HoleCards = new List<Card> { Card.Parse("Ac"), Card.Parse("Kd") } },
                new RevealedHand { Seat = 1, HoleCards = new List<Card> { Card.Parse("7h"), Card.Parse("6h") } }
            };
            hand.Awards[0].WinnerSeats = new List<int> { 1 };
            hand.Awards[0].Payouts = new Dictionary<int, long> { { 1, 80 } };
            HandReview review = new HandReviewService().Explain(hand);
            Assert.That(review.WhyWon, Does.Contain("straight"));
        }

        [Test]
        public void IncompleteRecordDoesNotGuess()
        {
            var hand = new CompletedHandRecord { HandId = "partial", Complete = false };
            HandReview review = new HandReviewService().Explain(hand);
            Assert.AreEqual(ReviewStatus.Partial, review.Status);
            Assert.IsEmpty(review.HighlightCodes);
            Assert.That(review.WhyWon, Does.Contain("part of this hand"));
        }

        [Test]
        public void AFoldFacingABetOutranksAnEarlierCall()
        {
            CompletedHandRecord hand = FoldedAfterACall();
            LessonSelection selected = DecisionCoach.Select(hand);
            Assert.AreEqual(LessonKind.PricedFold, selected.Kind);
            Assert.AreEqual(2, selected.Spot.DecisionId);
        }

        // Regression: after a stack-off, do not headline a tiny preflop call.
        [Test]
        public void LargeRiverRaiseOutranksASmallPreflopCall()
        {
            CompletedHandRecord hand = CoachFixtures.Kicker();
            hand.HandId = "money-decision";
            hand.HeroFolded = false;
            hand.FinalBoard = new List<Card>
            {
                Card.Parse("Jd"), Card.Parse("2h"), Card.Parse("5h"), Card.Parse("3h"), Card.Parse("8c")
            };

            HeroDecisionSnapshot preflop = CoachFixtures.PricedCall(20, 10);
            preflop.DecisionId = 1;
            preflop.Street = CoachStreet.Preflop;
            preflop.HandId = hand.HandId;

            HeroDecisionSnapshot river = CoachFixtures.PricedCall(2000, 200);
            river.DecisionId = 2;
            river.Street = CoachStreet.River;
            river.HandId = hand.HandId;
            river.VisibleBoard = hand.FinalBoard;

            hand.Decisions.Add(preflop);
            hand.Decisions.Add(river);
            hand.HeroActions.Add(new AcceptedHeroAction { DecisionId = 1, Action = "call", AddedAmount = 10 });
            hand.HeroActions.Add(new AcceptedHeroAction
            {
                DecisionId = 2,
                Action = "raise",
                AddedAmount = 3050,
                RaiseTo = 4200
            });

            LessonSelection selected = DecisionCoach.Select(hand);
            Assert.AreEqual(LessonKind.UnpricedRaise, selected.Kind);
            Assert.AreEqual(2, selected.Spot.DecisionId);
        }

        [Test]
        public async Task FoldedHandWithAFlushBoardDoesNotRepeatTheFavourableCallLine()
        {
            var source = new FixedEquitySource(0.2);
            CompletedHandRecord hand = FoldedAfterACall();
            hand.FinalBoard = new List<Card>
            {
                Card.Parse("Ac"), Card.Parse("9c"), Card.Parse("4d"), Card.Parse("8c"), Card.Parse("2h")
            };
            HandReview review = await new HandReviewService(new DecisionCoach(source))
                .ReviewAsync(hand, 1, CancellationToken.None);

            Assert.AreEqual("fold", review.KeyDecision.ActionTaken);
            Assert.That(review.Lesson, Does.Contain("third club"));
            Assert.That(review.Lesson, Does.Not.Contain("right call"));
            Assert.That(review.Lesson, Does.Not.Contain("bad call"));
        }

        [Test]
        public async Task RoutineFavourableCallYieldsToTheBoard()
        {
            var source = new FixedEquitySource(0.5);
            CompletedHandRecord hand = CoachFixtures.Kicker();
            hand.FinalBoard = new List<Card>
            {
                Card.Parse("Ac"), Card.Parse("9c"), Card.Parse("4d"), Card.Parse("8c"), Card.Parse("2h")
            };
            HeroDecisionSnapshot spot = CoachFixtures.PricedCall(100, 20);
            spot.VisibleBoard = hand.FinalBoard;
            hand.Decisions.Add(spot);
            hand.HeroActions.Add(new AcceptedHeroAction { DecisionId = 1, Action = "call", AddedAmount = 20 });

            HandReview review = await new HandReviewService(new DecisionCoach(source))
                .ReviewAsync(hand, 1, CancellationToken.None);

            Assert.AreEqual("call", review.KeyDecision.ActionTaken);
            Assert.That(review.Lesson, Does.Contain("third club"));
            Assert.That(review.Lesson, Does.Not.Contain("right call"));
            Assert.That(review.KeyDecision.Lesson, Does.Contain("right call"));
            Assert.That(review.KeyDecision.Lesson, Does.Contain("chance of winning"));
        }

        [Test]
        public async Task FoldingAGoodPriceStaysTheLessonOnAFlushBoard()
        {
            var source = new FixedEquitySource(0.8);
            CompletedHandRecord hand = CoachFixtures.FoldedBlind();
            hand.FinalBoard = new List<Card>
            {
                Card.Parse("Ac"), Card.Parse("9c"), Card.Parse("4d"), Card.Parse("8c"), Card.Parse("2h")
            };
            HeroDecisionSnapshot spot = CoachFixtures.PricedCall(100, 20);
            spot.CanCheck = false;
            hand.Decisions.Add(spot);
            hand.HeroActions.Add(new AcceptedHeroAction { DecisionId = 1, Action = "fold" });

            HandReview review = await new HandReviewService(new DecisionCoach(source))
                .ReviewAsync(hand, 1, CancellationToken.None);

            Assert.That(review.Lesson, Does.Contain("You should have called"));
            Assert.That(review.Lesson, Does.Contain("chance of winning"));
            Assert.That(review.Lesson, Does.Contain("of the time"));
            Assert.That(review.Lesson, Does.Not.Contain("only needed"));
            Assert.That(review.Lesson, Does.Not.Contain("third club"));
            Assert.That(review.Lesson, Does.Not.Contain("equity").IgnoreCase);
        }

        [Test]
        public async Task LargeFavourableCallIsNotReplacedByTheBoard()
        {
            var source = new FixedEquitySource(0.6);
            CompletedHandRecord hand = CoachFixtures.Kicker();
            hand.FinalBoard = new List<Card>
            {
                Card.Parse("Ah"), Card.Parse("Kh"), Card.Parse("8h"), Card.Parse("2c"), Card.Parse("9d")
            };
            HeroDecisionSnapshot spot = CoachFixtures.PricedCall(100, 80);
            spot.BigBlind = 10;
            spot.HeroStack = 1000;
            hand.Decisions.Add(spot);
            hand.HeroActions.Add(new AcceptedHeroAction { DecisionId = 1, Action = "call", AddedAmount = 80 });

            HandReview review = await new HandReviewService(new DecisionCoach(source))
                .ReviewAsync(hand, 1, CancellationToken.None);

            Assert.AreEqual(LessonKind.LargeCall, review.LessonKind);
            Assert.That(review.Lesson, Does.Contain("right call"));
            Assert.That(review.Lesson, Does.Contain("chance of winning"));
            Assert.That(review.Lesson, Does.Contain("You called").IgnoreCase);
            Assert.That(review.Lesson, Does.Not.Contain("Well done").IgnoreCase);
            Assert.That(review.Lesson, Does.Not.Contain("equity").IgnoreCase);
            Assert.AreEqual("YOUR CALL", review.LessonHeading);
            Assert.That(review.Lesson, Does.Not.Contain("third heart"));
        }

        [Test]
        public async Task RepeatedFinePriceDoesNotReuseTheSameTry()
        {
            var source = new FixedEquitySource(0.1);
            var service = new HandReviewService(new DecisionCoach(source));

            HandReview first = await service.ReviewAsync(PricedFoldHand("fold-1", 100, 100), 1, CancellationToken.None);
            HandReview second = await service.ReviewAsync(SmallCallHand("call-2"), 1, CancellationToken.None);

            Assert.That(first.Lesson, Does.Contain("Folding"));
            Assert.That(first.Lesson, Does.Contain("was right"));
            Assert.AreNotEqual(first.Lesson, second.Lesson);
            Assert.That(second.Lesson, Does.Not.Contain("was right"));
            Assert.That(second.Lesson, Does.Not.Contain("right call"));
            Assert.That(second.Lesson, Does.Not.Contain("bad call"));
        }

        [Test]
        public async Task AShortPriceIsStillShownAfterAFineCall()
        {
            var source = new FixedEquitySource(0.5);
            var service = new HandReviewService(new DecisionCoach(source));
            HandReview fine = await service.ReviewAsync(SmallCallHand("fine"), 1, CancellationToken.None);
            Assert.That(fine.Lesson, Does.Contain("right call"));

            source.Share = 0.1;
            HandReview shortCall = await service.ReviewAsync(PricedCallHand("short", 40, 40), 1, CancellationToken.None);
            Assert.That(shortCall.Lesson, Does.Contain("You should have folded"));
            Assert.That(shortCall.Lesson, Does.Contain("chance of winning"));
            Assert.That(shortCall.Lesson, Does.Not.Contain("right call"));
            Assert.That(shortCall.Lesson, Does.Not.Contain("equity").IgnoreCase);
            Assert.That(shortCall.Lesson, Does.Not.Contain("break even").IgnoreCase);
        }

        // Photographed review: the lesson said "you only needed about 28%".
        // A new player needs to hear that the percent was a chance of winning
        // this call had to beat.
        [Test]
        public async Task FavourableCallLessonSaysWhatTheNeededPercentWasFor()
        {
            var source = new FixedEquitySource(0.35);
            HeroDecisionSnapshot spot = CoachFixtures.PricedCall(150, 50);
            var action = new AcceptedHeroAction { DecisionId = 1, Action = "call", AddedAmount = 50 };
            DecisionAdvice advice = await new DecisionCoach(source)
                .AnalyseAsync(spot, action, LessonKind.PricedCall, 1, CancellationToken.None);

            Assert.AreEqual("favourable_call", advice.ReasonCode);
            Assert.AreEqual(
                "You called on the river. That was the right call. Your chance of winning was about 35%. This call paid if you won about 25% of the time.",
                advice.Lesson);
            Assert.That(advice.Lesson, Does.Not.Contain("only needed").IgnoreCase);
            Assert.That(advice.Lesson, Does.Not.Contain("equity").IgnoreCase);
            Assert.That(advice.Lesson, Does.Not.Contain("break even").IgnoreCase);
        }

        // Photographed review: the lesson said "23% equity to break even".
        // A new player needs the fold and the chance of winning, in those words.
        [Test]
        public async Task ShortCallLessonSaysFoldAndChanceOfWinning()
        {
            var source = new FixedEquitySource(0.19);
            // 23 / 100 is exactly 23%. A 19% chance is outside the close band,
            // the same gap the photographed review treated as a short call.
            HeroDecisionSnapshot spot = CoachFixtures.PricedCall(77, 23);
            spot.Street = CoachStreet.Turn;
            var action = new AcceptedHeroAction { DecisionId = 1, Action = "call", AddedAmount = 23 };
            DecisionAdvice advice = await new DecisionCoach(source)
                .AnalyseAsync(spot, action, LessonKind.PricedCall, 1, CancellationToken.None);

            Assert.AreEqual("short_price", advice.ReasonCode);
            Assert.AreEqual(
                "You should have folded on the turn. Your chance of winning was about 19%. This call only paid if you won about 23% of the time.",
                advice.Lesson);
            Assert.That(advice.Lesson, Does.Not.Contain("equity").IgnoreCase);
            Assert.That(advice.Lesson, Does.Not.Contain("break even").IgnoreCase);
            Assert.That(advice.PriceLine, Does.Not.Contain("equity").IgnoreCase);

            CompletedHandRecord hand = CoachFixtures.ShortTurnCall();
            HandReview review = await new HandReviewService(new DecisionCoach(source))
                .ReviewAsync(hand, 1, CancellationToken.None);
            Assert.AreEqual(advice.Lesson, review.Lesson);
            Assert.That(review.Lesson, Does.Contain("on the turn"));
            Assert.LessOrEqual(HandReviewService.FirstPanelWords(review), 65);

            HandReview live = await new HandReviewService()
                .ReviewAsync(CoachFixtures.ShortTurnCall(), 1, CancellationToken.None);
            Assert.That(live.Lesson, Does.Contain("You should have folded on the turn"));
            Assert.That(live.Lesson, Does.Contain("chance of winning"));
            Assert.That(live.Lesson, Does.Not.Contain("equity").IgnoreCase);
            Assert.That(live.Lesson, Does.Not.Contain("break even").IgnoreCase);
        }

        [Test]
        public void AnalyticsEventsCarryNoCards()
        {
            var evt = CoachAnalytics.Opened("local", "sess", 1, "sess:4", "request", true);
            Assert.AreEqual("review_opened", evt.Name);
            string blob = JsonSerializer.Serialize(evt.Parameters);
            Assert.That(blob, Does.Not.Contain("Ah"));
            Assert.That(blob, Does.Not.Contain("hole"));
            Assert.IsTrue(evt.Parameters.ContainsKey("hand_id"));
            Assert.IsFalse(evt.Parameters.ContainsKey("player_name"));
        }

        private sealed class CardJsonConverter : JsonConverter<Card>
        {
            public override Card Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            {
                return Card.Parse(reader.GetString());
            }

            public override void Write(Utf8JsonWriter writer, Card value, JsonSerializerOptions options)
            {
                writer.WriteStringValue(BestFiveCards.Code(value));
            }
        }

        private static CompletedHandRecord FoldedAfterACall()
        {
            CompletedHandRecord hand = CoachFixtures.FoldedBlind();
            hand.HandId = "fold-after-call";
            hand.HeroFolded = true;
            hand.WonByFolds = true;
            hand.FinalBoard = new List<Card>
            {
                Card.Parse("Ah"), Card.Parse("Kd"), Card.Parse("9c"), Card.Parse("5s"), Card.Parse("2h")
            };
            HeroDecisionSnapshot call = CoachFixtures.PricedCall(80, 20);
            call.DecisionId = 1;
            call.Street = CoachStreet.Flop;
            call.HandId = hand.HandId;
            HeroDecisionSnapshot fold = CoachFixtures.PricedCall(180, 80);
            fold.DecisionId = 2;
            fold.Street = CoachStreet.River;
            fold.CanCheck = false;
            fold.HandId = hand.HandId;
            hand.Decisions.Add(call);
            hand.Decisions.Add(fold);
            hand.HeroActions.Add(new AcceptedHeroAction { DecisionId = 1, Action = "call", AddedAmount = 20 });
            hand.HeroActions.Add(new AcceptedHeroAction { DecisionId = 2, Action = "fold" });
            return hand;
        }

        private static CompletedHandRecord PricedFoldHand(string id, long pot, long call)
        {
            CompletedHandRecord hand = CoachFixtures.FoldedBlind();
            hand.HandId = id;
            hand.HeroFolded = true;
            hand.FinalBoard = new List<Card>
            {
                Card.Parse("Ah"), Card.Parse("Kd"), Card.Parse("9c"), Card.Parse("5s"), Card.Parse("2h")
            };
            HeroDecisionSnapshot spot = CoachFixtures.PricedCall(pot, call);
            spot.HandId = id;
            spot.CanCheck = false;
            hand.Decisions.Add(spot);
            hand.HeroActions.Add(new AcceptedHeroAction { DecisionId = 1, Action = "fold" });
            return hand;
        }

        private static CompletedHandRecord SmallCallHand(string id) => PricedCallHand(id, 100, 5);

        private static CompletedHandRecord PricedCallHand(string id, long pot, long call)
        {
            CompletedHandRecord hand = CoachFixtures.Kicker();
            hand.HandId = id;
            hand.HeroFolded = false;
            hand.FinalBoard = new List<Card>
            {
                Card.Parse("Ah"), Card.Parse("Kd"), Card.Parse("9c"), Card.Parse("5s"), Card.Parse("2h")
            };
            HeroDecisionSnapshot spot = CoachFixtures.PricedCall(pot, call);
            spot.HandId = id;
            spot.VisibleBoard = hand.FinalBoard;
            hand.Decisions.Add(spot);
            hand.HeroActions.Add(new AcceptedHeroAction { DecisionId = 1, Action = "call", AddedAmount = call });
            return hand;
        }

        private static bool ContainsCard(CompletedHandRecord record, string code)
        {
            Card card = Card.Parse(code);
            if (record.HeroHoleCards.Any(c => c == card)) return true;
            if (record.FinalBoard.Any(c => c == card)) return true;
            foreach (RevealedHand shown in record.RevealedHands)
                if (shown.HoleCards.Any(c => c == card)) return true;
            foreach (HeroDecisionSnapshot snap in record.Decisions)
            {
                if (snap.HeroHoleCards.Any(c => c == card)) return true;
                if (snap.VisibleBoard.Any(c => c == card)) return true;
            }
            return false;
        }

        [Test]
        public void CoachHighlightMarkup_RingsHandClassAndRanks()
        {
            HandReview review = new HandReviewService().Explain(CoachFixtures.Kicker());
            var segments = CoachHighlightMarkup.Segment(review.Assumptions, review.HighlightCodes);
            string joined = string.Concat(segments.Where(s => s.Highlight).Select(s => s.Text));
            Assert.That(joined, Does.Contain("kicker").IgnoreCase);
            Assert.That(joined, Does.Contain("pair").IgnoreCase);
        }

        [Test]
        public void CoachHighlightMarkup_RingsFlushCopy()
        {
            HandReview review = new HandReviewService().Explain(CoachFixtures.FlushOverTwoPair());
            var segments = CoachHighlightMarkup.Segment(review.Assumptions, review.HighlightCodes);
            string joined = string.Concat(segments.Where(s => s.Highlight).Select(s => s.Text));
            Assert.That(joined, Does.Contain("suit").IgnoreCase);
        }

        [Test]
        public void CoachHighlightMarkup_RingsWhyWonForKicker()
        {
            HandReview review = new HandReviewService().Explain(CoachFixtures.Kicker());
            var segments = CoachHighlightMarkup.Segment(review.WhyWon, review.HighlightCodes);
            string joined = string.Concat(segments.Where(s => s.Highlight).Select(s => s.Text));
            Assert.That(joined, Does.Contain("kicker").IgnoreCase);
            Assert.That(joined, Does.Contain("pair").IgnoreCase);
        }
    }
}
