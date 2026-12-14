using System;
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
    /// Written like a table coach: first name the holding for learners, then
    /// why the numbers support the play, without unexplained jargon.
    /// </summary>
    public static class LiveCoachRationale
    {
        public static CoachLesson UnopenedBet(
            int winPercent,
            int boardCards = 0,
            LiveCoachHandContext hand = default)
        {
            // JJ on Q-Q-K river: still bet small for value, but name the paired
            // board crush — do not cheerlead without the Queen risk.
            bool pairedBoardTwoPair = hand.HasName
                && hand.Category >= HandCategory.TwoPair
                && hand.Category < HandCategory.Flush
                && !string.IsNullOrEmpty(hand.RiskNote)
                && hand.RiskNote.IndexOf(
                    "board is paired", StringComparison.OrdinalIgnoreCase) >= 0;

            // Q♠J♥ on 9♦2♣Q♣: name the holding via WithHand, then say bet for
            // value with a plain win-chance percent — not bare "this hand wins
            // often enough" / equity jargon.
            bool namedPairOrBetter = hand.HasName
                && hand.Category >= HandCategory.Pair;
            string valueLead = namedPairOrBetter
                ? "Bet for value — your chance of winning is about "
                    + winPercent
                    + "%. Make them pay to see the next card."
                : "This hand wins often enough to bet for value — make them pay to see the next card.";

            if (boardCards >= 5)
            {
                string lead = pairedBoardTwoPair
                    ? "Bet small for value — nobody has shown strength, and worse hands still call. The paired board can already crush you, so keep the size modest."
                    : namedPairOrBetter
                        ? "Bet for value — your chance of winning is about "
                            + winPercent
                            + "%. Make them pay off on the river."
                        : "This hand wins often enough to bet for value — make them pay off on the river.";
                string detail = pairedBoardTwoPair
                    ? "You win about "
                        + winPercent
                        + " times out of 100 versus random hands. A small bet gets paid by weaker two pair and underpairs; checking gives free showdowns to hands that would have folded. Read the paired-board risk above — that is why the size stays small."
                    : "You win about "
                        + winPercent
                        + " times out of 100 on this river. Betting builds the pot while you are ahead, so weaker hands must pay or fold. There is no later card — value comes from getting called now.";
                return WithHand(hand, lead, detail);
            }

            return WithHand(
                hand,
                valueLead,
                "You win about "
                    + winPercent
                    + " times out of 100 if we dealt the rest of the cards many times. Betting builds the pot while you are ahead, so weaker hands must pay or fold. Checking would gift free cards that can catch up and erase that edge.");
        }

        public static CoachLesson UnopenedCheck(
            int winPercent,
            int boardCards = 0,
            HandCategory category = HandCategory.HighCard,
            LiveCoachHandContext hand = default)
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
                    return WithHand(
                        hand,
                        "You already have a strong made hand — check is fine on this river.",
                        "All five board cards are out; there is no later card to wait for. Around "
                            + winPercent
                            + "% usually means many hands chop with you or beat you (for example a straight already on the board). Checking goes to showdown without bloating a pot you often split.");
                }

                // Never call 65%+ "not a clear favourite" (hand #3981 roast).
                if (winPercent >= 65)
                {
                    return WithHand(
                        hand,
                        "You are ahead often — check is pot control, not a claim you are behind.",
                        "Around " + winPercent
                            + "% is a clear favourite. If we still check, it is to keep the pot small on a dangerous board (for example a pair on board where boats beat two pair), not because the maths says you are behind. There is no next card.");
                }

                return winPercent > 40
                    ? WithHand(
                        hand,
                        "Decent showdown hand — check and keep the pot small.",
                        "Around " + winPercent
                            + "% is okay but not a clear favourite. Checking costs nothing and goes to showdown without bloating the pot. Betting here mostly gets called by stronger hands. There is no next card.")
                    : WithHand(
                        hand,
                        "Weak showdown hand. Check and hope they check back.",
                        "With about " + winPercent
                            + "% equity you are usually behind. All five board cards are out — there is no later card to wait for. Checking keeps the damage small.");
            }

            // JJ on K-Q-6: name the overcards in the skim — not bare "decent hand".
            bool overcardsOut = hand.HasName
                && !string.IsNullOrEmpty(hand.RiskNote)
                && hand.RiskNote.IndexOf(
                    "higher card", StringComparison.OrdinalIgnoreCase) >= 0;

            if (winPercent >= 65)
            {
                return WithHand(
                    hand,
                    overcardsOut
                        ? "You are ahead often, but higher cards are still out there — check and take the free card rather than building a pot they already crush."
                        : "You are ahead often — checking is pot control on a risky board, not giving up.",
                    "Around " + winPercent
                        + "% is a clear favourite. If we still check, it is because the board texture makes thin value messy — not because you are behind. Take the free card only when the next street can change that story.");
            }

            if (winPercent > 40 && overcardsOut)
            {
                return WithHand(
                    hand,
                    "Decent hand with that pair, but there are higher cards out there — check and take the free card.",
                    "Betting mostly gets called when those higher cards already have you beat, and folds out the junk you wanted to keep in. Checking costs nothing and lets you see another card before you decide.");
            }

            return winPercent > 40
                ? WithHand(
                    hand,
                    "Decent hand, not strong enough to build the pot — take the free card and see what develops.",
                    "Around " + winPercent
                        + "% is promising but not a clear favourite yet. Checking costs nothing and keeps the pot small while you wait for a friendlier card. Betting here mostly gets called by stronger hands and folds out the junk you wanted to keep in.")
                : WithHand(
                    hand,
                    "Weak hand. Check for free and only put chips in if the next card helps.",
                    "With about " + winPercent
                        + "% win chance you are usually behind. A bet would be guessing — check, see a free card, and reassess. Save chips for spots where the maths is clearer.");
        }

        public static CoachLesson NoPrice(
            bool canCheck,
            int boardCards = 0,
            LiveCoachHandContext hand = default) =>
            canCheck
                ? boardCards >= 5
                    ? WithHand(
                        hand,
                        "Nothing to call here — check and go to showdown.",
                        "There is no price to compare against your equity on the river. Check, see their hand, and ask again next time someone puts chips in.")
                    : WithHand(
                        hand,
                        "Nothing to call here — check and see the next card for free.",
                        "There is no price to compare against your equity on this street. Take the free card, then ask again once someone puts chips in.")
                : WithHand(
                    hand,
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
            LiveCoachFacingPolicy.RaiseShape shape = default,
            LiveCoachHandContext hand = default)
        {
            string vs = OpponentPhrase(opponents);
            int surplus = winPercent - potOddsPercent;

            if (shape.IsPlayingBoardPair)
            {
                return WithHand(
                    hand,
                    "The only pair is on the board — your kicker is too weak to call this bet.",
                    "Pot odds only ask for " + potOddsPercent
                        + "%; the count says " + winPercent
                        + "%. That looks cheap, but you are playing their pair with a side card. Anyone with a better kicker or a real hole-card pair has you crushed. Fold the board pair and wait for a hand of your own.");
            }

            if (shape.HasGutshotStraightDraw && !shape.HasOpenEndedStraightDraw && !shape.HasFlushDraw)
            {
                // A♥K♦ on Q-T-9: name the Jack gutshot and cards to come even
                // when we still fold (thin price / cushion). Never "no draw."
                return WithHand(
                    hand,
                    "You have an inside straight draw and cards still to come — but only four outs and no pair, so we fold this price.",
                    "An inside straight is real — name the card that completes it (see above). Turn and river still give you chances to hit, yet four outs rarely cover a bet that needs "
                        + potOddsPercent
                        + "% when you only count "
                        + winPercent
                        + "%. Fold and wait for a stronger draw or a made hand.");
            }

            if (shape.IsAir)
            {
                return WithHand(
                    hand,
                    "No pair and no real draw — fold. The count versus random overrates this hand.",
                    "The pot asks for " + potOddsPercent
                        + "% and the count shows " + winPercent
                        + "%, but that number assumes two random cards. Jack-high with no draw does not actually win that often against a bet. Fold and wait for a pair or a real draw.");
            }

            if (winPercent >= potOddsPercent)
            {
                if (surplus >= 8)
                {
                    return WithHand(
                        hand,
                        "The pot is paying you on paper — we still fold this shape, not because the price is close.",
                        "Break-even is " + potOddsPercent
                            + "% and we count " + winPercent
                            + "%. That is not barely break-even. The fold is about the hand (kicker, texture, later bets), not a claim that the pot odds are thin. Against "
                            + vs + " keep the chips for a clearer made hand.");
                }

                return WithHand(
                    hand,
                    "Your win chance only barely clears break-even. Against "
                        + vs + " that's too thin — fold and wait for a clearer edge.",
                    "Break-even (pot odds) is " + potOddsPercent
                        + "% — the share of wins you need for a call to pay for itself. Your estimate is "
                        + winPercent
                        + "%, so on raw maths the call is close. Pros still want a cushion for estimation error and later bets; against "
                        + vs + " that cushion is missing, so folding is the disciplined play.");
            }

            return WithHand(
                hand,
                "The pot isn't paying you back often enough for this call. Against "
                    + vs + ", fold and keep your chips for a better spot.",
                "To break even you need about " + potOddsPercent
                    + "% equity; we count roughly " + winPercent
                    + "%. That gap means each call loses money on average even before someone bets again. Folding is not giving up — it is refusing a price that does not pay.");
        }

        public static CoachLesson FacingCall(
            long callAmount,
            int winPercent,
            int potOddsPercent,
            LiveCoachHandContext hand = default)
        {
            // Do not cheerlead "worth it" when the board can already have them
            // beat: overcards under a pair, or two pair on a paired board
            // (JQ on A-A-J-x calling $740 — "Really????").
            // Match "board is paired" — not every RiskNote that mentions a
            // future full house on later streets (bottom nines under A/K/Q).
            bool pairedBoardBoatRisk = hand.HasName
                && !string.IsNullOrEmpty(hand.RiskNote)
                && hand.RiskNote.IndexOf(
                    "board is paired", StringComparison.OrdinalIgnoreCase) >= 0;
            bool overcardPairRisk = hand.HasName
                && hand.Category == HandCategory.Pair
                && !string.IsNullOrEmpty(hand.RiskNote)
                && hand.RiskNote.IndexOf("higher card", StringComparison.OrdinalIgnoreCase) >= 0;
            // A♥K♦ on Q♥T♣9♥5♥: call because of the heart flush (and Jack
            // gutshot) — never bare "worth it" without naming the draws.
            bool drawingCall = hand.HasName
                && hand.Category == HandCategory.HighCard
                && !string.IsNullOrEmpty(hand.YouHave)
                && (hand.YouHave.IndexOf("flush draw", StringComparison.OrdinalIgnoreCase) >= 0
                    || hand.YouHave.IndexOf("inside straight", StringComparison.OrdinalIgnoreCase) >= 0
                    || hand.YouHave.IndexOf("open-ended straight", StringComparison.OrdinalIgnoreCase) >= 0);
            bool dangerousCall = pairedBoardBoatRisk || overcardPairRisk;

            string lead;
            if (pairedBoardBoatRisk && callAmount > 0)
            {
                lead = "Calling $" + callAmount
                    + " clears pot odds on paper, but the board is paired — anyone with one of those already has trips or a full house that crushes you. Only put the chips in if you accept that risk.";
            }
            else if (overcardPairRisk && callAmount > 0)
            {
                lead = "Calling $" + callAmount
                    + " clears pot odds on paper, but this is a big call with a vulnerable pair — higher cards on the board may already have you beat. Only put the chips in if you accept that risk.";
            }
            else if (drawingCall && callAmount > 0)
            {
                // Lead is prefixed with "You have … flush/straight draw" via
                // WithHand — keep this clause about price, not bare "worth it".
                lead = "Calling $" + callAmount
                    + " is priced by those draws — the pot covers the call. Put the chips in.";
            }
            else if (callAmount > 0)
            {
                lead = "Calling $" + callAmount
                    + " is worth it — you win often enough that the pot covers the price. Put the chips in.";
            }
            else
            {
                lead = "You win often enough that the pot covers the price — calling is the play.";
            }

            // Learners struggle with "equity" — say win chance / break-even
            // in plain words, especially on scary boards.
            string priceDetail = dangerousCall
                ? "To break even you only need to win about "
                    + potOddsPercent
                    + " times out of 100; we think you win about "
                    + winPercent
                    + " versus a random hand. The numbers still favour a call, but the board is dangerous — read the risk above before you pay."
                : "To break even you need to win about "
                    + potOddsPercent
                    + " times out of 100; we think you win about "
                    + winPercent
                    + ". That gap is why calling is better than folding if the betting stopped here.";

            return WithHand(hand, lead, priceDetail);
        }

        public static CoachLesson FacingRaise(
            int winPercent,
            int potOddsPercent,
            LiveCoachHandContext hand = default)
        {
            // J♥Q♦ on A-J-x facing a bet: a fat raise looks reckless unless we
            // say in plain English why the Ace rarely has you beat already.
            bool overcardOnBoard = hand.HasName
                && !string.IsNullOrEmpty(hand.RiskNote)
                && hand.RiskNote.IndexOf(
                    "higher card out there", StringComparison.OrdinalIgnoreCase) >= 0;

            string lead = overcardOnBoard
                ? "Raise for value anyway — that overcard rarely has you beat already, and weaker one-pair hands will pay. Charge them."
                : "You're ahead often enough to charge them. Raise for value and get paid when they call.";

            string detail = overcardOnBoard
                ? "To merely call you only need about "
                    + potOddsPercent
                    + "% equity; we count roughly "
                    + winPercent
                    + "%. That fat surplus is why a big raise is still value, not a bluff: most hands that call are worse than your pair, and the chance they already hold the overcard or a bigger pocket pair is small (see the percent above). Raising builds the pot while you are ahead and makes draws pay for another card."
                : "Around " + winPercent
                    + "% equity clears the " + potOddsPercent
                    + "% break-even for a call by a wide margin — you are not just good enough to continue, you are good enough to make them pay more. Raising builds a bigger pot with the best of it and denies cheap cards to drawing hands.";

            return WithHand(hand, lead, detail);
        }

        /// <summary>
        /// Learners need the holding named first. Risk notes (higher flush,
        /// overcards, sets) append to the teaching detail.
        /// </summary>
        private static CoachLesson WithHand(LiveCoachHandContext hand, string lead, string detail)
        {
            string namedLead = lead;
            string namedDetail = detail;
            if (hand.HasName)
            {
                namedLead = "You have " + hand.YouHave + ". " + lead;
                // Risk first so learners see Ace / higher-pair % before the
                // equity essay scrolls off the plaque (JQ on A-J-x roast).
                if (!string.IsNullOrEmpty(hand.RiskNote))
                    namedDetail = hand.RiskNote + " " + detail;
            }

            return new CoachLesson(namedLead, namedDetail);
        }

        private static string OpponentPhrase(int opponents)
        {
            if (opponents <= 1) return "one player";
            return opponents + " players";
        }
    }
}
