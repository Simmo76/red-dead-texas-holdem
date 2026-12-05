using CinematicPoker.Engine.Coaching;
using NUnit.Framework;

namespace CinematicPoker.Engine.Tests
{
    /// <summary>
    /// Player report: the showdown strip ("And the pot goes to…") advances
    /// into the poker coach with no tap, and there is no screen showing the
    /// amount won.
    /// Auto-open inside the result hold started in 209c573 (2026-10-25).
    /// The certificate hide moved onto the victory carousel in 1e9c283
    /// (2026-11-20). Back to Table, the control that revealed the amount
    /// again, was removed in 5c62358 (2026-12-03).
    /// </summary>
    [TestFixture]
    public class PostHandWinScreenTests
    {
        [Test]
        public void AWinNeverAutoOpensTheCoach()
        {
            foreach (CoachMode mode in new[] { CoachMode.OnRequest, CoachMode.EveryHand, CoachMode.Notable, CoachMode.Off })
            {
                Assert.IsFalse(PostHandWinScreen.MayAutoOpenCoach(playerWonPot: true, mode, handNumber: 1), mode.ToString());
                Assert.IsFalse(PostHandWinScreen.MayAutoOpenCoach(playerWonPot: true, mode, handNumber: 2), mode.ToString());
                Assert.IsFalse(PostHandWinScreen.MayAutoOpenCoach(playerWonPot: true, mode, handNumber: 40), mode.ToString());
            }
        }

        [Test]
        public void ALossKeepsTheFirstTwoHandsAndEveryHandGates()
        {
            Assert.IsTrue(PostHandWinScreen.MayAutoOpenCoach(false, CoachMode.OnRequest, 1));
            Assert.IsTrue(PostHandWinScreen.MayAutoOpenCoach(false, CoachMode.OnRequest, 2));
            Assert.IsFalse(PostHandWinScreen.MayAutoOpenCoach(false, CoachMode.OnRequest, 3));
            Assert.IsFalse(PostHandWinScreen.MayAutoOpenCoach(false, CoachMode.OnRequest, 0));
            Assert.IsTrue(PostHandWinScreen.MayAutoOpenCoach(false, CoachMode.EveryHand, 40));
            Assert.IsFalse(PostHandWinScreen.MayAutoOpenCoach(false, CoachMode.Off, 1));
            Assert.IsFalse(PostHandWinScreen.MayAutoOpenCoach(false, CoachMode.Notable, 1));
        }

        [Test]
        public void TheAmountIsOnScreenOnlyWhenTheCoachIsNotCoveringIt()
        {
            Assert.IsTrue(PostHandWinScreen.AmountVisible(playerWonPot: true, certificateReady: true, coachCoveringCertificate: false));
            Assert.IsFalse(PostHandWinScreen.AmountVisible(playerWonPot: true, certificateReady: true, coachCoveringCertificate: true));
            Assert.IsFalse(PostHandWinScreen.AmountVisible(playerWonPot: true, certificateReady: false, coachCoveringCertificate: false));
            Assert.IsFalse(PostHandWinScreen.AmountVisible(playerWonPot: false, certificateReady: true, coachCoveringCertificate: false));
        }
    }
}
