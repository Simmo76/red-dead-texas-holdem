using System;
using System.Collections.Generic;
using System.Linq;
using CinematicPoker.Engine.Poker;

namespace CinematicPoker.Engine.Coaching
{
    /// <summary>
    /// Maps highlighted card codes to phrases in coach copy so the key-decision
    /// panel can ring the same ranks and hand classes as the lit cards.
    /// </summary>
    public static class CoachHighlightMarkup
    {
        public readonly struct TextSegment
        {
            public TextSegment(string text, bool highlight)
            {
                Text = text ?? string.Empty;
                Highlight = highlight;
            }

            public string Text { get; }
            public bool Highlight { get; }
        }

        public static IReadOnlyList<string> Phrases(IReadOnlyList<string> codes)
        {
            if (codes == null || codes.Count == 0) return Array.Empty<string>();

            var cards = new List<Card>();
            foreach (string code in codes)
            {
                if (string.IsNullOrWhiteSpace(code)) continue;
                try { cards.Add(Card.Parse(code)); }
                catch (FormatException) { }
            }

            if (cards.Count == 0) return Array.Empty<string>();

            var phrases = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Card card in cards)
            {
                AddRankPhrases(phrases, card.Rank);
            }

            foreach (IGrouping<Rank, Card> group in cards.GroupBy(c => c.Rank))
            {
                int n = group.Count();
                if (n >= 2)
                    phrases.Add("pair of " + HandOutcomeExplainer.Plural(group.Key));
                if (n >= 3)
                {
                    phrases.Add("three of a kind");
                    phrases.Add(HandOutcomeExplainer.Plural(group.Key));
                }
                if (n >= 4)
                    phrases.Add("four of a kind");
            }

            if (cards.Count >= 5)
            {
                HandValue value = HandEvaluator.Evaluate(cards);
                phrases.Add(HandOutcomeExplainer.CategoryPhrase(value));
                phrases.Add(HandOutcomeExplainer.ShortCategory(value.Category));

                Rank[] breaks = BestFiveCards.TieBreaks(value);
                if (value.Category == HandCategory.Pair
                    && breaks.Length > 1
                    && breaks[1] != 0)
                {
                    phrases.Add(HandOutcomeExplainer.Word(breaks[1]) + " kicker");
                }

                if (value.Category == HandCategory.TwoPair && breaks.Length >= 2)
                {
                    phrases.Add("pair of " + HandOutcomeExplainer.Plural(breaks[0]));
                    phrases.Add("pair of " + HandOutcomeExplainer.Plural(breaks[1]));
                }

                if (value.Category == HandCategory.Straight || value.Category == HandCategory.StraightFlush)
                {
                    Rank high = breaks[0];
                    phrases.Add(high == Rank.Five
                        ? "five-high straight"
                        : HandOutcomeExplainer.Word(high) + "-high straight");
                }
            }

            foreach (IGrouping<Suit, Card> group in cards.GroupBy(c => c.Suit))
            {
                if (group.Count() < 3) continue;
                string suit = SuitWord(group.Key);
                if (!string.IsNullOrEmpty(suit))
                {
                    phrases.Add(suit);
                    phrases.Add("three of a suit");
                }
            }

            return phrases
                .Where(p => !string.IsNullOrWhiteSpace(p) && p.Length >= 2)
                .OrderByDescending(p => p.Length)
                .ToList();
        }

