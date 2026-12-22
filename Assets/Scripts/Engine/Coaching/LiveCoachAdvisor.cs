using System;
using CinematicPoker.Engine.AI;
using CinematicPoker.Engine.Poker;

namespace CinematicPoker.Engine.Coaching
{
    /// <summary>
    /// The live "What would AI do?" read. Home.razor and the coach-audit
    /// soak call the same method so a table roast and a batch review cannot
    /// drift apart.
    /// </summary>
    public sealed class LiveCoachAdvice
    {
        public string ActionLabel;
        /// <summary>check, bet, call, fold, raise, or allin.</summary>
        public string ActionKind;
        public int WinPercent;
        public int? PotOddsPercent;
        public string Opponents;
        public string RationaleLead;
        public string RationaleDetail;
        public LiveCoachFacingPolicy.RaiseShape Shape;
        public bool FacingBet;
        public bool AceKingCheap;
        public bool CheapPreflop;
        /// <summary>Hole-card codes ("4d", "9h") the why-copy should ring.</summary>
        public System.Collections.Generic.List<string> HighlightCodes =
            new System.Collections.Generic.List<string>();
        /// <summary>
        /// Board-card codes that belong to the named holding, e.g. the aces
        /// and tens behind "two pair, aces and tens".
        /// </summary>
        public System.Collections.Generic.List<string> BoardHighlightCodes =
            new System.Collections.Generic.List<string>();
        /// <summary>Named holding from the lesson, e.g. "two pair, nines and fours".</summary>
        public string HighlightHand;
    }

    /// <summary>
    /// Professional-profile live coach. Policy and copy live in
    /// <see cref="LiveCoachFacingPolicy"/> and <see cref="LiveCoachRationale"/>;
    /// this class is the wiring the table used to keep in Home.razor.
    /// Settings Easy / Normal / Hard only scale NPC seats via
    /// <c>AIDifficulty.Apply</c> — they do not change these knobs or advice.
    /// </summary>
    public static class LiveCoachAdvisor
    {
        public const int EquityIterations = 400;
        public const double Aggression = 0.65;
        public const double Tightness = 0.6;
        public const double RiskTolerance = 0.5;

        public static LiveCoachAdvice Advise(DecisionContext ctx, Random rng)
        {
            if (ctx == null || ctx.HoleCards == null || ctx.HoleCards.Count != 2)
                return null;

            int opponents = Math.Max(1, ctx.OpponentsInHand);
            int iterations = ctx.EquityIterations > 0 ? ctx.EquityIterations : EquityIterations;
            double equity = EquityCalculator.Estimate(
                ctx.HoleCards,
                ctx.Board ?? Array.Empty<Card>(),
                opponents,
                iterations,
                rng ?? new Random(1));
            return Advise(ctx, equity);
        }

        public static LiveCoachAdvice Advise(DecisionContext ctx, double equity)
        {
            if (ctx == null || ctx.HoleCards == null || ctx.HoleCards.Count != 2)
                return null;
            if (ctx.Legal == null)
                return null;

            int opponents = Math.Max(1, ctx.OpponentsInHand);
            var advice = new LiveCoachAdvice
            {
                WinPercent = (int)Math.Round(equity * 100),
                Opponents = opponents == 1 ? "1 PLAYER" : opponents + " PLAYERS"
            };

            if (ctx.ToCall <= 0)
                AdviseUnopened(ctx, advice, equity);
            else
                AdviseFacingBet(ctx, advice, equity);

            advice.ActionKind = ActionKindOf(advice.ActionLabel);
            FillHandHighlights(ctx, advice);
            return advice;
        }

        // Why-copy names the holding. The plaque and the table ring only the
        // cards that holding uses — not a kicker sitting beside the hand.
        private static void FillHandHighlights(DecisionContext ctx, LiveCoachAdvice advice)
        {
            advice.HighlightCodes = new System.Collections.Generic.List<string>();
            advice.BoardHighlightCodes = new System.Collections.Generic.List<string>();
            if (ctx?.HoleCards == null) return;

            LiveCoachHandContext hand = HandContext(ctx, advice);
            if (hand.HasName)
                advice.HighlightHand = hand.YouHave;

            LiveCoachBoardHighlights.Fill(
                ctx.HoleCards,
                ctx.Board,
                advice.HighlightHand,
                advice.HighlightCodes,
                advice.BoardHighlightCodes);
        }

