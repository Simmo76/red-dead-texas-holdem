using System;

namespace CinematicPoker.Engine.Coaching
{
    /// <summary>
    /// Plain-language odds for the in-hand Poker Coach panel (no equity jargon).
    /// </summary>
    public static class LiveCoachOddsCopy
    {
        public const string WinChanceLabel = "WIN ABOUT";
        public const string CallNeedsLabel = "CALL NEEDS";

        public static string WinsInTenDisplay(double equityShare)
        {
            int wins = WinsInTenRounded(equityShare);
            return wins + " IN 10";
        }

        public static int WinsInTenRounded(double equityShare)
        {
            double clamped = Clamp01(equityShare);
            int wins = (int)Math.Round(clamped * 10);
            if (wins <= 0 && clamped > 0) wins = 1;
            return wins;
        }

        public static int WinsInTenNeeded(double breakEvenShare)
        {
            double clamped = Clamp01(breakEvenShare);
            if (clamped <= 0) return 0;
            int wins = (int)Math.Ceiling(clamped * 10 - 1e-9);
            return Math.Max(1, Math.Min(10, wins));
        }

        public static string WinAboutPhrase(double equityShare)
        {
            int wins = WinsInTenRounded(equityShare);
            if (wins <= 0) return "almost never";
            if (wins >= 10) return "nearly every time";
            return $"about {wins} in 10";
        }

        public static string Chip(long amount) => "$" + amount;

        public static string UnopenedBetRationale(double equityShare)
        {
            return $"Wins {WinAboutPhrase(equityShare)} here — strong enough to bet for value.";
        }

        public static string UnopenedCheckRationale(double equityShare)
        {
            if (equityShare > 0.40)
                return $"{Capitalize(WinAboutPhrase(equityShare))} to win is decent but not strong enough to build a pot — check for free.";
            return $"Only {WinAboutPhrase(equityShare)} to win — check and pay nothing to improve.";
        }

        public static string FoldFacingBetRationale(double equityShare, long potBefore, long callAmount, double breakEvenShare)
        {
            int about = WinsInTenRounded(equityShare);
            int need = WinsInTenNeeded(breakEvenShare);
            return $"Pay {Chip(callAmount)} to contest {Chip(potBefore)} — need {need} wins in 10, this hand is about {about}. Fold.";
        }

        public static string CallFacingBetRationale(double equityShare, double breakEvenShare)
        {
            int about = WinsInTenRounded(equityShare);
            int need = WinsInTenNeeded(breakEvenShare);
            return $"About {about} wins in 10 beats the {need} the call asks — good price, call.";
        }

        public static string RaiseFacingBetRationale(double equityShare, double breakEvenShare)
        {
            int about = WinsInTenRounded(equityShare);
            int need = WinsInTenNeeded(breakEvenShare);
            return $"About {about} wins in 10 — well above the {need} the call needs. Raise for value.";
        }

        private static double Clamp01(double value) => Math.Max(0, Math.Min(1, value));

        private static string Capitalize(string phrase)
        {
            if (string.IsNullOrEmpty(phrase)) return phrase;
            return char.ToUpperInvariant(phrase[0]) + phrase.Substring(1);
        }
    }
}