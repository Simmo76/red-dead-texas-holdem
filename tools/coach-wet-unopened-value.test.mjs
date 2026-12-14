// Live coach must value-bet strong one-pair on wet boards when unopened
// (hand #3976: TPTK checked for a "free card"). Thin one-pair still checks.
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import assert from 'node:assert/strict';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const policy = readFileSync(
  join(root, 'Assets/Scripts/Engine/Coaching/LiveCoachFacingPolicy.cs'),
  'utf8',
);
const tests = readFileSync(
  join(root, 'Assets/Tests/EditMode/LiveCoachFacingPolicyTests.cs'),
  'utf8',
);

assert(
  /OnePairOpenValueEquityFloor\s*=\s*0\.65/.test(policy),
  'LiveCoachFacingPolicy: one-pair open value floor is 65%',
);
assert(
  policy.includes('equity < OnePairOpenValueEquityFloor'),
  'LiveCoachFacingPolicy: wet one-pair unopened bets require the open floor',
);
assert(
  !/BoardWet && shape\.HeroCategory <= HandCategory\.Pair\)\s*\n\s*return false;/.test(policy),
  'LiveCoachFacingPolicy: must not blanket-block all wet one-pair unopened bets',
);
assert(
  tests.includes('StrongTopPairOnWetBoardMayUnopenedValueBet'),
  'NUnit: hand #3976 TPTK on wet board must allow unopened value bet',
);
assert(
  tests.includes('ThinOnePairOnWetBoardStillBlocksUnopenedValueBet'),
  'NUnit: thin one-pair on wet board still checks',
);
assert(
  /PairedBoardTwoPairValueEquityFloor\s*=\s*0\.75/.test(policy),
  'LiveCoachFacingPolicy: paired-board two-pair floor is 75%',
);
assert(
  /PairedBoardTwoPairRiverValueEquityFloor\s*=\s*0\.58/.test(policy),
  'LiveCoachFacingPolicy: river paired-board two-pair floor is 58%',
);
assert(
  tests.includes('StrongTwoPairOnPairedBoardMayUnopenedValueBet'),
  'NUnit: hand #3981 QQ on paired board must allow unopened value bet',
);
assert(
  tests.includes('RiverQueensAndJacksMayUnopenedValueBetVsTwo'),
  'NUnit: river queens+jacks vs two must allow a small unopened value bet',
);
assert(
  tests.includes('OnePairOnPairedBoardStillBlocksUnopenedValueBet'),
  'NUnit: one pair on paired board still checks',
);
assert(
  policy.includes('IsPlayingBoardPair'),
  'LiveCoachFacingPolicy: playing-board-pair shape is named',
);
assert(
  policy.includes('!shape.HasStrongBoardPairKicker || shape.FacingRaise'),
  'LiveCoachFacingPolicy: board-pair-only folds weak kickers and all raises',
);
assert(
  policy.includes('BoardPairIsTop'),
  'LiveCoachFacingPolicy: Ace/King kicker only counts on the top board pair',
);
assert(
  tests.includes('PlayingBoardPairFacingBetFoldsEvenWhenEquityClearsPotOdds'),
  'NUnit: hand #3989 board-pair kickers must fold vs a bet',
);
assert(
  tests.includes('AceKickerOnBoardPairCallsWhenPriced'),
  'NUnit: Ace kicker on a top board pair calls a good price',
);
assert(
  tests.includes('Hand4136AceHighUnderpairBoardPairFoldsFacingBet'),
  'NUnit: hand #4136 underpair board threes must fold ace-high',
);
assert(
  tests.includes('OpenEndedStraightDrawIsNotTreatedAsAir'),
  'NUnit: open-ended straight draws are not air',
);
assert(
  tests.includes('OpenEnderOnPairedBoardCallsWhenPriced'),
  'NUnit: open-enders on a paired board still call when priced',
);
assert(
  tests.includes('HighCardIsNeverAnUnopenedValueBet'),
  'NUnit: king-high must not unopened-bet for value',
);
assert(
  tests.includes('PairedBoardTwoPairAtSeventyThreeStillChecks'),
  'NUnit: paired-board two pair at 73% still under the 75% floor',
);

console.log('coach-wet-unopened-value: ok');
