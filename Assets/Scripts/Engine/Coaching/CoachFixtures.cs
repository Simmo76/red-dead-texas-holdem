using System.Collections.Generic;
using CinematicPoker.Engine.Poker;

namespace CinematicPoker.Engine.Coaching
{
    /// <summary>The deterministic hands named in the coaching plan. Cards are public facts only.</summary>
    public static class CoachFixtures
    {
        public static CompletedHandRecord FlushOverTwoPair()
        {
            var hand = Base("fixture-a", 0, "You");
            hand.SeatNames[1] = "Opponent";
            hand.FinalBoard = Cards("Ah", "Kh", "8h", "8c", "2s");
            hand.HeroHoleCards = Cards("As", "Kd");
            hand.RevealedHands.Add(Shown(0, "As", "Kd"));
            hand.RevealedHands.Add(Shown(1, "Qh", "Jh"));
            Award(hand, 0, 100, 1, false);
            hand.HeroNet = -50;
            hand.Complete = true;
            return hand;
        }

        public static HeroDecisionSnapshot PricedCall(long potBefore, long call, int opponents = 1)
        {
            return new HeroDecisionSnapshot
            {
                SessionId = "fixture",
                HandId = "fixture-b",
                DecisionId = 1,
                HeroSeat = 0,
                Street = CoachStreet.River,
                HeroHoleCards = Cards("As", "Kd"),
                VisibleBoard = Cards("Ah", "Kh", "8h", "8c", "2s"),
                PotBefore = potBefore,
                IncrementalCall = call,
                HeroStack = 1000,
                HeroCommittedThisStreet = 0,
                BigBlind = 10,
                SmallBlind = 5,
                CanCall = true,
                CanFold = true,
                ActiveOpponents = opponents,
                PlayersBehind = 0,
                SidePotSpot = false
            };
        }

        public static CompletedHandRecord Kicker()
        {
            var hand = Base("fixture-c", 0, "You");
            hand.SeatNames[1] = "Opponent";
            hand.FinalBoard = Cards("Ac", "9d", "7s", "4h", "2c");
            hand.HeroHoleCards = Cards("Ad", "Qc");
            hand.RevealedHands.Add(Shown(0, "Ad", "Qc"));
            hand.RevealedHands.Add(Shown(1, "Ah", "Kc"));
            Award(hand, 0, 80, 1, false);
            hand.HeroNet = -40;
            hand.Complete = true;
            return hand;
        }

        /// <summary>
        /// Bottom nines under A/K/Q lose to kings (Casey Trigger roast).
        /// Showdown copy must name both pairs, not "pair beat pair".
        /// </summary>
        public static CompletedHandRecord KingsBeatNines()
        {
            var hand = Base("fixture-kings-nines", 0, "You");
            hand.SeatNames[1] = "Casey Trigger";
            hand.FinalBoard = Cards("9h", "Kc", "Qh", "Ah", "3d");
            hand.HeroHoleCards = Cards("5d", "9c");
            hand.RevealedHands.Add(Shown(0, "5d", "9c"));
            hand.RevealedHands.Add(Shown(1, "Kh", "Tc"));
            Award(hand, 0, 794, 1, false);
            hand.HeroNet = -397;
            hand.Complete = true;
            return hand;
        }

        /// <summary>
        /// J♥Q♦ wins $2740 with aces+jacks on paired aces — closing note must
        /// still teach the trips/boat risk in plain English (no equity jargon).
        /// </summary>
        public static CompletedHandRecord TwoPairAcesJacksWin()
        {
            var hand = Base("fixture-aces-jacks-win", 0, "You");
            hand.SeatNames[1] = "Opponent";
            hand.FinalBoard = Cards("3c", "Js", "Ah", "6c", "Ac");
            hand.HeroHoleCards = Cards("Jh", "Qd");
            hand.RevealedHands.Add(Shown(0, "Jh", "Qd"));
            hand.RevealedHands.Add(Shown(1, "Td", "9s"));
            Award(hand, 0, 2740, 0, false);
            hand.HeroNet = 1370;
            hand.Complete = true;
            return hand;
        }

