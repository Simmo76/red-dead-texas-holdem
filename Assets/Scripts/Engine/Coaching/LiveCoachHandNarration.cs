using System;
using System.Collections.Generic;
using CinematicPoker.Engine.Poker;

namespace CinematicPoker.Engine.Coaching
{
    /// <summary>
    /// Learner-facing hand name + risk note for the live Poker Coach.
    /// Beginners often cannot name their own holding; every postflop lesson
    /// should say what they have and what still beats them.
    /// </summary>
    public readonly struct LiveCoachHandContext
    {
        /// <summary>"a pair of sixes — bottom pair", "two pair, aces and eights".</summary>
        public string YouHave { get; }
        /// <summary>Concrete beaters + chance language; empty when none needed.</summary>
        public string RiskNote { get; }
        public HandCategory Category { get; }
        public bool HasBoard { get; }

        public LiveCoachHandContext(string youHave, string riskNote, HandCategory category, bool hasBoard)
        {
            YouHave = youHave ?? string.Empty;
            RiskNote = riskNote ?? string.Empty;
            Category = category;
            HasBoard = hasBoard;
        }

        public bool HasName => HasBoard && !string.IsNullOrEmpty(YouHave);
    }

    public static class LiveCoachHandNarration
    {
        public static LiveCoachHandContext From(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            int winPercent,
            int opponents = 1)
        {
            int boardCards = board?.Count ?? 0;
            if (hole == null || hole.Count < 2 || boardCards < 3)
            {
                HandCategory pre = HandCategory.HighCard;
                if (hole != null && hole.Count >= 2 && hole[0].Rank == hole[1].Rank)
                    pre = HandCategory.Pair;
                return new LiveCoachHandContext(string.Empty, string.Empty, pre, false);
            }

            HandValue value = HandEvaluator.Evaluate(hole, board);
            string youHave = Describe(hole, board, value);
            string risk = RiskNote(hole, board, value, winPercent, Math.Max(1, opponents));
            return new LiveCoachHandContext(youHave, risk, value.Category, true);
        }

        public static string Describe(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            HandValue value)
        {
            Rank[] breaks = BestFiveCards.TieBreaks(value);
            switch (value.Category)
            {
                case HandCategory.HighCard:
                    return DescribeHighCard(hole, board, breaks);
                case HandCategory.Pair:
                    return DescribePair(hole, board, breaks[0]);
                case HandCategory.TwoPair:
                    return "two pair, "
                        + HandOutcomeExplainer.Plural(breaks[0])
                        + " and "
                        + HandOutcomeExplainer.Plural(breaks[1]);
                case HandCategory.ThreeOfAKind:
                    return DescribeTrips(hole, breaks[0]);
                case HandCategory.Straight:
                    return Article(HandOutcomeExplainer.Word(breaks[0]) == "ace"
                        ? "ace-high straight"
                        : breaks[0] == Rank.Five
                            ? "five-high straight"
                            : HandOutcomeExplainer.Word(breaks[0]) + "-high straight");
                case HandCategory.Flush:
                    return Article(HandOutcomeExplainer.Word(breaks[0]) + "-high flush");
                case HandCategory.FullHouse:
                    return "a full house, "
                        + HandOutcomeExplainer.Plural(breaks[0])
                        + " full of "
                        + HandOutcomeExplainer.Plural(breaks[1]);
                case HandCategory.FourOfAKind:
                    return "four " + HandOutcomeExplainer.Plural(breaks[0]);
                case HandCategory.StraightFlush:
                    return Article(
                        breaks[0] == Rank.Five
                            ? "five-high straight flush"
                            : HandOutcomeExplainer.Word(breaks[0]) + "-high straight flush");
                case HandCategory.RoyalFlush:
                    return "a royal flush";
                default:
                    return Article(HandOutcomeExplainer.ShortCategory(value.Category));
            }
        }

        public static string RiskNote(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            HandValue value,
            int winPercent,
            int opponents)
        {
            int losePercent = Math.Max(0, 100 - Math.Clamp(winPercent, 0, 100));
            if (losePercent <= 0 && value.Category >= HandCategory.StraightFlush)
                return string.Empty;

            switch (value.Category)
            {
                case HandCategory.Flush:
                    return FlushRisk(hole, board, value, losePercent);
                case HandCategory.Straight:
                    return StraightRisk(hole, board, value, losePercent);
                case HandCategory.Pair:
                    return OnePairRisk(hole, board, BestFiveCards.TieBreaks(value)[0], losePercent, opponents);
                case HandCategory.TwoPair:
                    return TwoPairRisk(hole, board, losePercent, opponents);
                case HandCategory.ThreeOfAKind:
                    return TripsRisk(hole, board, losePercent);
                case HandCategory.FullHouse:
                    return losePercent >= 5
                        ? "A better full house or four of a kind still beats you — that is part of the roughly "
                            + losePercent + "% of the time you lose from here."
                        : string.Empty;
                case HandCategory.HighCard:
                    return HighCardRisk(hole, board, losePercent);
                default:
                    return losePercent >= 15
                        ? "You still lose about " + losePercent
                            + "% of the time to better hands."
                        : string.Empty;
            }
        }

