using System;
using System.Collections.Generic;
using CinematicPoker.Engine.Poker;

namespace CinematicPoker.Engine.Coaching
{
    /// <summary>
    /// Presentation math for the table-win plaque. Poker rules stay in the
    /// evaluator; this only names card files, formats the existing totals,
    /// and lays out bitmap glyphs. Drop-in art lives under
    /// wwwroot/img/victory/ (ui, cards, title_glyphs, money_glyphs).
    /// </summary>
    public static class VictoryScreen
    {
        public static string Title(string displayName)
        {
            string name = string.IsNullOrWhiteSpace(displayName) ? "Player" : displayName.Trim();
            return name + " takes the table!";
        }

        /// <summary>
        /// Seat-ordered handles for the plaque roster. Empty entries are
        /// dropped so a missing overlay never leaves a blank chip.
        /// </summary>
        public static IReadOnlyList<string> RosterNames(IEnumerable<string> names)
        {
            if (names == null)
                return Array.Empty<string>();
            var cleaned = new List<string>();
            foreach (string name in names)
            {
                if (string.IsNullOrWhiteSpace(name))
                    continue;
                cleaned.Add(name.Trim());
            }
            return cleaned;
        }

        /// <summary>
        /// Spoken roster for aria-label. Null when nobody is named.
        /// </summary>
        public static string RosterLabel(IEnumerable<string> names)
        {
            IReadOnlyList<string> cleaned = RosterNames(names);
            if (cleaned.Count == 0)
                return null;
            return "Rivals at the table: " + string.Join(", ", cleaned);
        }

        /// <summary>
        /// Design-sheet rows for THE TABLE. Five rivals read as 3+2; four
        /// as 2+2; six as 3+3; three or fewer stay on one line.
        /// </summary>
        public static IReadOnlyList<IReadOnlyList<string>> RosterRows(IEnumerable<string> names)
        {
            IReadOnlyList<string> cleaned = RosterNames(names);
            if (cleaned.Count == 0)
                return Array.Empty<IReadOnlyList<string>>();
            if (cleaned.Count <= 3)
                return new IReadOnlyList<string>[] { cleaned };

            int first = cleaned.Count == 4 ? 2 : 3;
            var top = new List<string>(first);
            var bottom = new List<string>(cleaned.Count - first);
            for (int i = 0; i < cleaned.Count; i++)
            {
                if (i < first) top.Add(cleaned[i]);
                else bottom.Add(cleaned[i]);
            }
            return new IReadOnlyList<string>[] { top, bottom };
        }

        /// <summary>
        /// File stem used by the victory card pack: AS, 10H, QD, 8C.
        /// Ten is "10", not the engine's "T".
        /// </summary>
        public static string AssetCode(Card card)
        {
            string rank = card.Rank == Rank.Ten ? "10" : Card.RankSymbol(card.Rank);
            char suit = card.Suit switch
            {
                Suit.Clubs => 'C',
                Suit.Diamonds => 'D',
                Suit.Hearts => 'H',
                Suit.Spades => 'S',
                _ => '?'
            };
            return rank + suit;
        }

        public static string SpokenName(Card card)
        {
            string rank = card.Rank switch
            {
                Rank.Ace => "ace",
                Rank.King => "king",
                Rank.Queen => "queen",
                Rank.Jack => "jack",
                Rank.Ten => "ten",
                _ => ((int)card.Rank).ToString()
            };
            string suit = card.Suit switch
            {
                Suit.Clubs => "clubs",
                Suit.Diamonds => "diamonds",
                Suit.Hearts => "hearts",
                Suit.Spades => "spades",
                _ => "unknown suit"
            };
            return rank + " of " + suit;
        }

