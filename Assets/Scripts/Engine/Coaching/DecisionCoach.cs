using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CinematicPoker.Engine.AI;
using CinematicPoker.Engine.Poker;

namespace CinematicPoker.Engine.Coaching
{
    public interface IEquitySource
    {
        Task<EquityEstimate> EstimateAsync(
            HeroDecisionSnapshot spot,
            Random rng,
            int iterations,
            CancellationToken cancellationToken,
            DateTime? deadlineUtc);
    }

    /// <summary>
    /// Uniform random opponent hands. On the river against one opponent the
    /// unseen hands are enumerated exactly; otherwise a seeded Monte Carlo
    /// sample is used. This is a rough baseline, not a raising range.
    /// </summary>
    public sealed class UniformEquitySource : IEquitySource
    {
        public const int DefaultIterations = 400;

        public async Task<EquityEstimate> EstimateAsync(
            HeroDecisionSnapshot spot,
            Random rng,
            int iterations,
            CancellationToken cancellationToken,
            DateTime? deadlineUtc)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (deadlineUtc.HasValue && DateTime.UtcNow >= deadlineUtc.Value)
                throw new OperationCanceledException(cancellationToken);
            if (spot.HeroHoleCards == null || spot.HeroHoleCards.Count != 2)
                throw new ArgumentException("Hero hole cards are required.");
            if (spot.ActiveOpponents < 1 || spot.ActiveOpponents > 5)
                throw new ArgumentException("Opponent count must be 1-5.");

            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();

            if (spot.VisibleBoard != null && spot.VisibleBoard.Count >= 5 && spot.ActiveOpponents == 1)
                return ExactOneOpponent(spot, cancellationToken, deadlineUtc);

            int samples = iterations < 1 ? DefaultIterations : iterations;
            double share = EquityCalculator.Estimate(
                spot.HeroHoleCards,
                spot.VisibleBoard ?? new List<Card>(),
                spot.ActiveOpponents,
                samples,
                rng ?? new Random(1));
            return new EquityEstimate
            {
                Share = share,
                Method = "We dealt out thousands of pretend hands for the other players. Every card still in the deck had an equal chance, and we counted how often your hand would win.",
                Samples = samples,
                Exact = false
            };
        }

        private static EquityEstimate ExactOneOpponent(HeroDecisionSnapshot spot, CancellationToken cancellationToken, DateTime? deadlineUtc)
        {
            var used = new bool[52];
            foreach (Card card in spot.HeroHoleCards) used[card.Index] = true;
            foreach (Card card in spot.VisibleBoard) used[card.Index] = true;
            var remaining = new List<int>();
            for (int i = 0; i < 52; i++)
                if (!used[i]) remaining.Add(i);

            var mine = new List<Card>(spot.HeroHoleCards);
            mine.AddRange(spot.VisibleBoard);
            HandValue hero = HandEvaluator.Evaluate(mine);

            double share = 0;
            int samples = 0;
            var opp = new List<Card>(7);
            for (int a = 0; a < remaining.Count; a++)
            {
                for (int b = a + 1; b < remaining.Count; b++)
                {
                    if ((samples & 63) == 0)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        if (deadlineUtc.HasValue && DateTime.UtcNow >= deadlineUtc.Value)
                            throw new OperationCanceledException(cancellationToken);
                    }
                    opp.Clear();
                    opp.Add(Card.FromIndex(remaining[a]));
                    opp.Add(Card.FromIndex(remaining[b]));
                    opp.AddRange(spot.VisibleBoard);
                    HandValue theirs = HandEvaluator.Evaluate(opp);
                    if (theirs < hero) share += 1;
                    else if (theirs == hero) share += 0.5;
                    samples++;
                }
            }

