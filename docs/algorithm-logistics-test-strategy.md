# Algorithm logistics — test harness & unit-test strategy

How we keep **poker engine logistics** (money, cards, turn order, pots, legal
actions) stable when the web client, AI, and presentation change — and how we
**grow player trust** through testable, auditable behaviour.

Companion doc: [`testing-and-regression-plan.md`](testing-and-regression-plan.md)
(runnable harness and CI). This document defines **what to protect**, **how to
test it**, and **when every change must add tests**.

---

## 1. What “algorithm logistics” means here

Logistics are the **non-negotiable rules** the engine must satisfy every hand.
They are independent of UI, 3D, or platform. If logistics break, players lose
trust even when the table looks correct.

| Domain | Responsibility | Primary code | Primary tests |
|--------|----------------|--------------|---------------|
| **Deck & RNG** | 52 unique cards; deterministic shuffle per seed; no duplicate deals | `Deck`, `PokerGame` | `DeckTests` |
| **Blinds & rotation** | HU vs multi-way blind order; button moves clockwise | `PokerGame`, betting round | `BettingRuleTests` |
| **Action legality** | Only eligible seats act; `LegalActions` is the sole source of truth | `PokerGame.GetLegalActions` | `BettingRuleTests`, `PlayerTrustSurfaceTests` |
| **Pot & side pots** | Main pot, side pots, call prices, awards | Pot logic in round | `PotTests`, `SidePotCallPriceTests` |
| **Showdown** | Hand ranking, split pots, fold wins | `HandEvaluator` | `HandEvaluatorTests` |
| **Money conservation** | `TotalChipsInPlay` constant for the session; per-hand before == after | `PokerGame`, `SimulationRunner` | `GameFlowTests`, `SimulationTests` |
| **AI decisions** | NPC actions must always be legal | `PokerDecisionEngine`, `AIPlayer` | `AITests`, soak in `SimulationRunner` |
| **Session flow** | Save/restore hand & button; elimination | `PokerGame` | `GameFlowTests` |
| **Audit & export** | Hand CSV, coach alignment, telemetry schema | `HandSequenceLog`, telemetry | `HandSequenceLogCsvTests`, `TelemetryTests` |
| **Live coach** | Same “What would AI do?” read on the table and in batch; copy cannot invent a street or contradict the numbers | `LiveCoachAdvisor`, `CoachRoastLint`, `CoachAudit` | `CoachRoastLintTests`, `CoachAuditTests`, `LiveCoachFacingPolicyTests` |

The **authoritative runtime checker** for many of these invariants is
`SimulationRunner` (`Assets/Scripts/Engine/Simulation/SimulationRunner.cs`):

- No duplicate cards in a hand  
- No negative stacks  
- No decision deadlocks (bounded decisions per hand)  
- Only seats that `CanStillAct` are asked to act  
- Money conserved every hand and between hands  
- Every completed hand awards at least one pot  

The **10k-hand** NUnit test (`SimulationTests.TenThousandHandsSimulation`) runs
this checker at scale. The **500-hand** test is the default fast soak in CI.

---

## 2. Harness tiers

### Tier A — Full regression (CI gate)

```bash
tools/run-harness.sh
```

Engine (all NUnit) → every `tools/*.test.mjs` → branch-preview policy → shell
acceptance. **Required green before merge** (`regression-tests.yml`).

### Tier B — Algorithm logistics (local, ~1–3 min)

```bash
tools/run-algorithm-harness.sh
```

Runs the **engine suite excluding the 10k simulation** by default. Use this
after any change under `Assets/Scripts/Engine/` or `Assets/Tests/EditMode/`.

```bash
# Include the 10k soak (several minutes):
RUN_SIMULATION_10K=1 tools/run-algorithm-harness.sh
```

### Tier C — Simulation soak only

```bash
dotnet test DotNet/CinematicPoker.Engine.Tests/CinematicPoker.Engine.Tests.csproj \
  --filter "Category=Simulation"
```

Use before merging large AI, pot, or `PokerGame` refactors, or when fixing a
money-conservation bug.

### Tier D — Web logic (no engine)

```bash
node tools/<feature>.test.mjs
```

