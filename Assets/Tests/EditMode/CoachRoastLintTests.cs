using System.Collections.Generic;
using CinematicPoker.Engine.AI;
using CinematicPoker.Engine.Coaching;
using CinematicPoker.Engine.Poker;
using NUnit.Framework;

namespace CinematicPoker.Engine.Tests
{
    [TestFixture]
    public class CoachRoastLintTests
    {
        [Test]
        public void RiverFreeCardCopyFails()
        {
            var advice = Advice("CHECK", "check", 40,
                "Weak hand. Check for free and only put chips in if the next card helps.",
                "See a free card.");
            var facts = Facts(boardCards: 5, category: HandCategory.Straight);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "river-free-card"), Is.Not.Null);
            Assert.That(Id(flags, "river-next-card"), Is.Not.Null);
            Assert.That(Id(flags, "strong-called-weak"), Is.Not.Null);
        }

        [Test]
        public void HighEquityCheckDeniedFavouriteFails()
        {
            CoachLesson lesson = LiveCoachRationale.UnopenedCheck(
                45, boardCards: 5, HandCategory.TwoPair);
            var advice = Advice("CHECK", "check", 83, lesson.Lead, lesson.Detail);
            advice.RationaleLead = "Decent showdown hand — check and keep the pot small.";
            advice.RationaleDetail = "Around 83% is okay but not a clear favourite.";
            var facts = Facts(boardCards: 5, category: HandCategory.TwoPair);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "favourite-denied"), Is.Not.Null);
        }

        [Test]
        public void CurrentRiverCheckCopyDoesNotFail()
        {
            CoachLesson lesson = LiveCoachRationale.UnopenedCheck(
                83, boardCards: 5, HandCategory.TwoPair);
            var advice = Advice("CHECK", "check", 83, lesson.Lead, lesson.Detail);
            var facts = Facts(boardCards: 5, category: HandCategory.TwoPair);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Fails(flags), Is.Empty);
        }

        [Test]
        public void AirCallFails()
        {
            var advice = Advice("CALL $80", "call", 37, "Calling $80 is worth it.", "");
            var facts = Facts(boardCards: 4, category: HandCategory.HighCard, isAir: true, facingBet: true);
            facts.PotOddsPercent = 31;
            advice.PotOddsPercent = 31;

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "air-call"), Is.Not.Null);
        }

        [Test]
        public void BoardPairCallFails()
        {
            var advice = Advice("CALL $80", "call", 37, "Calling $80 is worth it.", "");
            var facts = Facts(
                boardCards: 5,
                category: HandCategory.Pair,
                isPlayingBoardPair: true,
                facingBet: true);
            facts.PotOddsPercent = 31;
            advice.PotOddsPercent = 31;

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "board-pair-call"), Is.Not.Null);
        }

        [Test]
        public void AceKickerBoardPairCallDoesNotFail()
        {
            var advice = Advice("CALL $22", "call", 60, "Calling $22 is worth it.", "");
            var facts = Facts(
                boardCards: 4,
                category: HandCategory.Pair,
                isPlayingBoardPair: true,
                facingBet: true);
            facts.HasStrongBoardPairKicker = true;
            facts.PotOddsPercent = 22;
            advice.PotOddsPercent = 22;

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "board-pair-call"), Is.Null);
            Assert.That(Fails(flags), Is.Empty);
        }

        [Test]
        public void FatPriceBarelyCopyFails()
        {
            CoachLesson lesson = LiveCoachRationale.FacingFold(42, 40, 2);
            var advice = Advice("FOLD", "fold", 60, lesson.Lead, lesson.Detail);
            var facts = Facts(boardCards: 4, facingBet: true, isPlayingBoardPair: true);
            facts.PotOddsPercent = 22;
            advice.PotOddsPercent = 22;

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "fat-price-barely"), Is.Not.Null);
        }

        [Test]
        public void HighCardValueBetFails()
        {
            var advice = Advice("BET $40", "bet", 52, "This hand wins often enough to bet for value.", "");
            var facts = Facts(boardCards: 3, category: HandCategory.HighCard);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "high-card-value-bet"), Is.Not.Null);
        }

        [Test]
        public void AceKingCheapFoldFails()
        {
            var advice = Advice("FOLD", "fold", 36, "The pot isn't paying you back.", "");
            var facts = Facts(boardCards: 0, aceKingCheap: true, facingBet: true);
            facts.PotOddsPercent = 40;
            advice.PotOddsPercent = 40;

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "ace-king-cheap-fold"), Is.Not.Null);
        }

        [Test]
        public void CheapPreflopKingTenFoldFails()
        {
            var advice = Advice("FOLD", "fold", 41,
                "Your win chance only barely clears break-even.", "");
            var facts = Facts(boardCards: 0, facingBet: true);
            facts.CheapPreflop = true;
            facts.PotOddsPercent = 40;
            advice.PotOddsPercent = 40;

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "cheap-preflop-fold"), Is.Not.Null);
        }

        [Test]
        public void ValueBetDetailPayOrFoldIsNotAFoldLead()
        {
            CoachLesson lesson = LiveCoachRationale.UnopenedBet(72, boardCards: 3);
            var advice = Advice("BET $22", "bet", 72, lesson.Lead, lesson.Detail);
            var facts = Facts(boardCards: 3, category: HandCategory.Pair);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "fold-copy-on-raise"), Is.Null);
            Assert.That(Id(flags, "strong-called-weak"), Is.Null);
            Assert.That(Fails(flags), Is.Empty);
        }

        [Test]
        public void PreflopRaiseIsNotAOnePairUnopenedBetReview()
        {
            var advice = Advice("RAISE TO $20", "raise", 56,
                "This hand wins often enough to bet for value — make them pay to see the next card.",
                "");
            var facts = Facts(boardCards: 0, category: HandCategory.HighCard);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "one-pair-unopened-bet"), Is.Null);
        }

        [Test]
        public void WeakerHandsInValueCopyIsNotAWeakLabel()
        {
            CoachLesson lesson = LiveCoachRationale.UnopenedBet(70, boardCards: 5);
            var advice = Advice("BET $98", "bet", 70, lesson.Lead, lesson.Detail);
            var facts = Facts(boardCards: 5, category: HandCategory.Straight);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "strong-called-weak"), Is.Null);
            Assert.That(Fails(flags), Is.Empty);
        }

        [Test]
        public void ThinValueRaiseFails()
        {
            var advice = Advice("RAISE TO $80", "raise", 47, "Raise for value.", "");
            var facts = Facts(boardCards: 0, facingBet: true, category: HandCategory.HighCard);
            facts.PotOddsPercent = 31;
            advice.PotOddsPercent = 31;

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "thin-value-raise"), Is.Not.Null);
        }

        [Test]
        public void OnePairRaiseIntoRaiseFails()
        {
            var advice = Advice("RAISE TO $246", "raise", 77, "Raise for value.", "");
            var facts = Facts(
                boardCards: 5,
                category: HandCategory.Pair,
                facingBet: true,
                facingRaise: true);

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "one-pair-raise-into-raise"), Is.Not.Null);
        }

        [Test]
        public void ThinFoldCopyDoesNotClaimBadPrice()
        {
            CoachLesson lesson = LiveCoachRationale.FacingFold(42, 40, 2);
            var advice = Advice("FOLD", "fold", 42, lesson.Lead, lesson.Detail);
            var facts = Facts(boardCards: 3, facingBet: true);
            facts.PotOddsPercent = 40;
            advice.PotOddsPercent = 40;

            IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, facts);

            Assert.That(Id(flags, "thin-fold-bad-price"), Is.Null);
            Assert.That(Id(flags, "thin-fold"), Is.Not.Null);
            Assert.That(Fails(flags), Is.Empty);
        }

        [Test]
        public void AdvisorSmokeOnOpeningDecision()
        {
            var game = TestHelpers.CreateGame(new long[] { 1000, 1000 }, seed: 7);
            game.StartHand();
            DecisionContext ctx = DecisionContext.ForCurrentActor(game, 40);
            LiveCoachAdvice advice = LiveCoachAdvisor.Advise(ctx, new System.Random(1));

            Assert.IsNotNull(advice);
            Assert.That(advice.ActionLabel, Is.Not.Empty);
            Assert.That(advice.RationaleLead, Is.Not.Empty);
            Assert.That(Fails(CoachRoastLint.Check(advice, ctx)), Is.Empty);
        }

        private static LiveCoachAdvice Advice(
            string label, string kind, int win, string lead, string detail)
        {
            return new LiveCoachAdvice
            {
                ActionLabel = label,
                ActionKind = kind,
                WinPercent = win,
                RationaleLead = lead,
                RationaleDetail = detail
            };
        }

        private static CoachRoastFacts Facts(
            int boardCards,
            HandCategory category = HandCategory.HighCard,
            bool isAir = false,
            bool isPlayingBoardPair = false,
            bool aceKingCheap = false,
            bool facingBet = false,
            bool facingRaise = false)
        {
            return new CoachRoastFacts
            {
                BoardCards = boardCards,
                Category = category,
                IsAir = isAir,
                IsPlayingBoardPair = isPlayingBoardPair,
                AceKingCheap = aceKingCheap,
                FacingBet = facingBet,
                FacingRaise = facingRaise
            };
        }

        private static RoastFlag Id(IReadOnlyList<RoastFlag> flags, string id)
        {
            foreach (RoastFlag flag in flags)
                if (flag.Id == id) return flag;
            return null;
        }

        private static System.Collections.Generic.List<RoastFlag> Fails(IReadOnlyList<RoastFlag> flags)
        {
            var list = new System.Collections.Generic.List<RoastFlag>();
            foreach (RoastFlag flag in flags)
                if (flag.Severity == RoastSeverity.Fail) list.Add(flag);
            return list;
        }
    }
}
