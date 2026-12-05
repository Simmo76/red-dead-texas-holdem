namespace CinematicPoker.Engine.Coaching
{
    /// <summary>
    /// What replaces the hand-compare strip after a pot the player won.
    /// The win-amount certificate is the screen they see, and it stays until
    /// they leave it. The post-hand coach must not open on its own over that
    /// certificate: coach-open hides it, so the amount never paints.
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
        /// the result. A pot the player won never auto-opens: the certificate
        /// stays until they tap it or NEXT HAND. Losses keep the intro rules
        /// (first two hands on request, or every hand in that mode).
        /// </summary>
        public static bool MayAutoOpenCoach(bool playerWonPot, CoachMode mode, int handNumber)
        {
            if (playerWonPot)
                return false;
            if (mode == CoachMode.EveryHand)
                return true;
            if (mode == CoachMode.OnRequest)
                return handNumber >= 1 && handNumber <= 2;
            return false;
        }
    }
}