            return new EquityEstimate
            {
                Share = samples == 0 ? 0 : share / samples,
                Method = "We went through every hand the other player could still have. Each leftover hand counted the same, and we counted how often your hand would win.",
                Samples = samples,
                Exact = true
            };
        }
    }

    /// <summary>Test double. The share is supplied by the test, not by cards.</summary>
    public sealed class FixedEquitySource : IEquitySource
    {
        public double Share { get; set; }
        public int Calls { get; private set; }

        public FixedEquitySource(double share)
        {
            Share = share;
        }

        public Task<EquityEstimate> EstimateAsync(
            HeroDecisionSnapshot spot,
            Random rng,
            int iterations,
            CancellationToken cancellationToken,
            DateTime? deadlineUtc)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (deadlineUtc.HasValue && DateTime.UtcNow >= deadlineUtc.Value)
                throw new OperationCanceledException(cancellationToken);
            Calls++;
            return Task.FromResult(new EquityEstimate
            {
                Share = Share,
                Method = "injected",
                Samples = 1,
                Exact = true
            });
        }
    }

    /// <summary>
    /// Turns one recorded decision into a single qualified lesson.
    /// Showdown equity is never used to claim a bet or raise was better.
    /// </summary>
    public sealed class DecisionCoach
    {
        private readonly IEquitySource _equity;
        private readonly Dictionary<string, DecisionAdvice> _cache = new Dictionary<string, DecisionAdvice>();

        public DecisionCoach(IEquitySource equity = null)
        {
            _equity = equity ?? new UniformEquitySource();
        }

        public static LessonSelection Select(CompletedHandRecord hand)
        {
            if (hand?.Decisions == null || hand.HeroActions == null)
                return BoardOrNeutral(hand);

            var actions = new Dictionary<int, AcceptedHeroAction>();
            foreach (AcceptedHeroAction action in hand.HeroActions)
                actions[action.DecisionId] = action;

            // Free-check folds are a clear teaching miss — keep them first.
            // Everything else is scored by chips at risk × street so a $10
            // preflop call cannot headline a multi-street stack-off.
            LessonSelection freeCheck = null;
            LessonSelection best = null;
            long bestScore = -1;

            foreach (HeroDecisionSnapshot spot in hand.Decisions)
            {
                if (!actions.TryGetValue(spot.DecisionId, out AcceptedHeroAction action)) continue;
                if (IsFreeCheckFold(spot, action))
                {
                    freeCheck = Qualitative(spot, action, LessonKind.FreeCheckFold, FreeCheckLesson());
                    continue;
                }

                LessonSelection pick = null;
                if (IsPricedCall(spot, action))
                {
                    pick = Qualitative(spot, action, LessonKind.PricedCall, "Reading the price you were offered.");
                    if (IsTerminal(spot, action))
                        pick.Kind = LessonKind.TerminalAllInCall;
                    else if (IsLarge(spot, action))
                        pick.Kind = LessonKind.LargeCall;
                }
                else if (IsPricedFold(spot, action))
                {
                    pick = Qualitative(spot, action, LessonKind.PricedFold, "Reading the price you folded.");
                }
                else if (IsUnpricedRaise(action))
                {
                    pick = Qualitative(spot, action, LessonKind.UnpricedRaise, RaiseLesson(hand, spot, action));
                }

                if (pick == null) continue;
                long score = StakeScore(spot, action);
                if (score > bestScore)
                {
                    best = pick;
                    bestScore = score;
                }
            }

            if (freeCheck != null) return freeCheck;
            if (best != null) return best;
            return BoardOrNeutral(hand);
        }

        /// <summary>
        /// Prefer the decision where the most chips were at stake, weighted
        /// toward later streets (river stack-offs beat preflop completes).
        /// </summary>
        private static long StakeScore(HeroDecisionSnapshot spot, AcceptedHeroAction action)
        {
            if (spot == null || action == null) return 0;
            int streetWeight = spot.Street switch
            {
                CoachStreet.River => 4,
                CoachStreet.Turn => 3,
                CoachStreet.Flop => 2,
                _ => 1
            };

            long chips = 0;
            if (action.Action == "call" || action.Action == "fold")
                chips = spot.IncrementalCall;
            else if (action.AddedAmount > 0)
                chips = action.AddedAmount;
            else if (action.RaiseTo > 0)
                chips = action.RaiseTo;

            return chips * streetWeight;
        }

        public async Task<DecisionAdvice> AnalyseAsync(
            HeroDecisionSnapshot spot,
            AcceptedHeroAction action,
            LessonKind kind,
            int seed,
            CancellationToken cancellationToken,
            DateTime? deadlineUtc = null)
        {
            if (spot == null || action == null)
                return Cancelled(null, null);

            if (cancellationToken.IsCancellationRequested || (deadlineUtc.HasValue && DateTime.UtcNow >= deadlineUtc.Value))
                return Cancelled(spot, action);

            if (kind == LessonKind.FreeCheckFold)
                return FromSelection(Qualitative(spot, action, kind, FreeCheckLesson()));
            if (kind == LessonKind.UnpricedRaise)
                return FromSelection(Qualitative(spot, action, kind, RaiseLesson()));
            if (kind != LessonKind.TerminalAllInCall && kind != LessonKind.LargeCall
                && kind != LessonKind.PricedCall && kind != LessonKind.PricedFold)
                return FromSelection(Qualitative(spot, action, kind, NeutralLesson()));

            if (spot.SidePotSpot)
                return SidePotAdvice(spot, action);
            if (spot.ActiveOpponents < 1 || spot.IncrementalCall <= 0)
                return SidePotAdvice(spot, action);

            string key = CacheKey(spot, action, seed, kind);
            if (_cache.TryGetValue(key, out DecisionAdvice cached))
                return cached;

            EquityEstimate estimate;
            try
            {
                estimate = await _equity.EstimateAsync(
                    spot,
                    new Random(seed),
                    UniformEquitySource.DefaultIterations,
                    cancellationToken,
                    deadlineUtc);
            }
            catch (OperationCanceledException)
            {
                return Cancelled(spot, action);
            }
            catch (ArgumentException)
            {
                var missing = Blank(spot, action);
                missing.ReasonCode = "equity_unavailable";
                missing.Lesson = "The price estimate wasn't available. The result above still stands.";
                return missing;
            }

            if (estimate == null || double.IsNaN(estimate.Share) || double.IsInfinity(estimate.Share))
            {
                var missing = Blank(spot, action);
                missing.ReasonCode = "equity_unavailable";
                missing.Lesson = "The price estimate wasn't available. The result above is still the one to trust.";
                missing.EquityShare = null;
                return missing;
            }

            double? breakEven = PotPrice.BreakEvenEquity(spot.PotBefore, spot.IncrementalCall);
            double? ev = breakEven.HasValue ? PotPrice.CallEv(estimate.Share, spot.PotBefore, spot.IncrementalCall) : null;
            int bePct = breakEven.HasValue ? (int)Math.Round(breakEven.Value * 100) : 0;
            int eqPct = (int)Math.Round(estimate.Share * 100);
            bool close = breakEven.HasValue && Math.Abs(estimate.Share - breakEven.Value) < CoachSchema.CloseEquityBand;
            bool called = action.Action == "call" || (action.Action == "all-in" && IsPricedCall(spot, action));
            bool ahead = breakEven.HasValue && estimate.Share > breakEven.Value + CoachSchema.CloseEquityBand;

            var advice = Blank(spot, action);
            advice.EquityShare = estimate.Share;
            advice.BreakEvenEquity = breakEven;
            advice.CallEv = ev;
            advice.SampleCount = estimate.Samples;
            advice.Method = estimate.Method;
            advice.CloseDecision = close;
            advice.PriceLine = breakEven.HasValue
                ? "Your chance of winning was about " + eqPct + "%. This call paid if you won about "
                    + bePct + "% of the time, if nobody bet again."
                : null;
            advice.Caveat = spot.PlayersBehind > 0
                ? "Someone could still bet after you. The price ignores that."
                : "A careful player would fold many of those hands. This is a rough guide, not how a cautious player really bets.";
            string how = estimate.Exact
                ? "We checked every hand that was still possible."
                : "We tried " + estimate.Samples + " pretend hands, not every hand that was possible.";
            advice.Detail = string.IsNullOrEmpty(advice.PriceLine)
                ? how + " " + advice.Caveat
                : advice.PriceLine + " " + how + " " + advice.Caveat;

            string where = StreetPhrase(spot.Street);
            if (close)
            {
                advice.ReasonCode = "close_price";
                advice.Lesson = "Calling or folding " + where + " was fine. Your chance of winning was about "
                    + eqPct + "%, close to the " + bePct + "% you needed to win.";
            }
            else if (called && ahead)
            {
                advice.ReasonCode = "favourable_call";
                // Past tense: the player already called. The gerund read as an
                // instruction to try a call they had just made.
                advice.Lesson = "You called " + where + ". That was the right call. Your chance of winning was about "
                    + eqPct + "%. This call paid if you won about " + bePct + "% of the time.";
            }
            else if (called && !ahead)
            {
                advice.ReasonCode = "short_price";
                advice.Lesson = "You should have folded " + where + ". Your chance of winning was about "
                    + eqPct + "%. This call only paid if you won about " + bePct + "% of the time.";
            }
            else if (!called && ahead)
            {
                advice.ReasonCode = "folded_favourable_price";
                advice.Lesson = "You should have called " + where + ". Your chance of winning was about "
                    + eqPct + "%. This call paid if you won about " + bePct + "% of the time.";
            }
            else
            {
                advice.ReasonCode = "folded_short_price";
                advice.Lesson = "Folding " + where + " was right. Your chance of winning was only about "
                    + eqPct + "%. This call only paid if you won about " + bePct + "% of the time.";
            }

            if (spot.CanCheck)
            {
                advice.ReasonCode = "free_check_available";
                advice.Lesson = FreeCheckLesson();
            }

            _cache[key] = advice;
            return advice;
        }

        /// <summary>
        /// A board note is something to try. Skip it when the hero folded
        /// before the flop — they never saw the suit land.
        /// </summary>
        public static string ActionableBoardLesson(CompletedHandRecord hand)
        {
            if (FoldedBeforeFlop(hand)) return null;
            // Scare-board texture tips are for learning after a loss or chop —
            // not a lecture when the player already won the pot.
            if (hand.HeroNet > 0 && !hand.HeroFolded) return null;
            return BoardLesson(hand);
        }

        public static string BoardLesson(CompletedHandRecord hand)
        {
            if (hand?.FinalBoard == null) return null;
            int best = 0;
            Suit suit = Suit.Hearts;
            var counts = new int[4];
            foreach (Card card in hand.FinalBoard)
                counts[(int)card.Suit]++;
            for (int i = 0; i < 4; i++)
            {
                if (counts[i] > best)
                {
                    best = counts[i];
                    suit = (Suit)i;
                }
            }
            if (best >= 3)
                return "When the third " + SuitWord(suit) + " lands, pause before calling a big bet.";
            return null;
        }

        public static string NeutralLesson() =>
            "No clear mistake in the spots we could price. One thing to try: name the price before you call.";

        public static string FreeCheckLesson() =>
            "You folded when checking was free. A free check keeps the pot without paying more.";

        /// <summary>
        /// Fallback when a raise is reviewed without the finished hand.
        /// The player-facing review uses <see cref="RaiseLesson(CompletedHandRecord, HeroDecisionSnapshot, AcceptedHeroAction)"/>.
        /// </summary>
        public static string RaiseLesson() =>
            "You put chips in. One thing to try: before you bet or raise, name who can call and what you do when they do.";

        /// <summary>
        /// Post-hand raise lesson. Uses the finished cards, the uncalled
        /// return, and who took the pot. Never prices the raise from showdown
        /// equity, and never repeats a fold-equity disclaimer as the thing to try.
        /// </summary>
        public static string RaiseLesson(
            CompletedHandRecord hand,
            HeroDecisionSnapshot spot,
            AcceptedHeroAction action)
        {
            if (hand == null || !hand.Complete)
                return RaiseLesson();

            string verb = RaiseVerb(action);
            string past = verb == "raise" ? "raised" : "bet";
            string gerund = verb == "raise" ? "raising" : "betting";
            HandValue? held = ScoreHeld(spot);
            bool showdown = !hand.WonByFolds
                && hand.FinalBoard != null
                && hand.FinalBoard.Count >= 5
                && !hand.HeroFolded;
            HandValue? heroFinal = showdown ? ScoreCards(hand.HeroHoleCards, hand.FinalBoard) : null;
            HandValue? oppFinal = showdown ? BestShownOpponent(hand) : null;
            bool won = hand.HeroNet > 0 && !hand.HeroFolded;
            long returned = HeroUncalledReturn(hand);

            if (won && hand.WonByFolds)
            {
                return "Well done. Your " + verb + " took the pot. One thing to try: when they fold, check whether a smaller size would have done the same work.";
            }

            if (won && showdown && heroFinal.HasValue && oppFinal.HasValue
                && heroFinal.Value.CompareTo(oppFinal.Value) > 0)
            {
                bool heldMade = held.HasValue && held.Value.Category >= HandCategory.Pair;
                bool preflop = spot == null || spot.Street == CoachStreet.Preflop
                    || spot.VisibleBoard == null || spot.VisibleBoard.Count < 3;
                if (preflop)
                {
                    return "Well done. The raise did its job. One thing to try: before the flop, raise hands you are happy to keep playing if they call.";
                }

                if (!heldMade)
                {
                    return "You got there after the " + verb + ". One thing to try: when you " + verb
                        + " a draw, name the cards you need before the chips go in.";
                }

                string yours = HandOutcomeExplainer.CategoryPhrase(heroFinal.Value);
                string theirs = WithArticle(HandOutcomeExplainer.CategoryPhrase(oppFinal.Value));
                bool crushed = heroFinal.Value.Category >= HandCategory.ThreeOfAKind
                    || oppFinal.Value.Category == HandCategory.HighCard;
                // Hand #5708 crushed the table, and part of the bet came back
                // because they could not cover it. Keep the well-done, and
                // name the size the player can use next time.
                if (returned > 0)
                {
                    string lead = crushed
                        ? "Well done. You crushed it with " + yours + ". They showed " + theirs + ". "
                        : "Well done. Your " + yours + " held up against " + theirs + ". ";
                    return lead + VictoryScreen.FormatGrouped(returned)
                        + " came back — keep " + gerund + ", sized to the chips they have left.";
                }

                if (crushed)
                {
                    return "Well done. You crushed it with " + yours + ". They showed " + theirs
                        + " — keep " + gerund + " when a worse hand will still call.";
                }

                return "Well done. Your " + yours + " held up against " + theirs
                    + ". Keep " + gerund + " when a worse hand will still call.";
            }

            if (won)
            {
                return "Well done. You crushed it. There is no clear leak to fix on this " + verb + ".";
            }

            if (hand.HeroFolded)
            {
                return "You " + past + ", then folded later. One thing to try: decide the worst hand you will continue with before you put the " + verb + " in.";
            }

            if (showdown && heroFinal.HasValue && oppFinal.HasValue
                && oppFinal.Value.CompareTo(heroFinal.Value) > 0)
            {
                return "They called and showed " + WithArticle(HandOutcomeExplainer.CategoryPhrase(oppFinal.Value))
                    + ", which beat your " + HandOutcomeExplainer.CategoryPhrase(heroFinal.Value)
                    + ". One thing to try: before you " + verb + ", name the hands that still beat you on this board.";
            }

            return "This " + verb + " did not hold up. One thing to try: name who still calls, and which of those hands beat you, before the chips go in.";
        }

        private static long HeroUncalledReturn(CompletedHandRecord hand)
        {
            if (hand?.Returns == null) return 0;
            long returned = 0;
            foreach (UncalledReturn item in hand.Returns)
                if (item != null && item.Seat == hand.HeroSeat) returned += item.Amount;
            return returned;
        }

        private static bool FoldedBeforeFlop(CompletedHandRecord hand)
        {
            if (hand == null || !hand.HeroFolded) return false;
            if (hand.Decisions == null || hand.Decisions.Count == 0) return true;
            CoachStreet last = CoachStreet.Preflop;
            foreach (HeroDecisionSnapshot spot in hand.Decisions)
                if (spot != null && spot.Street > last) last = spot.Street;
            return last == CoachStreet.Preflop;
        }

        private static LessonSelection BoardOrNeutral(CompletedHandRecord hand)
        {
            string board = ActionableBoardLesson(hand);
            if (!string.IsNullOrEmpty(board))
            {
                return new LessonSelection
                {
                    Kind = LessonKind.BoardAwareness,
                    Lesson = board
                };
            }
            if (FoldedBeforeFlop(hand))
            {
                return new LessonSelection
                {
                    Kind = LessonKind.Neutral,
                    Lesson = "You folded before the flop. A routine fold does not need a manufactured mistake."
                };
            }
            if (hand != null && hand.HeroNet > 0 && !hand.HeroFolded)
            {
                return new LessonSelection
                {
                    Kind = LessonKind.Neutral,
                    Lesson = "Well done. You won that pot. There is no clear leak in the spots we could review."
                };
            }
            return new LessonSelection { Kind = LessonKind.Neutral, Lesson = NeutralLesson() };
        }

        private static bool BoardHasFlushTexture(CompletedHandRecord hand) => BoardLesson(hand) != null;

        private static bool IsFreeCheckFold(HeroDecisionSnapshot spot, AcceptedHeroAction action) =>
            action.Action == "fold" && spot.CanCheck;

        private static bool IsPricedFold(HeroDecisionSnapshot spot, AcceptedHeroAction action) =>
            action.Action == "fold" && spot.IncrementalCall > 0 && !spot.CanCheck;

        private static bool IsUnpricedRaise(AcceptedHeroAction action) =>
            action.Action == "bet" || action.Action == "raise" ||
            (action.Action == "all-in" && action.RaiseTo > 0 && action.AddedAmount > 0);

        private static bool IsPricedCall(HeroDecisionSnapshot spot, AcceptedHeroAction action)
        {
            if (spot.IncrementalCall <= 0) return false;
            if (action.Action == "call") return true;
            if (action.Action != "all-in") return false;
            // A shove for more than the call is a raise. A short stack calling off is a call.
            return spot.HeroStack <= spot.IncrementalCall;
        }

        private static bool IsTerminal(HeroDecisionSnapshot spot, AcceptedHeroAction action)
        {
            if (!IsPricedCall(spot, action) || spot.SidePotSpot) return false;
            if (spot.PlayersBehind > 0) return false;
            long threshold = Math.Max(1, spot.BigBlind) * CoachSchema.TerminalCallBigBlinds;
            bool callingOff = action.Action == "all-in" || action.AddedAmount >= spot.HeroStack;
            return callingOff && spot.IncrementalCall >= threshold;
        }

        private static bool IsLarge(HeroDecisionSnapshot spot, AcceptedHeroAction action)
        {
            if (!IsPricedCall(spot, action) || spot.SidePotSpot) return false;
            long threshold = Math.Max(1, spot.BigBlind) * CoachSchema.LargeCallBigBlinds;
            return spot.IncrementalCall >= threshold;
        }

        private static LessonSelection Qualitative(HeroDecisionSnapshot spot, AcceptedHeroAction action, LessonKind kind, string lesson)
        {
            return new LessonSelection
            {
                Kind = kind,
                Spot = spot,
                Action = action,
                Lesson = lesson
            };
        }

        private static DecisionAdvice FromSelection(LessonSelection selection)
        {
            var advice = Blank(selection.Spot, selection.Action);
            advice.Lesson = selection.Lesson;
            advice.ReasonCode = selection.Kind.ToString();
            advice.EquityShare = null;
            advice.BreakEvenEquity = null;
            advice.CallEv = null;
            if (selection.Kind == LessonKind.FreeCheckFold)
                advice.Detail = "With the information you had then, checking was legal and free. Folding was not required.";
            else if (selection.Kind == LessonKind.UnpricedRaise)
                advice.Detail = "With the information you had then, this review judges the finished hand. It does not invent a fold percentage.";
            return advice;
        }

        private static DecisionAdvice SidePotAdvice(HeroDecisionSnapshot spot, AcceptedHeroAction action)
        {
            var advice = Blank(spot, action);
            if (spot.ActiveOpponents < 1 || spot.IncrementalCall <= 0)
            {
                advice.ReasonCode = spot.ActiveOpponents < 1 ? "no_opponent" : "no_price";
                advice.Lesson = spot.ActiveOpponents < 1
                    ? "No one was left to call. There is no price to compare."
                    : "No call price to compare on this action.";
                advice.Detail = advice.Lesson;
                advice.EquityShare = null;
                advice.BreakEvenEquity = null;
                advice.CallEv = null;
                return advice;
            }

            SidePotCallPrice.Split split = SidePotCallPrice.Analyse(spot);
            advice.ReasonCode = "side_pot";
            if (split == null)
            {
                advice.Lesson =
                    "One thing to try: someone is all-in for less — ask what the main pot costs and what any second pot costs before you call.";
                advice.Detail = advice.Lesson
                    + " When stacks differ, those are two separate deals, not one big pot odds number.";
            }
            else
            {
                advice.Lesson = SidePotLesson(split, spot.IncrementalCall);
                advice.PriceLine = SidePotPriceLine(split);
                advice.Detail = SidePotDetail(split);
            }

            advice.Caveat = "When someone is all-in for less, ask about each pot on its own — not one blended number.";
            advice.EquityShare = null;
            advice.BreakEvenEquity = null;
            advice.CallEv = null;
            return advice;
        }

        private static string SidePotLesson(SidePotCallPrice.Split split, long call)
        {
            if (split.CallToSidePot <= 0)
            {
                int mainPct = split.MainBreakEven.HasValue ? (int)System.Math.Round(split.MainBreakEven.Value * 100) : 0;
                return "One thing to try: someone is all-in for less. Your " + call
                    + "-chip call only plays for the main pot (" + split.MainPotAmount + " chips)"
                    + (split.MainBreakEven.HasValue
                        ? " — about " + mainPct + "% to make that call worth it"
                        : "")
                    + ". There is no second pot here.";
            }

            // Already matched the short stack: every chip in this call is side-pot
            // money. Saying "0 goes to the main pot / the other N join a side pot"
            // reads like a broken split and confuses a win that was decided by cards.
            if (split.CallToMainPot <= 0)
            {
                int sideOnly = split.SideBreakEven.HasValue
                    ? (int)System.Math.Round(split.SideBreakEven.Value * 100)
                    : 0;
                var sideOnlyLesson = "One thing to try: someone already put all their chips in. Your whole "
                    + call + "-chip call was only racing for a second pot";
                if (split.SidePotAmount > 0)
                    sideOnlyLesson += " (" + split.SidePotAmount + " chips)";
                sideOnlyLesson += " against the bigger stacks";
                if (split.SideBreakEven.HasValue)
                    sideOnlyLesson += " — about " + sideOnly + "% to make that call worth it";
                sideOnlyLesson += ". The main pot (" + split.MainPotAmount
                    + " chips) was already set; judge this call by the second pot alone.";
                return sideOnlyLesson;
            }

            int main = split.MainBreakEven.HasValue ? (int)System.Math.Round(split.MainBreakEven.Value * 100) : 0;
            int side = split.SideBreakEven.HasValue ? (int)System.Math.Round(split.SideBreakEven.Value * 100) : 0;
            var lesson = "One thing to try: someone is all-in for less, so your call buys two pots. "
                + split.CallToMainPot + " of your " + call + " chips play for the main pot ("
                + split.MainPotAmount + " chips)";
            if (split.MainBreakEven.HasValue)
                lesson += " — about " + main + "% to make that part worth it";
            lesson += ". The other " + split.CallToSidePot + " chips play for a second pot only bigger stacks can win";
            if (split.SidePotAmount > 0)
                lesson += " (" + split.SidePotAmount + " chips)";
            if (split.SideBreakEven.HasValue)
                lesson += " — about " + side + "% for that part";
            lesson += ". Ask about each pot separately.";
            return lesson;
        }

        private static string SidePotPriceLine(SidePotCallPrice.Split split)
        {
            if (split.CallToSidePot <= 0)
                return "Main pot: " + split.MainPotAmount + " chips. Your call adds " + split.CallToMainPot
                    + " chips there.";
            if (split.CallToMainPot <= 0)
                return "Main pot already set (" + split.MainPotAmount + " chips). This call puts "
                    + split.CallToSidePot + " chips into a second pot (" + split.SidePotAmount + " chips).";
            return "Main pot: " + split.MainPotAmount + " chips (" + split.CallToMainPot
                + " from this call). Second pot: " + split.SidePotAmount + " chips ("
                + split.CallToSidePot + " from this call).";
        }

        private static string SidePotDetail(SidePotCallPrice.Split split)
        {
            if (split.CallToSidePot <= 0)
            {
                string mainOnly = split.MainBreakEven.HasValue
                    ? "You need about " + (int)System.Math.Round(split.MainBreakEven.Value * 100)
                        + "% on the main pot to make this call worth it."
                    : "The main-pot break-even was not computed.";
                return mainOnly + " There is no second pot on this call.";
            }

            if (split.CallToMainPot <= 0)
            {
                string sideOnly = split.SideBreakEven.HasValue
                    ? "You need about " + (int)System.Math.Round(split.SideBreakEven.Value * 100)
                        + "% on the second pot alone."
                    : "The second-pot break-even was not computed.";
                return "This call does not add to the main pot. " + sideOnly;
            }

            string main = split.MainBreakEven.HasValue
                ? "Main pot: about " + (int)System.Math.Round(split.MainBreakEven.Value * 100) + "% needed."
                : "Main-pot break-even was not computed.";
            string side = split.SideBreakEven.HasValue
                ? " Second pot: about " + (int)System.Math.Round(split.SideBreakEven.Value * 100) + "% needed."
                : "";
            return main + side + " Treat them as two separate deals.";
        }

        private static DecisionAdvice Cancelled(HeroDecisionSnapshot spot, AcceptedHeroAction action)
        {
            var advice = Blank(spot, action);
            advice.Cancelled = true;
            advice.ReasonCode = "cancelled";
            advice.Lesson = "The price estimate didn't finish. The result above still stands.";
            advice.EquityShare = null;
            advice.BreakEvenEquity = null;
            advice.CallEv = null;
            return advice;
        }

        private static DecisionAdvice Blank(HeroDecisionSnapshot spot, AcceptedHeroAction action)
        {
            return new DecisionAdvice
            {
                DecisionId = spot?.DecisionId ?? 0,
                Street = spot == null ? "" : spot.Street.ToString(),
                ActionTaken = action?.Action ?? "",
                RecordedAction = Describe(spot, action),
                BoardText = Cards(spot?.VisibleBoard),
                Caveat = "With the information you had then."
            };
        }

        private static string Describe(HeroDecisionSnapshot spot, AcceptedHeroAction action)
        {
            if (spot == null || action == null) return "";
            string street = spot.Street.ToString().ToLowerInvariant();
            if (action.Action == "call")
                return "On the " + street + " you called " + spot.IncrementalCall + ".";
            if (action.Action == "all-in")
                return "On the " + street + " you moved all-in for " + action.AddedAmount + ".";
            if (action.Action == "bet" || action.Action == "raise")
                return "On the " + street + " you " + action.Action + "d to " + action.RaiseTo + ".";
            return "On the " + street + " you " + action.Action + ".";
        }

        private static string Cards(IReadOnlyList<Card> cards)
        {
            if (cards == null || cards.Count == 0) return "No board yet.";
            var parts = new List<string>();
            foreach (Card card in cards) parts.Add(BestFiveCards.Code(card));
            return string.Join(" ", parts);
        }

        private static string StreetPhrase(CoachStreet street) => street switch
        {
            CoachStreet.Preflop => "before the flop",
            CoachStreet.Flop => "on the flop",
            CoachStreet.Turn => "on the turn",
            _ => "on the river"
        };

        private static string RaiseVerb(AcceptedHeroAction action)
        {
            if (action == null) return "bet";
            if (action.Action == "raise" || action.Action == "all-in") return "raise";
            return "bet";
        }

        private static HandValue? ScoreHeld(HeroDecisionSnapshot spot)
        {
            if (spot?.HeroHoleCards == null || spot.HeroHoleCards.Count != 2) return null;
            if (spot.VisibleBoard == null || spot.VisibleBoard.Count < 3) return null;
            return ScoreCards(spot.HeroHoleCards, spot.VisibleBoard);
        }

        private static HandValue? ScoreCards(IReadOnlyList<Card> hole, IReadOnlyList<Card> board)
        {
            if (hole == null || hole.Count != 2 || board == null || board.Count < 3) return null;
            if (hole.Count + board.Count < 5 || hole.Count + board.Count > 7) return null;
            return HandEvaluator.Evaluate(hole, board);
        }

        private static HandValue? BestShownOpponent(CompletedHandRecord hand)
        {
            if (hand?.RevealedHands == null || hand.FinalBoard == null || hand.FinalBoard.Count < 5)
                return null;
            HandValue? best = null;
            foreach (RevealedHand shown in hand.RevealedHands)
            {
                if (shown == null || shown.Seat == hand.HeroSeat) continue;
                HandValue? value = ScoreCards(shown.HoleCards, hand.FinalBoard);
                if (!value.HasValue) continue;
                if (!best.HasValue || value.Value.CompareTo(best.Value) > 0)
                    best = value;
            }
            return best;
        }

        private static string WithArticle(string phrase)
        {
            if (string.IsNullOrEmpty(phrase)) return phrase;
            if (phrase.StartsWith("a ", StringComparison.Ordinal)
                || phrase.StartsWith("an ", StringComparison.Ordinal)
                || phrase.StartsWith("the ", StringComparison.Ordinal)
                || phrase.StartsWith("two pair", StringComparison.Ordinal)
                || phrase.StartsWith("three ", StringComparison.Ordinal)
                || phrase.StartsWith("four ", StringComparison.Ordinal))
                return phrase;
            char c = char.ToLowerInvariant(phrase[0]);
            return "aeiou".IndexOf(c) >= 0 ? "an " + phrase : "a " + phrase;
        }

        private static string SuitWord(Suit suit) => suit switch
        {
            Suit.Clubs => "club",
            Suit.Diamonds => "diamond",
            Suit.Hearts => "heart",
            Suit.Spades => "spade",
            _ => "suit"
        };

        private static string CacheKey(HeroDecisionSnapshot spot, AcceptedHeroAction action, int seed, LessonKind kind)
        {
            var board = new System.Text.StringBuilder();
            if (spot.VisibleBoard != null)
                foreach (Card card in spot.VisibleBoard) board.Append(card.Index).Append(',');
            var hole = new System.Text.StringBuilder();
            if (spot.HeroHoleCards != null)
                foreach (Card card in spot.HeroHoleCards) hole.Append(card.Index).Append(',');
            return spot.HandId + "|" + spot.DecisionId + "|" + action.Action + "|" + seed + "|v" + CoachSchema.Version
                + "|" + kind + "|" + spot.PotBefore + "|" + spot.IncrementalCall + "|" + hole + "|" + board;
        }
    }
}