        public static CompletedHandRecord BoardPlays()
        {
            var hand = Base("fixture-d", 0, "You");
            hand.SeatNames[1] = "Opponent";
            hand.FinalBoard = Cards("As", "Ks", "Qs", "Js", "Ts");
            hand.HeroHoleCards = Cards("2c", "3d");
            hand.RevealedHands.Add(Shown(0, "2c", "3d"));
            hand.RevealedHands.Add(Shown(1, "4c", "5d"));
            var award = new PotAwardRecord
            {
                PotIndex = 0,
                Amount = 100,
                ByFold = false,
                WinnerSeats = new List<int> { 0, 1 },
                Payouts = new Dictionary<int, long> { { 0, 50 }, { 1, 50 } }
            };
            hand.Awards.Add(award);
            hand.HeroNet = 0;
            hand.Complete = true;
            return hand;
        }

        public static CompletedHandRecord TwoPots()
        {
            var hand = Base("fixture-e", 0, "A");
            hand.SeatNames[0] = "A";
            hand.SeatNames[1] = "B";
            hand.SeatNames[2] = "C";
            hand.Awards.Add(new PotAwardRecord
            {
                PotIndex = 0,
                Amount = 150,
                ByFold = false,
                WinnerSeats = new List<int> { 0 },
                Payouts = new Dictionary<int, long> { { 0, 150 } }
            });
            hand.Awards.Add(new PotAwardRecord
            {
                PotIndex = 1,
                Amount = 100,
                ByFold = false,
                WinnerSeats = new List<int> { 1 },
                Payouts = new Dictionary<int, long> { { 1, 100 } }
            });
            hand.FinalBoard = Cards("Ah", "Kh", "8h", "8c", "2s");
            hand.HeroHoleCards = Cards("As", "Kd");
            hand.RevealedHands.Add(Shown(0, "As", "Kd"));
            hand.RevealedHands.Add(Shown(1, "Qh", "Jh"));
            hand.RevealedHands.Add(Shown(2, "9c", "7d"));
            hand.HeroNet = 100;
            hand.StackChanges[0] = 100;
            hand.StackChanges[1] = 0;
            hand.StackChanges[2] = -100;
            hand.Complete = true;
            return hand;
        }

        public static CompletedHandRecord UncalledReturn()
        {
            var hand = Base("fixture-f", 0, "A");
            hand.SeatNames[1] = "B";
            hand.FinalBoard = Cards("Ah", "Kd", "9c", "5s", "2h");
            hand.HeroHoleCards = Cards("Ac", "Qc");
            hand.RevealedHands.Add(Shown(0, "Ac", "Qc"));
            hand.RevealedHands.Add(Shown(1, "Jd", "Td"));
            Award(hand, 0, 80, 0, false);
            hand.Returns.Add(new UncalledReturn { Seat = 0, Amount = 60 });
            hand.HeroNet = 40;
            hand.Complete = true;
            return hand;
        }

        public static CompletedHandRecord FoldedBlind()
        {
            var hand = Base("fixture-fold", 0, "You");
            hand.SeatNames[1] = "Sam";
            hand.HeroHoleCards = Cards("7c", "2d");
            hand.HeroFolded = true;
            hand.WonByFolds = true;
            Award(hand, 0, 15, 1, true);
            hand.HeroNet = -5;
            hand.Complete = true;
            return hand;
        }

        /// <summary>
        /// Hero seat 0 wins alone with a pair over high card. Regression for the
        /// coach wrongly saying the pot split when winners.FirstOrDefault defaulted to 0.
        /// </summary>
        public static CompletedHandRecord PairBeatsHighCard()
        {
            var hand = Base("fixture-pair-win", 0, "You");
            hand.SeatNames[1] = "Trigger";
            hand.FinalBoard = Cards("Ad", "Kh", "8s", "4d", "6h");
            hand.HeroHoleCards = Cards("2s", "8h");
            hand.RevealedHands.Add(Shown(0, "2s", "8h"));
            hand.RevealedHands.Add(Shown(1, "Qc", "Jd"));
            Award(hand, 0, 600, 0, false);
            hand.HeroNet = 300;
            hand.Complete = true;
            return hand;
        }

