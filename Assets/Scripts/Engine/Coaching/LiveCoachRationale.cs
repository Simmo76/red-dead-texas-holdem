using CinematicPoker.Engine.Poker;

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
        public static CoachLesson UnopenedBet(int winPercent, int boardCards = 0)
        {
            if (boardCards >= 5)
            {
                return new CoachLesson(
                    "This hand wins often enough to bet for value — make them pay off on the river.",
                    "Your " + winPercent
                        + "% equity means that if we ran this river many times, you would win about "
                        + winPercent
                        + " of those showdowns. Betting builds the pot while you are ahead, so weaker hands must pay or fold. There is no later card — value comes from getting called now.");
            }

            return new CoachLesson(
                "This hand wins often enough to bet for value — make them pay to see the next card.",
                "Your " + winPercent
                    + "% equity means that if we dealt out the rest of the cards many times, you would win about "
                    + winPercent
                    + " of those runouts. Betting builds the pot while you are ahead, so weaker hands must pay or fold. Checking would gift free cards that can catch up and erase that edge.");
        }

        public static CoachLesson UnopenedCheck(
            int winPercent,
            int boardCards = 0,
            HandCategory category = HandCategory.HighCard)
        {
            // River: there is no "free card" left — saying so is a hallucination
            // (hand #3853: board straight, "see a free card" with five cards out).
            if (boardCards >= 5)
            {
                // Board-playing straights (~40% chop) — not near-nut flushes.
                // High equity should have bet; if we still check, do not claim
                // "many hands beat you" (hand #3887 roast copy).
                if (category >= HandCategory.Straight && winPercent <= 55)
                {
                    return new CoachLesson(
                        "You already have a strong made hand — check is fine on this river.",
                        "All five board cards are out; there is no later card to wait for. Around "
                            + winPercent
                            + "% usually means many hands chop with you or beat you (for example a straight already on the board). Checking goes to showdown without bloating a pot you often split.");
                }

                // Never call 65%+ "not a clear favourite" (hand #3981 roast).
                if (winPercent >= 65)
                {
                    return new CoachLesson(
                        "You are ahead often — check is pot control, not a claim you are behind.",
                        "Around " + winPercent
                            + "% is a clear favourite. If we still check, it is to keep the pot small on a dangerous board (for example a pair on board where boats beat two pair), not because the maths says you are behind. There is no next card.");
                }

                return winPercent > 40
                    ? new CoachLesson(
                        "Decent showdown hand — check and keep the pot small.",
                        "Around " + winPercent
                            + "% is okay but not a clear favourite. Checking costs nothing and goes to showdown without bloating the pot. Betting here mostly gets called by stronger hands. There is no next card.")
                    : new CoachLesson(
                        "Weak showdown hand. Check and hope they check back.",
                        "With about " + winPercent
                            + "% equity you are usually behind. All five board cards are out — there is no later card to wait for. Checking keeps the damage small.");
            }

            if (winPercent >= 65)
            {
                return new CoachLesson(
                    "You are ahead often — checking is pot control on a risky board, not giving up.",
                    "Around " + winPercent
                        + "% is a clear favourite. If we still check, it is because the board texture makes thin value messy — not because you are behind. Take the free card only when the next street can change that story.");
            }

            return winPercent > 40
                ? new CoachLesson(
                    "Decent hand, not strong enough to build the pot — take the free card and see what develops.",
                    "Around " + winPercent
                        + "% is promising but not a clear favourite yet. Checking costs nothing and keeps the pot small while you wait for a friendlier card. Betting here mostly gets called by stronger hands and folds out the junk you wanted to keep in.")
                : new CoachLesson(
                    "Weak hand. Check for free and only put chips in if the next card helps.",
                    "With about " + winPercent
                        + "% equity you are usually behind. A bet would be guessing — check, see a free card, and reassess. Save chips for spots where the maths is clearer.");
        }

        public static CoachLesson NoPrice(bool canCheck, int boardCards = 0) =>
            canCheck
                ? boardCards >= 5
                    ? new CoachLesson(
                        "Nothing to call here — check and go to showdown.",
                        "There is no price to compare against your equity on the river. Check, see their hand, and ask again next time someone puts chips in.")
                    : new CoachLesson(
                        "Nothing to call here — check and see the next card for free.",
                        "There is no price to compare against your equity on this street. Take the free card, then ask again once someone puts chips in.")
                : new CoachLesson(
                    "There isn't a call to price on this street — fold and wait.",
                    "Without a call amount we cannot weigh pot odds against your win chance. Fold, keep your chips, and look for a clearer decision next time.");

        /// <summary>
        /// Unraised ≤1 BB preflop with a playable hand (King-Ten, suited
        /// queens, etc.). Do not cite a 1-point Monte Carlo gap as a fold.
        /// </summary>
        public static CoachLesson CheapPreflopContinue() =>
            new CoachLesson(
                "One big blind to see a flop — this hand is close enough. Put the call in.",
                "Multiway counts often sit right on limp pot-odds, and the extra 'cushion' would dump King-Ten or suited Broadway for a single chip. Seeing the flop is the point of a cheap complete. Call, then play the board.");

        /// <summary>
        /// Ace-King limping in for ≤ one big blind: always continue (raise to
        /// isolate when legal). Do not cite multiway equity &lt; pot odds.
        /// </summary>
        public static CoachLesson AceKingCheapPreflop(bool raising) =>
            raising
                ? new CoachLesson(
                    "Ace-King is too strong to limp-fold — raise and make the blinds and limpers pay.",
                    "Uniform equity against several random hands can sit just under the limp pot-odds number, but Ace-King dominates most hands that take a cheap flop. Raising isolates, builds the pot with the best of it, and avoids teaching a fold that no serious player would make.")
                : new CoachLesson(
                    "Ace-King is too strong to fold for one big blind — put the call in.",
                    "Multiway Monte Carlo can make Ace-King look slightly below limp pot odds, but that price is still a clear continue. Call (or raise next time you can) — folding Ace-King here is the mistake the coach must never teach.");

        /// <summary>
        /// Fold when the coach wants more edge than raw pot odds. A thin fold
        /// (win % still at or above pot odds) must not contradict the stats row.
        /// A fat price (well above break-even) must never be called "barely."
        /// </summary>
        public static CoachLesson FacingFold(
            int winPercent,
            int potOddsPercent,
            int opponents,
            LiveCoachFacingPolicy.RaiseShape shape = default)
        {
            string vs = OpponentPhrase(opponents);
            int surplus = winPercent - potOddsPercent;

            if (shape.IsPlayingBoardPair)
            {
                return new CoachLesson(
                    "The only pair is on the board — your kicker is too weak to call this bet.",
                    "Pot odds only ask for " + potOddsPercent
                        + "%; the count says " + winPercent
                        + "%. That looks cheap, but you are playing their pair with a side card. Anyone with a better kicker or a real hole-card pair has you crushed. Fold the board pair and wait for a hand of your own.");
            }

            if (shape.IsAir)
            {
                return new CoachLesson(
                    "No pair and no real draw — fold. The count versus random overrates this hand.",
                    "The pot asks for " + potOddsPercent
                        + "% and the count shows " + winPercent
                        + "%, but that number assumes two random cards. Jack-high with no draw does not actually win that often against a bet. Fold and wait for a pair or a real draw.");
            }

            if (winPercent >= potOddsPercent)
            {
                if (surplus >= 8)
                {
                    return new CoachLesson(
                        "The pot is paying you on paper — we still fold this shape, not because the price is close.",
                        "Break-even is " + potOddsPercent
                            + "% and we count " + winPercent
                            + "%. That is not barely break-even. The fold is about the hand (kicker, texture, later bets), not a claim that the pot odds are thin. Against "
                            + vs + " keep the chips for a clearer made hand.");
                }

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
