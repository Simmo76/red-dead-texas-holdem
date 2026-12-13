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

        // Hand #4095: Q♣4♣ on 4♥A♦7♥9♣5♣, CALL $245 at 42% vs 31%. Bottom
        // pair facing a river barrel must fold — uniform equity vs random
        // overrates weak made pairs the same way it overrates air.
        [Test]
        public void BottomPairFacingBetFoldsEvenWhenEquityClearsPotOdds()
        {
            var hole = new[] { Card.Parse("Qc"), Card.Parse("4c") };
            var board = new[]
            {
                Card.Parse("4h"), Card.Parse("Ad"), Card.Parse("7h"),
                Card.Parse("9c"), Card.Parse("5c")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.HeroCategory, Is.EqualTo(HandCategory.Pair));
            Assert.That(shape.IsWeakOnePair, Is.True);
            Assert.That(shape.IsAir, Is.False);
            Assert.That(shape.IsPlayingBoardPair, Is.False);

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.42,
                potOdds: 0.31,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                shape);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Fold));
        }

        [Test]
        public void TopPairFacingBetMayStillCallWhenEquityClearsPotOdds()
        {
            var hole = new[] { Card.Parse("Ac"), Card.Parse("Qc") };
            var board = new[]
            {
                Card.Parse("Ah"), Card.Parse("7d"), Card.Parse("9c"),
                Card.Parse("5s"), Card.Parse("2c")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.HeroCategory, Is.EqualTo(HandCategory.Pair));
            Assert.That(shape.IsWeakOnePair, Is.False);

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.42,
                potOdds: 0.31,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                shape);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
        }

        [Test]
        public void OverpairFacingBetIsNotWeakOnePair()
        {
            // Kings over a Queen-high board — true overpair, not underpair.
            var hole = new[] { Card.Parse("Kc"), Card.Parse("Kd") };
            var board = new[]
            {
                Card.Parse("Qh"), Card.Parse("7d"), Card.Parse("4c"),
                Card.Parse("9s"), Card.Parse("5c")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.HeroCategory, Is.EqualTo(HandCategory.Pair));
            Assert.That(shape.IsWeakOnePair, Is.False);
        }

        [Test]
        public void UnderpairFacingBetIsWeakOnePair()
        {
            var hole = new[] { Card.Parse("2c"), Card.Parse("2d") };
            var board = new[]
            {
                Card.Parse("4h"), Card.Parse("Ad"), Card.Parse("7h"),
                Card.Parse("9c"), Card.Parse("5c")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.HeroCategory, Is.EqualTo(HandCategory.Pair));
            Assert.That(shape.IsWeakOnePair, Is.True);
        }

        // Hand #4110: Q♦4♣ on Q♣A♠4♠ — two pair under the Ace. Uniform equity
        // still looks like a value raise; teaching a multiway stack-off under
        // an Ace does not survive review (JJ hit trips; Q♥ also had top pair).
        [Test]
        public void NonTopTwoPairUnderAceDoesNotValueRaise()
        {
            var hole = new[] { Card.Parse("Qd"), Card.Parse("4c") };
            var board = new[]
            {
                Card.Parse("Qc"), Card.Parse("As"), Card.Parse("4s")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: true);

            Assert.That(shape.HeroCategory, Is.EqualTo(HandCategory.TwoPair));
            Assert.That(shape.IsNonTopTwoPair, Is.True);
            Assert.That(
                LiveCoachFacingPolicy.AllowsValueRaise(0.78, shape),
                Is.False);

            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.78,
                potOdds: 0.28,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true,
                shape);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
        }

        [Test]
        public void NonTopTwoPairUnderAceDoesNotUnopenedValueBet()
        {
            var hole = new[] { Card.Parse("Qd"), Card.Parse("4c") };
            var board = new[]
            {
                Card.Parse("Qc"), Card.Parse("As"), Card.Parse("4s")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.IsNonTopTwoPair, Is.True);
            Assert.That(
                LiveCoachFacingPolicy.AllowsUnopenedValueBet(0.78, betThreshold: 0.52, shape),
                Is.False);
        }

        [Test]
        public void TopTwoPairWithAceMayStillValueRaise()
        {
            var hole = new[] { Card.Parse("Ad"), Card.Parse("4c") };
            var board = new[]
            {
                Card.Parse("Qc"), Card.Parse("As"), Card.Parse("4s")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: true);

            Assert.That(shape.HeroCategory, Is.EqualTo(HandCategory.TwoPair));
            Assert.That(shape.IsNonTopTwoPair, Is.False);
            Assert.That(
                LiveCoachFacingPolicy.AllowsValueRaise(0.78, shape),
                Is.True);
        }

        [Test]
        public void TopAndBottomTwoPairIsNotNonTop()
        {
            var hole = new[] { Card.Parse("Qd"), Card.Parse("4c") };
            var board = new[]
            {
                Card.Parse("Qc"), Card.Parse("7s"), Card.Parse("4s")
            };
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(hole, board, facingRaise: false);

            Assert.That(shape.HeroCategory, Is.EqualTo(HandCategory.TwoPair));
            Assert.That(shape.IsNonTopTwoPair, Is.False);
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
    }
}
