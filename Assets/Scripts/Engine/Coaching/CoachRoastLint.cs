using System;
using System.Collections.Generic;
using CinematicPoker.Engine.AI;
using CinematicPoker.Engine.Poker;

namespace CinematicPoker.Engine.Coaching
{
    public enum RoastSeverity
    {
        /// <summary>Copy or action contradicts the facts. CI fails the soak.</summary>
        Fail,
        /// <summary>Judgement-call spot for product review, not an auto-fail.</summary>
        Review
    }

    public sealed class RoastFlag
    {
        public string Id;
        public RoastSeverity Severity;
        public string Message;
    }

    /// <summary>
    /// Independent of the advisor's own policy: flags copy that invents a
    /// street, contradicts the numbers, or teaches a line the recent roasts
    /// already banned (air calls, board-pair calls, cheap Ace-King folds,
    /// thin "value" raises). New player-reported inaccuracies should add a
    /// Fail rule here so the next thousand hands catch the class, not just
    /// the photographed instance.
    /// </summary>
    public static class CoachRoastLint
    {
        public static IReadOnlyList<RoastFlag> Check(LiveCoachAdvice advice, DecisionContext ctx)
        {
            if (advice == null) return Array.Empty<RoastFlag>();
            var facts = CoachRoastFacts.From(advice, ctx);
            return Check(advice, facts);
        }

