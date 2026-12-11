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
