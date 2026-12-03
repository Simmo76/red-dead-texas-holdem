// Copy into Assets/Tests/EditMode/<Area>Tests.cs
// Regression: PR #___ — one-line bug summary

using CinematicPoker.Engine.Poker;
using NUnit.Framework;
using static CinematicPoker.Engine.Tests.TestHelpers;

namespace CinematicPoker.Engine.Tests
{
    public partial class AreaTests
    {
        [Test]
        public void DescriptiveBehaviourName()
        {
            var game = CreateGame(new long[] { 1000, 1000 }, seed: 7);
            var events = Record(game);

            game.StartHand();
            // Act with PlayerAction / rigged deck via CreateGame(..., deck: ...)

            Assert.AreEqual(HandPhase.Flop, game.CurrentRound.Phase);
            // Assert state and/or EventsOf<SomeEvent>(events)
        }
    }
}