        public static IReadOnlyList<RoastFlag> Check(LiveCoachAdvice advice, CoachRoastFacts facts)
        {
            var flags = new List<RoastFlag>();
            if (advice == null) return flags;

            string copy = ((advice.RationaleLead ?? "") + " " + (advice.RationaleDetail ?? "")).Trim();
            string kind = advice.ActionKind ?? LiveCoachAdvisor.ActionKindOf(advice.ActionLabel);
            int boardCards = facts.BoardCards;
            int win = advice.WinPercent;

            // Hand #3853: river copy must not invent another card.
            if (boardCards >= 5)
            {
                if (Contains(copy, "free card"))
                    Fail(flags, "river-free-card",
                        "River copy invents a free card after the board is complete.");
                if (Contains(copy, "next card helps")
                    || Contains(copy, "see the next card")
                    || Contains(copy, "wait for a friendlier card"))
                    Fail(flags, "river-next-card",
                        "River copy talks about a later card when five cards are out.");
                // Hand #4194 / pocket sixes under Q-K-J-5-7: "Later streets"
                // with five cards out is a hallucination.
                if (Contains(copy, "later streets")
                    || Contains(copy, "on the turn or river")
                    || Contains(copy, "On the turn or river")
                    || Contains(copy, "On the river you can improve"))
                    Fail(flags, "river-later-streets",
                        "River copy invents later streets after the board is complete.");
                // Top-pair kings on 8♣K♣T♥3♥J♠: "club flush if another club
                // comes" contradicts "there is no later card".
                if (Contains(copy, "flush if another")
                    || Contains(copy, "flush if the river")
                    || (Contains(copy, "flush")
                        && Contains(copy, "if more ")
                        && Contains(copy, " come")))
                    Fail(flags, "river-flush-draw-invented",
                        "River copy invents a flush completing on a later card.");
            }

            // Made-hand and high-card lessons must name live board flush /
            // straight threats (three hearts flop, four-club river, Q9
            // straight on K-T-J). Hand #4428: QT two pair on four clubs
            // only said "sets and better two pair". Hand #5348: set of
            // queens on three hearts never said two hearts is a flush.
            // Hand #5356: K♦J♠ ace-high on four clubs never named the flush.
            if (boardCards >= 3
                && (facts.Category == HandCategory.HighCard
                    || facts.Category == HandCategory.Pair
                    || facts.Category == HandCategory.TwoPair
                    || facts.Category == HandCategory.ThreeOfAKind)
                && !facts.AceKingCheap
                && !facts.CheapPreflop)
            {
                string holding = facts.Category == HandCategory.TwoPair
                    ? "Two-pair"
                    : facts.Category == HandCategory.ThreeOfAKind
                        ? "Trips"
                        : facts.Category == HandCategory.HighCard
                            ? "High-card"
                            : "One-pair";
                if (facts.BoardFlushSuitCount >= 3
                    && !MentionsFlushThreat(copy))
                    Fail(flags, "unnamed-flush-threat",
                        holding
                        + " copy never names the "
                        + facts.BoardFlushSuitCount
                        + "-flush board threat.");
                if (facts.HasMadeStraightThreat
                    && !ContainsWord(copy, "straight"))
                    Fail(flags, "unnamed-straight-threat",
                        holding
                        + " copy never names a makeable straight on this board.");
            }

            // Board-pair (or any one-pair / trips) with a live flush draw
            // must name *hero's* draw — not only the opponent flush threat
            // (A♣3♣ on 6♣8♣6♠ roast; set of queens with Q♥ on three hearts).
            if (boardCards >= 3
                && boardCards < 5
                && (facts.Category == HandCategory.Pair
                    || facts.Category == HandCategory.ThreeOfAKind)
                && facts.HasFlushDraw
                && !facts.AceKingCheap
                && !facts.CheapPreflop
                && !MentionsHeroFlushDraw(copy))
            {
                Fail(flags, "unnamed-hero-flush-draw",
                    "One-pair or trips copy never names hero's live flush draw.");
            }

            // Hand #3981 / #3887: never call a clear favourite "not a clear favourite".
            if (win >= 65 && Contains(copy, "not a clear favourite"))
                Fail(flags, "favourite-denied",
                    win + "% copy still says the hand is not a clear favourite.");

            // Hand #5270: A♦ flush on four diamonds. Copy must not say a
            // higher flush can beat a hand no remaining flush beats.
            if (facts.Category == HandCategory.Flush
                && facts.HoleCards != null
                && facts.Board != null
                && facts.Board.Count >= 3
                && Contains(copy, "higher flush"))
            {
                HandValue heroFlush = HandEvaluator.Evaluate(facts.HoleCards, facts.Board);
                if (heroFlush.Category == HandCategory.Flush
                    && !LiveCoachHandNarration.BetterFlushBeats(
                        facts.HoleCards, facts.Board, heroFlush))
                    Fail(flags, "impossible-higher-flush",
                        "Flush copy says a higher flush can beat a hand no remaining flush beats.");
            }

            // Board broadway: the coach must not say a higher straight can
            // beat a straight that every remaining hand only chops with.
            if (facts.Category == HandCategory.Straight
                && facts.HoleCards != null
                && facts.Board != null
                && facts.Board.Count >= 3
                && Contains(copy, "higher straight"))
            {
                HandValue heroStraight = HandEvaluator.Evaluate(facts.HoleCards, facts.Board);
                if (heroStraight.Category == HandCategory.Straight
                    && !LiveCoachHandNarration.BetterStraightBeats(
                        facts.HoleCards, facts.Board, heroStraight))
                    Fail(flags, "impossible-higher-straight",
                        "Straight copy says a higher straight can beat a hand no remaining straight beats.");
            }

            // Hand #3853: a made straight+ on the river is not "weak".
            // Word match — value-bet copy says "weaker hands must pay".
            if (boardCards >= 5 && facts.Category >= HandCategory.Straight && ContainsWord(copy, "weak"))
                Fail(flags, "strong-called-weak",
                    facts.Category + " copy labels the hand weak.");

            // Hand #4125 / learner coach: postflop copy must name the holding
            // (pair, flush, straight, …) so beginners know what they have.
            if (boardCards >= 3
                && !facts.AceKingCheap
                && !facts.CheapPreflop
                && !NamesMadeHand(copy, facts.Category))
                Fail(flags, "unnamed-made-hand",
                    "Postflop copy never names the " + facts.Category + " holding.");

            if (facts.PotOddsPercent.HasValue
                && win >= facts.PotOddsPercent.Value
                && Contains(copy, "bad price"))
                Fail(flags, "thin-fold-bad-price",
                    "Thin fold copy claims a bad price while equity clears pot odds.");

            if (IsPassive(kind)
                && (Contains(copy, "Raise for value") || Contains(copy, "bet for value")))
                Fail(flags, "value-copy-on-check",
                    "Check/fold copy still tells the player to bet for value.");

            // Lead only — value-bet detail says "pay or fold" as the opponent's
            // choice, which is not teaching a fold.
            if (IsAggressive(kind) && ContainsWordFold(advice.RationaleLead) && !facts.AceKingCheap)
                Fail(flags, "fold-copy-on-raise",
                    "A bet/raise lead still tells the player to fold.");

            // Hand #3833: postflop air must not call.
            if (facts.IsAir && kind == "call")
                Fail(flags, "air-call",
                    "Postflop air is calling — uniform equity is overrating jack-high.");

            // Hand #3989: weak board-pair kickers must not call a barrel.
            // Ace/King on the *top* board pair may call a bet when priced —
            // never a raise, and never underpair board pairs (A-x on K-3-2-3).
            if (facts.IsPlayingBoardPair && facts.FacingRaise && kind == "call")
                Fail(flags, "board-pair-raise-call",
                    "Only the board pair is calling a raise.");

            if (facts.IsPlayingBoardPair && !facts.HasStrongBoardPairKicker && kind == "call")
                Fail(flags, "board-pair-call",
                    "Playing the board pair with kickers is calling a bet.");

            if (facts.IsPlayingBoardPair && facts.HasStrongBoardPairKicker && kind == "fold"
                && !facts.FacingRaise
                && facts.PotOddsPercent.HasValue
                && win - facts.PotOddsPercent.Value >= 8)
                Fail(flags, "ace-kicker-board-pair-fold",
                    "Ace/King kicker on the top board pair is folding a good price.");

            if (facts.HasOpenEndedStraightDraw && kind == "fold"
                && facts.PotOddsPercent.HasValue
                && win - facts.PotOddsPercent.Value >= 8)
                Fail(flags, "oesd-priced-fold",
                    "Open-ended straight draw is folding a good price.");

            if (facts.PotOddsPercent.HasValue
                && win - facts.PotOddsPercent.Value >= 8
                && Contains(copy, "barely clears"))
                Fail(flags, "fat-price-barely",
                    "Fold copy calls a fat price (win "
                    + win + "% vs " + facts.PotOddsPercent + "% needed) barely break-even.");

            if (!facts.FacingBet && IsAggressive(kind) && facts.BoardCards >= 3
                && facts.Category == HandCategory.HighCard)
                Fail(flags, "high-card-value-bet",
                    "Unopened value bet with high card — not a made hand to charge.");

            if (!facts.FacingBet && IsAggressive(kind) && facts.BoardCards >= 3
                && facts.Category == HandCategory.Pair
                && win < (int)Math.Round(LiveCoachFacingPolicy.OnePairOpenValueEquityFloor * 100))
                Fail(flags, "thin-one-pair-value-bet",
                    "Unopened value bet with one pair below the "
                    + (int)Math.Round(LiveCoachFacingPolicy.OnePairOpenValueEquityFloor * 100)
                    + "% floor.");

            // Hand #3829: Ace-King for ≤1 BB preflop must not fold.
            if (facts.AceKingCheap && kind == "fold")
                Fail(flags, "ace-king-cheap-fold",
                    "Ace-King is folding a cheap preflop continue.");

            // Dealer King-Ten / Q7s for ≤1 BB: 41% vs 40% is not a fold.
            if (facts.CheapPreflop && kind == "fold"
                && facts.PotOddsPercent.HasValue
                && win + (int)Math.Round(LiveCoachFacingPolicy.CheapPreflopImpliedOdds * 100)
                    >= facts.PotOddsPercent.Value)
                Fail(flags, "cheap-preflop-fold",
                    "Cheap unraised preflop is folding a playable complete.");

            // Coin-flip "value" raise (T5o roast).
            if (facts.FacingBet
                && IsAggressive(kind)
                && !facts.AceKingCheap
                && win < (int)Math.Round(LiveCoachFacingPolicy.ValueRaiseEquityFloor * 100))
                Fail(flags, "thin-value-raise",
                    "Raise/bet for value below the " 
                    + (int)Math.Round(LiveCoachFacingPolicy.ValueRaiseEquityFloor * 100)
                    + "% equity floor.");

            // Hand #3772: one pair into a raise is not a value raise.
            if (facts.FacingRaise
                && facts.Category <= HandCategory.Pair
                && IsAggressive(kind))
                Fail(flags, "one-pair-raise-into-raise",
                    "One pair (or worse) is raising into a raise.");

            if (facts.Legal != null)
                CheckLegal(flags, kind, facts.Legal);

            // Review queue — judgement calls the product owner has been
            // catching by playing. Not CI-fatal; dumped for batch review.
            if (kind == "check" && !facts.FacingBet && win >= 65 && facts.Category >= HandCategory.Pair)
                Review(flags, "passive-high-equity-check",
                    "Unopened check at " + win + "% with " + facts.Category + ".");

            if (!facts.FacingBet && IsAggressive(kind)
                && facts.BoardCards >= 3
                && facts.Category <= HandCategory.Pair)
                Review(flags, "one-pair-unopened-bet",
                    "Unopened " + kind + " with " + facts.Category + " at " + win + "%.");

            if (kind == "fold" && facts.PotOddsPercent.HasValue && win >= facts.PotOddsPercent.Value)
                Review(flags, "thin-fold",
                    "Fold while " + win + "% equity clears " + facts.PotOddsPercent + "% pot odds.");

            if (kind == "call" && facts.PotOddsPercent.HasValue
                && win - facts.PotOddsPercent.Value <= 8
                && win >= facts.PotOddsPercent.Value
                && facts.BoardCards >= 3)
                Review(flags, "thin-call",
                    "Postflop call with only " + (win - facts.PotOddsPercent.Value) + " points of surplus.");

            if (boardCards >= 5 && kind == "check" && facts.Category >= HandCategory.TwoPair && win >= 50)
                Review(flags, "river-strong-check",
                    "River check with " + facts.Category + " at " + win + "%.");

            if (facts.BoardPaired && facts.Category >= HandCategory.TwoPair
                && facts.Category < HandCategory.Flush && kind == "check" && win >= 70)
                Review(flags, "paired-board-two-pair-check",
                    "Paired-board " + facts.Category + " checks at " + win + "%.");

            return flags;
        }

