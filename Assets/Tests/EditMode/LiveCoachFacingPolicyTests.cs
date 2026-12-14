using CinematicPoker.Engine.AI;
using CinematicPoker.Engine.Coaching;
using CinematicPoker.Engine.Poker;
using NUnit.Framework;

namespace CinematicPoker.Engine.Tests
{
    [TestFixture]
    public class LiveCoachFacingPolicyTests
    {
        // Professional knobs mirrored by the live advisor in Home.razor.
        private const double Tightness = 0.6;
        private const double RiskTolerance = 0.5;

        private static LiveCoachFacingPolicy.RaiseShape TwoPairDry() =>
            new LiveCoachFacingPolicy.RaiseShape(
                HandCategory.TwoPair, boardPaired: false, boardWet: false, facingRaise: false);

        private static LiveCoachFacingPolicy.RaiseShape PairFacingRaiseWet() =>
            new LiveCoachFacingPolicy.RaiseShape(
                HandCategory.Pair, boardPaired: false, boardWet: true, facingRaise: true);

        // Regression: T5o vs random (~47%) with a cheap call (~31% pot odds)
        // used to clear the raise-margin gate and get "raise for value".
        // Call pot-odds surplus is not a value raise — call instead.
        [Test]
        public void CheapCallWithCoinFlipEquityCallsNotRaises()
        {
            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.47,
                potOdds: 0.31,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                TwoPairDry());

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
        }

