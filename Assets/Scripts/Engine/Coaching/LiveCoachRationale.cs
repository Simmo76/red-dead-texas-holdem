namespace CinematicPoker.Engine.Coaching
{
    /// <summary>
    /// Plain-English reasons for the live "What would AI do?" panel.
    /// Stats stay on the plaque above; this line teaches the decision so a
    /// learner does not have to decode percentages alone.
    /// </summary>
    public static class LiveCoachRationale
    {
        public static string UnopenedBet(int winPercent) =>
            "This hand wins often enough to bet for value — make them pay to see the next card.";

        public static string UnopenedCheck(int winPercent) =>
            winPercent > 40
                ? "Decent hand, not strong enough to build the pot — take the free card and see what develops."
                : "Weak hand. Check for free and only put chips in if the next card helps.";

        public static string NoPrice(bool canCheck) =>
            canCheck
                ? "Nothing to call here — check and see the next card for free."
                : "There isn't a call to price on this street — fold and wait.";

        /// <summary>
        /// Fold when the coach wants more edge than raw pot odds. A thin fold
        /// (win % still at or above pot odds) must not contradict the stats row.
        /// </summary>
        public static string FacingFold(int winPercent, int potOddsPercent, int opponents)
        {
            string vs = OpponentPhrase(opponents);
            if (winPercent >= potOddsPercent)
            {
                return "Your win chance only barely clears break-even. Against "
                    + vs + " that's too thin — fold and wait for a clearer edge.";
            }

            return "The pot isn't paying you back often enough for this call. Against "
                + vs + ", fold and keep your chips for a better spot.";
        }

        public static string FacingCall(long callAmount)
        {
            if (callAmount > 0)
            {
                return "Calling $" + callAmount
                    + " is worth it — you win often enough that the pot covers the price. Put the chips in.";
            }

            return "You win often enough that the pot covers the price — calling is the play.";
        }

        public static string FacingRaise() =>
            "You're ahead often enough to charge them. Raise for value and get paid when they call.";

        private static string OpponentPhrase(int opponents)
        {
            if (opponents <= 1) return "one player";
            return opponents + " players";
        }
    }
}