        /// <summary>
        /// Heads-up trips value bet that won the pot (hand #5708). The river
        /// bet is the key decision — the review must congratulate a crush,
        /// not recite a fold-equity disclaimer.
        /// </summary>
        public static CompletedHandRecord TripsRiverValueWin()
        {
            var hand = Base("fixture-trips-value", 0, "You");
            hand.SeatNames[1] = "Opponent";
            hand.FinalBoard = Cards("Jd", "4s", "4d", "6s", "2h");
            hand.HeroHoleCards = Cards("4c", "8c");
            hand.RevealedHands.Add(Shown(0, "4c", "8c"));
            hand.RevealedHands.Add(Shown(1, "Ah", "3s"));
            Award(hand, 0, 4176, 0, false);
            hand.Returns.Add(new UncalledReturn { Seat = 0, Amount = 698 });
            hand.HeroNet = 2088;
            hand.Complete = true;

            var river = PricedCall(1812, 0);
            river.HandId = hand.HandId;
            river.DecisionId = 1;
            river.Street = CoachStreet.River;
            river.HeroHoleCards = Cards("4c", "8c");
            river.VisibleBoard = Cards("Jd", "4s", "4d", "6s", "2h");
            river.IncrementalCall = 0;
            river.CanBet = true;
            river.CanCheck = true;
            river.CanCall = false;
            river.PotBefore = 1812;
            hand.Decisions.Add(river);
            hand.HeroActions.Add(new AcceptedHeroAction
            {
                DecisionId = 1,
                Action = "bet",
                AddedAmount = 1880,
                RaiseTo = 1880
            });
            return hand;
        }

        /// <summary>
        /// River flush crushes a pair of tens, and part of the bet comes back.
        /// The well-done line must say "a flush", not bare "flush".
        /// </summary>
        public static CompletedHandRecord FlushRiverValueWin()
        {
            var hand = Base("fixture-flush-value", 0, "You");
            hand.SeatNames[1] = "Opponent";
            hand.FinalBoard = Cards("Kh", "9h", "4h", "8c", "3d");
            hand.HeroHoleCards = Cards("Ah", "2h");
            hand.RevealedHands.Add(Shown(0, "Ah", "2h"));
            hand.RevealedHands.Add(Shown(1, "Ts", "Td"));
            Award(hand, 0, 1680, 0, false);
            hand.Returns.Add(new UncalledReturn { Seat = 0, Amount = 434 });
            hand.HeroNet = 841;
            hand.Complete = true;

            var river = PricedCall(840, 0);
            river.HandId = hand.HandId;
            river.DecisionId = 1;
            river.Street = CoachStreet.River;
            river.HeroHoleCards = Cards("Ah", "2h");
            river.VisibleBoard = Cards("Kh", "9h", "4h", "8c", "3d");
            river.IncrementalCall = 0;
            river.CanBet = true;
            river.CanCheck = true;
            river.CanCall = false;
            river.PotBefore = 840;
            hand.Decisions.Add(river);
            hand.HeroActions.Add(new AcceptedHeroAction
            {
                DecisionId = 1,
                Action = "bet",
                AddedAmount = 860,
                RaiseTo = 860
            });
            return hand;
        }

        /// <summary>
        /// Hand #5731. Hero raised the turn, called the river, and won with
        /// three of a kind. The review must credit those actions instead of
        /// offering the river call as something still to try.
        /// </summary>
        public static CompletedHandRecord TripsCallAfterRaiseWin()
        {
            var hand = Base("fixture-trips-call-win", 0, "You");
            hand.SeatNames[5] = "Opponent";
            hand.FinalBoard = Cards("5c", "4h", "Td", "4d", "Qc");
            hand.HeroHoleCards = Cards("4s", "3s");
            hand.RevealedHands.Add(Shown(0, "4s", "3s"));
            hand.RevealedHands.Add(Shown(5, "Ad", "Th"));
            Award(hand, 0, 6494, 0, false);
            hand.HeroNet = 3264;
            hand.Complete = true;
            hand.BigBlind = 10;

            hand.Decisions.Add(CallSpot(hand, 1, CoachStreet.Flop, 78, 24, "5c", "4h", "Td"));
            hand.HeroActions.Add(new AcceptedHeroAction { DecisionId = 1, Action = "call", AddedAmount = 24 });

            var turnRaise = CallSpot(hand, 2, CoachStreet.Turn, 192, 90, "5c", "4h", "Td", "4d");
            turnRaise.CanRaise = true;
            turnRaise.CanCall = true;
            hand.Decisions.Add(turnRaise);
            hand.HeroActions.Add(new AcceptedHeroAction
            {
                DecisionId = 2,
                Action = "raise",
                AddedAmount = 400,
                RaiseTo = 400
            });

            hand.Decisions.Add(CallSpot(hand, 3, CoachStreet.Turn, 1621, 719, "5c", "4h", "Td", "4d"));
            hand.HeroActions.Add(new AcceptedHeroAction { DecisionId = 3, Action = "call", AddedAmount = 719 });

            // Pot 4417 before the call; 2077 to call needs about 32% wins.
            var river = CallSpot(hand, 4, CoachStreet.River, 4417, 2077, "5c", "4h", "Td", "4d", "Qc");
            river.HeroStack = 4000;
            hand.Decisions.Add(river);
            hand.HeroActions.Add(new AcceptedHeroAction { DecisionId = 4, Action = "call", AddedAmount = 2077 });
            return hand;
        }