        private static string DescribeHighCard(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            Rank[] breaks)
        {
            string highs;
            if (hole != null && hole.Count >= 2)
            {
                Rank a = hole[0].Rank;
                Rank b = hole[1].Rank;
                if (a < b) { Rank t = a; a = b; b = t; }
                highs = HandOutcomeExplainer.Word(a) + "-" + HandOutcomeExplainer.Word(b) + " high";
            }
            else
            {
                highs = "high card only (" + HandOutcomeExplainer.Word(breaks[0]) + " high)";
            }

            bool flush = LiveCoachBoard.TryFlushDrawSuit(hole, board, out Suit flushSuit);
            bool oesd = LiveCoachBoard.TryOpenEndedCompletingRanks(
                hole, board, out Rank oesdLow, out Rank oesdHigh);
            bool gutshot = LiveCoachBoard.TryGutshotCompletingRank(hole, board, out Rank need);
            if (flush && oesd)
            {
                return highs
                    + " with a "
                    + SuitWord(flushSuit)
                    + " flush draw and an open-ended straight draw ("
                    + StraightOutPhrase(oesdLow, oesdHigh)
                    + ")";
            }
            if (flush && gutshot)
            {
                return highs
                    + " with a "
                    + SuitWord(flushSuit)
                    + " flush draw and an inside straight draw (a "
                    + Title(HandOutcomeExplainer.Word(need))
                    + " completes the straight)";
            }
            if (oesd)
            {
                return highs
                    + " with an open-ended straight draw ("
                    + StraightOutPhrase(oesdLow, oesdHigh)
                    + ")";
            }
            if (flush)
            {
                return highs + " with a " + SuitWord(flushSuit) + " flush draw";
            }
            if (gutshot)
            {
                return highs
                    + " with an inside straight draw (a "
                    + Title(HandOutcomeExplainer.Word(need))
                    + " completes it)";
            }

            return "high card only (" + HandOutcomeExplainer.Word(breaks[0]) + " high)";
        }

        private static string HighCardRisk(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            int losePercent)
        {
            // Hand #5356: K♦J♠ on Q♣4♣9♣5♥A♣. The gutshot note on earlier
            // streets, and the ace-high river note, never named the club
            // flush. Append the live board threat on every high-card path.
            string note = HighCardRiskCore(hole, board, losePercent);
            string texture = BoardTextureRiskSentence(board);
            if (string.IsNullOrEmpty(texture))
                return note;
            if (string.IsNullOrEmpty(note))
            {
                string alone = texture.TrimStart();
                const string watchAlso = "Watch also for ";
                if (alone.StartsWith(watchAlso, StringComparison.Ordinal))
                    alone = "Opponents can still have "
                        + alone.Substring(watchAlso.Length);
                return alone;
            }
            return note + texture;
        }

        private static string HighCardRiskCore(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            int losePercent)
        {
            int boardCards = board?.Count ?? 0;
            string cardsLeft = boardCards >= 4
                ? "One card is still to come."
                : "Two cards are still to come (turn and river), so you get two chances.";

            bool flush = LiveCoachBoard.TryFlushDrawSuit(hole, board, out Suit flushSuit);
            bool oesd = LiveCoachBoard.TryOpenEndedCompletingRanks(
                hole, board, out Rank oesdLow, out Rank oesdHigh);
            bool gutshot = LiveCoachBoard.TryGutshotCompletingRank(hole, board, out Rank need);
            if (flush && oesd)
            {
                return "You are one "
                    + SuitWord(flushSuit)
                    + " away from a flush"
                    + (HoleHasAceOf(hole, flushSuit) ? " (nut flush with your Ace)" : "")
                    + ", and "
                    + OpenEndedRiskClause(oesdLow, oesdHigh)
                    + " "
                    + cardsLeft
                    + " Those draws are why the call can be priced even without a pair yet.";
            }
            if (flush && gutshot)
            {
                return "You are one "
                    + SuitWord(flushSuit)
                    + " away from a flush"
                    + (HoleHasAceOf(hole, flushSuit) ? " (the nut flush with your Ace)" : "")
                    + ", and an inside straight needs a "
                    + Title(HandOutcomeExplainer.Word(need))
                    + ". "
                    + cardsLeft
                    + " Those draws are why the call can be priced even without a pair yet.";
            }
            if (oesd)
            {
                return "There is a possible straight — "
                    + OpenEndedRiskClause(oesdLow, oesdHigh)
                    + " "
                    + cardsLeft
                    + " That possible straight is why calling can be priced even without a pair yet.";
            }
            if (flush)
            {
                return "You are one "
                    + SuitWord(flushSuit)
                    + " away from a flush"
                    + (HoleHasAceOf(hole, flushSuit) ? " (nut flush with your Ace)" : "")
                    + ". "
                    + cardsLeft
                    + " That flush draw is the main reason to continue.";
            }
            if (gutshot)
            {
                return "An inside straight needs a "
                    + Title(HandOutcomeExplainer.Word(need))
                    + " — only four of those left in the deck. "
                    + cardsLeft
                    + " That is a real draw to name, but it is still only four outs and no pair yet.";
            }

            return losePercent >= 20
                ? "Without a pair you are usually behind — you lose about "
                    + losePercent + "% of the time from here."
                : string.Empty;
        }

        private static string StraightOutPhrase(Rank low, Rank high)
        {
            if (low == high)
                return "a " + Title(HandOutcomeExplainer.Word(low)) + " completes the straight";
            return "a "
                + Title(HandOutcomeExplainer.Word(low))
                + " or a "
                + Title(HandOutcomeExplainer.Word(high))
                + " completes the straight";
        }

        private static string OpenEndedRiskClause(Rank low, Rank high)
        {
            if (low == high)
            {
                return "an open-ended straight needs a "
                    + Title(HandOutcomeExplainer.Word(low))
                    + ".";
            }
            return "an open-ended straight needs a "
                + Title(HandOutcomeExplainer.Word(low))
                + " or a "
                + Title(HandOutcomeExplainer.Word(high))
                + " (about eight outs).";
        }

        private static bool HoleHasAceOf(IReadOnlyList<Card> hole, Suit suit)
        {
            if (hole == null) return false;
            foreach (Card card in hole)
                if (card.Rank == Rank.Ace && card.Suit == suit) return true;
            return false;
        }

