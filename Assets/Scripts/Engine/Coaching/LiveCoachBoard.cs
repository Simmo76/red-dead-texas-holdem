using System.Collections.Generic;
using CinematicPoker.Engine.Poker;

namespace CinematicPoker.Engine.Coaching
{
    /// <summary>
    /// Board texture helpers for the live coach. Kept in the engine so the
    /// web advisor cannot invent a second set of poker rules in JS/Razor.
    /// </summary>
    public static class LiveCoachBoard
    {
        /// <summary>Map <see cref="Rank"/> (2–14) onto a dense 0–12 index.</summary>
        private static int RankIndex(Rank rank) => (int)rank - 2;

        /// <summary>Three or more of one suit on the board.</summary>
        public static bool IsFlushHeavy(IReadOnlyList<Card> board) =>
            MaxSuitCount(board) >= 3;

        /// <summary>
        /// Highest single-suit count on the board (0 when empty). Used by
        /// beginner risk notes and roast lint so flush threats are named.
        /// </summary>
        public static int MaxSuitCount(IReadOnlyList<Card> board)
        {
            if (board == null || board.Count == 0) return 0;
            var suits = new int[4];
            int best = 0;
            foreach (Card card in board)
            {
                int n = ++suits[(int)card.Suit];
                if (n > best) best = n;
            }
            return best;
        }

        /// <summary>
        /// Suit with the most board cards (Clubs when tied/empty). Pair with
        /// <see cref="MaxSuitCount"/> when naming a flush threat.
        /// </summary>
        public static bool TryDominantSuit(IReadOnlyList<Card> board, out Suit suit, out int count)
        {
            suit = Suit.Clubs;
            count = 0;
            if (board == null || board.Count == 0) return false;
            var suits = new int[4];
            foreach (Card card in board)
                suits[(int)card.Suit]++;
            for (int s = 0; s < 4; s++)
            {
                if (suits[s] > count)
                {
                    count = suits[s];
                    suit = (Suit)s;
                }
            }
            return count > 0;
        }

        /// <summary>At least one paired rank on the board.</summary>
        public static bool IsPaired(IReadOnlyList<Card> board)
        {
            if (board == null || board.Count < 2) return false;
            var ranks = new int[13];
            foreach (Card card in board)
            {
                int r = RankIndex(card.Rank);
                ranks[r]++;
                if (ranks[r] >= 2) return true;
            }
            return false;
        }

        /// <summary>Rank of the first pair found on the board (highest if several).</summary>
        public static Rank BoardPairRank(IReadOnlyList<Card> board)
        {
            var counts = new int[15];
            Rank best = Rank.Two;
            bool any = false;
            if (board != null)
            {
                foreach (Card card in board)
                    counts[(int)card.Rank]++;
                for (int r = 14; r >= 2; r--)
                {
                    if (counts[r] < 2) continue;
                    best = (Rank)r;
                    any = true;
                    break;
                }
            }
            return any ? best : Rank.Two;
        }

        /// <summary>
        /// True when <paramref name="pairRank"/> is at least as high as every
        /// unpaired board card (shared top pair, not underpair threes under a King).
        /// </summary>
        public static bool BoardPairIsTop(IReadOnlyList<Card> board, Rank pairRank)
        {
            if (board == null) return false;
            var counts = new int[15];
            foreach (Card card in board)
                counts[(int)card.Rank]++;
            foreach (Card card in board)
            {
                if (counts[(int)card.Rank] != 1) continue;
                if (card.Rank > pairRank) return false;
            }
            return counts[(int)pairRank] >= 2;
        }

        /// <summary>
        /// Connected enough that straights are a live concern for one-pair
        /// value raises (four distinct ranks spanning a 4-gap window, or a
        /// three-straight already on board).
        /// </summary>
        public static bool IsConnected(IReadOnlyList<Card> board)
        {
            if (board == null || board.Count < 3) return false;
            var present = new bool[13];
            int distinct = 0;
            foreach (Card card in board)
            {
                int r = RankIndex(card.Rank);
                if (present[r]) continue;
                present[r] = true;
                distinct++;
            }
            if (distinct < 3) return false;

            // Wheel: A-2-3 counts as connected (Ace = index 12).
            if (present[12] && present[0] && present[1]) return true;

            int bestRun = 0;
            int run = 0;
            for (int r = 0; r < 13; r++)
            {
                if (present[r])
                {
                    run++;
                    if (run > bestRun) bestRun = run;
                }
                else run = 0;
            }
            if (bestRun >= 3) return true;

            // Four unique ranks inside a five-rank window (e.g. 2-5-7-J).
            for (int hi = 4; hi < 13; hi++)
            {
                int count = 0;
                for (int r = hi - 4; r <= hi; r++)
                    if (present[r]) count++;
                if (count >= 4) return true;
            }
            return false;
        }

