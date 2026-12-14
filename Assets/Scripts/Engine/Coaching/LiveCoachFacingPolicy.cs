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
        /// River, checked to: pocket JJ making queens+jacks on Q-Q-K-x is only
        /// ~59% vs two random hands, but a small value bet is still the teach
        /// when nobody has shown strength — the 75% street floor was blocking
        /// that thin value (Gallery $30 win roast).
        /// </summary>
        public const double PairedBoardTwoPairRiverValueEquityFloor = 0.58;

        /// <summary>
        /// Extra cushion over break-even before a raise is even considered.
        /// </summary>
        public const double RaiseMarginOverPrice = 0.12;

        /// <summary>
        /// Implied-odds allowance on an unraised preflop complete of ≤1 BB.
        /// Multiway Monte Carlo sits a few points under limp pot-odds for
        /// playable hands (AK ~36% vs 40%, KT ~41% vs 40% then folded for
        /// the Professional cushion, Q7s ~39% vs 40%). Seeing the flop is
        /// the point of the cheap complete; trash still folds.
        /// </summary>
        public const double CheapPreflopImpliedOdds = 0.08;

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
            public bool HasOpenEndedStraightDraw { get; }
            public bool HasGutshotStraightDraw { get; }
            public Rank BoardPairKicker { get; }
            /// <summary>Rank of the board's pair when <see cref="BoardPaired"/>.</summary>
            public Rank BoardPairRank { get; }
            /// <summary>True when the board pair is also the highest board rank.</summary>
            public bool BoardPairIsTop { get; }

            public RaiseShape(
                HandCategory heroCategory,
                bool boardPaired,
                bool boardWet,
                bool facingRaise,
                int boardCards = 0,
                bool hasFlushDraw = false,
                bool hasOpenEndedStraightDraw = false,
                Rank boardPairKicker = Rank.Two,
                Rank boardPairRank = Rank.Two,
                bool boardPairIsTop = false,
                bool hasGutshotStraightDraw = false)
            {
                HeroCategory = heroCategory;
                BoardPaired = boardPaired;
                BoardWet = boardWet;
                FacingRaise = facingRaise;
                BoardCards = boardCards;
                HasFlushDraw = hasFlushDraw;
                HasOpenEndedStraightDraw = hasOpenEndedStraightDraw;
                HasGutshotStraightDraw = hasGutshotStraightDraw;
                BoardPairKicker = boardPairKicker;
                BoardPairRank = boardPairRank;
                BoardPairIsTop = boardPairIsTop;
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
                bool paired = LiveCoachBoard.IsPaired(board);
                Rank pairRank = paired ? LiveCoachBoard.BoardPairRank(board) : Rank.Two;
                bool pairIsTop = paired && LiveCoachBoard.BoardPairIsTop(board, pairRank);
                return new RaiseShape(
                    category,
                    paired,
                    LiveCoachBoard.IsWet(board),
                    facingRaise,
                    boardCards,
                    LiveCoachBoard.HasFlushDraw(hole, board),
                    LiveCoachBoard.HasOpenEndedStraightDraw(hole, board),
                    LiveCoachBoard.HighestUnpairedHoleRank(hole, board),
                    pairRank,
                    pairIsTop,
                    LiveCoachBoard.HasGutshotStraightDraw(hole, board));
            }

            /// <summary>
            /// Postflop with no made hand, no flush draw, and no straight
            /// draw (open-ender or gutshot) — jack-high on A-K boards, etc.
            /// Uniform equity vs random still clears cheap pot odds; that
            /// call does not survive review (hand #3833). Draws are not air.
            /// </summary>
            public bool IsAir =>
                BoardCards >= 3
                && HeroCategory == HandCategory.HighCard
                && !HasFlushDraw
                && !HasOpenEndedStraightDraw
                && !HasGutshotStraightDraw;

            /// <summary>
            /// Only the board's pair, no hole card in the pair, no flush draw,
            /// and no open-ended straight draw. On a paired board
            /// <see cref="HandCategory.Pair"/> always means kickers-only (a
            /// hole pair would be two pair; a board-pair hole card would be
            /// trips). Same roast class as air: uniform equity clears pot
            /// odds while the call fails review (hand #3989: J♥9♥ on
            /// Q-Q-K-7-5 calling a river barrel). Flush draws and open-enders
            /// keep pot-odds math — they are not "just the board pair."
            /// </summary>
            public bool IsPlayingBoardPair =>
                BoardCards >= 3
                && BoardPaired
                && HeroCategory == HandCategory.Pair
                && !HasFlushDraw
                && !HasOpenEndedStraightDraw;

            /// <summary>
            /// Ace or King kicker on the <em>top</em> board pair. Weak kickers
            /// still fold. Ace-high under a King on a pair of threes is not
            /// "strong" — that is still only the board's underpair (Casey
            /// Trigger / JT ace-high call roast).
            /// </summary>
            public bool HasStrongBoardPairKicker =>
                IsPlayingBoardPair
                && BoardPairIsTop
                && BoardPairKicker >= Rank.King;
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
        /// When <paramref name="cheapPreflopUnraised"/> is set, skip the
        /// Professional fold cushion and allow a small implied-odds gap so
        /// King-Ten / suited queens are not dumped for one big blind.
        /// </summary>
        public static Action Decide(
            double equity,
            double potOdds,
            double tightness,
            double riskTolerance,
            bool canRaise,
            RaiseShape shape = default,
            bool aceKingCheapPreflop = false,
            bool cheapPreflopUnraised = false)
        {
            // Hand #3829 / JT photo: AKo, call $10, ~36% vs 3, pot odds 40%
            // → raw maths said fold. That advice does not survive review.
            if (aceKingCheapPreflop)
                return canRaise ? Action.Raise : Action.Call;

            // Dealer King-Ten / Q7s for ≤1 BB: 41% vs 40% still folded
            // because tightness wants ~3% extra. Compare rounded percents
            // so the plaque (41 vs 40) and the action cannot disagree.
            if (cheapPreflopUnraised)
            {
                int winPct = (int)Math.Round(equity * 100.0);
                int needPct = (int)Math.Round(potOdds * 100.0);
                int impliedPct = (int)Math.Round(CheapPreflopImpliedOdds * 100.0);
                if (winPct + impliedPct >= needPct)
                    return Action.Call;
            }

            // Hand #3833: J8o on K♠A♦6♦4♣, CALL $127 at 37% vs 31%. Air
            // against a barrel — fold even when uniform equity clears price.
            // Open-ended straight draws are not air: they continue when priced.
            if (shape.IsAir)
                return Action.Fold;

            // Hand #3989: J♥9♥ on 7♣K♠Q♥Q♠5♣ — "pair" is only the board queens
            // with a jack kicker. Weak kickers still auto-fold. Ace/King on
            // the *top* board pair may call a bet when priced — but never a
            // raise, and never when the board pair sits under an overcard
            // (A-x on K-3-2-3 calling a raise after flopping ace-high air).
            if (shape.IsPlayingBoardPair
                && (!shape.HasStrongBoardPairKicker || shape.FacingRaise))
                return Action.Fold;

            double requiredEdge = tightness * 0.08 - riskTolerance * 0.04;
            double margin = equity - (potOdds + requiredEdge);

            if (margin < 0)
            {
                // Open-enders and Ace/King board-pair kickers: the pot odds
                // are the line. Do not add the Professional cushion on top
                // and then teach a fold of a hand the price is paying.
                if ((shape.HasOpenEndedStraightDraw
                        || shape.HasGutshotStraightDraw
                        || shape.HasStrongBoardPairKicker)
                    && equity >= potOdds)
                    return Action.Call;
                return Action.Fold;
            }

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

            // High card is never a value bet (King-high ~52% "for value").
            if (shape.BoardCards >= 3 && shape.HeroCategory == HandCategory.HighCard)
                return false;

            // One pair needs a clear favourite — bottom pair / underpair at
            // 51–54% is the same family as the T5o "raise for value" roast.
            if (shape.BoardCards >= 3
                && shape.HeroCategory == HandCategory.Pair
                && equity < OnePairOpenValueEquityFloor)
                return false;

            if (shape.BoardPaired && shape.HeroCategory < HandCategory.Flush)
            {
                // One pair on a paired board is almost never a value bet.
                // Two pair / trips may value-bet when equity clears the street
                // floor — river (checked to) is looser than flop/turn.
                double pairedFloor = shape.BoardCards >= 5
                    ? PairedBoardTwoPairRiverValueEquityFloor
                    : PairedBoardTwoPairValueEquityFloor;
                if (shape.HeroCategory < HandCategory.TwoPair
                    || equity < pairedFloor)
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