        public static bool IsFacingRaise(DecisionContext ctx)
        {
            if (ctx == null || ctx.ToCall <= 0) return false;
            long committed = ctx.CurrentBet - ctx.ToCall;
            return ctx.Street == HandPhase.Preflop
                ? ctx.CurrentBet > ctx.BigBlind
                : committed > 0;
        }

        public static string ActionKindOf(string label)
        {
            if (string.IsNullOrEmpty(label)) return "check";
            if (label.StartsWith("ALL-IN", StringComparison.Ordinal)) return "allin";
            if (label.StartsWith("BET", StringComparison.Ordinal)) return "bet";
            if (label.StartsWith("CALL", StringComparison.Ordinal)) return "call";
            if (label.StartsWith("FOLD", StringComparison.Ordinal)) return "fold";
            if (label.StartsWith("RAISE", StringComparison.Ordinal)) return "raise";
            return "check";
        }

        private static void ApplyLesson(LiveCoachAdvice advice, CoachLesson lesson)
        {
            advice.RationaleLead = lesson.Lead;
            advice.RationaleDetail = lesson.Detail;
        }

        // Nothing to call: bet for value past the Professional's threshold,
        // otherwise check. Uniform equity still may not bet thin one pair on wet
        // boards or one pair on paired boards (LiveCoachFacingPolicy gate);
        // strong one-pair favourites on wet boards still value-bet. River copy
        // must never invent a "free card" — the board is already complete.
        // Postflop lessons always name the holding for learners (hand #4125).
        private static void AdviseUnopened(DecisionContext ctx, LiveCoachAdvice advice, double equity)
        {
            LegalActions legal = ctx.Legal;
            int boardCards = ctx.Board?.Count ?? 0;
            bool canOpen = legal.CanBet || legal.CanRaise;
            double betThreshold = 0.5 + Tightness * 0.15 - Aggression * 0.12;
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(
                ctx.HoleCards, ctx.Board, facingRaise: false);
            advice.Shape = shape;
            advice.FacingBet = false;
            LiveCoachHandContext hand = HandContext(ctx, advice);

            if (canOpen
                && LiveCoachFacingPolicy.AllowsUnopenedValueBet(equity, betThreshold, shape))
            {
                double fraction = Math.Max(0.3, Math.Min(1.2,
                    0.4 + Aggression * 0.5 + (equity - 0.5) * 0.5));
                long desired = Math.Max(ctx.BigBlind, (long)(ctx.Pot * fraction));
                SetAggressiveLabel(ctx, advice, desired);
                ApplyLesson(advice, LiveCoachRationale.UnopenedBet(
                    advice.WinPercent, boardCards, hand));
                return;
            }

            advice.ActionLabel = "CHECK";
            ApplyLesson(advice, LiveCoachRationale.UnopenedCheck(
                advice.WinPercent, boardCards, shape.HeroCategory, hand));
        }

