using System.Collections.Generic;
using CinematicPoker.Engine.Poker;
using NUnit.Framework;

namespace CinematicPoker.Engine.Tests
{
    [TestFixture]
    public class ChipIncrementTests
    {
        [Test]
        public void AdviceSizesRoundToFiveDollarChips()
        {
            // Facing a $79 bet, the pot-add target is $151. The plaque must
            // not print that odd total. $246 was the one-pair raise roast.
            Assert.That(ChipIncrement.Snap(151, 20, 4000), Is.EqualTo(150));
            Assert.That(ChipIncrement.Snap(246, 20, 4000), Is.EqualTo(245));
            Assert.That(ChipIncrement.Snap(22, 10, 1000), Is.EqualTo(20));
            Assert.That(ChipIncrement.Snap(98, 10, 1000), Is.EqualTo(100));
            Assert.That(ChipIncrement.Snap(82, 79, 1000), Is.EqualTo(80));
        }

        [Test]
        public void AllInStaysExactWhenTheStackIsOffTheGrid()
        {
            Assert.That(ChipIncrement.Snap(1003, 20, 1003), Is.EqualTo(1003));
            Assert.That(ChipIncrement.Snap(1002, 20, 1003), Is.EqualTo(1000));
        }

        [Test]
        public void OffGridMinimumOpensOnTheNextFiveDollarChip()
        {
            Assert.That(ChipIncrement.Snap(79, 79, 1000), Is.EqualTo(80));
        }

        [Test]
        public void RangeWithNoFiveDollarChipKeepsTheLegalTotal()
        {
            Assert.That(ChipIncrement.Snap(82, 81, 84), Is.EqualTo(82));
            Assert.That(ChipIncrement.Snap(81, 81, 81), Is.EqualTo(81));
        }

        [Test]
        public void SliderAmountsStayOnFiveDollarStops()
        {
            const long min = 20;
            const long max = 4000;
            int steps = ChipIncrement.SliderSteps(min, max);
            var seen = new HashSet<long>();
            long previous = ChipIncrement.SliderAmount(min, max, 0);

            for (int i = 0; i <= steps; i++)
            {
                long amount = ChipIncrement.SliderAmount(min, max, i);
                Assert.That(amount, Is.GreaterThanOrEqualTo(previous));
                if (amount != max)
                    Assert.That(amount % ChipIncrement.Step, Is.EqualTo(0), $"position {i} -> {amount}");
                if (amount > previous)
                    Assert.That(amount - previous, Is.EqualTo(ChipIncrement.Step),
                        $"position {i} jumped {previous} -> {amount}");
                seen.Add(amount);
                previous = amount;
            }

            for (long chip = min; chip <= max; chip += ChipIncrement.Step)
                Assert.That(seen, Does.Contain(chip));
            Assert.That(ChipIncrement.SliderAmount(min, max, 0), Is.EqualTo(min));
            Assert.That(ChipIncrement.SliderAmount(min, max, steps), Is.EqualTo(max));
        }

        [Test]
        public void SliderKeepsTheLogarithmicScale()
        {
            const long min = 20;
            const long max = 4000;
            int steps = ChipIncrement.SliderSteps(min, max);

            long atThirty = ChipIncrement.SliderAmount(min, max, (int)(steps * 0.30));
            long atHalf = ChipIncrement.SliderAmount(min, max, steps / 2);
            long linearHalf = (min + max) / 2;

            // Geometric mean of $20 and $4,000 is about $283. A linear slider
            // would already be near $2,000. $20–$100 still owns the left third.
            Assert.That(atThirty, Is.InRange(80, 140));
            Assert.That(atHalf, Is.InRange(250, 330));
            Assert.That(atHalf, Is.LessThan(linearHalf / 2));
        }

        [Test]
        public void OffGridAllInIsTheLastSliderPositionOnly()
        {
            const long min = 20;
            const long max = 1003;
            int steps = ChipIncrement.SliderSteps(min, max);

            Assert.That(ChipIncrement.SliderAmount(min, max, 0) % ChipIncrement.Step, Is.EqualTo(0));
            Assert.That(ChipIncrement.SliderAmount(min, max, steps), Is.EqualTo(max));
            Assert.That(ChipIncrement.SliderAmount(min, max, steps - 1), Is.EqualTo(1000));
        }

        [Test]
        public void SliderPositionRoundTripsAFiveDollarAmount()
        {
            int position = ChipIncrement.SliderPosition(20, 4000, 150);
            Assert.That(ChipIncrement.SliderAmount(20, 4000, position), Is.EqualTo(150));
        }
    }
}
