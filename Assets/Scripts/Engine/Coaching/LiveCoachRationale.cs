namespace CinematicPoker.Engine.Coaching
{
    /// <summary>
    /// One live-coach lesson: a short lead the player can skim, then a
    /// second paragraph that teaches the maths in beginner language.
    /// Stats stay on the plaque above; these lines explain the decision.
    /// </summary>
    public readonly struct CoachLesson
    {
        public string Lead { get; }
        public string Detail { get; }

        public CoachLesson(string lead, string detail)
        {
            Lead = lead ?? string.Empty;
            Detail = detail ?? string.Empty;
        }
    }

    /// <summary>
    /// Plain-English reasons for the live "What would AI do?" panel.
    /// Written like a table coach: first the call, then why the numbers
    /// support it, without jargon the learner has not earned yet.
    /// </summary>
    public static class LiveCoachRationale
    {
        public static CoachLesson UnopenedBet(int winPercent) =>
            new CoachLesson(
                "This hand wins often enough to bet for value — make them pay to see the next card.",
                "Your " + winPercent
                    + "% equity means that if we dealt out the rest of the cards many times, you would win about "
                    + winPercent
                    + " of those runouts. Betting builds the pot while you are ahead, so weaker hands must pay or fold. Checking would gift free cards that can catch up and erase that edge.");

        public static CoachLesson UnopenedCheck(int winPercent) =>
            winPercent > 40
                ? new CoachLesson(
                    "Decent hand, not strong enough to build the pot — take the free card and see what develops.",
                    "Around " + winPercent
                        + "% is promising but not a clear favourite yet. Checking costs nothing and keeps the pot small while you wait for a friendlier card. Betting here mostly gets called by stronger hands and folds out the junk you wanted to keep in.")
                : new CoachLesson(
                    "Weak hand. Check for free and only put chips in if the next card helps.",
                    "With about " + winPercent
                        + "% equity you are usually behind. A bet would be guessing — check, see a free card, and reassess. Save chips for spots where the maths is clearer.");

        public static CoachLesson NoPrice(bool canCheck) =>
            canCheck
                ? new CoachLesson(
                    "Nothing to call here — check and see the next card for free.",
                    "There is no price to compare against your equity on this street. Take the free card, then ask again once someone puts chips in.")
                : new CoachLesson(
                    "There isn't a call to price on this street — fold and wait.",
                    "Without a call amount we cannot weigh pot odds against your win chance. Fold, keep your chips, and look for a clearer decision next time.");

        /// <summary>
        /// Fold when the coach wants more edge than raw pot odds. A thin fold
        /// (win % still at or above pot odds) must not contradict the stats row.
        /// </summary>
        public static CoachLesson FacingFold(int winPercent, int potOddsPercent, int opponents)
        {
            string vs = OpponentPhrase(opponents);
            if (winPercent >= potOddsPercent)
            {
                return new CoachLesson(
                    "Your win chance only barely clears break-even. Against "
                        + vs + " that's too thin — fold and wait for a clearer edge.",
                    "Break-even (pot odds) is " + potOddsPercent
                        + "% — the share of wins you need for a call to pay for itself. Your estimate is "
                        + winPercent
                        + "%, so on raw maths the call is close. Pros still want a cushion for estimation error and later bets; against "
                        + vs + " that cushion is missing, so folding is the disciplined play.");
            }

            return new CoachLesson(
                "The pot isn't paying you back often enough for this call. Against "
                    + vs + ", fold and keep your chips for a better spot.",
                "To break even you need about " + potOddsPercent
                    + "% equity; we count roughly " + winPercent
                    + "%. That gap means each call loses money on average even before someone bets again. Folding is not giving up — it is refusing a price that does not pay.");
        }

        public static CoachLesson FacingCall(long callAmount, int winPercent, int potOddsPercent)
        {
            string lead = callAmount > 0
                ? "Calling $" + callAmount
                    + " is worth it — you win often enough that the pot covers the price. Put the chips in."
                : "You win often enough that the pot covers the price — calling is the play.";

            return new CoachLesson(
                lead,
                "Pot odds say you need about " + potOddsPercent
                    + "% to break even on this call; your equity is about " + winPercent
                    + "%. That surplus is your expected profit if the betting stopped here. Call to realise it — folding would throw away a favourable price.");
        }

        public static CoachLesson FacingRaise(int winPercent, int potOddsPercent) =>
            new CoachLesson(
                "You're ahead often enough to charge them. Raise for value and get paid when they call.",
                "Around " + winPercent
                    + "% equity clears the " + potOddsPercent
                    + "% break-even for a call by a wide margin — you are not just good enough to continue, you are good enough to make them pay more. Raising builds a bigger pot with the best of it and denies cheap cards to drawing hands.");

        private static string OpponentPhrase(int opponents)
        {
            if (opponents <= 1) return "one player";
            return opponents + " players";
        }
    }
}