        private static string SuitWord(Suit suit) => suit switch
        {
            Suit.Hearts => "heart",
            Suit.Diamonds => "diamond",
            Suit.Clubs => "club",
            Suit.Spades => "spade",
            _ => "suit"
        };

        private static string DescribePair(IReadOnlyList<Card> hole, IReadOnlyList<Card> board, Rank pairRank)
        {
            string baseName = "a pair of " + HandOutcomeExplainer.Plural(pairRank);
            bool pocket = hole[0].Rank == hole[1].Rank && hole[0].Rank == pairRank;
            string described;
            if (pocket)
            {
                Rank boardHigh = HighestBoardRank(board);
                if (pairRank > boardHigh) described = baseName + " — an overpair";
                // JJ on K-Q-6: name the overcards, not vague "mid pocket pair".
                else
                {
                    var overs = OvercardRanks(pairRank, board);
                    if (overs.Count >= 2)
                        described = baseName + " — under overcards";
                    else if (overs.Count == 1)
                        described = baseName + " — under the "
                            + Title(HandOutcomeExplainer.Word(overs[0]));
                    else if (pairRank < LowestUnpairedBoardRank(board))
                        described = baseName + " — an underpair";
                    else
                        described = baseName + " — a mid pocket pair";
                }
            }
            else
            {
                bool holeHitsPair = hole[0].Rank == pairRank || hole[1].Rank == pairRank;
                if (!holeHitsPair && LiveCoachBoard.IsPaired(board))
                {
                    Rank kicker = LiveCoachBoard.HighestUnpairedHoleRank(hole, board);
                    described = "only the board's pair of "
                        + HandOutcomeExplainer.Plural(pairRank)
                        + " with "
                        + Article(HandOutcomeExplainer.Word(kicker) + " kicker")
                        + " — not a pair from your hole cards";
                }
                else
                {
                    string relative = PairRelativeToBoard(pairRank, board);
                    described = string.IsNullOrEmpty(relative)
                        ? baseName
                        : baseName + " — " + relative;
                }
            }

            // A♣3♣ on 6♣8♣6♠: board pair + club flush draw — name the draw
            // in YouHave so the lead says what can still improve.
            return AppendHeroFlushDrawHolding(described, hole, board);
        }

        /// <summary>
        /// Appends " with a club flush draw" when hero has a live four-flush.
        /// </summary>
        private static string AppendHeroFlushDrawHolding(
            string described,
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board)
        {
            if (string.IsNullOrEmpty(described)) return described;
            if (!LiveCoachBoard.TryFlushDrawSuit(hole, board, out Suit flushSuit))
                return described;
            return described + " with a " + SuitWord(flushSuit) + " flush draw";
        }

        /// <summary>
        /// One-pair risk add-on: hero's own flush draw (and nut Ace note),
        /// distinct from board-texture "Watch also for a possible club flush".
        /// </summary>
        private static string HeroFlushDrawRiskSuffix(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board)
        {
            if (!LiveCoachBoard.TryFlushDrawSuit(hole, board, out Suit flushSuit))
                return string.Empty;

            int boardCards = board?.Count ?? 0;
            string cardsLeft = boardCards >= 4
                ? "One card is still to come."
                : "Two cards are still to come (turn and river), so you get two chances.";
            return " You are also one "
                + SuitWord(flushSuit)
                + " away from a flush"
                + (HoleHasAceOf(hole, flushSuit) ? " (ace-high — the nut flush with your Ace)" : "")
                + ". "
                + cardsLeft;
        }

        private static string DescribeTrips(IReadOnlyList<Card> hole, Rank tripRank)
        {
            bool set = hole[0].Rank == hole[1].Rank && hole[0].Rank == tripRank;
            return set
                ? "a set of " + HandOutcomeExplainer.Plural(tripRank)
                : "three " + HandOutcomeExplainer.Plural(tripRank);
        }

        private static string PairRelativeToBoard(Rank pairRank, IReadOnlyList<Card> board)
        {
            var unpaired = new List<Rank>();
            var counts = new int[15];
            foreach (Card card in board)
                counts[(int)card.Rank]++;
            foreach (Card card in board)
            {
                if (counts[(int)card.Rank] != 1) continue;
                if (!unpaired.Contains(card.Rank))
                    unpaired.Add(card.Rank);
            }
            unpaired.Sort((a, b) => b.CompareTo(a));
            if (unpaired.Count == 0) return "on a paired board";

            int idx = unpaired.IndexOf(pairRank);
            if (idx < 0) return string.Empty;
            int higher = 0;
            foreach (Rank r in unpaired)
                if (r > pairRank) higher++;
            // A-K-Q-9-x with a nine: learners hear "mid pair" as safe — call
            // out the overcards instead (river $244 nines roast).
            if (higher >= 3) return "bottom pair under overcards";
            if (higher == 2) return "low pair under overcards";
            // JQ on A-J-3: one overcard → "second pair", not vague "mid".
            if (higher == 1) return "second pair";
            // Learners: "highest pair out there" reads clearer than "top pair".
            if (idx == 0) return "the highest pair out there";
            if (idx == unpaired.Count - 1) return unpaired.Count >= 3 ? "bottom pair" : "low pair";
            return "a mid pair";
        }

