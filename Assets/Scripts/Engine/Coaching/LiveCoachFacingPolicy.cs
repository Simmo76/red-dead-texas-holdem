using System;
using System.Collections.Generic;
using CinematicPoker.Engine.Poker;

namespace CinematicPoker.Engine.Coaching
{
    /// <summary>
    /// Fold / call / raise choice for the live "What would AI do?" panel when
    /// the hero faces a bet. Pot-odds maths against counted equity, with a
    /// hard trust rule: never label a raise "for value" from uniform equity
    /// alone when the shape is thin (one pair into aggression, wet/paired
    /// boards, etc.). Experienced players will forgive a soft call; they
    /// will not forgive a confident bad raise.
    /// </summary>
    public static class LiveCoachFacingPolicy
    {
        /// <summary>
        /// Minimum equity to raise for value when the hand shape allows it.
        /// Clearing call pot-odds alone is not enough — that only proves a call.
        /// </summary>
        public const double ValueRaiseEquityFloor = 0.55;

        /// <summary>
        /// One-pair open-bet value raises need a clearer favourite than the
        /// generic floor — uniform equity overrates top pair.
        /// </summary>
        public const double OnePairOpenValueEquityFloor = 0.65;

        /// <summary>
        /// Two pair / trips on a paired board may still lose to boats.
        /// Unopened value bets need a fatter favourite than the one-pair floor
        /// before we teach a bet (hand #3981: QQ on 88xxx ~83%).
        /// </summary>
        public const double PairedBoardTwoPairValueEquityFloor = 0.75;

        /// <summary>
        /// Extra cushion over break-even before a raise is even considered.
        /// </summary>
        public const double RaiseMarginOverPrice = 0.12;

        public enum Action
        {
            Fold,
            Call,
            Raise
        }

