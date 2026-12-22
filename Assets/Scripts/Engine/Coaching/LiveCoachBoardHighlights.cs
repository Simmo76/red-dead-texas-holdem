using System;
using System.Collections.Generic;
using CinematicPoker.Engine.Poker;

namespace CinematicPoker.Engine.Coaching
{
    /// <summary>
    /// Cards that belong to the holding the live coach just named.
    /// Kickers and unrelated board cards stay plain, so "two pair, aces and
    /// tens" rings those four cards and leaves a queen-deuce alone.
    /// </summary>
    public static class LiveCoachBoardHighlights
    {
        public static void Fill(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            string youHave,
            List<string> holeCodes,
            List<string> boardCodes)
        {
            holeCodes.Clear();
            boardCodes.Clear();
            if (hole == null || hole.Count != 2) return;

            // Preflop the lesson is about the two cards in hand.
            if (board == null || board.Count < 3)
            {
                Add(holeCodes, hole[0]);
                Add(holeCodes, hole[1]);
                return;
            }

            var associated = new List<Card>();
            HandValue value = HandEvaluator.Evaluate(hole, board);
            Rank[] breaks = BestFiveCards.TieBreaks(value);
            bool boardOnlyPair = value.Category == HandCategory.Pair
                && hole[0].Rank != breaks[0]
                && hole[1].Rank != breaks[0]
                && LiveCoachBoard.IsPaired(board);

            // A pair that lives only on the board is not the player's hand.
            // The lesson names the hole kicker, so those board cards stay plain.
            if (boardOnlyPair)
                AddHoleRank(associated, hole, NamedKicker(hole, board));
            else
                AddMadeHand(associated, hole, board, value, breaks);

            AddNamedDraws(associated, hole, board, youHave);

            foreach (Card card in associated)
            {
                if (Contains(hole, card)) Add(holeCodes, card);
                else if (Contains(board, card)) Add(boardCodes, card);
            }
        }

        public static List<string> Codes(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            string youHave)
        {
            var holeCodes = new List<string>();
            var boardCodes = new List<string>();
            Fill(hole, board, youHave, holeCodes, boardCodes);
            return boardCodes;
        }

        public static List<string> HoleCodes(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            string youHave)
        {
            var holeCodes = new List<string>();
            var boardCodes = new List<string>();
            Fill(hole, board, youHave, holeCodes, boardCodes);
            return holeCodes;
        }

        private static void AddMadeHand(
            List<Card> cards,
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            HandValue value,
            Rank[] breaks)
        {
            switch (value.Category)
            {
                case HandCategory.HighCard:
                    cards.Add(hole[0]);
                    cards.Add(hole[1]);
                    break;
                case HandCategory.Pair:
                case HandCategory.ThreeOfAKind:
                case HandCategory.FourOfAKind:
                    AddRankCards(cards, hole, board, breaks[0]);
                    break;
                case HandCategory.TwoPair:
                case HandCategory.FullHouse:
                    AddRankCards(cards, hole, board, breaks[0]);
                    AddRankCards(cards, hole, board, breaks[1]);
                    break;
                case HandCategory.Straight:
                case HandCategory.Flush:
                case HandCategory.StraightFlush:
                case HandCategory.RoyalFlush:
                    AddBestFive(cards, hole, board);
                    break;
            }
        }

        private static void AddNamedDraws(
            List<Card> cards,
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            string youHave)
        {
            if (board.Count >= 5 || string.IsNullOrEmpty(youHave)) return;
            string lower = youHave.ToLowerInvariant();
            if (lower.IndexOf("flush draw", StringComparison.Ordinal) >= 0
                && LiveCoachBoard.TryFlushDrawSuit(hole, board, out Suit suit))
            {
                foreach (Card card in hole)
                {
                    if (card.Suit == suit)
                        AddCard(cards, card);
                }
                foreach (Card card in board)
                {
                    if (card.Suit == suit)
                        AddCard(cards, card);
                }
            }

            if (lower.IndexOf("straight draw", StringComparison.Ordinal) >= 0)
                AddStraightDraw(cards, hole, board);
        }

        // Four ranks toward a straight, using at least one hole card.
        // Five-rank windows catch both open-enders and inside draws.
        private static void AddStraightDraw(
            List<Card> cards,
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board)
        {
            if (HandEvaluator.Evaluate(hole, board).Category >= HandCategory.Straight)
                return;

            var present = new bool[15];
            var fromHole = new bool[15];
            foreach (Card card in hole)
            {
                present[(int)card.Rank] = true;
                fromHole[(int)card.Rank] = true;
            }
            foreach (Card card in board)
                present[(int)card.Rank] = true;

            var use = new bool[15];
            MarkStraightWindow(present, fromHole, use, new[] { 14, 2, 3, 4, 5 });
            for (int low = 2; low <= 10; low++)
            {
                MarkStraightWindow(
                    present,
                    fromHole,
                    use,
                    new[] { low, low + 1, low + 2, low + 3, low + 4 });
            }

            foreach (Card card in hole)
            {
                if (use[(int)card.Rank])
                    AddCard(cards, card);
            }
            foreach (Card card in board)
            {
                if (use[(int)card.Rank])
                    AddCard(cards, card);
            }
        }

        private static void MarkStraightWindow(
            bool[] present,
            bool[] fromHole,
            bool[] use,
            int[] ranks)
        {
            int have = 0;
            bool hole = false;
            for (int i = 0; i < ranks.Length; i++)
            {
                int rank = ranks[i];
                if (!present[rank]) continue;
                have++;
                if (fromHole[rank]) hole = true;
            }
            if (have != 4 || !hole) return;
            for (int i = 0; i < ranks.Length; i++)
            {
                if (present[ranks[i]])
                    use[ranks[i]] = true;
            }
        }

        private static void AddBestFive(
            List<Card> cards,
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board)
        {
            var all = new List<Card>(hole.Count + board.Count);
            all.AddRange(hole);
            all.AddRange(board);
            foreach (Card card in BestFiveCards.Select(all))
                AddCard(cards, card);
        }

        private static void AddRankCards(
            List<Card> cards,
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            Rank rank)
        {
            foreach (Card card in hole)
            {
                if (card.Rank == rank)
                    AddCard(cards, card);
            }
            foreach (Card card in board)
            {
                if (card.Rank == rank)
                    AddCard(cards, card);
            }
        }

        private static void AddHoleRank(List<Card> cards, IReadOnlyList<Card> hole, Rank rank)
        {
            foreach (Card card in hole)
            {
                if (card.Rank == rank)
                    AddCard(cards, card);
            }
        }

        private static Rank NamedKicker(IReadOnlyList<Card> hole, IReadOnlyList<Card> board)
        {
            return LiveCoachBoard.HighestUnpairedHoleRank(hole, board);
        }

        private static void AddCard(List<Card> cards, Card card)
        {
            if (!Contains(cards, card))
                cards.Add(card);
        }

        private static void Add(List<string> codes, Card card)
        {
            string code = BestFiveCards.Code(card);
            for (int i = 0; i < codes.Count; i++)
            {
                if (string.Equals(codes[i], code, StringComparison.OrdinalIgnoreCase))
                    return;
            }
            codes.Add(code);
        }

        private static bool Contains(IReadOnlyList<Card> cards, Card card)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i].Equals(card))
                    return true;
            }
            return false;
        }
    }
}