        private static HeroDecisionSnapshot CallSpot(
            CompletedHandRecord hand,
            int decisionId,
            CoachStreet street,
            long potBefore,
            long call,
            params string[] board)
        {
            var spot = PricedCall(potBefore, call);
            spot.HandId = hand.HandId;
            spot.DecisionId = decisionId;
            spot.Street = street;
            spot.HeroHoleCards = Cards("4s", "3s");
            spot.VisibleBoard = Cards(board);
            spot.CanCheck = false;
            spot.CanCall = true;
            spot.CanFold = true;
            spot.BigBlind = 10;
            spot.HeroStack = 4000;
            return spot;
        }

        /// <summary>
        /// Weak high card calls the turn and loses. The review must say to fold
        /// and name the chance of winning, not recite equity or break-even.
        /// Pot 77, call 23 is 23% to make the call pay.
        /// </summary>
        public static CompletedHandRecord ShortTurnCall()
        {
            var hand = Base("fixture-short-turn-call", 0, "You");
            hand.SeatNames[1] = "Jesse Deadeye";
            hand.FinalBoard = Cards("Ah", "Kd", "9s", "4c", "3h");
            hand.HeroHoleCards = Cards("7c", "2d");
            hand.RevealedHands.Add(Shown(0, "7c", "2d"));
            hand.RevealedHands.Add(Shown(1, "As", "Qh"));
            Award(hand, 0, 100, 1, false);
            hand.HeroNet = -23;
            hand.Complete = true;
            hand.BigBlind = 10;

            var turn = CallSpot(hand, 1, CoachStreet.Turn, 77, 23, "Ah", "Kd", "9s", "4c");
            turn.HeroHoleCards = Cards("7c", "2d");
            hand.Decisions.Add(turn);
            hand.HeroActions.Add(new AcceptedHeroAction { DecisionId = 1, Action = "call", AddedAmount = 23 });
            return hand;
        }

        /// <summary>Hero full house over an opponent who only plays board two pair.</summary>
        public static CompletedHandRecord FullHouseBeatsTwoPair()
        {
            var hand = Base("fixture-boat-win", 0, "You");
            hand.SeatNames[1] = "Opponent";
            hand.FinalBoard = Cards("9c", "Ks", "As", "9d", "Kh");
            hand.HeroHoleCards = Cards("9h", "8c");
            hand.RevealedHands.Add(Shown(0, "9h", "8c"));
            hand.RevealedHands.Add(Shown(1, "7h", "Tc"));
            Award(hand, 0, 74, 0, false);
            hand.HeroNet = 42;
            hand.Complete = true;
            return hand;
        }

        private static CompletedHandRecord Base(string id, int hero, string heroName)
        {
            return new CompletedHandRecord
            {
                SessionId = "fixture",
                HandId = id,
                HandNumber = 1,
                HeroSeat = hero,
                ButtonSeat = 1,
                SmallBlind = 5,
                BigBlind = 10,
                SeatNames = new Dictionary<int, string> { { hero, heroName } }
            };
        }

        private static List<Card> Cards(params string[] codes)
        {
            var list = new List<Card>();
            foreach (string code in codes) list.Add(Card.Parse(code));
            return list;
        }

        private static RevealedHand Shown(int seat, string a, string b) =>
            new RevealedHand { Seat = seat, HoleCards = Cards(a, b) };

        private static void Award(CompletedHandRecord hand, int index, long amount, int winner, bool byFold)
        {
            hand.Awards.Add(new PotAwardRecord
            {
                PotIndex = index,
                Amount = amount,
                ByFold = byFold,
                WinnerSeats = new List<int> { winner },
                Payouts = new Dictionary<int, long> { { winner, amount } }
            });
        }
    }
}