        /// <summary>
        /// Shape inputs for the value-raise gate. Built by the advisor from
        /// hole cards, board, and whether this decision faces a raise.
        /// </summary>
        public readonly struct RaiseShape
        {
            public HandCategory HeroCategory { get; }
            public bool BoardPaired { get; }
            public bool BoardWet { get; }
            public bool FacingRaise { get; }
            public int BoardCards { get; }
            public bool HasFlushDraw { get; }

            /// <summary>
            /// Bottom / middle pair or underpair — a hole card makes a pair
            /// that is not top pair and not an overpair. Set by
            /// <see cref="FromCards"/>; default false for hand-built shapes.
            /// </summary>
            public bool IsWeakOnePair { get; }

            /// <summary>
            /// Two pair whose higher pair is below the board's highest card
            /// (e.g. Q-and-4 on Q-A-4). Uniform equity still looks fat and
            /// used to teach stack-off raises under an Ace (hand #4110).
            /// </summary>
            public bool IsNonTopTwoPair { get; }

            public RaiseShape(
                HandCategory heroCategory,
                bool boardPaired,
                bool boardWet,
                bool facingRaise,
                int boardCards = 0,
                bool hasFlushDraw = false,
                bool weakOnePair = false,
                bool nonTopTwoPair = false)
            {
                HeroCategory = heroCategory;
                BoardPaired = boardPaired;
                BoardWet = boardWet;
                FacingRaise = facingRaise;
                BoardCards = boardCards;
                HasFlushDraw = hasFlushDraw;
                IsWeakOnePair = weakOnePair;
                IsNonTopTwoPair = nonTopTwoPair;
            }

            public static RaiseShape FromCards(
                IReadOnlyList<Card> hole,
                IReadOnlyList<Card> board,
                bool facingRaise)
            {
                HandCategory category = HandCategory.HighCard;
                HandValue? evaluated = null;
                if (hole != null && hole.Count >= 1)
                {
                    // Preflop / short boards: evaluate what we can.
                    if (board == null || board.Count == 0)
                    {
                        if (hole.Count >= 2 && hole[0].Rank == hole[1].Rank)
                            category = HandCategory.Pair;
                    }
                    else
                    {
                        evaluated = HandEvaluator.Evaluate(hole, board);
                        category = evaluated.Value.Category;
                    }
                }

                int boardCards = board?.Count ?? 0;
                bool hasFlushDraw = LiveCoachBoard.HasFlushDraw(hole, board);
                bool weakOnePair = IsWeakOnePairShape(
                    hole, board, boardCards, category, hasFlushDraw, evaluated);
                bool nonTopTwoPair = IsNonTopTwoPairShape(
                    hole, board, boardCards, category, evaluated);

                return new RaiseShape(
                    category,
                    LiveCoachBoard.IsPaired(board),
                    LiveCoachBoard.IsWet(board),
                    facingRaise,
                    boardCards,
                    hasFlushDraw,
                    weakOnePair,
                    nonTopTwoPair);
            }

            /// <summary>
            /// Hole-card pair below top pair / overpair (bottom pair, middle
            /// pair, underpair). Uniform Monte Carlo vs random still clears
            /// river pot odds; that call fails review (hand #4095: Q♣4♣ on
            /// 4♥A♦7♥9♣5♣ calling a river barrel with bottom pair).
            /// </summary>
            private static bool IsWeakOnePairShape(
                IReadOnlyList<Card> hole,
                IReadOnlyList<Card> board,
                int boardCards,
                HandCategory category,
                bool hasFlushDraw,
                HandValue? evaluated)
            {
                if (boardCards < 3 || category != HandCategory.Pair || hasFlushDraw)
                    return false;
                if (hole == null || hole.Count < 1 || board == null || board.Count < 3)
                    return false;

                HandValue value = evaluated
                    ?? HandEvaluator.Evaluate(hole, board);
                Rank pairRank = BestFiveCards.TieBreaks(value)[0];

                // Kickers-only on a paired board: no hole card in the pair.
                // That case is <see cref="IsPlayingBoardPair"/>, not this gate.
                bool holeMakesPair = false;
                for (int i = 0; i < hole.Count; i++)
                {
                    if (hole[i].Rank == pairRank)
                    {
                        holeMakesPair = true;
                        break;
                    }
                }
                if (!holeMakesPair) return false;

                Rank boardHigh = board[0].Rank;
                for (int i = 1; i < board.Count; i++)
                    if (board[i].Rank > boardHigh) boardHigh = board[i].Rank;

                bool pocketPair = hole.Count >= 2 && hole[0].Rank == hole[1].Rank;
                if (pocketPair && hole[0].Rank > boardHigh)
                    return false; // overpair

                if (pairRank == boardHigh)
                    return false; // top pair

                return true;
            }

            /// <summary>
            /// Two pair under the board's high card (higher pair rank strictly
            /// below board high). Top two pair / Aces-up clear this gate.
            /// Hand #4110: Q♦4♣ on Q♣A♠4♠ — coach stack-raised multiway.
            /// </summary>
            private static bool IsNonTopTwoPairShape(
                IReadOnlyList<Card> hole,
                IReadOnlyList<Card> board,
                int boardCards,
                HandCategory category,
                HandValue? evaluated)
            {
                if (boardCards < 3 || category != HandCategory.TwoPair)
                    return false;
                if (hole == null || hole.Count < 1 || board == null || board.Count < 3)
                    return false;

                HandValue value = evaluated
                    ?? HandEvaluator.Evaluate(hole, board);
                Rank[] breaks = BestFiveCards.TieBreaks(value);
                Rank higherPair = breaks[0];

                Rank boardHigh = board[0].Rank;
                for (int i = 1; i < board.Count; i++)
                    if (board[i].Rank > boardHigh) boardHigh = board[i].Rank;

                return higherPair < boardHigh;
            }

            /// <summary>
            /// Postflop with no made hand and no flush draw — jack-high on
            /// A-K boards, etc. Uniform equity vs random still clears cheap
            /// pot odds; that call does not survive review (hand #3833).
            /// </summary>
            public bool IsAir =>
                BoardCards >= 3
                && HeroCategory == HandCategory.HighCard
                && !HasFlushDraw;

            /// <summary>
            /// Only the board's pair, no hole card in the pair, no flush draw.
            /// On a paired board <see cref="HandCategory.Pair"/> always means
            /// kickers-only (a hole pair would be two pair; a board-pair hole
            /// card would be trips). Same roast class as air: uniform equity
            /// clears pot odds while the call fails review (hand #3989:
            /// J♥9♥ on Q-Q-K-7-5 calling a river barrel).
            /// </summary>
            public bool IsPlayingBoardPair =>
                BoardCards >= 3
                && BoardPaired
                && HeroCategory == HandCategory.Pair
                && !HasFlushDraw;
        }

        /// <summary>
        /// Ace-King (suited or not). Multiway Monte Carlo vs random often
        /// sits just under limp pot-odds — folding AK for one big blind is
        /// the roast line we refuse to teach.
        /// </summary>
        public static bool IsAceKing(IReadOnlyList<Card> hole)
        {
            if (hole == null || hole.Count < 2) return false;
            Rank a = hole[0].Rank, b = hole[1].Rank;
            return (a == Rank.Ace && b == Rank.King)
                || (a == Rank.King && b == Rank.Ace);
        }

        /// <summary>
        /// Cheap preflop continue: calling at most one big blind and not
        /// facing a raise (limps / completing). Used to override uniform
        /// multiway equity folds for premiums like AK.
        /// </summary>
        public static bool IsCheapPreflopContinue(
            bool isPreflop,
            bool facingRaise,
            long callAmount,
            long bigBlind)
        {
            if (!isPreflop || facingRaise) return false;
            if (bigBlind <= 0) return false;
            return callAmount > 0 && callAmount <= bigBlind;
        }

