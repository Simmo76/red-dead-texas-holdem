using System;
using System.Collections.Generic;
using System.Linq;
using CinematicPoker.Engine.Coaching;
using CinematicPoker.Engine.Poker;
using NUnit.Framework;

namespace CinematicPoker.Engine.Tests
{
    [TestFixture]
    public class VictoryScreenTests
    {
        [Test]
        public void EveryRankAndSuitMapsToAVictoryFile()
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < 52; i++)
            {
                Card card = Card.FromIndex(i);
                string code = VictoryScreen.AssetCode(card);
                Assert.IsTrue(seen.Add(code), "Duplicate asset code " + code);
                string rank = card.Rank == Rank.Ten ? "10" : Card.RankSymbol(card.Rank);
                char suit = "CDHS"[(int)card.Suit];
                Assert.AreEqual(rank + suit, code);
                StringAssert.DoesNotContain("T", code);
            }
            Assert.AreEqual(52, seen.Count);
            Assert.AreEqual("AS", VictoryScreen.AssetCode(Card.Parse("As")));
            Assert.AreEqual("10H", VictoryScreen.AssetCode(Card.Parse("Th")));
            Assert.AreEqual("QD", VictoryScreen.AssetCode(Card.Parse("Qd")));
            Assert.AreEqual("8C", VictoryScreen.AssetCode(Card.Parse("8c")));
        }

        [Test]
        public void BestFiveMatchesTheEvaluator()
        {
            Card[] hole = { Card.Parse("As"), Card.Parse("Ac") };
            Card[] board =
            {
                Card.Parse("Kd"), Card.Parse("Qh"), Card.Parse("Js"),
                Card.Parse("Th"), Card.Parse("2c")
            };

            IReadOnlyList<Card> five = VictoryScreen.BestFive(hole, board);

            Assert.AreEqual(5, five.Count);
            HandValue full = HandEvaluator.Evaluate(hole, board);
            HandValue picked = HandEvaluator.Evaluate(five);
            Assert.AreEqual(full.Score, picked.Score);
            Assert.AreEqual(HandCategory.Straight, picked.Category);
            CollectionAssert.AreEquivalent(
                new[] { "AC", "KD", "QH", "JS", "10H" },
                five.Select(VictoryScreen.AssetCode).ToArray());
        }

        [Test]
        public void ShortBoardDoesNotInventCards()
        {
            IReadOnlyList<Card> five = VictoryScreen.BestFive(
                new[] { Card.Parse("As"), Card.Parse("Kd") },
                new[] { Card.Parse("Qh") });
            Assert.IsEmpty(five);
        }

        [Test]
        public void MissingHoleDoesNotInventCards()
        {
            IReadOnlyList<Card> five = VictoryScreen.BestFive(
                null,
                new[]
                {
                    Card.Parse("As"), Card.Parse("Kd"), Card.Parse("Qh"),
                    Card.Parse("Js"), Card.Parse("Th")
                });
            Assert.IsEmpty(five);
        }

        [Test]
        public void DuplicateCardsAreUnavailable()
        {
            IReadOnlyList<Card> five = VictoryScreen.BestFive(
                new[] { Card.Parse("As"), Card.Parse("As") },
                new[]
                {
                    Card.Parse("Kd"), Card.Parse("Qh"), Card.Parse("Js"),
                    Card.Parse("Th"), Card.Parse("2c")
                });
            Assert.IsEmpty(five);
        }

        [Test]
        public void EqualSubsetsStillReturnOneBestFive()
        {
            // Two nines are the same kicker rank, so more than one five
            // shares the winning score. The plaque still shows one of them.
            Card[] hole = { Card.Parse("Ah"), Card.Parse("Ad") };
            Card[] board =
            {
                Card.Parse("Kh"), Card.Parse("Qd"), Card.Parse("Jc"),
                Card.Parse("9s"), Card.Parse("9c")
            };
            IReadOnlyList<Card> five = VictoryScreen.BestFive(hole, board);
            Assert.AreEqual(5, five.Count);
            Assert.AreEqual(HandEvaluator.Evaluate(hole, board).Score, HandEvaluator.Evaluate(five).Score);
        }

        [Test]
        public void MoneyUsesGroupingAndKeepsLargeIntegers()
        {
            Assert.AreEqual("$0", VictoryScreen.FormatMoney(0));
            Assert.AreEqual("$126", VictoryScreen.FormatMoney(126));
            Assert.AreEqual("$126,000", VictoryScreen.FormatMoney(126000));
            Assert.AreEqual("$126,000,000", VictoryScreen.FormatMoney(126000000));
            Assert.AreEqual("$126,000,000,000", VictoryScreen.FormatMoney(126000000000L));
            Assert.AreEqual("5", VictoryScreen.FormatGrouped(5));
            Assert.AreEqual("1,594", VictoryScreen.FormatGrouped(1594));
            Assert.AreEqual("$5,160", VictoryScreen.FormatMoney(5160));
        }

        [Test]
        public void TitleKeepsCasePunctuationAndUnicode()
        {
            Assert.AreEqual("Jt takes the table!", VictoryScreen.Title("Jt"));
            Assert.AreEqual("JT takes the table!", VictoryScreen.Title("JT"));
            Assert.AreEqual("J.T. takes the table!", VictoryScreen.Title("J.T."));
            Assert.AreEqual("Mary-Jane takes the table!", VictoryScreen.Title("Mary-Jane"));
            Assert.AreEqual("José takes the table!", VictoryScreen.Title("José"));
            Assert.AreEqual(
                "A Very Long Outlaw Name takes the table!",
                VictoryScreen.Title("  A Very Long Outlaw Name  "));
        }

        [Test]
        public void RosterNamesDropBlanksAndKeepOrder()
        {
            IReadOnlyList<string> names = VictoryScreen.RosterNames(
                new[] { "  Jt ", "", null, "Sam Six-Shot", "  ", "Billie" });
            CollectionAssert.AreEqual(
                new[] { "Jt", "Sam Six-Shot", "Billie" },
                names.ToArray());
            Assert.IsEmpty(VictoryScreen.RosterNames(null));
            Assert.IsEmpty(VictoryScreen.RosterNames(Array.Empty<string>()));
            Assert.IsNull(VictoryScreen.RosterLabel(null));
            Assert.AreEqual(
                "Rivals at the table: Sam Six-Shot, Billie",
                VictoryScreen.RosterLabel(new[] { "Sam Six-Shot", "Billie" }));
        }

        [Test]
        public void RosterRowsFollowTheDesignSheetSplit()
        {
            IReadOnlyList<IReadOnlyList<string>> five = VictoryScreen.RosterRows(
                new[] { "A", "B", "C", "D", "E" });
            Assert.AreEqual(2, five.Count);
            CollectionAssert.AreEqual(new[] { "A", "B", "C" }, five[0]);
            CollectionAssert.AreEqual(new[] { "D", "E" }, five[1]);

            IReadOnlyList<IReadOnlyList<string>> four = VictoryScreen.RosterRows(
                new[] { "A", "B", "C", "D" });
            Assert.AreEqual(2, four.Count);
            CollectionAssert.AreEqual(new[] { "A", "B" }, four[0]);
            CollectionAssert.AreEqual(new[] { "C", "D" }, four[1]);

            IReadOnlyList<IReadOnlyList<string>> three = VictoryScreen.RosterRows(
                new[] { "A", "B", "C" });
            Assert.AreEqual(1, three.Count);
            CollectionAssert.AreEqual(new[] { "A", "B", "C" }, three[0]);
        }

        [Test]
        public void GlyphsShareABaselineAndDoNotDrawSpace()
        {
            var metrics = SampleMetrics();
            VictoryGlyphLine line = VictoryScreen.Layout("Jt!", metrics, 0, 0);

            VictoryGlyphPlacement j = line.Placements[0];
            VictoryGlyphPlacement t = line.Placements[1];
            Assert.AreEqual("J.png", j.File);
            Assert.AreEqual("t.png", t.File);
            Assert.IsFalse(line.Placements.Any(p => p.Character == ' ' && p.Decorative));
            // J baseline 100, t baseline 80, shared baseline 100.
            // t sits 20px lower before its own offsetY of 2.
            Assert.AreEqual(0, j.Y, 0.01);
            Assert.AreEqual(22, t.Y, 0.01);
            Assert.AreEqual(j.X + 40, t.X, 0.01);
            Assert.AreEqual(1, line.Scale, 0.001);
        }

        [Test]
        public void SpaceAdvancesWithoutAnImage()
        {
            VictoryGlyphLine line = VictoryScreen.Layout("J t", SampleMetrics(), 0, 0);
            VictoryGlyphPlacement space = line.Placements[1];
            Assert.AreEqual(' ', space.Character);
            Assert.IsFalse(space.Decorative);
            Assert.IsNull(space.File);
            Assert.AreEqual(20, space.Width, 0.01);
            Assert.AreEqual(line.Placements[0].X + 40, space.X, 0.01);
            Assert.AreEqual(space.X + 20, line.Placements[2].X, 0.01);
        }

        [Test]
        public void UnsupportedCharactersStayAsSerifFallbacks()
        {
            VictoryGlyphLine line = VictoryScreen.Layout("Jé!", SampleMetrics(), 0, 0);
            VictoryGlyphPlacement missing = line.Placements[1];
            Assert.IsTrue(missing.Fallback);
            Assert.AreEqual('é', missing.Character);
            Assert.IsTrue(line.MixedFallback);
            Assert.IsFalse(line.AllFallback);
            Assert.AreEqual(3, line.Placements.Count);
        }

        [Test]
        public void LongLineScalesDownUniformlyAndNeverPastOne()
        {
            VictoryGlyphLine wide = VictoryScreen.Layout("JtJtJtJt", SampleMetrics(), 100, 0);
            Assert.Less(wide.Scale, 1);
            Assert.AreEqual(100, wide.Width, 0.01);
            double ratio = wide.Placements[0].Width / wide.Placements[1].Width;
            Assert.AreEqual(30d / 28d, ratio, 0.001, "Source aspect of each glyph stays put.");

            VictoryGlyphLine roomy = VictoryScreen.Layout("Jt", SampleMetrics(), 4000, 4000);
            Assert.AreEqual(1, roomy.Scale, 0.001);
        }

        [Test]
        public void EmptyMetricsFallBackForTheWholeLine()
        {
            VictoryGlyphLine line = VictoryScreen.Layout("Jt takes the table!", null, 400, 80);
            Assert.IsTrue(line.AllFallback);
            Assert.AreEqual("Jt takes the table!".Length, line.Placements.Count);
            Assert.IsTrue(line.Placements.All(p => p.Character == ' ' || p.Fallback));
        }

        [Test]
        public void PillCapsScaleWithHeightAndDoNotSwap()
        {
            VictoryScreen.PillCaps(180, 140, 200, 50, out double left, out double right);
            Assert.AreEqual(45, left, 0.001);
            Assert.AreEqual(35, right, 0.001);

            VictoryScreen.PillCaps(180, 140, 0, 50, out left, out right);
            Assert.AreEqual(0, left, 0.001);
            Assert.AreEqual(0, right, 0.001);
        }

        private static Dictionary<char, VictoryGlyphMetric> SampleMetrics() =>
            new Dictionary<char, VictoryGlyphMetric>
            {
                ['J'] = Glyph("J.png", 30, 80, 40, 0, 100),
                ['t'] = Glyph("t.png", 28, 60, 32, 2, 80),
                ['!'] = Glyph("bang.png", 16, 80, 20, 0, 100),
                [' '] = new VictoryGlyphMetric { Advance = 20 }
            };

        private static VictoryGlyphMetric Glyph(
            string file, int width, int height, int advance, int offsetY, int baseline) =>
            new VictoryGlyphMetric
            {
                File = file,
                Width = width,
                Height = height,
                Advance = advance,
                OffsetY = offsetY,
                Baseline = baseline
            };
    }
}