        /// <summary>
        /// Phrases in live Poker Coach copy that name the hole cards or the
        /// holding those cards make. Rank hits stay on word boundaries so
        /// "four" does not light up inside an unrelated word.
        /// </summary>
        public static IReadOnlyList<string> LivePhrases(
            IReadOnlyList<string> holeCodes,
            string handName,
            IReadOnlyList<string> boardCodes = null)
        {
            var phrases = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            IReadOnlyList<string> holePhrases = Phrases(holeCodes);
            foreach (string phrase in holePhrases)
                phrases.Add(phrase);

            // Board ranks the lesson named ("aces and tens") throb with those
            // community cards. A board-only pair is left out of boardCodes.
            foreach (string phrase in Phrases(boardCodes))
                phrases.Add(phrase);

            var cards = ParseCodes(holeCodes);
            if (cards.Count == 2 && cards[0].Suit == cards[1].Suit)
            {
                string suit = LiveSuitWord(cards[0].Suit);
                if (!string.IsNullOrEmpty(suit))
                    phrases.Add(suit);
            }

            if (!string.IsNullOrWhiteSpace(handName))
            {
                string lowerHand = handName.ToLowerInvariant();
                // A board pair is not the player's hand. Keep the glow on the
                // hole ranks (the kicker) and leave the board pair plain.
                bool boardOnlyPair = lowerHand.IndexOf("board's pair", StringComparison.Ordinal) >= 0
                    || lowerHand.IndexOf("not a pair from your hole", StringComparison.Ordinal) >= 0;
                HashSet<string> namedRanks = HoleRankWords(holeCodes);
                foreach (string word in HoleRankWords(boardCodes))
                    namedRanks.Add(word);
                if (!boardOnlyPair && HoleNamedIn(lowerHand, namedRanks))
                {
                    foreach (HandCategory category in LiveCategories)
                    {
                        string label = HandOutcomeExplainer.ShortCategory(category);
                        if (lowerHand.IndexOf(label, StringComparison.Ordinal) >= 0)
                            phrases.Add(label);
                    }

                    if (lowerHand.IndexOf("flush draw", StringComparison.Ordinal) >= 0)
                        phrases.Add("flush draw");
                    if (lowerHand.IndexOf("open-ended straight draw", StringComparison.Ordinal) >= 0)
                        phrases.Add("open-ended straight draw");
                    if (lowerHand.IndexOf("inside straight draw", StringComparison.Ordinal) >= 0)
                        phrases.Add("inside straight draw");
                }

                // A named draw still rings its suit when the board pair itself
                // stays plain.
                if (lowerHand.IndexOf("flush draw", StringComparison.Ordinal) >= 0)
                {
                    if (lowerHand.IndexOf("club", StringComparison.Ordinal) >= 0) phrases.Add("club");
                    if (lowerHand.IndexOf("heart", StringComparison.Ordinal) >= 0) phrases.Add("heart");
                    if (lowerHand.IndexOf("diamond", StringComparison.Ordinal) >= 0) phrases.Add("diamond");
                    if (lowerHand.IndexOf("spade", StringComparison.Ordinal) >= 0) phrases.Add("spade");
                    phrases.Add("flush draw");
                }
            }

            return phrases
                .Where(p => !string.IsNullOrWhiteSpace(p) && p.Length >= 2)
                .OrderByDescending(p => p.Length)
                .ToList();
        }

        public static IReadOnlyList<TextSegment> SegmentLive(
            string text,
            IReadOnlyList<string> holeCodes,
            string handName,
            IReadOnlyList<string> boardCodes = null)
        {
            HashSet<string> namedRanks = HoleRankWords(holeCodes);
            foreach (string word in HoleRankWords(boardCodes))
                namedRanks.Add(word);
            return SegmentPhrases(
                text,
                LivePhrases(holeCodes, handName, boardCodes),
                wholeWords: true,
                namedRanks);
        }

        // "King-Ten" in a lesson is an example hand, not the ten in your hole
        // cards, unless both sides of the hyphen are ranks you actually hold.
        private static bool HoleNamedIn(string lowerHand, HashSet<string> holeWords)
        {
            if (string.IsNullOrEmpty(lowerHand) || holeWords == null) return false;
            foreach (string word in holeWords)
            {
                string needle = word.ToLowerInvariant();
                int from = 0;
                while (from < lowerHand.Length)
                {
                    int hit = lowerHand.IndexOf(needle, from, StringComparison.Ordinal);
                    if (hit < 0) break;
                    if (Bounded(lowerHand, hit, needle.Length)) return true;
                    from = hit + 1;
                }
            }
            return false;
        }