        private static string OnePairRisk(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            Rank pairRank,
            int losePercent,
            int opponents)
        {
            var overcards = OvercardRanks(pairRank, board);
            int threatPct = ApproxHigherPairOrBetterPercent(hole, board, pairRank, opponents);
            string relative = PairRelativeToBoard(pairRank, board);
            bool pocket = hole[0].Rank == hole[1].Rank && hole[0].Rank == pairRank;
            bool weakPair = relative.IndexOf("bottom", StringComparison.Ordinal) >= 0
                || relative.IndexOf("low", StringComparison.Ordinal) >= 0
                || relative.IndexOf("mid", StringComparison.Ordinal) >= 0
                // Pocket JJ under K/Q: PairRelativeToBoard is empty — still weak.
                || (pocket && overcards.Count > 0);

            string note;
            if (overcards.Count > 0)
            {
                // J♥Q♦ on 3♣J♠A♥ value-bet: name the Ace and the tight
                // "Ace or pocket QQ+" chance — not a vague "or better".
                if (overcards.Count == 1 && !weakPair)
                {
                    string overName = Title(HandOutcomeExplainer.Word(overcards[0]));
                    int aceOrOverpairPct = ApproxOvercardOrOverpairPercent(
                        hole, board, pairRank, overcards, opponents);
                    string overArticle = "aeiou".IndexOf(
                        char.ToLowerInvariant(overName[0])) >= 0
                        ? "an "
                        : "a ";
                    // Hand #4165 flop 9♣4♣ on 5♣K♣9♥: still name the club
                    // flush threat — overcard copy used to skip board texture.
                    note = "There is a higher card out there, the "
                        + overName
                        + ", but only about "
                        + aceOrOverpairPct
                        + "% of random hands already have "
                        + overArticle
                        + overName
                        + " or a pocket pair higher than "
                        + HandOutcomeExplainer.Plural(pairRank)
                        + "."
                        + BoardTextureRiskSentence(board);
                }
                else
                {
                    string cardList = JoinRanks(overcards);
                    string higherCards = overcards.Count == 1
                        ? "there is one higher card out there (" + cardList + ")"
                        : "there are " + overcards.Count
                            + " higher cards out there (" + cardList + ")";
                    string chance = threatPct > 0
                        ? "About " + threatPct
                            + "% of the time your opponent already has a higher pair (or better) using those cards"
                        : "Your opponent can already have a higher pair (or better) using those cards";
                    // Hand #4130: bottom 6s under Q/T — name the crush class so a
                    // queens-full showdown does not make the call look blind.
                    // River: never invent "later streets" (hand #4194 roast).
                    int boardCards = board?.Count ?? 0;
                    string later;
                    if (LiveCoachBoard.IsPaired(board))
                    {
                        Rank boardPair = LiveCoachBoard.BoardPairRank(board);
                        int boatPct = ApproxHoleCardOfRankPercent(hole, board, boardPair, opponents);
                        later = "The board is paired ("
                            + HandOutcomeExplainer.Plural(boardPair)
                            + ") — about "
                            + boatPct
                            + "% of random hands have one of those for a full house that crushes this pair. ";
                    }
                    else if (boardCards >= 5)
                    {
                        later = "Those overcards can already be a higher pair, two pair, or better that crush this pair. ";
                    }
                    else
                    {
                        later = "Later streets can turn those overcards into a full house that crushes this pair. ";
                    }

                    string texture = BoardTextureRiskSentence(board);
                    string strength = weakPair
                        ? "With bottom/mid pair under overcards, that risk is why the call is never free. "
                        : "Even with the highest pair, those overcards can still make a better hand. ";
                    note = "But "
                        + higherCards
                        + ". "
                        + chance
                        + ". "
                        + later
                        + texture
                        + strength
                        + "Overall you lose about "
                        + Math.Max(losePercent, threatPct)
                        + "% of the time from here.";
                }
            }
            else if (LiveCoachBoard.IsPaired(board))
            {
                Rank boardPair = LiveCoachBoard.BoardPairRank(board);
                int setPct = ApproxHoleCardOfRankPercent(hole, board, boardPair, opponents);
                // Still name flush / straight texture (e.g. three hearts on a
                // paired board) — roast lint flags silent suit threats.
                note = "The board is paired. They could have three "
                    + HandOutcomeExplainer.Plural(boardPair)
                    + " (about "
                    + setPct
                    + "% of random hands) or a full house — you lose roughly "
                    + losePercent
                    + "% of the time."
                    + BoardTextureRiskSentence(board);
            }
            else
            {
                // Beginners: never leave top pair with a vague "better hands beat you".
                // Name how you improve on later streets and what they can hold/make.
                note = BeginnerOnePairOutlook(hole, board, pairRank, losePercent, pocket);
            }

            // Board-pair A♣3♣ on 6♣8♣6♠: "Watch also for a possible club flush"
            // is opponent texture — also name *your* ace-high club draw.
            return note + HeroFlushDrawRiskSuffix(hole, board);
        }

        /// <summary>
        /// Plain-English outlook for one pair with no overcards on board:
        /// what you can make next, and what opponents can have or complete.
        /// </summary>
        private static string BeginnerOnePairOutlook(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            Rank pairRank,
            int losePercent,
            bool pocket)
        {
            int boardCards = board?.Count ?? 0;
            var parts = new List<string>();

            if (boardCards > 0 && boardCards < 5)
            {
                string streets = boardCards >= 4
                    ? "On the river"
                    : "On the turn or river";
                if (pocket)
                {
                    parts.Add(
                        streets
                        + " you can improve to a set (three "
                        + HandOutcomeExplainer.Plural(pairRank)
                        + ") or a full house if the board pairs.");
                }
                else
                {
                    Rank kicker = HoleKicker(hole, pairRank);
                    parts.Add(
                        streets
                        + " you can improve to two pair (a "
                        + Title(HandOutcomeExplainer.Word(kicker))
                        + ") or three "
                        + HandOutcomeExplainer.Plural(pairRank)
                        + ".");
                }
            }

            var threats = new List<string>();
            if (!pocket && pairRank < Rank.Ace)
            {
                threats.Add(
                    "an overpair (pocket cards higher than "
                    + HandOutcomeExplainer.Plural(pairRank)
                    + ")");
            }
            threats.Add("a set (three of a kind using a board card)");
            AppendBoardTextureThreats(threats, board);

            parts.Add(
                "Opponents can still beat you with "
                + JoinEnglishList(threats)
                + ".");

            if (losePercent >= 8)
            {
                parts.Add(
                    "That is part of the roughly "
                    + losePercent
                    + "% of the time you lose from here.");
            }

            return string.Join(" ", parts);
        }

