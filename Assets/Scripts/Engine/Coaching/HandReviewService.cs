using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CinematicPoker.Engine.Coaching
{
    /// <summary>
    /// Read-only review. Outcome text is cheap; the chosen decision is priced
    /// only when a caller asks. Nothing here deals cards or spends the table RNG.
    /// </summary>
    public sealed class HandReviewService
    {
        private readonly DecisionCoach _coach;
        private readonly Queue<string> _shown = new Queue<string>();
        private const int ShownWindow = 5;
        private int _tipCursor;

        public HandReviewService(DecisionCoach coach = null)
        {
            _coach = coach ?? new DecisionCoach();
        }

        public HandReview Explain(CompletedHandRecord hand)
        {
            HandReview review = HandOutcomeExplainer.Build(hand);
            if (hand == null || !hand.Complete)
                return review;

            LessonSelection selection = DecisionCoach.Select(hand);
            review.LessonKind = selection.Kind;
            review.Lesson = selection.Lesson;
            review.LessonHeading = LessonHeading(review.Lesson);
            if (selection.Spot != null && !NeedsPrice(selection.Kind))
            {
                review.KeyDecision = new DecisionAdvice
                {
                    DecisionId = selection.Spot.DecisionId,
                    Street = selection.Spot.Street.ToString(),
                    ActionTaken = selection.Action?.Action,
                    RecordedAction = selection.Lesson,
                    BoardText = Board(selection.Spot),
                    Lesson = selection.Lesson,
                    ReasonCode = selection.Kind.ToString(),
                    Caveat = "With the information you had then.",
                    Detail = selection.Kind == LessonKind.FreeCheckFold
                        ? "Checking was legal. Folding gave the pot away for nothing."
                        : selection.Kind == LessonKind.UnpricedRaise
                            ? "This review judges the finished hand."
                            : "This note is about the finished hand."
                };
            }
            else if (selection.Spot != null)
            {
                review.KeyDecision = new DecisionAdvice
                {
                    DecisionId = selection.Spot.DecisionId,
                    Street = selection.Spot.Street.ToString(),
                    ActionTaken = selection.Action?.Action,
                    BoardText = Board(selection.Spot),
                    Lesson = selection.Lesson,
                    ReasonCode = "pending",
                    Caveat = "With the information you had then."
                };
            }
            review.Assumptions = HandClosingInsight.Build(hand, review, selection, review.KeyDecision);
            return review;
        }

        public async Task<HandReview> ReviewAsync(CompletedHandRecord hand, int seed, CancellationToken cancellationToken, DateTime? deadlineUtc = null)
        {
            HandReview review = Explain(hand);
            if (hand == null || !hand.Complete) return review;

            LessonSelection selection = DecisionCoach.Select(hand);
            if (!NeedsPrice(selection.Kind) || selection.Spot == null || selection.Action == null)
                return review;

            HeroDecisionSnapshot spot = selection.Spot;
            // A fold-out ends the hand before side-pot slices matter. Price the
            // call as one pot so the panel does not contradict "everyone folded".
            bool clearedSidePot = false;
            if (HeroWonByFolds(hand) && spot.SidePotSpot)
            {
                spot.SidePotSpot = false;
                clearedSidePot = true;
            }

            DecisionAdvice advice;
            try
            {
                advice = await _coach.AnalyseAsync(
                    spot, selection.Action, selection.Kind, seed, cancellationToken, deadlineUtc);
            }
            finally
            {
                if (clearedSidePot) spot.SidePotSpot = true;
            }

            if (HeroWonByFolds(hand) && advice != null && advice.ReasonCode == "side_pot")
                advice = FoldWinAdvice(advice);

            CreditCompletedCall(hand, advice);
            review.KeyDecision = advice;
            review.LessonKind = selection.Kind;
            review.Lesson = PanelLesson(hand, selection, advice);
            review.LessonHeading = LessonHeading(review.Lesson);
            review.Assumptions = HandClosingInsight.Build(hand, review, selection, advice);
            if (advice.Cancelled || advice.ReasonCode == "equity_unavailable")
                review.Status = ReviewStatus.Partial;
            return review;
        }

        private static bool HeroWonByFolds(CompletedHandRecord hand)
        {
            if (hand == null || !hand.WonByFolds || hand.HeroFolded) return false;
            if (hand.Awards == null) return hand.HeroNet > 0;
            foreach (PotAwardRecord pot in hand.Awards)
            {
                if (pot?.WinnerSeats != null && pot.WinnerSeats.Contains(hand.HeroSeat))
                    return true;
            }
            return false;
        }

        private static DecisionAdvice FoldWinAdvice(DecisionAdvice sidePot)
        {
            return new DecisionAdvice
            {
                DecisionId = sidePot.DecisionId,
                Street = sidePot.Street,
                ActionTaken = sidePot.ActionTaken,
                RecordedAction = sidePot.RecordedAction,
                BoardText = sidePot.BoardText,
                ReasonCode = "fold_win",
                Caveat = "With the information you had then.",
                Lesson = "You took the pot without a showdown. One thing to try: when pressure wins the hand, the size of your bet mattered more than the hand you held.",
                Detail = "The hand ended when everyone else folded, so sliced pot prices are not the story of this result."
            };
        }

        /// <summary>
        /// "You were fine" is one sentence. It was showing on almost every
        /// called hand, including hands the player folded. Prefer a board
        /// note, and don't repeat that reassurance inside a short window.
        /// The priced numbers stay on the key decision either way.
        /// </summary>
        private string PanelLesson(CompletedHandRecord hand, LessonSelection selection, DecisionAdvice advice)
        {
            bool routine = selection.Kind == LessonKind.PricedCall || selection.Kind == LessonKind.PricedFold;
            if (routine && IsReassurance(advice.ReasonCode))
            {
                if (hand.HeroNet <= 0)
                {
                    string board = DecisionCoach.ActionableBoardLesson(hand);
                    if (!string.IsNullOrEmpty(board) && !Shown(board))
                    {
                        Remember(advice.ReasonCode);
                        Remember(board);
                        return board;
                    }
                }
                if (ReassuranceCoolingDown() || Shown(advice.Lesson))
                {
                    string tip = FreshTip(hand, selection);
                    Remember(advice.ReasonCode);
                    Remember(tip);
                    return tip;
                }
            }

            Remember(advice.ReasonCode);
            return advice.Lesson;
        }

        /// <summary>
        /// A favourable call is something the player already did. On a win,
        /// say so, and name a postflop bet or raise from the same hand so the
        /// review does not hand back that call as homework.
        /// </summary>
        private static void CreditCompletedCall(CompletedHandRecord hand, DecisionAdvice advice)
        {
            if (advice == null || advice.ReasonCode != "favourable_call" || string.IsNullOrEmpty(advice.Lesson))
                return;
            if (hand == null || hand.HeroNet <= 0 || hand.HeroFolded)
                return;
            if (advice.Lesson.StartsWith("Well done", StringComparison.OrdinalIgnoreCase))
                return;

            string called = advice.Lesson;
            if (called.StartsWith("You called ", StringComparison.Ordinal))
                called = "called " + called.Substring("You called ".Length);

            string aggression = PostflopAggression(hand);
            advice.Lesson = string.IsNullOrEmpty(aggression)
                ? "Well done. " + advice.Lesson
                : "Well done. " + aggression + " and " + called;
        }

        private static string PostflopAggression(CompletedHandRecord hand)
        {
            if (hand?.Decisions == null || hand.HeroActions == null) return null;

            var actions = new Dictionary<int, AcceptedHeroAction>();
            foreach (AcceptedHeroAction action in hand.HeroActions)
            {
                if (action != null) actions[action.DecisionId] = action;
            }

            HeroDecisionSnapshot bestSpot = null;
            AcceptedHeroAction bestAction = null;
            long bestScore = -1;
            foreach (HeroDecisionSnapshot spot in hand.Decisions)
            {
                if (spot == null || spot.Street == CoachStreet.Preflop) continue;
                if (!actions.TryGetValue(spot.DecisionId, out AcceptedHeroAction action) || action == null)
                    continue;
                if (!IsAggression(action)) continue;
                long chips = action.AddedAmount > 0 ? action.AddedAmount : action.RaiseTo;
                int streetWeight = spot.Street == CoachStreet.River ? 4
                    : spot.Street == CoachStreet.Turn ? 3
                    : 2;
                long score = chips * streetWeight;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestSpot = spot;
                    bestAction = action;
                }
            }

            if (bestSpot == null || bestAction == null) return null;
            string verb = bestAction.Action == "bet" ? "bet" : "raised";
            return "You " + verb + " " + StreetPhrase(bestSpot.Street);
        }

        private static bool IsAggression(AcceptedHeroAction action) =>
            action.Action == "bet" || action.Action == "raise"
            || (action.Action == "all-in" && action.RaiseTo > 0 && action.AddedAmount > 0);

        private static string StreetPhrase(CoachStreet street) => street switch
        {
            CoachStreet.Flop => "on the flop",
            CoachStreet.Turn => "on the turn",
            CoachStreet.River => "on the river",
            _ => "before the flop"
        };

        /// <summary>
        /// The second review block used to say ONE THING TO TRY even when the
        /// lesson only confirmed a call or a raise the player had already made.
        /// </summary>
        public static string LessonHeading(string lesson)
        {
            if (string.IsNullOrWhiteSpace(lesson)) return "ONE THING TO TRY";
            if (lesson.IndexOf("one thing to try", StringComparison.OrdinalIgnoreCase) >= 0)
                return "ONE THING TO TRY";
            if (lesson.StartsWith("Well done", StringComparison.OrdinalIgnoreCase))
                return "WHAT WENT WELL";
            if (lesson.StartsWith("You called", StringComparison.OrdinalIgnoreCase))
                return "YOUR CALL";
            return "ONE THING TO TRY";
        }

        private static bool NeedsPrice(LessonKind kind) =>
            kind == LessonKind.TerminalAllInCall
            || kind == LessonKind.LargeCall
            || kind == LessonKind.PricedCall
            || kind == LessonKind.PricedFold;

        private static bool IsReassurance(string reason) =>
            reason == "favourable_call" || reason == "close_price" || reason == "folded_short_price";

        private bool ReassuranceCoolingDown()
        {
            foreach (string item in _shown)
                if (IsReassurance(item)) return true;
            return false;
        }

        private bool Shown(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            foreach (string item in _shown)
                if (item == key) return true;
            return false;
        }

        private void Remember(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            _shown.Enqueue(key);
            while (_shown.Count > ShownWindow) _shown.Dequeue();
        }

        private string FreshTip(CompletedHandRecord hand, LessonSelection selection)
        {
            var options = new List<string>();
            if (selection?.Spot != null && selection.Spot.PlayersBehind > 0)
                options.Add("Someone was still to act. One thing to try: the price changes if a player behind you raises.");
            if (hand != null && hand.HeroFolded && CalledEarlier(hand))
                options.Add("You called, then folded. One thing to try: decide which cards you will continue with before that first call.");
            options.Add(StreetTip(selection?.Spot == null ? CoachStreet.Preflop : selection.Spot.Street));
            options.Add("One thing to try: before you call, ask whether you win often enough to pay that price.");
            options.Add("One thing to try: judge this street on its own, not on the last pot you lost.");
            for (int i = 0; i < options.Count; i++)
            {
                string tip = options[(_tipCursor + i) % options.Count];
                if (Shown(tip)) continue;
                _tipCursor = (_tipCursor + i + 1) % options.Count;
                return tip;
            }
            string again = options[_tipCursor % options.Count];
            _tipCursor = (_tipCursor + 1) % options.Count;
            return again;
        }

        private static bool CalledEarlier(CompletedHandRecord hand)
        {
            if (hand.HeroActions == null) return false;
            foreach (AcceptedHeroAction action in hand.HeroActions)
                if (action != null && action.Action == "call") return true;
            return false;
        }

        private static string StreetTip(CoachStreet street) => street switch
        {
            CoachStreet.Preflop => "One thing to try: before the flop, call only if you already know which flops you will give up.",
            CoachStreet.Flop => "One thing to try: on the flop, picture the turn bet before you call this one.",
            CoachStreet.Turn => "One thing to try: a turn call commits you to a river price. Name that price first.",
            _ => "One thing to try: on the river there is no next card. Let the price decide, then live with it."
        };

        public static int FirstPanelWords(HandReview review)
        {
            if (review == null) return 0;
            return HandOutcomeExplainer.WordCount(review.WhyWon) + HandOutcomeExplainer.WordCount(review.Lesson);
        }

        private static string Board(HeroDecisionSnapshot spot)
        {
            if (spot?.VisibleBoard == null || spot.VisibleBoard.Count == 0) return "No board yet.";
            var parts = new System.Collections.Generic.List<string>();
            foreach (var card in spot.VisibleBoard) parts.Add(BestFiveCards.Code(card));
            return string.Join(" ", parts);
        }
    }
}
