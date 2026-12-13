using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using CinematicPoker.Engine.Simulation;

namespace CinematicPoker.Simulation
{
    /// <summary>
    /// Console soak runner: plays automated AI-vs-AI poker and verifies engine
    /// invariants. Usage:
    ///   dotnet run [hands] [seed] [equityIterations] [markdownLogPath]
    ///   dotnet run --coach-audit [hands] [seed] [adviceEquityIterations] [markdownPath]
    /// </summary>
    public static class Program
    {
        public static int Main(string[] args)
        {
            if (args.Length > 0 && string.Equals(args[0], "--coach-audit", StringComparison.OrdinalIgnoreCase))
                return RunCoachAudit(args);

            int hands = args.Length > 0 ? int.Parse(args[0]) : 10000;
            int seed = args.Length > 1 ? int.Parse(args[1]) : 42;
            int equityIterations = args.Length > 2 ? int.Parse(args[2]) : 60;
            string markdownPath = args.Length > 3 ? args[3] : null;

            Console.WriteLine($"Running {hands} hands (seed {seed}, {equityIterations} equity iterations)...");
            if (!string.IsNullOrEmpty(markdownPath))
                Console.WriteLine($"Hand log markdown: {Path.GetFullPath(markdownPath)}");

            var sw = Stopwatch.StartNew();
            HandSequenceLog handLog = !string.IsNullOrEmpty(markdownPath) ? new HandSequenceLog() : null;

            try
            {
                SimulationResult result = SimulationRunner.Run(
                    hands, seed, equityIterations, Console.WriteLine, handLog);
                sw.Stop();

                if (handLog != null)
                {
                    string fullPath = Path.GetFullPath(markdownPath);
                    Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? ".");
                    using (var writer = new StreamWriter(fullPath, false))
                        handLog.WriteMarkdown(writer, seed, hands, result);
                    Console.WriteLine($"Wrote {handLog.Hands.Count} hands to {fullPath}");
                }

                Console.WriteLine();
                Console.WriteLine($"PASS in {sw.Elapsed.TotalSeconds:F1}s — all invariants held.");
                Console.WriteLine(result);
                Console.WriteLine();
                Console.WriteLine("Winning hand categories at showdown:");
                foreach (var kv in result.WinningCategories)
                    Console.WriteLine($"  {kv.Key,-15} {kv.Value}");
                return 0;
            }
            catch (Exception ex)
            {
                sw.Stop();
                Console.Error.WriteLine($"FAIL after {sw.Elapsed.TotalSeconds:F1}s: {ex}");
                return 1;
            }
        }

        private static int RunCoachAudit(string[] args)
        {
            int hands = args.Length > 1 ? int.Parse(args[1]) : 200;
            int seed = args.Length > 2 ? int.Parse(args[2]) : 42;
            int adviceEquity = args.Length > 3 ? int.Parse(args[3]) : 120;
            string markdownPath = args.Length > 4 ? args[4] : null;

            Console.WriteLine(
                $"Coach audit: {hands} hands (seed {seed}, {adviceEquity} advice equity iterations)...");

            var sw = Stopwatch.StartNew();
            try
            {
                CoachAuditResult audit = CoachAudit.Run(
                    hands, seed, aiEquityIterations: 30, adviceEquityIterations: adviceEquity);
                sw.Stop();

                int fails = audit.Fails.Count();
                int reviews = audit.Reviews.Count();
                Console.WriteLine(
                    $"Scored {audit.SpotsScored} spots in {sw.Elapsed.TotalSeconds:F1}s — "
                    + $"{fails} fail, {reviews} review.");

                if (!string.IsNullOrEmpty(markdownPath))
                {
                    string fullPath = Path.GetFullPath(markdownPath);
                    string dir = Path.GetDirectoryName(fullPath);
                    if (!string.IsNullOrEmpty(dir))
                        Directory.CreateDirectory(dir);
                    using (var writer = new StreamWriter(fullPath, false))
                        audit.WriteMarkdown(writer);
                    Console.WriteLine($"Wrote review gallery to {fullPath}");
                }
                else
                {
                    audit.WriteMarkdown(Console.Out, reviewCap: 20);
                }

                if (fails > 0)
                {
                    Console.Error.WriteLine($"FAIL: {fails} coach roast lint violation(s).");
                    return 1;
                }

                Console.WriteLine("PASS — no Fail-severity coach roast flags.");
                return 0;
            }
            catch (Exception ex)
            {
                sw.Stop();
                Console.Error.WriteLine($"FAIL after {sw.Elapsed.TotalSeconds:F1}s: {ex}");
                return 1;
            }
        }
    }
}