        private static void CheckLegal(List<RoastFlag> flags, string kind, LegalActions legal)
        {
            bool ok = kind switch
            {
                "fold" => legal.CanFold && !legal.CanCheck,
                "check" => legal.CanCheck,
                "call" => legal.CanCall,
                "bet" => legal.CanBet,
                "raise" => legal.CanRaise,
                "allin" => legal.CanAllIn || legal.CanBet || legal.CanRaise,
                _ => true
            };
            if (!ok)
                Fail(flags, "illegal-action",
                    "Coach recommends " + kind + " which is not legal here (" + legal + ").");
        }

        private static bool IsPassive(string kind) =>
            kind == "check" || kind == "fold";

        private static bool IsAggressive(string kind) =>
            kind == "bet" || kind == "raise" || kind == "allin";

        private static bool Contains(string hay, string needle) =>
            !string.IsNullOrEmpty(hay)
            && hay.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;

        private static bool ContainsWord(string hay, string word)
        {
            if (string.IsNullOrEmpty(hay) || string.IsNullOrEmpty(word)) return false;
            int start = 0;
            while (start < hay.Length)
            {
                int i = hay.IndexOf(word, start, StringComparison.OrdinalIgnoreCase);
                if (i < 0) return false;
                bool left = i == 0 || !char.IsLetterOrDigit(hay[i - 1]);
                int end = i + word.Length;
                bool right = end >= hay.Length || !char.IsLetterOrDigit(hay[end]);
                if (left && right) return true;
                start = i + 1;
            }
            return false;
        }

