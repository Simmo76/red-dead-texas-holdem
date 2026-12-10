// Live coach must not "raise for value" on a cheap call with coin-flip equity.
// Policy lives in LiveCoachFacingPolicy; Home.razor must call it.
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import assert from 'node:assert/strict';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const policy = readFileSync(
  join(root, 'Assets/Scripts/Engine/Coaching/LiveCoachFacingPolicy.cs'),
  'utf8',
);
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const tests = readFileSync(
  join(root, 'Assets/Tests/EditMode/LiveCoachFacingPolicyTests.cs'),
  'utf8',
);
const preview = readFileSync(
  join(root, 'tools/coach-value-raise-preview/index.html'),
  'utf8',
);

assert(
  /ValueRaiseEquityFloor\s*=\s*0\.55/.test(policy),
  'LiveCoachFacingPolicy: value-raise floor is 55%',
);
assert(
  policy.includes('equity >= ValueRaiseEquityFloor'),
  'LiveCoachFacingPolicy: raise requires the equity floor',
);
assert(
  home.includes('LiveCoachFacingPolicy.Decide'),
  'Home.razor: facing-bet path uses LiveCoachFacingPolicy.Decide',
);
assert(
  !/margin\s*>\s*0\.12\s*&&\s*legal\.CanRaise/.test(home),
  'Home.razor: must not raise on margin alone',
);
assert(
  tests.includes('CheapCallWithCoinFlipEquityCallsNotRaises'),
  'NUnit: T5o-style cheap call must assert Call',
);
assert(
  tests.includes('StrongTwoPairWithPriceSurplusRaisesForValue'),
  'NUnit: true favourite must still raise',
);
assert(
  preview.includes('CALL $16') && preview.includes('47%') && preview.includes('31%'),
  'preview: shows the reported T5o call spot',
);
assert(
  preview.includes('RAISE TO $80') && preview.includes('70%'),
  'preview: still shows a true value raise',
);

console.log('coach-value-raise-floor: ok');
