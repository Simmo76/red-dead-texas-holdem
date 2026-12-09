using CinematicPoker.Engine.Coaching;
using NUnit.Framework;

namespace CinematicPoker.Engine.Tests
{
    [TestFixture]
    public class LiveCoachFacingPolicyTests
    {
        // Professional knobs mirrored by the live advisor in Home.razor.
        private const double Tightness = 0.6;
        private const double RiskTolerance = 0.5;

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
                canRaise: true);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
        }

        [Test]
        public void StrongEquityWithPriceSurplusRaisesForValue()
        {
            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.70,
                potOdds: 0.26,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Raise));
        }

        [Test]
        public void EquityJustUnderFloorCallsEvenWithWideMargin()
        {
            // 54% clears pot odds + edge by far more than 12%, but is still
            // not "ahead enough" to raise for value.
            var action = LiveCoachFacingPolicy.Decide(
                equity: 0.54,
                potOdds: 0.20,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
            Assert.That(0.54, Is.LessThan(LiveCoachFacingPolicy.ValueRaiseEquityFloor));
        }

        [Test]
        public void EquityAtFloorRaisesWhenMarginClears()
        {
            var action = LiveCoachFacingPolicy.Decide(
                equity: LiveCoachFacingPolicy.ValueRaiseEquityFloor,
                potOdds: 0.25,
                tightness: Tightness,
                riskTolerance: RiskTolerance,
                canRaise: true);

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
                canRaise: true);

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
                canRaise: false);

            Assert.That(action, Is.EqualTo(LiveCoachFacingPolicy.Action.Call));
        }
    }
}
