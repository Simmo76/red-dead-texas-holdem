// ?advicepreview=1 deep link for live Poker Coach beginner-odds QA.
// Run: node tools/advice-preview.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

assert(home.includes('advicepreview=1'), 'Home.razor: ?advicepreview=1 hook present');
assert(home.includes('LiveCoachOddsCopy.WinChanceLabel'), 'advice preview uses beginner coach labels');
assert(home.includes('FoldFacingBetRationale'), 'advice preview shows facing-bet copy');

console.log('advice-preview.test: ok');