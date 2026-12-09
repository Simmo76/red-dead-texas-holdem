namespace CinematicPoker.Engine.Coaching
{
    /// <summary>
    /// Fold / call / raise choice for the live "What would AI do?" panel when
    /// the hero faces a bet. Pure pot-odds maths against counted equity — no
    /// range reading — with one hard rule: never label a raise "for value"
    /// unless equity is clearly ahead of a coin flip.
    /// </summary>
    public static class LiveCoachFacingPolicy
    {
        /// <summary>
        /// Minimum equity to raise for value. Clearing call pot-odds alone is
        /// not enough — that only proves a call. Below this floor the coach
        /// calls (or checks) instead of inventing a value raise.
        /// </summary>
        public const double ValueRaiseEquityFloor = 0.55;

        /// <summary>
        /// Extra cushion over break-even before a raise is even considered.
        /// Same band the live advisor used before the equity floor existed.
        /// </summary>
        public const double RaiseMarginOverPrice = 0.12;

        public enum Action
        {
            Fold,
            Call,
            Raise
        }

        /// <summary>
        /// Decide facing a priced bet. <paramref name="tightness"/> and
        /// <paramref name="riskTolerance"/> match the Professional profile
        /// knobs the live advisor mirrors (0–1).
        /// </summary>
        public static Action Decide(
            double equity,
            double potOdds,
            double tightness,
            double riskTolerance,
            bool canRaise)
        {
            double requiredEdge = tightness * 0.08 - riskTolerance * 0.04;
            double margin = equity - (potOdds + requiredEdge);

            if (margin < 0)
                return Action.Fold;

            if (canRaise
                && margin > RaiseMarginOverPrice
                && equity >= ValueRaiseEquityFloor)
                return Action.Raise;

            return Action.Call;
        }
    }
}