        /// <summary>
        /// The winner's best five, in evaluator order, when hole plus board
        /// can make one. Short boards, missing holes, and duplicate cards
        /// return nothing — the plaque must not invent a hand.
        /// </summary>
        public static IReadOnlyList<Card> BestFive(IReadOnlyList<Card> hole, IReadOnlyList<Card> board)
        {
            if (hole == null || hole.Count == 0)
                return Array.Empty<Card>();

            var all = new List<Card>(hole.Count + (board == null ? 0 : board.Count));
            var seen = new HashSet<int>();
            foreach (Card card in hole)
            {
                if (!seen.Add(card.Index))
                    return Array.Empty<Card>();
                all.Add(card);
            }
            if (board != null)
            {
                foreach (Card card in board)
                {
                    if (!seen.Add(card.Index))
                        return Array.Empty<Card>();
                    all.Add(card);
                }
            }
            if (all.Count < 5)
                return Array.Empty<Card>();

            List<Card> five = BestFiveCards.Select(all);
            return five.Count == 5 ? five : (IReadOnlyList<Card>)Array.Empty<Card>();
        }

        /// <summary>
        /// Grouped integer, no currency sign. Commas are written directly so
        /// the plaque still groups when the web host enables invariant
        /// globalization. The value stays a long — it is never passed
        /// through a floating-point format.
        /// </summary>
        public static string FormatGrouped(long value)
        {
            if (value == long.MinValue)
                return "-" + FormatGroupedUnsigned(1UL << 63);
            if (value < 0)
                return "-" + FormatGroupedUnsigned((ulong)(-value));
            return FormatGroupedUnsigned((ulong)value);
        }

        public static string FormatMoney(long value)
        {
            if (value < 0)
                return "-$" + FormatGrouped(value).TrimStart('-');
            return "$" + FormatGrouped(value);
        }

        /// <summary>
        /// Cap widths at display height H: sourceCap * H / sourceHeight.
        /// Caps stay fixed; only the centre slice stretches.
        /// </summary>
        public static void PillCaps(
            int leftSource,
            int rightSource,
            int sourceHeight,
            double displayHeight,
            out double left,
            out double right)
        {
            if (sourceHeight <= 0 || displayHeight <= 0 || leftSource < 0 || rightSource < 0)
            {
                left = 0;
                right = 0;
                return;
            }
            double scale = displayHeight / sourceHeight;
            left = leftSource * scale;
            right = rightSource * scale;
        }

        /// <summary>
        /// Lay a glyph line out in source pixels, then scale the whole line
        /// down so it fits. Individual glyphs are never stretched, and the
        /// line is never scaled above 1. Space advances and draws nothing.
        /// A character missing from <paramref name="metrics"/> is kept as a
        /// serif fallback instead of being dropped.
        /// </summary>
        public static VictoryGlyphLine Layout(
            string text,
            IReadOnlyDictionary<char, VictoryGlyphMetric> metrics,
            double maxWidth,
            double maxHeight)
        {
            if (text == null)
                text = "";

            int sharedBaseline = 0;
            if (metrics != null)
            {
                foreach (char ch in text)
                {
                    if (ch == ' ')
                        continue;
                    if (metrics.TryGetValue(ch, out VictoryGlyphMetric metric) && IsSprite(metric))
                        sharedBaseline = Math.Max(sharedBaseline, metric.Baseline);
                }
            }

            var placements = new List<VictoryGlyphPlacement>(text.Length);
            double pen = 0;
            double maxBottom = 0;
            bool anySprite = false;
            bool anyFallback = false;

            foreach (char ch in text)
            {
                if (ch == ' ')
                {
                    int advance = SpaceAdvance(metrics, sharedBaseline);
                    placements.Add(new VictoryGlyphPlacement
                    {
                        Character = ' ',
                        X = pen,
                        Width = advance
                    });
                    pen += advance;
                    continue;
                }

                VictoryGlyphMetric glyph = null;
                bool known = metrics != null && metrics.TryGetValue(ch, out glyph);
                if (known && IsSprite(glyph))
                {
                    anySprite = true;
                    double y = (sharedBaseline - glyph.Baseline) + glyph.OffsetY;
                    placements.Add(new VictoryGlyphPlacement
                    {
                        Character = ch,
                        File = glyph.File,
                        Decorative = true,
                        X = pen,
                        Y = y,
                        Width = glyph.Width,
                        Height = glyph.Height
                    });
                    pen += glyph.Advance;
                    maxBottom = Math.Max(maxBottom, y + glyph.Height);
                }
                else
                {
                    anyFallback = true;
                    int advance = known && glyph.Advance > 0
                        ? glyph.Advance
                        : FallbackAdvance(sharedBaseline);
                    double height = sharedBaseline > 0 ? sharedBaseline : FallbackAdvance(0);
                    placements.Add(new VictoryGlyphPlacement
                    {
                        Character = ch,
                        Fallback = true,
                        X = pen,
                        Y = 0,
                        Width = advance,
                        Height = height
                    });
                    pen += advance;
                    maxBottom = Math.Max(maxBottom, height);
                }
            }

            double minY = 0;
            foreach (VictoryGlyphPlacement placement in placements)
            {
                if (placement.Decorative)
                    minY = Math.Min(minY, placement.Y);
            }
            if (minY < 0)
            {
                foreach (VictoryGlyphPlacement placement in placements)
                    placement.Y -= minY;
                maxBottom -= minY;
            }

            double sourceWidth = Math.Max(pen, 1);
            double sourceHeight = Math.Max(maxBottom, 1);
            double scale = 1;
            if (maxWidth > 0 && sourceWidth > maxWidth)
                scale = maxWidth / sourceWidth;
            if (maxHeight > 0 && sourceHeight * scale > maxHeight)
                scale = maxHeight / sourceHeight;
            if (scale > 1)
                scale = 1;

            return new VictoryGlyphLine
            {
                Scale = scale,
                SourceWidth = sourceWidth,
                SourceHeight = sourceHeight,
                Width = sourceWidth * scale,
                Height = sourceHeight * scale,
                Placements = placements,
                AllFallback = !anySprite,
                MixedFallback = anySprite && anyFallback
            };
        }