        private static bool ContainsWordFold(string copy)
        {
            if (string.IsNullOrEmpty(copy)) return false;
            // Ace-King copy mentions "limp-fold" / "folding Ace-King" as the
            // mistake — that is teaching a raise, not a fold.
            if (Contains(copy, "limp-fold") || Contains(copy, "too strong to fold"))
                return false;
            return Contains(copy, "fold");
        }

        private static bool MentionsFlushThreat(string copy) =>
            ContainsWord(copy, "flush")
            || Contains(copy, "hearts out")
            || Contains(copy, "clubs out")
            || Contains(copy, "diamonds out")
            || Contains(copy, "spades out")
            || Contains(copy, "three hearts")
            || Contains(copy, "three clubs")
            || Contains(copy, "three diamonds")
            || Contains(copy, "three spades")
            || Contains(copy, "four hearts")
            || Contains(copy, "four clubs")
            || Contains(copy, "four diamonds")
            || Contains(copy, "four spades");

        /// <summary>
        /// Hero's own flush draw (not opponent board-texture "possible flush").
        /// </summary>
        private static bool MentionsHeroFlushDraw(string copy) =>
            Contains(copy, "flush draw")
            || Contains(copy, "away from a flush")
            || Contains(copy, "nut flush");

        /// <summary>
        /// True when the lesson names the category in beginner language.
        /// Sets may say "set of" / "three sixes" instead of "three of a kind".
        /// </summary>
        private static bool NamesMadeHand(string copy, HandCategory category)
        {
            if (string.IsNullOrEmpty(copy)) return false;
            switch (category)
            {
                case HandCategory.HighCard:
                    // "ace-king high with a heart flush draw" / gutshots name
                    // the holding without the older "high card only" phrase.
                    return Contains(copy, "high card")
                        || Contains(copy, "No pair")
                        || Contains(copy, "no pair")
                        || Contains(copy, "flush draw")
                        || Contains(copy, "inside straight")
                        || Contains(copy, "open-ended straight")
                        || Contains(copy, "possible straight")
                        || Contains(copy, " high");
                case HandCategory.Pair:
                    return ContainsWord(copy, "pair");
                case HandCategory.TwoPair:
                    return Contains(copy, "two pair");
                case HandCategory.ThreeOfAKind:
                    return Contains(copy, "three of a kind")
                        || ContainsWord(copy, "set")
                        || Contains(copy, "three ");
                case HandCategory.Straight:
                    return ContainsWord(copy, "straight");
                case HandCategory.Flush:
                    return ContainsWord(copy, "flush");
                case HandCategory.FullHouse:
                    return Contains(copy, "full house");
                case HandCategory.FourOfAKind:
                    return Contains(copy, "four of a kind") || Contains(copy, "four ");
                case HandCategory.StraightFlush:
                    return Contains(copy, "straight flush");
                case HandCategory.RoyalFlush:
                    return Contains(copy, "royal");
                default:
                    return Contains(copy, HandOutcomeExplainer.ShortCategory(category));
            }
        }

