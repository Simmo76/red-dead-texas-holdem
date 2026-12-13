using System.Linq;
using CinematicPoker.Engine.Coaching;
using CinematicPoker.Engine.Simulation;
using NUnit.Framework;

namespace CinematicPoker.Engine.Tests
{
    [TestFixture]
    public class CoachAuditTests
    {
        // 80 AI-vs-AI hands, live advisor at every seat. Catches the roast
        // classes (copy vs street, air calls, cheap AK folds, thin value
        // raises) without waiting for a photographed hand.
        [Test]
        public void EightyHandsProduceNoFailRoasts()
        {
            CoachAuditResult audit = CoachAudit.Run(
                hands: 80, seed: 42, aiEquityIterations: 30, adviceEquityIterations: 60);

            Assert.GreaterOrEqual(audit.SpotsScored, 80, "audit must score real decisions");
            Assert.GreaterOrEqual(audit.Simulation.HandsPlayed, 80);

            var fails = audit.Fails.ToList();
            if (fails.Count == 0) return;

            var lines = fails.Take(8).Select(s =>
                "hand " + s.HandNumber + " " + s.Street + " " + s.Hole + " / " + s.Board
                + " → " + s.Advice?.ActionLabel
                + " [" + string.Join(", ", s.Flags.Where(f => f.Severity == RoastSeverity.Fail).Select(f => f.Id))
                + "]");
            Assert.Fail(fails.Count + " Fail roast(s):\n" + string.Join("\n", lines));
        }
    }
}
