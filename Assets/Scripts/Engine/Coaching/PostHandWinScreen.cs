namespace CinematicPoker.Engine.Coaching
{
    /// <summary>
    /// What stays on screen after the hand-compare strip. The win certificate
    /// and the opponent pot window are that screen, and each stays until the
    /// player leaves it. The post-hand coach must not open on its own over
    /// either one: coach-open hides the window, so the result never paints.
    /// </summary>
    public static class PostHandWinScreen
    {
        /// <summary>
        /// True when the dollar amount is actually on screen. A coach
        /// opened over the certificate covers it.
        /// </summary>
        public static bool AmountVisible(bool playerWonPot, bool certificateReady, bool coachCoveringCertificate)
        {
            return playerWonPot && certificateReady && !coachCoveringCertificate;
        }

        /// <summary>
        /// Whether the review may open by itself while the table is holding
        /// the result. It never may. A win certificate and a loss window both
        /// stay until the player taps Poker Coach Feedback or NEXT HAND.
        /// Opening here hid that window on the first two losses, and on every
        /// loss when the coach was set to every hand.
        /// </summary>
        public static bool MayAutoOpenCoach(bool playerWonPot, CoachMode mode, int handNumber)
        {
            _ = playerWonPot;
            _ = mode;
            _ = handNumber;
            return false;
        }
    }
}