Table lineup, frame governor, pixel budget, toolbar acceptance — see
[`testing-and-regression-plan.md`](testing-and-regression-plan.md). Web changes
must not reimplement betting rules; if JS starts encoding poker logic, **move
it to the engine and add NUnit instead**.

---

## 3. Unit-test creation strategy (baked-in workflow)

Every PR that touches logistics **must** extend tests in the same PR. Agents and
humans follow the same rules (see `.cursor/rules/algorithm-unit-tests.mdc`).

### 3.1 Decision tree

```
Did you change Assets/Scripts/Engine/** or betting/pot/showdown behaviour?
├─ YES → Add or extend NUnit in Assets/Tests/EditMode/
│         ├─ Single rule edge case? → One fixture method + TestHelpers rigged game
│         ├─ Cross-cutting invariant? → Assert on events via TestHelpers.Record(game)
│         └─ AI / fuzz behaviour? → Seeded loop; use SimulationRunner if multi-hand
└─ NO → Did you change wwwroot/js with pure logic?
          ├─ YES → Export functions; add tools/<name>.test.mjs
          └─ NO → UI/asset only? → toolbar-acceptance or manual smoke (document in PR)
```

### 3.2 Naming and structure (engine)

- **File**: `Assets/Tests/EditMode/<Area>Tests.cs` (match existing areas).
- **Fixture**: one class per subsystem; method name describes behaviour
  (`SixPlayerBlindOrderWorks`, not `Test1`).
- **Arrange**: `TestHelpers.CreateGame(stacks, deck?, rules?, seed)` — prefer
  **rigged decks** for deterministic edge cases.
- **Act**: `game.SubmitAction(...)` or `SimulationRunner.Run(...)`.
- **Assert**: state **and** event stream when logistics matter (`EventsOf<T>`).
- **Regression**: bug-fix tests include a one-line comment: `// Regression: PR #NNN`.

Snippet template: [`docs/templates/engine-unit-test.snippet.cs`](templates/engine-unit-test.snippet.cs)

### 3.3 Naming and structure (web)

Follow [`testing-and-regression-plan.md`](testing-and-regression-plan.md) §
“Adding a web unit test module”. Snippet:
[`docs/templates/web-unit-test.snippet.mjs`](templates/web-unit-test.snippet.mjs)

### 3.4 What “done” means for a logistics change

1. `tools/run-algorithm-harness.sh` passes locally.  
2. If AI/pots/game core changed: consider `RUN_SIMULATION_10K=1` once.  
3. Full `tools/run-harness.sh` before push (matches CI).  
4. PR description lists **invariants touched** and **new/updated test files**.

---

## 4. Invariant checklist (do not break)

Use this when reviewing diffs. Any new failure mode should gain a dedicated
test.

| ID | Invariant | Enforced by |
|----|-----------|-------------|
| L1 | 52-card deck; shuffle bijection; seed-deterministic | `DeckTests`, simulation |
| L2 | No duplicate card index in a single hand | `DeckTests`, `SimulationRunner` |
| L3 | `TotalChipsInPlay` == stacks + pot (when round active) | `PlayerTrustSurfaceTests` |
| L4 | Per-hand and session money conservation | `SimulationRunner`, `GameFlowTests` |
| L5 | Correct blind posting and HU vs 6-max order | `BettingRuleTests` |
| L6 | Only `CanStillAct` seats receive `CurrentSeat` | `SimulationRunner` |
| L7 | `GetLegalActions()` bounds match stack and street rules | `PlayerTrustSurfaceTests` |
| L8 | Submitted human/UI/AI actions ⊆ legal set | `AITests`, presentation uses `LegalActions` only |
| L9 | Side pot call prices and awards | `SidePotCallPriceTests`, `PotTests` |
| L10 | Hand evaluator ordering and split pots | `HandEvaluatorTests` |
| L11 | Coach / victory copy matches engine outcome | `VictoryCoachAlignmentTests` |
| L12 | Telemetry session sequence monotonic | `TelemetryTests` |
| L13 | Exported hand CSV reflects played hands | `HandSequenceLogCsvTests` |
| L14 | Live coach copy and action match street/shape facts (no river “free card”, no air calls, no cheap AK folds, no thin value raises) | `CoachRoastLintTests`, `CoachAuditTests` |

