// SKIP stays beside NEXT only while spectating; hide it on the hand-compare
// strip when the player did not fold.
// Run: node tools/hide-skip-showdown.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

assert(home.includes('ShowStepwiseSkip'), 'Home.razor: ShowStepwiseSkip property present');
assert(
  /@if \(ShowStepwiseSkip\)[\s\S]*?action-skip\.png/.test(home),
  'Home.razor: Skip plaque gated on ShowStepwiseSkip',
);
assert(
  /ShowStepwiseSkip[\s\S]*?Folded: true/.test(home),
  'Home.razor: folded spectating keeps step-wise Skip',
);
assert(
  /ShowStepwiseSkip[\s\S]*?!ShowShowdownCompare/.test(home),
  'Home.razor: hand-compare strip hides Skip for live players',
);

console.log('hide-skip-showdown: OK');