        // Facing a bet: compare counted equity against the pot odds plus the
        // Professional's required edge. Raise for value only when equity clears
        // LiveCoachFacingPolicy.ValueRaiseEquityFloor AND the hand/board shape
        // allows it — one pair into a raise, or on wet/paired boards, stays a
        // call even when uniform equity looks fat. Ace-King for ≤1 BB preflop
        // never folds (hand #3829 roast). Raise size is pot-add, not ×3 ladder.
        private static void AdviseFacingBet(DecisionContext ctx, LiveCoachAdvice advice, double equity)
        {
            LegalActions legal = ctx.Legal;
            int boardCards = ctx.Board?.Count ?? 0;
            double? price = PotPrice.BreakEvenEquity(ctx.Pot, legal.CallAmount);
            LiveCoachHandContext hand = HandContext(ctx, advice);
            if (price == null)
            {
                advice.ActionLabel = legal.CanCheck ? "CHECK" : "FOLD";
                ApplyLesson(advice, LiveCoachRationale.NoPrice(legal.CanCheck, boardCards, hand));
                return;
            }

            double potOdds = price.Value;
            advice.PotOddsPercent = (int)Math.Round(potOdds * 100);
            int opponents = Math.Max(1, ctx.OpponentsInHand);
            int potOddsPct = advice.PotOddsPercent.Value;

            bool facingRaise = IsFacingRaise(ctx);
            var shape = LiveCoachFacingPolicy.RaiseShape.FromCards(
                ctx.HoleCards, ctx.Board, facingRaise);
            advice.Shape = shape;
            advice.FacingBet = true;

            bool cheapPreflop = LiveCoachFacingPolicy.IsCheapPreflopContinue(
                ctx.Street == HandPhase.Preflop,
                facingRaise,
                legal.CallAmount,
                ctx.BigBlind);
            bool aceKingCheap = cheapPreflop
                && LiveCoachFacingPolicy.IsAceKing(ctx.HoleCards);
            advice.CheapPreflop = cheapPreflop;
            advice.AceKingCheap = aceKingCheap;

            var choice = LiveCoachFacingPolicy.Decide(
                equity, potOdds, Tightness, RiskTolerance, legal.CanRaise, shape,
                aceKingCheapPreflop: aceKingCheap,
                cheapPreflopUnraised: cheapPreflop);

            if (choice == LiveCoachFacingPolicy.Action.Fold)
            {
                advice.ActionLabel = legal.CanCheck ? "CHECK" : "FOLD";
                ApplyLesson(advice, LiveCoachRationale.FacingFold(
                    advice.WinPercent, potOddsPct, opponents, shape, hand));
                return;
            }

            if (choice == LiveCoachFacingPolicy.Action.Raise)
            {
                long desired = aceKingCheap
                    ? Math.Max(legal.MinBetOrRaiseTo, ctx.BigBlind * 3)
                    : LiveCoachFacingPolicy.FacingRaiseTarget(
                        ctx.CurrentBet, ctx.Pot, ctx.BigBlind, Aggression);
                SetAggressiveLabel(ctx, advice, desired);
                ApplyLesson(advice, aceKingCheap
                    ? LiveCoachRationale.AceKingCheapPreflop(raising: true)
                    : LiveCoachRationale.FacingRaise(advice.WinPercent, potOddsPct, hand));
                return;
            }

            advice.ActionLabel = legal.CanCall
                ? "CALL " + VictoryScreen.FormatMoney(legal.CallAmount)
                : "CHECK";
            ApplyLesson(advice, aceKingCheap
                ? LiveCoachRationale.AceKingCheapPreflop(raising: false)
                : cheapPreflop
                    ? LiveCoachRationale.CheapPreflopContinue()
                    : LiveCoachRationale.FacingCall(
                        legal.CallAmount, advice.WinPercent, potOddsPct, hand));
        }

        private static LiveCoachHandContext HandContext(DecisionContext ctx, LiveCoachAdvice advice)
        {
            int opponents = Math.Max(1, ctx.OpponentsInHand);
            return LiveCoachHandNarration.From(
                ctx.HoleCards, ctx.Board, advice.WinPercent, opponents);
        }

        private static void SetAggressiveLabel(DecisionContext ctx, LiveCoachAdvice advice, long desired)
        {
            LegalActions legal = ctx.Legal;
            // Same $5 chips as the raise slider. All-in stays the exact stack.
            long to = ChipIncrement.Snap(desired, legal.MinBetOrRaiseTo, legal.MaxBetOrRaiseTo);
            if (to >= legal.MaxBetOrRaiseTo && legal.CanAllIn)
                advice.ActionLabel = "ALL-IN";
            else if (legal.CanBet)
                advice.ActionLabel = "BET " + VictoryScreen.FormatMoney(to);
            else
                advice.ActionLabel = "RAISE TO " + VictoryScreen.FormatMoney(to);
        }
    }
}
