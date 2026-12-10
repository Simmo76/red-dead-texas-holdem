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
    }
}
