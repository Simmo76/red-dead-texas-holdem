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
        public static bool IsFlushHeavy(IReadOnlyList<Card> board)
        {
            if (board == null || board.Count < 3) return false;
            var suits = new int[4];
            foreach (Card card in board)
                suits[(int)card.Suit]++;
            for (int i = 0; i < 4; i++)
                if (suits[i] >= 3) return true;
            return false;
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

        public static bool IsWet(IReadOnlyList<Card> board) =>
            IsFlushHeavy(board) || IsConnected(board);

        /// <summary>
        /// Open-ended straight draw: four consecutive ranks (2–A, not the
        /// wheel) using at least one hole card, and not already a made
        /// straight. Eight-out draws must not be taught as "air."
        /// </summary>
        public static bool HasOpenEndedStraightDraw(IReadOnlyList<Card> hole, IReadOnlyList<Card> board)
        {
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
                if (all && usesHole) return true;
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
        public static bool HasFlushDraw(IReadOnlyList<Card> hole, IReadOnlyList<Card> board)
        {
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
                if (holeSuits[s] && suits[s] >= 4 && suits[s] < 5)
                    return true;
            return false;
        }
    }
}