        /// <summary>
        /// An opponent can already hold a made straight with at most two hole
        /// cards (board contributes ≥3 ranks of some five-card straight).
        /// Catches K-T-J-8-x where Q9 makes a straight even when
        /// <see cref="IsConnected"/> is false (no three-run / four-in-window).
        /// </summary>
        public static bool HasMadeStraightThreat(IReadOnlyList<Card> board)
        {
            if (board == null || board.Count < 3) return false;
            var present = new bool[13];
            foreach (Card card in board)
                present[RankIndex(card.Rank)] = true;

            // Non-wheel straights: five consecutive ranks A-high down to 5-high.
            for (int high = 12; high >= 4; high--)
            {
                int onBoard = 0;
                for (int r = high - 4; r <= high; r++)
                    if (present[r]) onBoard++;
                // ≥3 on board ⇒ ≤2 missing ⇒ two hole cards can complete it.
                if (onBoard >= 3) return true;
            }

            // Wheel A-2-3-4-5 (Ace = index 12).
            int wheel = 0;
            if (present[12]) wheel++;
            for (int r = 0; r <= 3; r++)
                if (present[r]) wheel++;
            return wheel >= 3;
        }

        /// <summary>
        /// Straight is a live one-pair beater: already makeable, or the board
        /// is connected enough that draws can get there on later streets.
        /// </summary>
        public static bool HasStraightThreat(IReadOnlyList<Card> board)
        {
            if (HasMadeStraightThreat(board)) return true;
            int n = board?.Count ?? 0;
            return n > 0 && n < 5 && IsConnected(board);
        }

        public static bool IsWet(IReadOnlyList<Card> board) =>
            IsFlushHeavy(board) || IsConnected(board);

        /// <summary>
        /// Open-ended straight draw: four consecutive ranks (2–A, not the
        /// wheel) using at least one hole card, and not already a made
        /// straight. Eight-out draws must not be taught as "air."
        /// </summary>
        public static bool HasOpenEndedStraightDraw(IReadOnlyList<Card> hole, IReadOnlyList<Card> board) =>
            TryOpenEndedCompletingRanks(hole, board, out _, out _);

        /// <summary>
        /// When <see cref="HasOpenEndedStraightDraw"/>, the two ranks that
        /// complete the straight (e.g. Seven and Queen for T-9 on J-8-x).
        /// </summary>
        public static bool TryOpenEndedCompletingRanks(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            out Rank lowOut,
            out Rank highOut)
        {
            lowOut = Rank.Two;
            highOut = Rank.Two;
            if (hole == null || hole.Count < 1 || board == null || board.Count < 3)
                return false;
            if (board.Count >= 5) return false;
            if (HandEvaluator.Evaluate(hole, board).Category >= HandCategory.Straight)
                return false;

            var present = new bool[13];
            var fromHole = new bool[13];
            foreach (Card card in hole)
            {
                int r = RankIndex(card.Rank);
                present[r] = true;
                fromHole[r] = true;
            }
            foreach (Card card in board)
                present[RankIndex(card.Rank)] = true;

            // 2-3-4-5 through J-Q-K-A. A-2-3-4 is a wheel gutshot, not OESD.
            for (int lo = 0; lo <= 9; lo++)
            {
                bool all = true;
                bool usesHole = false;
                for (int k = 0; k < 4; k++)
                {
                    int r = lo + k;
                    if (!present[r])
                    {
                        all = false;
                        break;
                    }
                    if (fromHole[r]) usesHole = true;
                }
                if (!all || !usesHole) continue;

                // Completing ranks at each end of the four-run.
                // 8-9-T-J (lo=6): Seven + Queen. 2-3-4-5: Ace + Six.
                // J-Q-K-A (lo=9): only Ten (both outs equal — still a draw).
                if (lo == 0)
                {
                    lowOut = Rank.Ace;
                    highOut = Rank.Six;
                }
                else if (lo + 4 > 12)
                {
                    lowOut = (Rank)(lo - 1 + 2);
                    highOut = lowOut;
                }
                else
                {
                    lowOut = (Rank)(lo - 1 + 2);
                    highOut = (Rank)(lo + 4 + 2);
                }
                return true;
            }
            return false;
        }

