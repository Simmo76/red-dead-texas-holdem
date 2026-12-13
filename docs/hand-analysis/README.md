# Hand analysis logs

Ordered markdown transcripts of simulated hands for checking pot math, side pots, stack deltas, and chip conservation.

Each log lists hands in **strict play order** (sequential hand number). For every hand you get:

- Hole cards and board (full visibility — AI-vs-AI simulation only)
- Action sequence
- Pot awards with winning hand category and per-seat payouts
- Per-seat stack changes (should sum to zero)
- Total chips before/after the hand (should match)

## Regenerate

From the repo root:

```bash
cd DotNet
dotnet run --project CinematicPoker.Simulation -- \
  1000 42 60 ../docs/hand-analysis/hands-seed42-1000.md
```

Arguments: `hands`, `seed`, `equityIterations`, optional `markdownLogPath`.

Smaller sample (faster to skim):

```bash
dotnet run --project CinematicPoker.Simulation -- \
  100 42 60 ../docs/hand-analysis/hands-seed42-100.md
```

The simulation must pass all invariants before writing the file. If a hand fails conservation checks, the run aborts and no log is updated.

## Committed files

| File | Hands | Seed | Notes |
| --- | ---: | ---: | --- |
| [hands-seed42-100.md](./hands-seed42-100.md) | 100 | 42 | Quick manual review |
| [hands-seed42-1000.md](./hands-seed42-1000.md) | 1000 | 42 | Deeper spot checks |

Use a different seed or hand count when investigating a specific failure; keep the same seed to diff logs across engine versions.

## Poker Coach audit (review gallery)

The live advisor is `LiveCoachAdvisor` — the same method the table panel
calls. `CoachAudit` scores it at every AI-vs-AI decision:

- **Fail** flags are copy/action contradictions (river “free card”, air
  calls, cheap Ace-King folds, thin value raises). CI fails
  `CoachAuditTests.EightyHandsProduceNoFailRoasts` on any of these.
- **Review** flags are borderline judgement spots (high-equity checks, thin
  folds, one-pair bets). Dump them for a product pass instead of waiting to
  stumble on each line in play.

```bash
cd DotNet
dotnet run --project CinematicPoker.Simulation -- \
  --coach-audit 200 42 120 ../docs/hand-analysis/coach-audit.md
```

Arguments after `--coach-audit`: `hands`, `seed`, `adviceEquityIterations`,
optional markdown path. Omit the path to print a short gallery to stdout.

Do not commit the generated gallery unless you are documenting a specific
roast; regenerate when reviewing a new engine tip.