        /// <summary>
        /// Flush / straight beaters for one-pair risk notes. Street-aware:
        /// river never says "if another club comes" (hand #4165 / screenshot).
        /// </summary>
        private static void AppendBoardTextureThreats(
            List<string> threats,
            IReadOnlyList<Card> board)
        {
            if (threats == null || board == null) return;
            int boardCards = board.Count;
            if (LiveCoachBoard.HasStraightThreat(board))
            {
                threats.Add(
                    boardCards >= 5 && LiveCoachBoard.HasMadeStraightThreat(board)
                        ? "a straight"
                        : "a straight (or a straight draw that gets there)");
            }

            string flush = FlushThreatPhrase(board);
            if (!string.IsNullOrEmpty(flush))
                threats.Add(flush);
        }

        private static string BoardTextureRiskSentence(IReadOnlyList<Card> board)
        {
            var threats = new List<string>();
            AppendBoardTextureThreats(threats, board);
            if (threats.Count == 0) return string.Empty;
            return " Watch also for " + JoinEnglishList(threats) + ".";
        }

        /// <summary>
        /// Learner flush-threat phrase, or empty when a flush is impossible
        /// from here (e.g. only two of a suit on the river).
        /// </summary>
        private static string FlushThreatPhrase(IReadOnlyList<Card> board)
        {
            if (!TryBoardFlushThreatSuit(board, out Suit flushSuit, out int suitCount))
                return string.Empty;

            int boardCards = board?.Count ?? 0;
            string suitWord = SuitWord(flushSuit);
            string suitPlural = suitWord + "s";

            // Four+ of a suit: one hole card already makes a flush.
            if (suitCount >= 4)
            {
                return "a "
                    + suitWord
                    + " flush (anyone holding a "
                    + suitWord
                    + " already has one)";
            }

            // Three of a suit: two hole cards make a flush; one is a draw
            // before the river.
            if (suitCount >= 3)
            {
                if (boardCards >= 5)
                {
                    return "a "
                        + suitWord
                        + " flush (two "
                        + suitPlural
                        + " in their hand)";
                }

                // Hand #4204 flop 3♥6♥9♥: name the three hearts explicitly.
                return "three "
                    + suitPlural
                    + " out there (a flush if they hold two "
                    + suitPlural
                    + ", or a flush draw with one)";
            }

            // Two of a suit: need three more for a flush — impossible with
            // two hole cards once the board is complete.
            if (boardCards >= 5)
                return string.Empty;
            if (boardCards >= 4)
            {
                return "a "
                    + suitWord
                    + " flush if the river is another "
                    + suitWord;
            }

            return "a possible "
                + suitWord
                + " flush if more "
                + suitPlural
                + " come";
        }

        private static Rank HoleKicker(IReadOnlyList<Card> hole, Rank pairRank)
        {
            if (hole == null || hole.Count < 2) return Rank.Two;
            if (hole[0].Rank == pairRank) return hole[1].Rank;
            if (hole[1].Rank == pairRank) return hole[0].Rank;
            return hole[0].Rank > hole[1].Rank ? hole[0].Rank : hole[1].Rank;
        }

        private static bool TryBoardFlushThreatSuit(
            IReadOnlyList<Card> board,
            out Suit suit,
            out int count)
        {
            if (!LiveCoachBoard.TryDominantSuit(board, out suit, out count))
                return false;
            // Two of a suit is only a live threat while cards remain; river
            // with two clubs cannot make a flush (needs three hole cards).
            int boardCards = board?.Count ?? 0;
            if (count >= 3) return true;
            if (count >= 2 && boardCards < 5) return true;
            return false;
        }

        private static string JoinEnglishList(IReadOnlyList<string> items)
        {
            if (items == null || items.Count == 0) return string.Empty;
            if (items.Count == 1) return items[0];
            if (items.Count == 2) return items[0] + " or " + items[1];
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < items.Count; i++)
            {
                if (i > 0) sb.Append(i == items.Count - 1 ? ", or " : ", ");
                sb.Append(items[i]);
            }
            return sb.ToString();
        }

        private static string TwoPairRisk(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            int losePercent,
            int opponents)
        {
            // Hand #4428 river QT on 4♣Q♠T♣9♣3♣: always name the four-club
            // flush — "sets and better two pair" alone left the suit threat silent.
            string texture = BoardTextureRiskSentence(board);

            // J♥Q♦ on A-A-J-6-3 calling $740: always name trips/boat on the
            // paired board — never leave "worth it" as the only story.
            if (LiveCoachBoard.IsPaired(board))
            {
                Rank boardPair = LiveCoachBoard.BoardPairRank(board);
                int tripPct = ApproxHoleCardOfRankPercent(hole, board, boardPair, opponents);
                string pairName = HandOutcomeExplainer.Plural(boardPair);
                string loseBit = losePercent >= 8
                    ? " That is a big part of the roughly " + losePercent
                        + "% of the time you lose."
                    : " Even when equity looks fat, that is the hand that stacks you.";
                return "The board is paired ("
                    + pairName
                    + "). Anyone with one of those already has three "
                    + pairName
                    + " — or a full house — that beats two pair (about "
                    + tripPct
                    + "% of random hands)."
                    + loseBit
                    + texture;
            }

            int boardCards = board?.Count ?? 0;
            if (boardCards > 0 && boardCards < 5)
            {
                string streets = boardCards >= 4 ? "On the river" : "On the turn or river";
                string improve = streets
                    + " you can improve to a full house if the board pairs or you hit trips.";
                string beats = losePercent >= 8
                    ? " Opponents can still have a set or a better two pair — about "
                        + losePercent
                        + "% of the time you lose from here."
                    : " Opponents can still have a set or a better two pair.";
                return improve + beats + texture;
            }

            if (losePercent >= 15)
            {
                return "Sets and better two-pair combinations still beat you — about "
                    + losePercent + "% of the time you lose from here."
                    + texture;
            }

            // Strong two pair on a wet board with a low lose% still needs the
            // flush / straight named (roast lint: unnamed-flush-threat).
            if (!string.IsNullOrEmpty(texture))
            {
                string trimmed = texture.TrimStart();
                return losePercent >= 8
                    ? trimmed
                        + " Overall you lose about "
                        + losePercent
                        + "% of the time from here."
                    : trimmed;
            }

            return string.Empty;
        }