        /// <summary>
        /// Decide facing a priced bet. <paramref name="tightness"/> and
        /// <paramref name="riskTolerance"/> match the Professional profile
        /// knobs the live advisor mirrors (0–1).
        /// When <paramref name="aceKingCheapPreflop"/> is set, never fold —
        /// raise to isolate if allowed, otherwise call.
        /// </summary>
        public static Action Decide(
            double equity,
            double potOdds,
            double tightness,
            double riskTolerance,
            bool canRaise,
            RaiseShape shape = default,
            bool aceKingCheapPreflop = false)
        {
            // Hand #3829 / JT photo: AKo, call $10, ~36% vs 3, pot odds 40%
            // → raw maths said fold. That advice does not survive review.
            if (aceKingCheapPreflop)
                return canRaise ? Action.Raise : Action.Call;

            // Hand #3833: J8o on K♠A♦6♦4♣, CALL $127 at 37% vs 31%. Air
            // against a barrel — fold even when uniform equity clears price.
            // Hand #3989: J♥9♥ on 7♣K♠Q♥Q♠5♣ — "pair" is only the board queens;
            // same failure mode as air after a river barrel.
            // Hand #4095: Q♣4♣ on 4♥A♦7♥9♣5♣ — bottom pair vs a river bet at
            // 42% vs 31%; uniform equity overrates weak made pairs the same way.
            if (shape.IsAir || shape.IsPlayingBoardPair || shape.IsWeakOnePair)
                return Action.Fold;

            double requiredEdge = tightness * 0.08 - riskTolerance * 0.04;
            double margin = equity - (potOdds + requiredEdge);

            if (margin < 0)
                return Action.Fold;

            if (canRaise
                && margin > RaiseMarginOverPrice
                && AllowsValueRaise(equity, shape))
                return Action.Raise;

            return Action.Call;
        }

        /// <summary>
        /// Facing-raise size: add a pot fraction on top of the current bet.
        /// The old CurrentBet × ~3 ladder (2.2 + agg×1.3) is what produced
        /// the "triple up" 30 → 79 → 245 → 783 → 2320 stack-offs.
        /// </summary>
        public static long FacingRaiseTarget(
            long currentBet,
            long pot,
            long bigBlind,
            double aggression)
        {
            double fraction = Math.Max(0.45, Math.Min(0.85, 0.5 + aggression * 0.25));
            long raiseBy = Math.Max(bigBlind * 2, (long)(pot * fraction));
            long target = currentBet + raiseBy;
            return target < currentBet ? currentBet : target;
        }

        /// <summary>
        /// True when uniform (or range) equity is allowed to recommend a
        /// value raise for this hand/board shape. Call remains available
        /// whenever pot odds clear — this gate only blocks aggression.
        /// </summary>
        public static bool AllowsValueRaise(double equity, RaiseShape shape)
        {
            if (equity < ValueRaiseEquityFloor)
                return false;

            HandCategory cat = shape.HeroCategory;

            // Paired boards: one pair / two pair are often dominated or
            // chopping. Demand a full house or better to "raise for value."
            if (shape.BoardPaired)
                return cat >= HandCategory.FullHouse;

            // Wet boards: one pair is a bluff-catcher, not a value raise.
            if (shape.BoardWet && cat <= HandCategory.Pair)
                return false;

            // Facing a raise: never value-raise one pair (or worse) off
            // uniform equity — that is the #3772 / "RAISE TO $246" failure.
            if (shape.FacingRaise && cat <= HandCategory.Pair)
                return false;

            // Two pair under the board high card (Q-and-4 on Ace-high) must
            // not "raise for value" off uniform equity — hand #4110 roast.
            if (shape.IsNonTopTwoPair)
                return false;

            if (cat >= HandCategory.TwoPair)
                return equity >= ValueRaiseEquityFloor;

            if (cat == HandCategory.Pair)
                return !shape.FacingRaise
                    && !shape.BoardWet
                    && equity >= OnePairOpenValueEquityFloor;

            return false;
        }

        /// <summary>
        /// Unopened (check/bet) value bets: still more liberal than raises.
        /// Paired boards: flush+ always clears when equity passes the bet
        /// threshold (hand #3887). Two pair / trips need a fatter favourite
        /// (<see cref="PairedBoardTwoPairValueEquityFloor"/>) — checking QQ
        /// at ~83% while calling it "not a clear favourite" (hand #3981) is
        /// the roast we refuse to teach. One pair on a paired board still
        /// checks. Wet boards block thin one-pair bets, but clear favourites
        /// (top pair / overpairs clearing <see cref="OnePairOpenValueEquityFloor"/>)
        /// still value-bet (hand #3976).
        /// </summary>
        public static bool AllowsUnopenedValueBet(
            double equity,
            double betThreshold,
            RaiseShape shape)
        {
            if (equity <= betThreshold)
                return false;

            // Non-top two pair under an Ace (etc.) checks — do not teach a
            // lead that invites multiway raises (hand #4110).
            if (shape.IsNonTopTwoPair)
                return false;

            if (shape.BoardPaired && shape.HeroCategory < HandCategory.Flush)
            {
                // One pair on a paired board is almost never a value bet.
                // Two pair / trips may value-bet when equity is clearly fat.
                if (shape.HeroCategory < HandCategory.TwoPair
                    || equity < PairedBoardTwoPairValueEquityFloor)
                    return false;
            }

            // Wet boards: thin one-pair still checks. Strong one-pair that is
            // a clear favourite value-bets for protection and value.
            if (shape.BoardWet
                && shape.HeroCategory <= HandCategory.Pair
                && equity < OnePairOpenValueEquityFloor)
                return false;

            return true;
        }
    }
}
