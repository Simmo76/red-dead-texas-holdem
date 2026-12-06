using CinematicPoker.Engine.Coaching;
using NUnit.Framework;

namespace CinematicPoker.Engine.Tests
{
    /// <summary>
    /// Player report: the showdown strip ("And the pot goes to…") advances
    /// into the poker coach with no tap, and there is no screen showing the
    /// amount won. The same jump still happened on a loss: Hand Review
    /// opened over the opponent pot window before NEXT HAND.
    /// Auto-open inside the result hold started in 209c573 (2026-10-25).
    /// The certificate hide moved onto the victory carousel in 1e9c283
    /// (2026-11-20). Back to Table, the control that revealed the amount
    /// again, was removed in 5c62358 (2026-12-03). Wins stopped auto-opening
    /// after that. Losses kept the first-two-hands and every-hand visits,
    /// which still hid the result.
    /// </summary>
    [TestFixture]
    public class PostHandWinScreenTests
    {
        [Test]
        public void AFinishedHandNeverAutoOpensTheCoach()
        {
            foreach (bool won in new[] { true, false })
            {
                foreach (CoachMode mode in new[] { CoachMode.OnRequest, CoachMode.EveryHand, CoachMode.Notable, CoachMode.Off })
                {
                    foreach (int hand in new[] { 0, 1, 2, 3, 40 })
                    {
                        Assert.IsFalse(
                            PostHandWinScreen.MayAutoOpenCoach(won, mode, hand),
                            $"{(won ? "win" : "loss")} {mode} hand {hand}");
                    }
                }
            }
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