        /// <summary>
        /// Trips beaters, plus the live board flush/straight threat.
        /// Hand #5348: set of queens on 6♥2♥T♥Q♣. Equity was high enough
        /// that the old lose% gate left the two-heart flush silent.
        /// </summary>
        private static string TripsRisk(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            int losePercent)
        {
            // Always name a live flush or straight. A set can be a big
            // favourite versus random cards and still lose when the
            // opponent holds two of the board's three suit cards.
            string texture = BoardTextureRiskSentence(board);
            string heroDraw = HeroFlushDrawRiskSuffix(hole, board);

            if (losePercent >= 8)
            {
                string core;
                if (LiveCoachBoard.IsPaired(board))
                {
                    core = "Full houses or quads can still beat trips — you lose about "
                        + losePercent + "% of the time.";
                }
                else if (LiveCoachBoard.IsFlushHeavy(board))
                {
                    core = "A flush can still beat trips — you lose about "
                        + losePercent + "% of the time.";
                }
                else
                {
                    core = "A higher set or full house can still beat you — about "
                        + losePercent + "% of the time you lose.";
                }
                return core + texture + heroDraw;
            }

            if (string.IsNullOrEmpty(texture) && string.IsNullOrEmpty(heroDraw))
                return string.Empty;

            // High equity used to stay silent. Lead with the threat itself
            // rather than "Watch also", which assumes an earlier warning.
            string note = string.Empty;
            if (!string.IsNullOrEmpty(texture))
            {
                note = texture.TrimStart();
                const string watchAlso = "Watch also for ";
                if (note.StartsWith(watchAlso, StringComparison.Ordinal))
                    note = "Opponents can still beat you with "
                        + note.Substring(watchAlso.Length);
            }
            if (!string.IsNullOrEmpty(heroDraw))
                note += heroDraw;
            return note.TrimStart();
        }

        private static string FlushRisk(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            HandValue value,
            int losePercent)
        {
            if (IsNutFlush(hole, board, value))
            {
                return losePercent >= 5
                    ? "You have the nut flush, but a full house or quads on a paired board can still beat you — about "
                        + losePercent + "% of the time."
                    : string.Empty;
            }

            int higherFlushPct = ApproxHigherFlushPercent(hole, board);
            if (higherFlushPct > 0)
            {
                return "This is not the nut flush — a higher flush still beats you (about "
                    + higherFlushPct
                    + "% of random hands). Overall you lose around "
                    + Math.Max(losePercent, higherFlushPct)
                    + "% of the time from here.";
            }

            // Hand #5270: A♦ on 4♦2♦K♠K♦9♦ is an ace-high flush. The ace is
            // in hero's hand, so no remaining hand makes a higher flush.
            // Do not blame the lose% on a flush that cannot exist.
            if (losePercent < 5)
                return string.Empty;

            if (StraightFlushBeats(hole, board, value))
            {
                return "A straight flush can still beat this flush — about "
                    + losePercent + "% of the time you lose from here.";
            }

            if (LiveCoachBoard.IsPaired(board))
            {
                return "No higher flush beats you, but a full house or four of a kind can — about "
                    + losePercent + "% of the time you lose from here.";
            }

            return string.Empty;
        }

        private static string StraightRisk(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            HandValue hero,
            int losePercent)
        {
            bool higherStraight = BetterStraightBeats(hole, board, hero);
            bool flushBeats = FlushBeatsStraight(hole, board, hero);

            if (LiveCoachBoard.IsFlushHeavy(board) && flushBeats)
            {
                return "A flush beats a straight on this suit-heavy board. You lose about "
                    + losePercent + "% of the time — often to that flush.";
            }

            if (losePercent < 15)
                return string.Empty;

            // Board Q-J-A-K-T plays the nut straight for everyone. The low
            // win% is a chop, not a higher straight or a flush.
            if (!higherStraight && !flushBeats)
            {
                return "This straight is often a chop. No better straight or flush beats you.";
            }

            if (higherStraight && flushBeats)
            {
                return "A higher straight or a flush can still beat you — about "
                    + losePercent + "% of the time you lose from here.";
            }

            if (higherStraight)
            {
                return "A higher straight can still beat you — about "
                    + losePercent + "% of the time you lose from here.";
            }

            return "A flush can still beat you — about "
                + losePercent + "% of the time you lose from here.";
        }

        /// <summary>
        /// True when some opponent straight is higher than hero's straight.
        /// </summary>
        public static bool BetterStraightBeats(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            HandValue hero)
        {
            return CountStraightThreats(hole, board, hero, straightsOnly: true) > 0;
        }

        private static bool FlushBeatsStraight(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            HandValue hero)
        {
            return CountStraightThreats(hole, board, hero, straightsOnly: false) > 0;
        }

