using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CinematicPoker.Engine.AI;
using CinematicPoker.Engine.Coaching;
using CinematicPoker.Engine.Poker;

namespace CinematicPoker.Engine.Simulation
{
    public sealed class CoachAuditSpot
    {
        public int HandNumber;
        public int Seat;
        public HandPhase Street;
        public string Hole;
        public string Board;
        public LiveCoachAdvice Advice;
        public IReadOnlyList<RoastFlag> Flags;
        public long Pot;
        public long ToCall;
    }

    public sealed class CoachAuditResult
    {
        public int Hands;
        public int Seed;
        public int AdviceEquityIterations;
        public int SpotsScored;
        public SimulationResult Simulation;
        public readonly List<CoachAuditSpot> Spots = new List<CoachAuditSpot>();

        public IEnumerable<CoachAuditSpot> Fails =>
            Spots.Where(s => s.Flags.Any(f => f.Severity == RoastSeverity.Fail));

        public IEnumerable<CoachAuditSpot> Reviews =>
            Spots.Where(s => s.Flags.Any(f => f.Severity == RoastSeverity.Review)
                             && s.Flags.All(f => f.Severity != RoastSeverity.Fail));

        public Dictionary<string, int> FlagCounts()
        {
            var counts = new Dictionary<string, int>();
            foreach (CoachAuditSpot spot in Spots)
            {
                foreach (RoastFlag flag in spot.Flags)
                {
                    counts.TryGetValue(flag.Id, out int n);
                    counts[flag.Id] = n + 1;
                }
            }
            return counts;
        }

        public void WriteMarkdown(TextWriter writer, int reviewCap = 80)
        {
            writer.WriteLine("# Poker Coach audit");
            writer.WriteLine();
            writer.WriteLine("Same live advisor the table uses (`LiveCoachAdvisor`), run on every AI-vs-AI decision.");
            writer.WriteLine("**Fail** flags are copy/action contradictions — CI fails the soak on any of these.");
            writer.WriteLine("**Review** flags are borderline judgement spots for a product pass, grouped so you can scan a corpus instead of waiting to stumble on each line in play.");
            writer.WriteLine();
            writer.WriteLine("- Hands: **" + Hands + "**");
            writer.WriteLine("- Seed: **" + Seed + "**");
            writer.WriteLine("- Advice equity iterations: **" + AdviceEquityIterations + "**");
            writer.WriteLine("- Spots scored: **" + SpotsScored + "**");
            writer.WriteLine("- Fail spots: **" + Fails.Count() + "**");
            writer.WriteLine("- Review spots (uncapped): **" + Reviews.Count() + "**");
            writer.WriteLine();
            writer.WriteLine("## Flag counts");
            writer.WriteLine();
            Dictionary<string, int> counts = FlagCounts();
            if (counts.Count == 0)
            {
                writer.WriteLine("_None._");
            }
            else
            {
                foreach (var kv in counts.OrderByDescending(p => p.Value))
                    writer.WriteLine("- `" + kv.Key + "`: " + kv.Value);
            }

            writer.WriteLine();
            writer.WriteLine("## Fail (must fix)");
            writer.WriteLine();
            List<CoachAuditSpot> fails = Fails.ToList();
            if (fails.Count == 0)
                writer.WriteLine("_None._");
            else
                foreach (CoachAuditSpot spot in fails)
                    WriteSpot(writer, spot);

            writer.WriteLine();
            writer.WriteLine("## Review queue");
            writer.WriteLine();
            List<CoachAuditSpot> reviews = Reviews
                .OrderByDescending(ReviewWeight)
                .Take(reviewCap)
                .ToList();
            if (reviews.Count == 0)
            {
                writer.WriteLine("_None._");
                return;
            }

            foreach (IGrouping<string, CoachAuditSpot> group in reviews.GroupBy(PrimaryReviewId))
            {
                writer.WriteLine("### `" + group.Key + "`");
                writer.WriteLine();
                foreach (CoachAuditSpot spot in group)
                    WriteSpot(writer, spot);
            }
        }

        private static string PrimaryReviewId(CoachAuditSpot spot) =>
            spot.Flags.First(f => f.Severity == RoastSeverity.Review).Id;

        private static int ReviewWeight(CoachAuditSpot spot)
        {
            int win = spot.Advice?.WinPercent ?? 0;
            int pot = spot.Advice?.PotOddsPercent ?? 0;
            int best = 0;
            foreach (RoastFlag flag in spot.Flags)
            {
                if (flag.Severity != RoastSeverity.Review) continue;
                int w = flag.Id switch
                {
                    "passive-high-equity-check" => win,
                    "paired-board-two-pair-check" => win,
                    "river-strong-check" => win,
                    "thin-fold" => win - pot,
                    "thin-call" => 20 - Math.Max(0, win - pot),
                    "one-pair-unopened-bet" => 100 - win,
                    _ => win
                };
                if (w > best) best = w;
            }
            return best;
        }