        private static HashSet<string> HoleRankWords(IReadOnlyList<string> holeCodes)
        {
            var words = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Card card in ParseCodes(holeCodes))
            {
                words.Add(HandOutcomeExplainer.Word(card.Rank));
                words.Add(HandOutcomeExplainer.Plural(card.Rank));
            }
            return words;
        }

        private static bool ForeignHandLabel(
            string text,
            int start,
            int length,
            HashSet<string> holeWords)
        {
            if (holeWords == null || holeWords.Count == 0) return false;
            string hit = text.Substring(start, length);
            if (!holeWords.Contains(hit)) return false;

            int left = start - 1;
            if (left >= 0 && text[left] == '-')
            {
                int wordEnd = left;
                int wordStart = wordEnd;
                while (wordStart > 0 && IsWordChar(text[wordStart - 1])) wordStart--;
                string leftWord = text.Substring(wordStart, wordEnd - wordStart);
                if (IsRankWord(leftWord) && !holeWords.Contains(leftWord))
                    return true;
            }

            int right = start + length;
            if (right < text.Length && text[right] == '-')
            {
                int wordStart = right + 1;
                int wordEnd = wordStart;
                while (wordEnd < text.Length && IsWordChar(text[wordEnd])) wordEnd++;
                string rightWord = text.Substring(wordStart, wordEnd - wordStart);
                if (IsRankWord(rightWord) && !holeWords.Contains(rightWord))
                    return true;
            }

            return false;
        }

        public static IReadOnlyList<TextSegment> Segment(string text, IReadOnlyList<string> codes)
        {
            if (string.IsNullOrEmpty(text))
                return Array.Empty<TextSegment>();

            return SegmentPhrases(text, Phrases(codes), wholeWords: false);
        }

        private static readonly HandCategory[] LiveCategories =
        {
            HandCategory.RoyalFlush,
            HandCategory.StraightFlush,
            HandCategory.FourOfAKind,
            HandCategory.FullHouse,
            HandCategory.ThreeOfAKind,
            HandCategory.TwoPair,
            HandCategory.HighCard,
            HandCategory.Straight,
            HandCategory.Flush,
            HandCategory.Pair
        };

        private static List<Card> ParseCodes(IReadOnlyList<string> codes)
        {
            var cards = new List<Card>();
            if (codes == null) return cards;
            foreach (string code in codes)
            {
                if (string.IsNullOrWhiteSpace(code)) continue;
                try { cards.Add(Card.Parse(code)); }
                catch (FormatException) { }
            }
            return cards;
        }

        private static string LiveSuitWord(Suit suit) => suit switch
        {
            Suit.Hearts => "heart",
            Suit.Diamonds => "diamond",
            Suit.Clubs => "club",
            Suit.Spades => "spade",
            _ => null
        };

        private static bool IsRankWord(string word)
        {
            if (string.IsNullOrEmpty(word)) return false;
            for (int rank = 2; rank <= 14; rank++)
            {
                if (string.Equals(word, HandOutcomeExplainer.Word((Rank)rank), StringComparison.OrdinalIgnoreCase)
                    || string.Equals(word, HandOutcomeExplainer.Plural((Rank)rank), StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static bool IsWordChar(char c) => char.IsLetterOrDigit(c);

        private static bool Bounded(string text, int start, int length)
        {
            if (start > 0 && IsWordChar(text[start - 1])) return false;
            int end = start + length;
            if (end < text.Length && IsWordChar(text[end])) return false;
            return true;
        }

        private static IReadOnlyList<TextSegment> SegmentPhrases(
            string text,
            IReadOnlyList<string> phrases,
            bool wholeWords,
            HashSet<string> holeWords = null)
        {
            if (string.IsNullOrEmpty(text))
                return Array.Empty<TextSegment>();

            if (phrases == null || phrases.Count == 0)
                return new[] { new TextSegment(text, false) };

            var spans = new List<(int start, int end)>();
            string lower = text.ToLowerInvariant();
            foreach (string phrase in phrases)
            {
                string needle = phrase.ToLowerInvariant();
                if (needle.Length == 0) continue;
                int from = 0;
                while (from < lower.Length)
                {
                    int hit = lower.IndexOf(needle, from, StringComparison.Ordinal);
                    if (hit < 0) break;
                    if ((!wholeWords || Bounded(lower, hit, needle.Length))
                        && !ForeignHandLabel(lower, hit, needle.Length, holeWords))
                    {
                        spans.Add((hit, hit + needle.Length));
                        from = hit + needle.Length;
                    }
                    else
                    {
                        from = hit + 1;
                    }
                }
            }

            if (spans.Count == 0)
                return new[] { new TextSegment(text, false) };

            spans.Sort((a, b) => a.start != b.start ? a.start.CompareTo(b.start) : b.end.CompareTo(a.end));
            var merged = new List<(int start, int end)>();
            foreach ((int start, int end) span in spans)
            {
                if (merged.Count == 0)
                {
                    merged.Add(span);
                    continue;
                }

                (int lastStart, int lastEnd) = merged[merged.Count - 1];
                if (span.start <= lastEnd)
                {
                    merged[merged.Count - 1] = (lastStart, Math.Max(lastEnd, span.end));
                    continue;
                }

                merged.Add(span);
            }

            var segments = new List<TextSegment>();
            int cursor = 0;
            foreach ((int start, int end) in merged)
            {
                if (start > cursor)
                    segments.Add(new TextSegment(text.Substring(cursor, start - cursor), false));
                segments.Add(new TextSegment(text.Substring(start, end - start), true));
                cursor = end;
            }

            if (cursor < text.Length)
                segments.Add(new TextSegment(text.Substring(cursor), false));
            return segments;
        }

        private static void AddRankPhrases(HashSet<string> phrases, Rank rank)
        {
            string word = HandOutcomeExplainer.Word(rank);
            string plural = HandOutcomeExplainer.Plural(rank);
            phrases.Add(word);
            phrases.Add(plural);
            phrases.Add(word + " kicker");
            phrases.Add(plural + " kicker");
        }

        private static string SuitWord(Suit suit) => suit switch
        {
            Suit.Hearts => "hearts",
            Suit.Diamonds => "diamonds",
            Suit.Clubs => "clubs",
            Suit.Spades => "spades",
            _ => null
        };
    }
}