        private static int CountStraightThreats(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            HandValue hero,
            bool straightsOnly)
        {
            if (hole == null || board == null) return 0;

            var dead = new bool[52];
            foreach (Card card in hole) dead[card.Index] = true;
            foreach (Card card in board) dead[card.Index] = true;

            int hits = 0;
            for (int a = 0; a < 52; a++)
            {
                if (dead[a]) continue;
                for (int b = a + 1; b < 52; b++)
                {
                    if (dead[b]) continue;
                    var oppHole = new[] { Card.FromIndex(a), Card.FromIndex(b) };
                    HandValue opp = HandEvaluator.Evaluate(oppHole, board);
                    if (opp.CompareTo(hero) <= 0) continue;
                    if (straightsOnly)
                    {
                        if (opp.Category == HandCategory.Straight) hits++;
                    }
                    else if (opp.Category >= HandCategory.Flush)
                    {
                        hits++;
                    }
                }
            }
            return hits;
        }

        /// <summary>
        /// True when no remaining two-card hand makes a flush, straight flush,
        /// or royal flush that beats hero. Hero's own cards are dead, so an
        /// ace-high flush is the nuts unless a straight flush is still possible.
        /// </summary>
        public static bool IsNutFlush(IReadOnlyList<Card> hole, IReadOnlyList<Card> board, HandValue hero)
        {
            if (hero.Category != HandCategory.Flush) return false;
            return !BetterFlushBeats(hole, board, hero);
        }

        /// <summary>
        /// True when some opponent holding beats hero with a flush or better
        /// suit hand (flush, straight flush, or royal flush).
        /// </summary>
        public static bool BetterFlushBeats(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            HandValue hero)
        {
            return CountBetterFlushHands(hole, board, hero, straightFlushOnly: false) > 0;
        }

        private static bool StraightFlushBeats(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            HandValue hero)
        {
            return CountBetterFlushHands(hole, board, hero, straightFlushOnly: true) > 0;
        }

        private static int CountBetterFlushHands(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            HandValue hero,
            bool straightFlushOnly)
        {
            if (hole == null || board == null) return 0;

            var dead = new bool[52];
            foreach (Card card in hole) dead[card.Index] = true;
            foreach (Card card in board) dead[card.Index] = true;

            int better = 0;
            for (int a = 0; a < 52; a++)
            {
                if (dead[a]) continue;
                for (int b = a + 1; b < 52; b++)
                {
                    if (dead[b]) continue;
                    var oppHole = new[] { Card.FromIndex(a), Card.FromIndex(b) };
                    HandValue opp = HandEvaluator.Evaluate(oppHole, board);
                    if (opp.CompareTo(hero) <= 0) continue;
                    if (straightFlushOnly)
                    {
                        if (opp.Category == HandCategory.StraightFlush
                            || opp.Category == HandCategory.RoyalFlush)
                            better++;
                    }
                    else if (opp.Category == HandCategory.Flush
                        || opp.Category == HandCategory.StraightFlush
                        || opp.Category == HandCategory.RoyalFlush)
                    {
                        better++;
                    }
                }
            }
            return better;
        }

        /// <summary>
        /// Share of random two-card hands that make a higher flush than hero
        /// on this board (same suit), as a whole percent.
        /// </summary>
        public static int ApproxHigherFlushPercent(IReadOnlyList<Card> hole, IReadOnlyList<Card> board)
        {
            HandValue hero = HandEvaluator.Evaluate(hole, board);
            if (hero.Category != HandCategory.Flush) return 0;
            if (!TryFlushSuit(hole, board, out Suit suit)) return 0;

            var dead = new bool[52];
            foreach (Card card in hole) dead[card.Index] = true;
            foreach (Card card in board) dead[card.Index] = true;

            int total = 0;
            int higher = 0;
            for (int a = 0; a < 52; a++)
            {
                if (dead[a]) continue;
                for (int b = a + 1; b < 52; b++)
                {
                    if (dead[b]) continue;
                    total++;
                    var oppHole = new[] { Card.FromIndex(a), Card.FromIndex(b) };
                    HandValue opp = HandEvaluator.Evaluate(oppHole, board);
                    if (opp.Category == HandCategory.Flush && opp.CompareTo(hero) > 0)
                        higher++;
                }
            }

            if (total == 0) return 0;
            return (int)Math.Round(100.0 * higher / total);
        }

        private static bool TryFlushSuit(IReadOnlyList<Card> hole, IReadOnlyList<Card> board, out Suit suit)
        {
            var counts = new int[4];
            foreach (Card card in hole) counts[(int)card.Suit]++;
            foreach (Card card in board) counts[(int)card.Suit]++;
            for (int s = 0; s < 4; s++)
            {
                if (counts[s] >= 5)
                {
                    suit = (Suit)s;
                    return true;
                }
            }
            suit = Suit.Clubs;
            return false;
        }

        /// <summary>
        /// Random hands that already have a pair higher than hero's pair rank
        /// (pocket overpair, or pairing an overcard on board), trips+, etc.
        /// </summary>
        public static int ApproxHigherPairOrBetterPercent(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            Rank pairRank,
            int opponents)
        {
            var dead = new bool[52];
            foreach (Card card in hole) dead[card.Index] = true;
            foreach (Card card in board) dead[card.Index] = true;

            int total = 0;
            int hits = 0;
            for (int a = 0; a < 52; a++)
            {
                if (dead[a]) continue;
                for (int b = a + 1; b < 52; b++)
                {
                    if (dead[b]) continue;
                    total++;
                    var oppHole = new[] { Card.FromIndex(a), Card.FromIndex(b) };
                    HandValue opp = HandEvaluator.Evaluate(oppHole, board);
                    if (opp.Category > HandCategory.Pair
                        || (opp.Category == HandCategory.Pair
                            && BestFiveCards.TieBreaks(opp)[0] > pairRank))
                        hits++;
                }
            }

            if (total == 0) return 0;
            double oneOpp = (double)hits / total;
            // Soft multiway: chance at least one of N random opponents hits.
            double any = 1.0 - Math.Pow(1.0 - oneOpp, Math.Max(1, opponents));
            return (int)Math.Round(100.0 * any);
        }

