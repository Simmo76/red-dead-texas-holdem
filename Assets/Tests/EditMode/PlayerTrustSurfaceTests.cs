using System.Linq;
using CinematicPoker.Engine.Poker;
using NUnit.Framework;
using static CinematicPoker.Engine.Tests.TestHelpers;

namespace CinematicPoker.Engine.Tests
{
    /// <summary>
    /// Player-visible trust surface: chip accounting and legal-action bounds
    /// that the UI and AI must mirror. See docs/algorithm-logistics-test-strategy.md (L3, L7).
    /// </summary>
    [TestFixture]
    public class PlayerTrustSurfaceTests
    {
        [Test]
        public void TotalChipsInPlayMatchesStacksAndPotThroughoutHand()
        {
            var game = CreateGame(new long[] { 500, 500, 500, 500 }, seed: 11);

            void AssertAccounting()
            {
                long fromParts = game.Players.Sum(p => p.Stack);
                if (game.Phase == GamePhase.HandInProgress && game.CurrentRound != null)
                    fromParts += game.CurrentRound.PotTotal;
                Assert.AreEqual(fromParts, game.TotalChipsInPlay,
                    "Stacks + pot must match TotalChipsInPlay (player trust / no phantom chips).");
            }

            AssertAccounting();
            game.StartHand();
            AssertAccounting();

            int guard = 0;
            while (game.Phase == GamePhase.HandInProgress)
            {
                if (++guard > 200) Assert.Fail("Deadlock in trust accounting walk.");
                AssertAccounting();
                var seatState = game.CurrentRound.GetSeat(game.CurrentSeat);
                AssertLegalBounds(game.GetLegalActions(), seatState);
                LegalActions legal = game.GetLegalActions();
                game.SubmitAction(legal.CanCheck ? PlayerAction.Check() : PlayerAction.Call());
            }

            AssertAccounting();
        }

        [Test]
        public void LegalActionsBoundsHoldAcrossSeededSpots()
        {
            for (int seed = 0; seed < 25; seed++)
            {
                var game = CreateGame(new long[] { 400, 400, 400 }, seed: seed);
                game.StartHand();
                int guard = 0;
                while (game.Phase == GamePhase.HandInProgress)
                {
                    if (++guard > 200) Assert.Fail($"Deadlock seed {seed}.");
                    int seat = game.CurrentSeat;
                    AssertLegalBounds(game.GetLegalActions(), game.CurrentRound.GetSeat(seat));
                    game.SubmitAction(PlayerAction.Fold());
                }
            }
        }

        private static void AssertLegalBounds(LegalActions legal, SeatState seat)
        {
            if (legal.CanCall)
                Assert.LessOrEqual(legal.CallAmount, seat.Stack,
                    "Call amount must not exceed the actor's remaining stack.");

            long expectedMaxTo = seat.CommittedThisStreet + seat.Stack;
            Assert.AreEqual(expectedMaxTo, legal.MaxBetOrRaiseTo,
                "Max bet/raise 'to' must match committed + stack (UI slider trust).");

            if (legal.CanBet || legal.CanRaise)
                Assert.LessOrEqual(legal.MinBetOrRaiseTo, legal.MaxBetOrRaiseTo,
                    "Min bet/raise total must not exceed max.");

            Assert.IsFalse(legal.CanCheck && legal.CanCall,
                "Check and call must not both be offered.");
        }
    }
}