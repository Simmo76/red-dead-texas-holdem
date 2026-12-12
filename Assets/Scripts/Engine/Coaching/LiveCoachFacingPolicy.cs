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

            public RaiseShape(
                HandCategory heroCategory,
                bool boardPaired,
                bool boardWet,
                bool facingRaise,
                int boardCards = 0,
                bool hasFlushDraw = false)
            {
                HeroCategory = heroCategory;
                BoardPaired = boardPaired;
                BoardWet = boardWet;
                FacingRaise = facingRaise;
                BoardCards = boardCards;
                HasFlushDraw = hasFlushDraw;
            }

            public static RaiseShape FromCards(
                IReadOnlyList<Card> hole,
                IReadOnlyList<Card> board,
                bool facingRaise)
            {
                HandCategory category = HandCategory.HighCard;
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
                        category = HandEvaluator.Evaluate(hole, board).Category;
                    }
                }

                int boardCards = board?.Count ?? 0;
                return new RaiseShape(
                    category,
                    LiveCoachBoard.IsPaired(board),
                    LiveCoachBoard.IsWet(board),
                    facingRaise,
                    boardCards,
                    LiveCoachBoard.HasFlushDraw(hole, board));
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
            if (shape.IsAir)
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

            if (cat >= HandCategory.TwoPair)
                return equity >= ValueRaiseEquityFloor;

            if (cat == HandCategory.Pair)
                return !shape.FacingRaise
                    && !shape.BoardWet
                    && equity >= OnePairOpenValueEquityFloor;

            return false;
        }

        /// <summary>
        /// Unopened (check/bet) value bets: still more liberal than raises,
        /// but do not bet one pair for value on paired or wet boards.
        /// Paired boards still allow a flush or better to bet when equity
        /// clears the threshold — boats exist, but checking a near-nut flush
        /// (hand #3887, ~89%) is the roast we refuse to teach.
        /// </summary>
        public static bool AllowsUnopenedValueBet(
            double equity,
            double betThreshold,
            RaiseShape shape)
        {
            if (equity <= betThreshold)
                return false;

            // Below a flush on a paired board: two pair / trips often lose to
            // boats. Flush+ is still a clear value bet when equity is fat.
            if (shape.BoardPaired && shape.HeroCategory < HandCategory.Flush)
                return false;

            if (shape.BoardWet && shape.HeroCategory <= HandCategory.Pair)
                return false;

            return true;
        }
    }
}
