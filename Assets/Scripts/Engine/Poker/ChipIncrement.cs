using System;

namespace CinematicPoker.Engine.Poker
{
    /// <summary>
    /// Chip denomination for amounts the player chooses: the raise slider and
    /// Poker Coach bet/raise sizes. Totals land on $5 increments inside the
    /// legal range. An all-in stack that is not a multiple of $5 stays exact,
    /// and a range with no $5 chip in it keeps the legal total.
    /// The slider thumb still travels on a logarithmic curve; only the dollar
    /// amount is quantized, and the curve is sampled finely enough that every
    /// $5 stop has its own position.
    /// </summary>
    public static class ChipIncrement
    {
        public const long Step = 5;

        /// <summary>
        /// Nearest $5 total inside [min, max]. The all-in maximum is kept
        /// when it is not itself a multiple of $5. When the range holds no
        /// $5 chip, the clamped total is returned unchanged.
        /// </summary>
        public static long Snap(long amount, long min, long max)
        {
            if (max < min) max = min;
            if (amount < min) amount = min;
            else if (amount > max) amount = max;
            if (min == max) return min;
            if (amount == max) return max;

            if (!TryGrid(min, max, out long first, out long last))
                return amount;

            long snapped = (long)Math.Round(amount / (double)Step, MidpointRounding.AwayFromZero) * Step;
            if (snapped < first) return first;
            if (snapped > last) return last;
            return snapped;
        }

        /// <summary>
        /// How many logarithmic steps the slider needs so the largest dollar
        /// change, at the top of the curve, is at most half a $5 chip.
        /// Rounding then cannot skip a stop.
        /// </summary>
        public static int SliderSteps(long min, long max)
        {
            if (max <= min) return 1;
            double span = min > 0 ? Math.Log((double)max / min) : 2.2;
            double top = min > 0 ? max : Math.Max(1L, max - min);
            double steps = Math.Ceiling(top * span / (Step / 2.0));
            if (double.IsNaN(steps) || steps < 1) return 1;
            if (steps > 5_000_000d) return 5_000_000;
            return (int)steps;
        }

        /// <summary>
        /// Dollar amount for a logarithmic slider position. Position 0 is the
        /// first legal $5 total; the last position is the exact all-in.
        /// </summary>
        public static long SliderAmount(long min, long max, int position)
        {
            int steps = SliderSteps(min, max);
            if (max < min) max = min;
            if (max == min) return min;
            if (position >= steps) return max;
            if (position <= 0) position = 0;

            double t = position / (double)steps;
            double continuous = min > 0
                ? min * Math.Exp(Math.Log((double)max / min) * t)
                : min + (max - min) * Math.Pow(t, 2.2);
            long dollars = (long)Math.Round(continuous, MidpointRounding.AwayFromZero);
            return Snap(dollars, min, max);
        }

        /// <summary>Logarithmic slider position for a dollar amount.</summary>
        public static int SliderPosition(long min, long max, long amount)
        {
            int steps = SliderSteps(min, max);
            if (max <= min) return 0;
            if (amount >= max) return steps;
            if (amount <= min) return 0;

            double t = min > 0
                ? Math.Log((double)amount / min) / Math.Log((double)max / min)
                : Math.Pow((double)(amount - min) / (max - min), 1.0 / 2.2);
            return (int)Math.Round(Math.Clamp(t, 0, 1) * steps, MidpointRounding.AwayFromZero);
        }

        private static bool TryGrid(long min, long max, out long first, out long last)
        {
            first = CeilToStep(min);
            last = FloorToStep(max);
            return first <= last && first >= min && first <= max && last >= min && last <= max;
        }

        private static long CeilToStep(long amount)
        {
            if (amount <= 0) return 0;
            long rem = amount % Step;
            return rem == 0 ? amount : amount + (Step - rem);
        }

        private static long FloorToStep(long amount)
        {
            if (amount <= 0) return 0;
            return amount - (amount % Step);
        }
    }
}