        [Test]
        public void StrongTwoPairWithPriceSurplusRaisesForValue()
        {
            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.70,
                potOdds: 0.26,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                TwoPairDry());

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Raise));
        }

        [Test]
        public void EquityJustUnderFloorCallsEvenWithWideMargin()
        {
            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.54,
                potOdds: 0.20,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                TwoPairDry());

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
            Assert.That(0.54, Is.LessThan(LiveCoachFacingPolicy.ValueRaiseEquityFloor));
        }

        [Test]
        public void EquityAtFloorRaisesWhenShapeAllows()
        {
            var action = LiveCoachFacingPolicy.Decide(
                equity: LiveCoachFacingPolicy.ValueRaiseEquityFloor,
                potOdds: 0.25,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                TwoPairDry());

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Raise));
        }

        [Test]
        public void BelowPotOddsFolds()
        {
            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.29,
                potOdds: 0.38,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                TwoPairDry());

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Fold));
        }

        [Test]
        public void StrongEquityWithoutRaiseOptionCalls()
        {
            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.70,
                potOdds: 0.26,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: false,
                TwoPairDry());

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
        }

        // Regression: coach photo — 66 on a paired jack board, 76% vs 20%,
        // "RAISE TO $246". Two pair on a paired board must stay a call.
        [Test]
        public void TwoPairOnPairedBoardCallsNotValueRaises()
        {
            var shape = new LiveCoachFacingPolicy.RaiseShape(
                HandCategory.TwoPair, boardPaired: true, boardWet: false, facingRaise: true);

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.76,
                potOdds: 0.20,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                shape);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
        }

        // Regression: hand #3772 — top pair into a raise on a wet board.
        [Test]
        public void OnePairFacingRaiseOnWetBoardCallsNotValueRaises()
        {
            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.77,
                potOdds: 0.20,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                PairFacingRaiseWet());

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
        }

        [Test]
        public void FullHouseOnPairedBoardMayValueRaise()
        {
            var shape = new LiveCoachFacingPolicy.RaiseShape(
                HandCategory.FullHouse, boardPaired: true, boardWet: false, facingRaise: true);

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.90,
                potOdds: 0.20,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                shape);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Raise));
        }

        [Test]
        public void RaiseShapeFromCardsDetectsPairedBoardAndTwoPair()
        {
            var hole = new[] { Card.Parse("6s"), Card.Parse("6c") };
            var board = new[]
            {
                Card.Parse("Jd"), Card.Parse("2h"), Card.Parse("5h"),
                Card.Parse("7s"), Card.Parse("Jc")
            };

            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: true);

            Assert.That(shape.HeroCategory, Is.EqualTo(HandCategory.TwoPair));
            Assert.That(shape.BoardPaired, Is.True);
            Assert.That(shape.FacingRaise, Is.True);
        }

        // Completing the big blind is not "facing a raise" — pocket pairs may
        // still clear the open one-pair value-raise path when shape says so.
        [Test]
        public void OnePairOpenOnDryBoardMayValueRaise()
        {
            var shape = new LiveCoachFacingPolicy.RaiseShape(
                HandCategory.Pair, boardPaired: false, boardWet: false, facingRaise: false);

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.72,
                potOdds: 0.25,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                shape);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Raise));
        }

        // Regression: Rank is 2–14; indexing a length-13 array with (int)Rank
        // crashed the live coach whenever a King or Ace hit the board.
        [Test]
        public void BoardHelpersTolerateKingAndAce()
        {
            var withKing = new[]
            {
                Card.Parse("Kh"), Card.Parse("9d"), Card.Parse("3c")
            };
            var withAcePair = new[]
            {
                Card.Parse("As"), Card.Parse("Ad"), Card.Parse("7h"), Card.Parse("2c")
            };
            var wheelish = new[]
            {
                Card.Parse("Ah"), Card.Parse("2d"), Card.Parse("3c"), Card.Parse("9s")
            };

            Assert.DoesNotThrow(() => LiveCoachBoard.IsPaired(withKing));
            Assert.DoesNotThrow(() => LiveCoachBoard.IsConnected(withKing));
            Assert.DoesNotThrow(() => LiveCoachBoard.IsWet(withKing));
            Assert.IsFalse(LiveCoachBoard.IsPaired(withKing));

            Assert.IsTrue(LiveCoachBoard.IsPaired(withAcePair));
            Assert.IsTrue(LiveCoachBoard.IsConnected(wheelish));

            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(
                new[] { Card.Parse("Qs"), Card.Parse("Jd") },
                withKing,
                facingRaise: false);
            Assert.That(shape.HeroCategory, Is.EqualTo(HandCategory.HighCard));
        }

        // Hand #3829 / JT photo: AKo, call $10 into $15 (40% pot odds) vs 3
        // random (~36% equity) used to fold. Never teach that.
        [Test]
        public void AceKingCheapPreflopNeverFoldsEvenWhenEquityUnderPotOdds()
        {
            var ako = new[] { Card.Parse("Ac"), Card.Parse("Kd") };
            Assert.That(LiveCoachFacingPolicy.IsAceKing(ako), Is.True);
            Assert.That(
                LiveCoachFacingPolicy.IsCheapPreflopContinue(
                    isPreflop: true, facingRaise: false, callAmount: 10, bigBlind: 10),
                Is.True);

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.36,
                potOdds: 0.40,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                shape: default,
                aceKingCheapPreflop: true);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Raise));
        }

        // Dealer KTo, call $10, 41% vs 40% vs 2 — Professional cushion
        // used to fold a one-big-blind complete. Call instead.
        [Test]
        public void KingTenCheapPreflopCallsWhenJustOverPotOdds()
        {
            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.41,
                potOdds: 0.40,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                shape: default,
                aceKingCheapPreflop: false,
                cheapPreflopUnraised: true);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
        }

        [Test]
        public void SuitedQueenSevenCheapPreflopCallsInsideImpliedOddsGap()
        {
            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.39,
                potOdds: 0.40,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                shape: default,
                cheapPreflopUnraised: true);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
        }

        [Test]
        public void TrashCheapPreflopStillFoldsWellUnderPotOdds()
        {
            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.30,
                potOdds: 0.40,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                shape: default,
                cheapPreflopUnraised: true);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Fold));
        }

        [Test]
        public void AceKingFacingRaiseStillUsesNormalFoldMath()
        {
            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.36,
                potOdds: 0.40,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                shape: default,
                aceKingCheapPreflop: false);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Fold));
        }

        // Kill the ×3 ladder: facing $79 into a ~$109 pot should add a pot
        // fraction, not jump to ~$240.
        [Test]
        public void FacingRaiseTargetIsPotAddNotTriplePreviousBet()
        {
            long target = LiveCoachFacingPolicy.FacingRaiseTarget(
                currentBet: 79, pot: 109, bigBlind: 10, aggression: 0.65);

            Assert.That(target, Is.EqualTo(151));
            Assert.That(target, Is.LessThan(79 * 2), "must not ≈3× the previous bet");
        }

        // Hand #3833 photo: J♦8♥ on K♠A♦6♦4♣, CALL at 37% vs 31%. Air
        // facing a barrel must fold — uniform equity overrates jack-high.
        [Test]
        public void AirFacingBetFoldsEvenWhenUniformEquityClearsPotOdds()
        {
            var hole = new[] { Card.Parse("Jd"), Card.Parse("8h") };
            var board = new[]
            {
                Card.Parse("Ks"), Card.Parse("Ad"), Card.Parse("6d"), Card.Parse("4c")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.IsAir, Is.True);
            Assert.That(shape.HasFlushDraw, Is.False);

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.37,
                potOdds: 0.31,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                shape);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Fold));
        }

        [Test]
        public void FlushDrawIsNotTreatedAsAir()
        {
            var hole = new[] { Card.Parse("Ah"), Card.Parse("2h") };
            var board = new[]
            {
                Card.Parse("Kh"), Card.Parse("9h"), Card.Parse("3c")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.HasFlushDraw, Is.True);
            Assert.That(shape.IsAir, Is.False);
        }

        // Hand #3989: J♥9♥ on 7♣K♠Q♥Q♠5♣, CALL $80 at 37% vs 31%. Playing the
        // board queens with a jack kicker after a barrel must fold — the
        // evaluator's "Pair" is not a hole-card pair.
        [Test]
        public void PlayingBoardPairFacingBetFoldsEvenWhenEquityClearsPotOdds()
        {
            var hole = new[] { Card.Parse("Jh"), Card.Parse("9h") };
            var board = new[]
            {
                Card.Parse("7c"), Card.Parse("Ks"), Card.Parse("Qh"),
                Card.Parse("Qs"), Card.Parse("5c")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.HeroCategory, Is.EqualTo(HandCategory.Pair));
            Assert.That(shape.BoardPaired, Is.True);
            Assert.That(shape.IsPlayingBoardPair, Is.True);
            Assert.That(shape.IsAir, Is.False);

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.37,
                potOdds: 0.31,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                shape);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Fold));
        }

        [Test]
        public void TripsOnPairedBoardAreNotPlayingBoardPair()
        {
            var hole = new[] { Card.Parse("Qc"), Card.Parse("2s") };
            var board = new[]
            {
                Card.Parse("7c"), Card.Parse("Ks"), Card.Parse("Qh"),
                Card.Parse("Qs"), Card.Parse("5c")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.HeroCategory, Is.EqualTo(HandCategory.ThreeOfAKind));
            Assert.That(shape.IsPlayingBoardPair, Is.False);
        }

        // Hand #3887: A♦Q♣ on 6♣2♣4♣8♣2♠ — queen-high flush, ~89% equity,
        // coach said CHECK because the paired-board gate demanded a boat.
        [Test]
        public void FlushOnPairedBoardMayValueBetWhenEquityClearsThreshold()
        {
            var hole = new[] { Card.Parse("Ad"), Card.Parse("Qc") };
            var board = new[]
            {
                Card.Parse("6c"), Card.Parse("2c"), Card.Parse("4c"),
                Card.Parse("8c"), Card.Parse("2s")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.HeroCategory, Is.EqualTo(HandCategory.Flush));
            Assert.That(shape.BoardPaired, Is.True);
            Assert.That(
                LiveCoachFacingPolicy.AllowsUnopenedValueBet(0.89, betThreshold: 0.52, shape),
                Is.True);
        }

        [Test]
        public void ThinTwoPairOnPairedBoardStillBlocksUnopenedValueBet()
        {
            var shape = new LiveCoachFacingPolicy.RaiseShape(
                HandCategory.TwoPair, boardPaired: true, boardWet: false, facingRaise: false);

            Assert.That(
                LiveCoachFacingPolicy.AllowsUnopenedValueBet(0.68, betThreshold: 0.52, shape),
                Is.False);
        }

        // Hand #3981: Q♥Q♠ on 8♥8♠3♠5♠2♦ — two pair, ~83% equity, coach said
        // CHECK and called 83% "not a clear favourite" because the paired-board
        // gate blocked every two-pair value bet.
        [Test]
        public void StrongTwoPairOnPairedBoardMayUnopenedValueBet()
        {
            var hole = new[] { Card.Parse("Qh"), Card.Parse("Qs") };
            var board = new[]
            {
                Card.Parse("8h"), Card.Parse("8s"), Card.Parse("3s"),
                Card.Parse("5s"), Card.Parse("2d")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.HeroCategory, Is.EqualTo(HandCategory.TwoPair));
            Assert.That(shape.BoardPaired, Is.True);
            Assert.That(
                LiveCoachFacingPolicy.AllowsUnopenedValueBet(0.83, betThreshold: 0.52, shape),
                Is.True);
        }

        [Test]
        public void OnePairOnPairedBoardStillBlocksUnopenedValueBet()
        {
            var shape = new LiveCoachFacingPolicy.RaiseShape(
                HandCategory.Pair, boardPaired: true, boardWet: false, facingRaise: false);

            Assert.That(
                LiveCoachFacingPolicy.AllowsUnopenedValueBet(0.90, betThreshold: 0.52, shape),
                Is.False);
        }

        // Hand #3976: A♥Q♣ on 4♥3♥2♣A♠ — top pair, ~72% equity, coach said
        // CHECK because the wet-board gate blocked every one-pair value bet.
        [Test]
        public void StrongTopPairOnWetBoardMayUnopenedValueBet()
        {
            var hole = new[] { Card.Parse("Ah"), Card.Parse("Qc") };
            var board = new[]
            {
                Card.Parse("4h"), Card.Parse("3h"), Card.Parse("2c"),
                Card.Parse("As")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.HeroCategory, Is.EqualTo(HandCategory.Pair));
            Assert.That(shape.BoardWet, Is.True);
            Assert.That(
                LiveCoachFacingPolicy.AllowsUnopenedValueBet(0.72, betThreshold: 0.52, shape),
                Is.True);
        }

        [Test]
        public void ThinOnePairOnWetBoardStillBlocksUnopenedValueBet()
        {
            var shape = new LiveCoachFacingPolicy.RaiseShape(
                HandCategory.Pair, boardPaired: false, boardWet: true, facingRaise: false);

            Assert.That(
                LiveCoachFacingPolicy.AllowsUnopenedValueBet(0.58, betThreshold: 0.52, shape),
                Is.False);
        }

        // Audit soak: AhTh on 7c Kc Kh 2d, ~60% vs ~22% — Ace kicker on the
        // board kings must call, not inherit the Jack-kicker auto-fold.
        [Test]
        public void AceKickerOnBoardPairCallsWhenPriced()
        {
            var hole = new[] { Card.Parse("Ah"), Card.Parse("Th") };
            var board = new[]
            {
                Card.Parse("7c"), Card.Parse("Kc"), Card.Parse("Kh"), Card.Parse("2d")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.IsPlayingBoardPair, Is.True);
            Assert.That(shape.BoardPairIsTop, Is.True);
            Assert.That(shape.HasStrongBoardPairKicker, Is.True);
            Assert.That(shape.BoardPairKicker, Is.EqualTo(Rank.Ace));

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.60,
                potOdds: 0.22,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                shape);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
        }

        // Hand #4136: A♣7♠ on K♣3♠2♠ / turn 3♦ — flop ace-high "weak", then
        // turn board-pairs and the old Ace-kicker carve-out called Casey's
        // bets; showdown lost to JJ for jacks and threes.
        [Test]
        public void Hand4136AceHighUnderpairBoardPairFoldsFacingBet()
        {
            var hole = new[] { Card.Parse("Ac"), Card.Parse("7s") };
            var turn = new[]
            {
                Card.Parse("Kc"), Card.Parse("3s"), Card.Parse("2s"), Card.Parse("3d")
            };
            var river = new[]
            {
                Card.Parse("Kc"), Card.Parse("3s"), Card.Parse("2s"), Card.Parse("3d"),
                Card.Parse("6s")
            };

            foreach (var board in new[] { turn, river })
            {
                var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(
                    hole, board, facingRaise: false);
                Assert.That(shape.IsPlayingBoardPair, Is.True);
                Assert.That(shape.BoardPairIsTop, Is.False);
                Assert.That(shape.HasStrongBoardPairKicker, Is.False);

                var action = LiveCoachFacingPolicy.Decide(
                    equity: 0.35,
                    potOdds: 0.28,
                    tightness: Tightness,
                    riskTolerance: RiskTolerance,
                    canRaise: true,
                    shape);

                Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Fold));
            }
        }

        [Test]
        public void AceKickerOnTopBoardPairStillFoldsToRaise()
        {
            var hole = new[] { Card.Parse("Ah"), Card.Parse("Th") };
            var board = new[]
            {
                Card.Parse("7c"), Card.Parse("Kc"), Card.Parse("Kh"), Card.Parse("2d")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: true);

            Assert.That(shape.HasStrongBoardPairKicker, Is.True);

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.60,
                potOdds: 0.22,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                shape);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Fold));
        }

        [Test]
        public void KingKickerOnBoardPairCallsWhenPriced()
        {
            var hole = new[] { Card.Parse("Kd"), Card.Parse("9c") };
            var board = new[]
            {
                Card.Parse("8h"), Card.Parse("8d"), Card.Parse("3c"), Card.Parse("2s")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.HasStrongBoardPairKicker, Is.True);

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.58,
                potOdds: 0.22,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: false,
                shape);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
        }

        [Test]
        public void OpenEndedStraightDrawIsNotTreatedAsAir()
        {
            var hole = new[] { Card.Parse("Ts"), Card.Parse("Jc") };
            var board = new[]
            {
                Card.Parse("Qs"), Card.Parse("9d"), Card.Parse("4s")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.HasOpenEndedStraightDraw, Is.True);
            Assert.That(shape.IsAir, Is.False);
            Assert.That(shape.HeroCategory, Is.EqualTo(HandCategory.HighCard));

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.63,
                potOdds: 0.35,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                shape);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
        }

        [Test]
        public void OpenEnderOnEightTenNineBoardCallsWhenPriced()
        {
            var hole = new[] { Card.Parse("Jc"), Card.Parse("9s") };
            var board = new[]
            {
                Card.Parse("3h"), Card.Parse("8s"), Card.Parse("Td")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.HasOpenEndedStraightDraw, Is.True);
            Assert.That(shape.IsAir, Is.False);

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.62,
                potOdds: 0.33,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: false,
                shape);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
        }

        [Test]
        public void OpenEnderCallsWhenEquityMeetsPotOddsWithoutExtraCushion()
        {
            var hole = new[] { Card.Parse("Ts"), Card.Parse("Jc") };
            var board = new[]
            {
                Card.Parse("Qs"), Card.Parse("9d"), Card.Parse("4s")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.40,
                potOdds: 0.38,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: false,
                shape);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
        }

        [Test]
        public void HighCardIsNeverAnUnopenedValueBet()
        {
            var hole = new[] { Card.Parse("Ks"), Card.Parse("8d") };
            var board = new[]
            {
                Card.Parse("Js"), Card.Parse("Qh"), Card.Parse("2s")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.HeroCategory, Is.EqualTo(HandCategory.HighCard));
            Assert.That(
                LiveCoachFacingPolicy.AllowsUnopenedValueBet(0.52, betThreshold: 0.50, shape),
                Is.False);
        }

        [Test]
        public void BottomPairBelowOnePairFloorIsNotAnUnopenedValueBet()
        {
            var hole = new[] { Card.Parse("6d"), Card.Parse("5s") };
            var board = new[]
            {
                Card.Parse("6h"), Card.Parse("Td"), Card.Parse("Js"),
                Card.Parse("Kd"), Card.Parse("3h")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.HeroCategory, Is.EqualTo(HandCategory.Pair));
            Assert.That(
                LiveCoachFacingPolicy.AllowsUnopenedValueBet(0.53, betThreshold: 0.50, shape),
                Is.False);
        }

        [Test]
        public void UnderpairBelowOnePairFloorIsNotAnUnopenedValueBet()
        {
            var hole = new[] { Card.Parse("7c"), Card.Parse("7h") };
            var board = new[]
            {
                Card.Parse("Qc"), Card.Parse("9s"), Card.Parse("6h"),
                Card.Parse("Js"), Card.Parse("5c")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.HeroCategory, Is.EqualTo(HandCategory.Pair));
            Assert.That(
                LiveCoachFacingPolicy.AllowsUnopenedValueBet(0.54, betThreshold: 0.50, shape),
                Is.False);
        }

        // Watch item: 73% two pair on a paired board on the flop/turn still
        // sits under the 75% floor from the Queens-on-eights roast.
        [Test]
        public void PairedBoardTwoPairAtSeventyThreeStillChecks()
        {
            var shape = new LiveCoachFacingPolicy.RaiseShape(
                HandCategory.TwoPair, boardPaired: true, boardWet: false, facingRaise: false,
                boardCards: 3);

            Assert.That(
                LiveCoachFacingPolicy.AllowsUnopenedValueBet(0.73, betThreshold: 0.52, shape),
                Is.False);
            Assert.That(LiveCoachFacingPolicy.PairedBoardTwoPairValueEquityFloor, Is.EqualTo(0.75));
        }

        // Pocket JJ on 6♦K♠Q♦5♥Q♠ — queens+jacks ~59% vs 2. Checked-to river
        // must allow a small value bet (Gallery $30 win roast).
        [Test]
        public void RiverQueensAndJacksMayUnopenedValueBetVsTwo()
        {
            var hole = new[] { Card.Parse("Jd"), Card.Parse("Jh") };
            var board = new[]
            {
                Card.Parse("6d"), Card.Parse("Ks"), Card.Parse("Qd"),
                Card.Parse("5h"), Card.Parse("Qs")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.HeroCategory, Is.EqualTo(HandCategory.TwoPair));
            Assert.That(shape.BoardPaired, Is.True);
            Assert.That(shape.BoardCards, Is.EqualTo(5));
            Assert.That(
                LiveCoachFacingPolicy.AllowsUnopenedValueBet(0.594, betThreshold: 0.52, shape),
                Is.True);
            Assert.That(
                LiveCoachFacingPolicy.PairedBoardTwoPairRiverValueEquityFloor,
                Is.EqualTo(0.58));
        }

        [Test]
        public void LiveCoachAdvisorKnobsMatchProfessionalProfile()
        {
            AIProfile pro = AIProfile.Professional();
            Assert.That(LiveCoachAdvisor.Aggression, Is.EqualTo(pro.Aggression).Within(1e-9));
            Assert.That(LiveCoachAdvisor.Tightness, Is.EqualTo(pro.Tightness).Within(1e-9));
            Assert.That(LiveCoachAdvisor.RiskTolerance, Is.EqualTo(pro.RiskTolerance).Within(1e-9));
        }

        // Settings difficulty only scales NPC skill/noise. After Easy/Normal/Hard
        // Apply, Professional tightness/risk are unchanged — so the P1 call spots
        // stay identical at every table difficulty.
        [TestCase(AIDifficulty.Easy)]
        [TestCase(AIDifficulty.Normal)]
        [TestCase(AIDifficulty.Hard)]
        public void AceKickerBoardPairCallIsStableAcrossDifficultyKnobs(int difficulty)
        {
            AIProfile scaled = AIDifficulty.Apply(AIProfile.Professional(), difficulty);
            var hole = new[] { Card.Parse("Ah"), Card.Parse("Th") };
            var board = new[]
            {
                Card.Parse("7c"), Card.Parse("Kc"), Card.Parse("Kh"), Card.Parse("2d")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.60,
                potOdds: 0.22,
                tightness: scaled.Tightness,
                riskTolerance: scaled.RiskTolerance,
                canRaise: true,
                shape);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
        }

        [TestCase(AIDifficulty.Easy)]
        [TestCase(AIDifficulty.Normal)]
        [TestCase(AIDifficulty.Hard)]
        public void OpenEnderCallIsStableAcrossDifficultyKnobs(int difficulty)
        {
            AIProfile scaled = AIDifficulty.Apply(AIProfile.Professional(), difficulty);
            var hole = new[] { Card.Parse("Ts"), Card.Parse("Jc") };
            var board = new[]
            {
                Card.Parse("Qs"), Card.Parse("9d"), Card.Parse("4s")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.40,
                potOdds: 0.38,
                tightness: scaled.Tightness,
                riskTolerance: scaled.RiskTolerance,
                canRaise: false,
                shape);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
        }

        [TestCase(AIDifficulty.Easy)]
        [TestCase(AIDifficulty.Normal)]
        [TestCase(AIDifficulty.Hard)]
        public void KingTenCheapPreflopCallIsStableAcrossDifficultyKnobs(int difficulty)
        {
            AIProfile scaled = AIDifficulty.Apply(AIProfile.Professional(), difficulty);

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.41,
                potOdds: 0.40,
                tightness: scaled.Tightness,
                riskTolerance: scaled.RiskTolerance,
                canRaise: true,
                shape: default,
                cheapPreflopUnraised: true);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
        }

        [Test]
        public void QueenKickerOnBoardPairStillAutoFoldsWhenPriced()
        {
            var hole = new[] { Card.Parse("Qd"), Card.Parse("9c") };
            var board = new[]
            {
                Card.Parse("8h"), Card.Parse("8d"), Card.Parse("3c"), Card.Parse("2s")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.IsPlayingBoardPair, Is.True);
            Assert.That(shape.HasStrongBoardPairKicker, Is.False);

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.58,
                potOdds: 0.22,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: false,
                shape);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Fold));
        }

        [Test]
        public void AceKickerOnBoardPairStillFoldsWhenUnderPotOdds()
        {
            var hole = new[] { Card.Parse("Ah"), Card.Parse("Th") };
            var board = new[]
            {
                Card.Parse("7c"), Card.Parse("Kc"), Card.Parse("Kh"), Card.Parse("2d")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.20,
                potOdds: 0.40,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: false,
                shape);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Fold));
        }

        // Gutshots are real draws — not "no real draw" air. When priced, call.
        [Test]
        public void GutshotIsNotAirAndCallsWhenPriced()
        {
            var hole = new[] { Card.Parse("Kh"), Card.Parse("Td") };
            var board = new[]
            {
                Card.Parse("Qs"), Card.Parse("9c"), Card.Parse("2h")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.HasOpenEndedStraightDraw, Is.False);
            Assert.That(shape.HasGutshotStraightDraw, Is.True);
            Assert.That(shape.IsAir, Is.False);

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.37,
                potOdds: 0.31,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: false,
                shape);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
        }

        // Mirror of the flush-draw carve-out: an open-ender on a paired board
        // is not "just the board pair" — use pot-odds math (and the OESD
        // cushion skip) instead of the weak-kicker auto-fold.
        [Test]
        public void OpenEnderOnPairedBoardCallsWhenPriced()
        {
            var hole = new[] { Card.Parse("6c"), Card.Parse("7d") };
            var board = new[]
            {
                Card.Parse("5h"), Card.Parse("5s"), Card.Parse("8c")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.BoardPaired, Is.True);
            Assert.That(shape.HasOpenEndedStraightDraw, Is.True);
            Assert.That(shape.IsPlayingBoardPair, Is.False);

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.45,
                potOdds: 0.33,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: false,
                shape);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
        }

        // Watch: flush draws skip the air auto-fold but still take the
        // Professional cushion. Smoke-test before extending the OESD
        // equity>=potOdds bypass to flush draws.
        [Test]
        public void FlushDrawStillFoldsInsideProfessionalCushion()
        {
            var hole = new[] { Card.Parse("Ah"), Card.Parse("2h") };
            var board = new[]
            {
                Card.Parse("Kh"), Card.Parse("9h"), Card.Parse("3c")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.HasFlushDraw, Is.True);
            Assert.That(shape.IsAir, Is.False);

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.40,
                potOdds: 0.38,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: false,
                shape);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Fold));
        }

        // Watch: +8% cheap-preflop implied lets ~32% vs 40% limp completes
        // (A3o-class) call. Smoke-test whether that feels too loose before
        // tightening the allowance.
        [Test]
        public void CheapPreflopThirtyTwoVsFortyStillCallsInsideImpliedOdds()
        {
            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.32,
                potOdds: 0.40,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                shape: default,
                cheapPreflopUnraised: true);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
        }
    }
}
