using System;
using System.Collections.Generic;
using CinematicPoker.Engine.Poker;

namespace CinematicPoker.Engine.Coaching
{
    /// <summary>
    /// Plain-English copy for the in-hand Poker Coach Advice panel.
    /// </summary>
    /// <remarks>
    /// Language rules (beginner-first):
    /// <list type="bullet">
    /// <item>Name what the player holds before equity or pot-odds math.</item>
    /// <item>Use everyday hand names (flush, straight, three of a kind) — not evaluator jargon.</item>
    /// <item>Preflop: describe hole cards only; never imply a five-card made hand.</item>
    /// <item>Postflop: evaluate the best made hand from hole cards + board (5–7 cards).</item>
    /// <item>High card: say the top rank ("ace-high"), not just "high card".</item>
    /// <item>Pairs and trips: name the rank ("pair of kings", "three jacks").</item>
    /// </list>
    /// </remarks>
    public static class LiveAdviceLanguage
    {
        /// <summary>One sentence the player can read at a glance, e.g. "You have a flush."</summary>
        public static string HandSummary(IReadOnlyList<Card> hole, IReadOnlyList<Card> board)
        {
            if (hole == null || hole.Count != 2) return null;

            int boardCards = board?.Count ?? 0;
            if (boardCards < 3)
                return PreflopSummary(hole);

            if (boardCards + 2 < 5) return null;

            var all = new List<Card>(hole.Count + boardCards);
            all.AddRange(hole);
            all.AddRange(board);
            HandValue value = HandEvaluator.Evaluate(all);
            string phrase = MadeHandPhrase(value);
            if (string.IsNullOrEmpty(phrase)) return null;
            return "You have " + phrase + ".";
        }

        public static string UnopenedRationale(int winPercent) =>
            $"The count says {winPercent} wins in 100 deals here — strong enough to bet for value.";

        public static string CheckRationaleDecent(int winPercent) =>
            $"{winPercent}% to win is decent but not enough to build a pot — see a free card.";

        public static string CheckRationaleWeak(int winPercent) =>
            $"Only {winPercent}% to win — check and pay nothing to improve.";

        public static string NoCallToPrice() =>
            "There isn't a call to price on this street.";

        public static string FoldBadPrice(int potOddsPercent, int winPercent) =>
            $"The call needs better than {potOddsPercent}% but the cards only win {winPercent}% — bad price, let it go.";

        public static string RaiseForValue(int winPercent, int potOddsPercent) =>
            $"{winPercent}% to win dwarfs the {potOddsPercent}% pot odds — raise for value.";

        public static string CallGoodPrice(int winPercent, int potOddsPercent) =>
            $"{winPercent}% to win beats the {potOddsPercent}% pot odds — the price is right.";

        private static string PreflopSummary(IReadOnlyList<Card> hole)
        {
            Card a = hole[0];
            Card b = hole[1];
            if (a.Rank == b.Rank)
                return "You have pocket " + HandOutcomeExplainer.Plural(a.Rank) + ".";

            Card hi = a.Rank >= b.Rank ? a : b;
            Card lo = a.Rank >= b.Rank ? b : a;
            string hiWord = HandOutcomeExplainer.Word(hi.Rank);
            string loWord = HandOutcomeExplainer.Word(lo.Rank);
            if (a.Suit == b.Suit)
                return $"You hold {hiWord}-{loWord} suited.";
            return $"You hold {hiWord}-{loWord}.";
        }

        private static string MadeHandPhrase(HandValue value)
        {
            Rank[] breaks = BestFiveCards.TieBreaks(value);
            switch (value.Category)
            {
                case HandCategory.HighCard:
                    return breaks[0] == 0 ? "high card" : HandOutcomeExplainer.Word(breaks[0]) + "-high";
                case HandCategory.Pair:
                    return breaks[0] == 0
                        ? HandOutcomeExplainer.ShortCategory(value.Category)
                        : "a pair of " + HandOutcomeExplainer.Plural(breaks[0]);
                case HandCategory.TwoPair:
                    if (breaks.Length >= 2 && breaks[0] != 0 && breaks[1] != 0)
                        return "two pair, " + HandOutcomeExplainer.Plural(breaks[0])
                            + " and " + HandOutcomeExplainer.Plural(breaks[1]);
                    return HandOutcomeExplainer.ShortCategory(value.Category);
                case HandCategory.ThreeOfAKind:
                    return breaks[0] == 0
                        ? HandOutcomeExplainer.ShortCategory(value.Category)
                        : "three " + HandOutcomeExplainer.Plural(breaks[0]);
                case HandCategory.Straight:
                case HandCategory.Flush:
                case HandCategory.FullHouse:
                case HandCategory.FourOfAKind:
                    return WithArticle(HandOutcomeExplainer.CategoryPhrase(value));
                case HandCategory.StraightFlush:
                    if (breaks[0] == 0)
                        return WithArticle(HandOutcomeExplainer.ShortCategory(value.Category));
                    Rank high = breaks[0];
                    string name = high == Rank.Five
                        ? "five-high straight flush"
                        : HandOutcomeExplainer.Word(high) + "-high straight flush";
                    return WithArticle(name);
                case HandCategory.RoyalFlush:
                    return WithArticle(HandOutcomeExplainer.CategoryPhrase(value));
                default:
                    return WithArticle(HandOutcomeExplainer.ShortCategory(value.Category));
            }
        }

        private static string WithArticle(string phrase)
        {
            if (string.IsNullOrEmpty(phrase)) return phrase;
            if (phrase.StartsWith("a ", StringComparison.Ordinal)
                || phrase.StartsWith("an ", StringComparison.Ordinal)
                || phrase.StartsWith("the ", StringComparison.Ordinal))
                return phrase;
            return "aeiou".IndexOf(char.ToLowerInvariant(phrase[0])) >= 0 ? "an " + phrase : "a " + phrase;
        }
    }
}