        /// <summary>
        /// Learner framing for second pair under one overcard: share of random
        /// hands that already hold that overcard (e.g. an Ace) or a pocket
        /// pair higher than hero's pair (QQ+ vs jacks) — not every two-pair/set.
        /// </summary>
        public static int ApproxOvercardOrOverpairPercent(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            Rank pairRank,
            IReadOnlyList<Rank> overcards,
            int opponents)
        {
            if (overcards == null || overcards.Count == 0) return 0;

            var dead = new bool[52];
            foreach (Card card in hole) dead[card.Index] = true;
            foreach (Card card in board) dead[card.Index] = true;

            int total = 0;
            int hits = 0;
            for (int a = 0; a < 52; a++)
            {
                if (dead[a]) continue;
                for (int b = a + 1; b < 52; b++)
                {
                    if (dead[b]) continue;
                    total++;
                    Rank ra = Card.FromIndex(a).Rank;
                    Rank rb = Card.FromIndex(b).Rank;
                    bool hasOvercard = false;
                    for (int i = 0; i < overcards.Count; i++)
                    {
                        if (ra == overcards[i] || rb == overcards[i])
                        {
                            hasOvercard = true;
                            break;
                        }
                    }
                    bool overpair = ra == rb && ra > pairRank;
                    if (hasOvercard || overpair) hits++;
                }
            }

            if (total == 0) return 0;
            double oneOpp = (double)hits / total;
            double any = 1.0 - Math.Pow(1.0 - oneOpp, Math.Max(1, opponents));
            return (int)Math.Round(100.0 * any);
        }

        public static int ApproxHoleCardOfRankPercent(
            IReadOnlyList<Card> hole,
            IReadOnlyList<Card> board,
            Rank rank,
            int opponents)
        {
            var dead = new bool[52];
            foreach (Card card in hole) dead[card.Index] = true;
            foreach (Card card in board) dead[card.Index] = true;

            int leftOfRank = 0;
            int leftTotal = 0;
            for (int i = 0; i < 52; i++)
            {
                if (dead[i]) continue;
                leftTotal++;
                if (Card.FromIndex(i).Rank == rank) leftOfRank++;
            }

            if (leftTotal < 2 || leftOfRank == 0) return 0;
            // P(at least one of two hole cards is that rank) ≈ 1 - C(n-k,2)/C(n,2)
            double none = leftTotal >= 2 && leftTotal - leftOfRank >= 2
                ? Comb(leftTotal - leftOfRank, 2) / (double)Comb(leftTotal, 2)
                : 0;
            double oneOpp = 1.0 - none;
            double any = 1.0 - Math.Pow(1.0 - oneOpp, Math.Max(1, opponents));
            return (int)Math.Round(100.0 * any);
        }

        private static long Comb(int n, int k)
        {
            if (k < 0 || k > n) return 0;
            if (k == 0 || k == n) return 1;
            long r = 1;
            for (int i = 1; i <= k; i++)
                r = r * (n - k + i) / i;
            return r;
        }

        private static List<Rank> OvercardRanks(Rank pairRank, IReadOnlyList<Card> board)
        {
            var ranks = new List<Rank>();
            foreach (Card card in board)
            {
                if (card.Rank <= pairRank) continue;
                if (!ranks.Contains(card.Rank))
                    ranks.Add(card.Rank);
            }
            ranks.Sort((a, b) => b.CompareTo(a));
            return ranks;
        }

        private static Rank HighestBoardRank(IReadOnlyList<Card> board)
        {
            Rank best = Rank.Two;
            foreach (Card card in board)
                if (card.Rank > best) best = card.Rank;
            return best;
        }

        private static Rank LowestUnpairedBoardRank(IReadOnlyList<Card> board)
        {
            var counts = new int[15];
            foreach (Card card in board)
                counts[(int)card.Rank]++;
            Rank low = Rank.Ace;
            bool any = false;
            foreach (Card card in board)
            {
                if (counts[(int)card.Rank] != 1) continue;
                if (!any || card.Rank < low)
                {
                    low = card.Rank;
                    any = true;
                }
            }
            return any ? low : Rank.Two;
        }

        private static string JoinRanks(IReadOnlyList<Rank> ranks)
        {
            if (ranks == null || ranks.Count == 0) return string.Empty;
            if (ranks.Count == 1) return Title(HandOutcomeExplainer.Word(ranks[0]));
            if (ranks.Count == 2)
                return Title(HandOutcomeExplainer.Word(ranks[0]))
                    + " and "
                    + Title(HandOutcomeExplainer.Word(ranks[1]));
            var parts = new List<string>();
            for (int i = 0; i < ranks.Count; i++)
            {
                string w = Title(HandOutcomeExplainer.Word(ranks[i]));
                if (i == ranks.Count - 1) parts.Add("and " + w);
                else parts.Add(w);
            }
            return string.Join(", ", parts);
        }

        private static string Title(string word) =>
            string.IsNullOrEmpty(word) ? word : char.ToUpperInvariant(word[0]) + word.Substring(1);

        private static string Article(string phrase)
        {
            if (string.IsNullOrEmpty(phrase)) return phrase;
            if (phrase.StartsWith("a ", StringComparison.Ordinal)
                || phrase.StartsWith("an ", StringComparison.Ordinal))
                return phrase;
            char c = char.ToLowerInvariant(phrase[0]);
            return ("aeiou".IndexOf(c) >= 0 ? "an " : "a ") + phrase;
        }
    }
}