        private static void WriteSpot(TextWriter writer, CoachAuditSpot spot)
        {
            LiveCoachAdvice advice = spot.Advice;
            writer.WriteLine("**Hand " + spot.HandNumber + ", seat " + spot.Seat + ", "
                + spot.Street + "** — " + spot.Hole + " on " + (string.IsNullOrEmpty(spot.Board) ? "(preflop)" : spot.Board));
            writer.WriteLine();
            writer.Write("- **" + (advice?.ActionLabel ?? "?") + "**");
            writer.Write(" · " + (advice?.WinPercent ?? 0) + "% equity");
            if (advice != null && advice.PotOddsPercent.HasValue)
                writer.Write(" · " + advice.PotOddsPercent.Value + "% pot odds");
            writer.Write(" · pot $" + spot.Pot);
            if (spot.ToCall > 0) writer.Write(" · to call $" + spot.ToCall);
            writer.WriteLine();
            if (advice != null && !string.IsNullOrEmpty(advice.RationaleLead))
                writer.WriteLine("- Lead: " + advice.RationaleLead);
            foreach (RoastFlag flag in spot.Flags)
                writer.WriteLine("- `" + flag.Id + "` (" + flag.Severity + "): " + flag.Message);
            writer.WriteLine();
        }
    }

    /// <summary>
    /// Replays AI-vs-AI hands and scores the live coach at every decision.
    /// Product owners review the markdown queue; CI fails on any Fail flag.
    /// </summary>
    public static class CoachAudit
    {
        public static CoachAuditResult Run(
            int hands,
            int seed,
            int aiEquityIterations = 30,
            int adviceEquityIterations = 80)
        {
            var result = new CoachAuditResult
            {
                Hands = hands,
                Seed = seed,
                AdviceEquityIterations = adviceEquityIterations
            };
            var adviceRng = new Random(seed ^ 0xC0A5);

            result.Simulation = SimulationRunner.Run(
                hands,
                seed,
                aiEquityIterations,
                log: null,
                handLog: null,
                beforeAction: (game, ctx) =>
                {
                    result.SpotsScored++;
                    var captured = CloneContext(ctx, adviceEquityIterations);
                    LiveCoachAdvice advice;
                    try
                    {
                        advice = LiveCoachAdvisor.Advise(captured, adviceRng);
                    }
                    catch (Exception ex)
                    {
                        result.Spots.Add(new CoachAuditSpot
                        {
                            HandNumber = game.HandNumber,
                            Seat = game.CurrentSeat,
                            Street = ctx.Street,
                            Hole = FormatCards(ctx.HoleCards),
                            Board = FormatCards(ctx.Board),
                            Pot = ctx.Pot,
                            ToCall = ctx.ToCall,
                            Advice = null,
                            Flags = new[]
                            {
                                new RoastFlag
                                {
                                    Id = "advisor-threw",
                                    Severity = RoastSeverity.Fail,
                                    Message = ex.GetType().Name + ": " + ex.Message
                                }
                            }
                        });
                        return;
                    }

                    if (advice == null) return;

                    IReadOnlyList<RoastFlag> flags = CoachRoastLint.Check(advice, captured);
                    if (flags.Count == 0) return;

                    result.Spots.Add(new CoachAuditSpot
                    {
                        HandNumber = game.HandNumber,
                        Seat = game.CurrentSeat,
                        Street = ctx.Street,
                        Hole = FormatCards(ctx.HoleCards),
                        Board = FormatCards(ctx.Board),
                        Pot = ctx.Pot,
                        ToCall = ctx.ToCall,
                        Advice = advice,
                        Flags = flags
                    });
                });

            return result;
        }

        private static DecisionContext CloneContext(DecisionContext ctx, int equityIterations)
        {
            return new DecisionContext
            {
                HoleCards = ctx.HoleCards,
                Board = ctx.Board,
                Street = ctx.Street,
                Pot = ctx.Pot,
                ToCall = ctx.ToCall,
                Stack = ctx.Stack,
                BigBlind = ctx.BigBlind,
                CurrentBet = ctx.CurrentBet,
                Legal = ctx.Legal,
                OpponentsInHand = ctx.OpponentsInHand,
                PlayersBehind = ctx.PlayersBehind,
                OpponentModel = ctx.OpponentModel,
                EquityIterations = equityIterations
            };
        }

        private static string FormatCards(IReadOnlyList<Card> cards)
        {
            if (cards == null || cards.Count == 0) return "";
            var parts = new string[cards.Count];
            for (int i = 0; i < cards.Count; i++)
                parts[i] = cards[i].ToString();
            return string.Join(" ", parts);
        }
    }
}