        private static bool IsSprite(VictoryGlyphMetric metric) =>
            metric != null
            && !string.IsNullOrEmpty(metric.File)
            && metric.Width > 0
            && metric.Height > 0
            && metric.Advance > 0;

        private static int SpaceAdvance(IReadOnlyDictionary<char, VictoryGlyphMetric> metrics, int sharedBaseline)
        {
            if (metrics != null
                && metrics.TryGetValue(' ', out VictoryGlyphMetric space)
                && space != null
                && space.Advance > 0)
                return space.Advance;
            return sharedBaseline > 0 ? Math.Max(1, sharedBaseline / 3) : 40;
        }

        private static int FallbackAdvance(int sharedBaseline) =>
            sharedBaseline > 0 ? Math.Max(1, sharedBaseline / 2) : 40;

        private static string FormatGroupedUnsigned(ulong value)
        {
            if (value == 0)
                return "0";

            char[] reverse = new char[32];
            int n = 0;
            int digits = 0;
            while (value > 0)
            {
                if (digits == 3)
                {
                    reverse[n++] = ',';
                    digits = 0;
                }
                reverse[n++] = (char)('0' + (value % 10));
                value /= 10;
                digits++;
            }

            var chars = new char[n];
            for (int i = 0; i < n; i++)
                chars[i] = reverse[n - 1 - i];
            return new string(chars);
        }
    }

    public sealed class VictoryGlyphMetric
    {
        public string File { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int Advance { get; set; }
        public int OffsetY { get; set; }
        public int Baseline { get; set; }
    }

    public sealed class VictoryGlyphPlacement
    {
        public char Character { get; set; }
        public string File { get; set; }
        public bool Decorative { get; set; }
        public bool Fallback { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
    }

    public sealed class VictoryGlyphLine
    {
        public double Scale { get; set; }
        public double SourceWidth { get; set; }
        public double SourceHeight { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public bool AllFallback { get; set; }
        public bool MixedFallback { get; set; }
        public IReadOnlyList<VictoryGlyphPlacement> Placements { get; set; }
    }

    public struct VictoryPillSlice
    {
        public int SourceHeight { get; set; }
        public int LeftWidth { get; set; }
        public int RightWidth { get; set; }

        public bool IsReady => SourceHeight > 0 && LeftWidth > 0 && RightWidth > 0;
    }
}