        /// <summary>
        /// Inside straight (gutshot): exactly one rank short of a five-card
        /// straight, using a hole card. A♥K♦ on Q♥T♣9♥ needs a Jack.
        /// </summary>
        public static bool HasGutshotStraightDraw(IReadOnlyList<Card> hole, IReadOnlyList<Card> board) =>
            TryGutshotCompletingRank(hole, board, out _);

        /// <summary>
        /// When <see cref="HasGutshotStraightDraw"/>, the rank that fills the
        /// inside straight (e.g. Jack for A-K on Q-T-9).
        /// </summary>
        public static bool TryGutshotCompletingRank(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            out Rank completingRank)
        {
            completingRank = Rank.Two;
            if (hole == null || hole.Count < 1 || board == null || board.Count < 3)
                return false;
            if (board.Count >= 5) return false;
            if (HandEvaluator.Evaluate(hole, board).Category >= HandCategory.Straight)
                return false;
            // Prefer teaching the open-ender when both apply.
            if (HasOpenEndedStraightDraw(hole, board)) return false;

            var present = new bool[13];
            var fromHole = new bool[13];
            foreach (Card card in hole)
            {
                int r = RankIndex(card.Rank);
                present[r] = true;
                fromHole[r] = true;
            }
            foreach (Card card in board)
                present[RankIndex(card.Rank)] = true;

            // Five-rank windows: A-2-3-4-5 (wheel) then 2-3-4-5-6 … T-J-Q-K-A.
            for (int w = 0; w < 10; w++)
            {
                int[] window = w == 0
                    ? new[] { 12, 0, 1, 2, 3 } // A,2,3,4,5
                    : new[] { w - 1, w, w + 1, w + 2, w + 3 }; // 2..A high

                int missing = -1;
                int have = 0;
                bool usesHole = false;
                for (int i = 0; i < 5; i++)
                {
                    int r = window[i];
                    if (present[r])
                    {
                        have++;
                        if (fromHole[r]) usesHole = true;
                    }
                    else if (missing < 0) missing = r;
                    else
                    {
                        missing = -2; // more than one gap
                        break;
                    }
                }

                if (have != 4 || missing < 0 || !usesHole) continue;

                // Double-ended (OESD-shaped) windows are handled above.
                bool missingIsEnd = missing == window[0] || missing == window[4];
                if (missingIsEnd) continue;

                completingRank = (Rank)(missing + 2);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Highest hole-card rank that is not part of a board pair (the
        /// kicker when playing the board's pair).
        /// </summary>
        public static Rank HighestUnpairedHoleRank(IReadOnlyList<Card> hole, IReadOnlyList<Card> board)
        {
            var boardCounts = new int[13];
            if (board != null)
            {
                foreach (Card card in board)
                    boardCounts[RankIndex(card.Rank)]++;
            }

            Rank best = Rank.Two;
            bool any = false;
            if (hole != null)
            {
                foreach (Card card in hole)
                {
                    if (boardCounts[RankIndex(card.Rank)] >= 2)
                        continue;
                    if (!any || card.Rank > best)
                    {
                        best = card.Rank;
                        any = true;
                    }
                }
            }
            return any ? best : Rank.Two;
        }

        /// <summary>
        /// Hero has four+ cards to one suit including at least one hole card
        /// (a live flush draw). Completed board flushes are not "draws".
        /// </summary>
        public static bool HasFlushDraw(IReadOnlyList<Card> hole, IReadOnlyList<Card> board) =>
            TryFlushDrawSuit(hole, board, out _);

        /// <summary>
        /// When <see cref="HasFlushDraw"/>, the suit of the four-flush
        /// (e.g. hearts for A♥ on Q♥9♥5♥).
        /// </summary>
        public static bool TryFlushDrawSuit(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            out Suit suit)
        {
            suit = Suit.Clubs;
            if (hole == null || hole.Count < 1 || board == null || board.Count < 3)
                return false;
            if (board.Count >= 5) return false;

            var suits = new int[4];
            var holeSuits = new bool[4];
            foreach (Card card in hole)
            {
                int s = (int)card.Suit;
                suits[s]++;
                holeSuits[s] = true;
            }
            foreach (Card card in board)
                suits[(int)card.Suit]++;

            for (int s = 0; s < 4; s++)
            {
                if (holeSuits[s] && suits[s] >= 4 && suits[s] < 5)
                {
                    suit = (Suit)s;
                    return true;
                }
            }
            return false;
        }
    }
}
