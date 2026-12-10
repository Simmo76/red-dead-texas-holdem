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

            public RaiseShape(
                HandCategory heroCategory,
                bool boardPaired,
                bool boardWet,
                bool facingRaise)
            {
                HeroCategory = heroCategory;
                BoardPaired = boardPaired;
                BoardWet = boardWet;
                FacingRaise = facingRaise;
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

                return new RaiseShape(
                    category,
                    LiveCoachBoard.IsPaired(board),
                    LiveCoachBoard.IsWet(board),
                    facingRaise);
            }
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
            bool canRaise,
            RaiseShape shape = default)
        {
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
        /// </summary>
        public static bool AllowsUnopenedValueBet(
            double equity,
            double betThreshold,
            RaiseShape shape)
        {
            if (equity <= betThreshold)
                return false;

            if (shape.BoardPaired && shape.HeroCategory < HandCategory.FullHouse)
                return false;

            if (shape.BoardWet && shape.HeroCategory <= HandCategory.Pair)
                return false;

            return true;
        }
    }
}