        private static void Fail(List<RoastFlag> flags, string id, string message) =>
            flags.Add(new RoastFlag { Id = id, Severity = RoastSeverity.Fail, Message = message });

        private static void Review(List<RoastFlag> flags, string id, string message) =>
            flags.Add(new RoastFlag { Id = id, Severity = RoastSeverity.Review, Message = message });
    }

    /// <summary>Shape + street facts the linter needs without a full game.</summary>
    public struct CoachRoastFacts
    {
        public int BoardCards;
        public int? PotOddsPercent;
        public HandCategory Category;
        public bool IsAir;
        public bool IsPlayingBoardPair;
        public bool HasStrongBoardPairKicker;
        public bool HasOpenEndedStraightDraw;
        public bool HasFlushDraw;
        public bool AceKingCheap;
        public bool CheapPreflop;
        public bool FacingBet;
        public bool FacingRaise;
        public bool BoardPaired;
        public bool BoardWet;
        public int BoardFlushSuitCount;
        public bool HasMadeStraightThreat;
        public LegalActions Legal;
        public IReadOnlyList<Card> HoleCards;
        public IReadOnlyList<Card> Board;

        public static CoachRoastFacts From(LiveCoachAdvice advice, DecisionContext ctx)
        {
            LiveCoachFacingPolicy.RaiseShape shape = advice != null
                ? advice.Shape
                : default;
            if (shape.BoardCards == 0 && ctx?.HoleCards != null && (ctx.Board?.Count ?? 0) > 0)
            {
                bool facingRaise = advice != null && advice.FacingBet
                    && LiveCoachAdvisor.IsFacingRaise(ctx);
                shape = LiveCoachFacingPolicy.RaiseShape.FromCards(
                    ctx.HoleCards, ctx.Board, facingRaise);
            }

            IReadOnlyList<Card> board = ctx?.Board;
            return new CoachRoastFacts
            {
                BoardCards = board?.Count ?? shape.BoardCards,
                PotOddsPercent = advice?.PotOddsPercent,
                Category = shape.HeroCategory,
                IsAir = shape.IsAir,
                IsPlayingBoardPair = shape.IsPlayingBoardPair,
                HasStrongBoardPairKicker = shape.HasStrongBoardPairKicker,
                HasOpenEndedStraightDraw = shape.HasOpenEndedStraightDraw,
                HasFlushDraw = shape.HasFlushDraw,
                AceKingCheap = advice != null && advice.AceKingCheap,
                CheapPreflop = advice != null && advice.CheapPreflop,
                FacingBet = advice != null && advice.FacingBet,
                FacingRaise = shape.FacingRaise,
                BoardPaired = shape.BoardPaired,
                BoardWet = shape.BoardWet,
                BoardFlushSuitCount = LiveCoachBoard.MaxSuitCount(board),
                HasMadeStraightThreat = LiveCoachBoard.HasMadeStraightThreat(board),
                Legal = ctx?.Legal,
                HoleCards = ctx?.HoleCards,
                Board = board
            };
        }
    }
}
