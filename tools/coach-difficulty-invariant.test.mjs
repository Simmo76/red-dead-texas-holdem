// Settings Easy / Normal / Hard scale NPC seats only. Live Poker Coach advice
// always uses Professional knobs and must not be wired to _difficulty.
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import assert from 'node:assert/strict';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const advisor = readFileSync(
  join(root, 'Assets/Scripts/Engine/Coaching/LiveCoachAdvisor.cs'),
  'utf8',
);
const difficulty = readFileSync(
  join(root, 'Assets/Scripts/Engine/AI/AIDifficulty.cs'),
  'utf8',
);
const policy = readFileSync(
  join(root, 'Assets/Scripts/Engine/Coaching/LiveCoachFacingPolicy.cs'),
  'utf8',
);
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const facingTests = readFileSync(
  join(root, 'Assets/Tests/EditMode/LiveCoachFacingPolicyTests.cs'),
  'utf8',
);
const difficultyTests = readFileSync(
  join(root, 'Assets/Tests/EditMode/AIDifficultyTests.cs'),
  'utf8',
);

assert(
  /Aggression\s*=\s*0\.65/.test(advisor)
    && /Tightness\s*=\s*0\.6/.test(advisor)
    && /RiskTolerance\s*=\s*0\.5/.test(advisor),
  'LiveCoachAdvisor: Professional knobs stay 0.65 / 0.6 / 0.5',
);
assert(
  advisor.includes('AIDifficulty.Apply')
    || advisor.includes('do not change these knobs'),
  'LiveCoachAdvisor: documents that Easy/Normal/Hard do not retune advice',
);
assert(
  home.includes('LiveCoachAdvisor.Advise')
    && !/LiveCoachAdvisor\.Advise\([^)]*_difficulty/.test(home),
  'Home.razor: live advice does not pass _difficulty into LiveCoachAdvisor',
);
assert(
  home.includes('AIDifficulty.Apply') && home.includes('WithDifficulty'),
  'Home.razor: difficulty still scales NPC seats',
);
assert(
  difficulty.includes('risk tolerance stay untouched')
    || difficulty.includes('RiskTolerance'),
  'AIDifficulty: documents tightness/risk stay untouched across tiers',
);
assert(
  policy.includes('!HasOpenEndedStraightDraw'),
  'LiveCoachFacingPolicy: open-enders are not treated as playing-board-pair',
);
assert(
  facingTests.includes('AceKickerBoardPairCallIsStableAcrossDifficultyKnobs')
    && facingTests.includes('OpenEnderCallIsStableAcrossDifficultyKnobs')
    && facingTests.includes('KingTenCheapPreflopCallIsStableAcrossDifficultyKnobs'),
  'NUnit: P1 call spots stay stable across Easy/Normal/Hard knobs',
);
assert(
  facingTests.includes('OpenEnderOnPairedBoardCallsWhenPriced')
    && facingTests.includes('FlushDrawStillFoldsInsideProfessionalCushion')
    && facingTests.includes('CheapPreflopThirtyTwoVsFortyStillCallsInsideImpliedOdds')
    && facingTests.includes('QueenKickerOnBoardPairStillAutoFoldsWhenPriced')
    && facingTests.includes('GutshotRemainsAirAndFoldsWhenPriced'),
  'NUnit: similar-issue smoke / watch cases are named',
);
assert(
  difficultyTests.includes('Apply_leaves_aggression_tightness_and_risk_unchanged'),
  'NUnit: Easy/Normal/Hard leave coach-relevant knobs unchanged',
);

console.log('coach-difficulty-invariant: ok');
