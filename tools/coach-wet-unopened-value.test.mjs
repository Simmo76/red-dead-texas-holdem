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
  tests.includes('StrongTwoPairOnPairedBoardMayUnopenedValueBet'),
  'NUnit: hand #3981 QQ on paired board must allow unopened value bet',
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
  policy.includes('shape.IsAir || shape.IsPlayingBoardPair || shape.IsWeakOnePair'),
  'LiveCoachFacingPolicy: weak one-pair folds like air vs a bet',
);
assert(
  tests.includes('PlayingBoardPairFacingBetFoldsEvenWhenEquityClearsPotOdds'),
  'NUnit: hand #3989 board-pair kickers must fold vs a bet',
);
assert(
  policy.includes('IsWeakOnePair'),
  'LiveCoachFacingPolicy: weak one-pair shape is named',
);
assert(
  tests.includes('BottomPairFacingBetFoldsEvenWhenEquityClearsPotOdds'),
  'NUnit: hand #4095 bottom pair must fold vs a river bet',
);
assert(
  tests.includes('TopPairFacingBetMayStillCallWhenEquityClearsPotOdds'),
  'NUnit: top pair may still call when equity clears pot odds',
);
assert(
  policy.includes('IsNonTopTwoPair'),
  'LiveCoachFacingPolicy: non-top two-pair shape is named',
);
assert(
  policy.includes('shape.IsNonTopTwoPair'),
  'LiveCoachFacingPolicy: non-top two-pair blocks value raises and unopened bets',
);
assert(
  tests.includes('NonTopTwoPairUnderAceDoesNotValueRaise'),
  'NUnit: hand #4110 Q4 under Ace must not value-raise',
);
assert(
  tests.includes('TopTwoPairWithAceMayStillValueRaise'),
  'NUnit: Aces-up two pair may still value-raise',
);

console.log('coach-wet-unopened-value: ok');