---

## 5. Player trust — test-backed opportunities

Trust is **perceived fairness + explainability**. Current tests already support
several pillars; the roadmap below adds **measurable** trust without changing
game feel until product chooses to.

### 5.1 Already covered (keep green)

| Trust signal | Player-facing effect | Tests |
|--------------|---------------------|-------|
| No “phantom” chips | Stacks and pots always add up | L3–L4 |
| No impossible actions | Buttons match real rules | L7–L8, `ActionPanel` uses engine `LegalActions` |
| Reproducible shuffle (seeded) | Debug/replay fairness | `DeckTests.ShuffleWithSameSeedIsDeterministic` |
| NPC doesn’t cheat via illegal moves | AI fuzz legality | `AITests.DecisionEngineOnlyReturnsLegalActions` |
| Hand history export integrity | CSV for review / dispute | `HandSequenceLogCsvTests` |
| Analytics honesty | Session boundaries, sequence | `TelemetryTests` |

### 5.2 Recommended next tests (no UI required)

Prioritised backlog — implement as small EditMode tests when touching nearby
code:

1. **Action log replay** — Given a recorded `PokerEvent` list for one hand,
   recomputed chip totals match `PotAwarded` sums (strengthens dispute
   resolution). Extend `HandReviewTests` or add `HandReplayTrustTests`.
2. **Rake / fee hook** — If monetisation adds rake, **L4 must include rake
   destination** in `TotalChipsInPlay`; add explicit zero-rake conservation test
   today so rake never ships untested.
3. **Showdown reveal order** — Event order stable for UI animation; snapshot
   test on `ShowdownStarted` / hole-card reveal events.
4. **Difficulty disclosure** — `AIDifficultyTests` aligned with UI labels so
   “Hard” maps to documented profile parameters (no hidden strength).
5. **Equity display bounds** — Coach overlay uses `EquityCalculator`; property
   test equity ∈ [0,1] and increases when hero improves on river (extends
   `AITests` equity cases).
6. **Live coach roast corpus** — `CoachAudit.Run` already soaks 80 hands in
   CI (`CoachAuditTests`). After a player-reported inaccuracy, add a
   **Fail** rule in `CoachRoastLint` (if it is a copy/facts contradiction) or
   a **Review** heuristic (if it is a judgement call). Dump a gallery for
   product with:

   ```bash
   dotnet run --project DotNet/CinematicPoker.Simulation -- \
     --coach-audit 200 42 120 docs/hand-analysis/coach-audit.md
   ```

### 5.3 Trust UX (product; tests when built)

- **Provably fair seed display** — Show hand seed or hash in hand review;
   test that displayed seed matches `PokerGame` construction for that hand.
- **“Why did NPC do that?”** — Coach mode cites `DecisionContext`; golden-file
   test one spot per profile.
- **Post-hand chip delta line** — UI reads from events; NUnit already logs
   conservation in simulation — expose same delta in CSV (assert in export tests).

---

## 6. CI and merge policy

- **Regression harness** remains the single CI gate (see branch protection doc).
- **Do not** skip `SimulationTests` in CI without team agreement; the 500-hand
  test stays in the default filter; 10k remains `[Category("Simulation")]`.
- Optional future job: nightly `RUN_SIMULATION_10K=1` on `main` (not required for
  this strategy doc).

---

## 7. Quick reference for agents

| I changed… | Run | Add test in… |
|------------|-----|--------------|
| Engine poker rules | `tools/run-algorithm-harness.sh` | `Assets/Tests/EditMode/` |
| AI profiles / equity | Algorithm harness + consider 10k | `AITests`, `AIDifficultyTests` |
| Hand export / coach | Algorithm harness | `HandSequenceLogCsvTests`, `CoachRoastLintTests`, `CoachAuditTests` |
| Telemetry | Algorithm harness | `TelemetryTests` |
| Web table JS logic | `node tools/….test.mjs` | `wwwroot/js` + `tools/` |
| Toolbar / CSS only | `node tools/toolbar-acceptance.test.mjs` | acceptance file |

**Rule:** If you cannot point to an invariant ID (L1–L14) your change affects,
you probably need a design note before coding — logistics changes without
invariants are high risk.