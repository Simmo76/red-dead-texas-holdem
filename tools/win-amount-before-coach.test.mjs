// A finished hand must leave its result up until the player leaves it.
// The hand-compare strip must not advance into the poker coach on its own.
//
// Player report: from the "And the pot goes to…" strip, with no tap, the
// game opens the poker coach and there is no screen showing the amount.
// The same jump still happened on a loss: Hand Review covered the opponent
// pot window before NEXT HAND. Auto-open inside the result hold: 209c573
// (2026-10-25). .coach-open hides .banner and .victory-carousel (1e9c283,
// 2026-11-20), so that same turn never paints the result. 5c62358
// (2026-12-03) removed Back to Table, so Next Hand deals and the window
// cannot be brought back.
//
// OpenCoachAfterHand must refuse every result. PostHandWinScreen.MayAutoOpenCoach
// is the rule: the window stays until the player leaves it.
//
// Run: node tools/win-amount-before-coach.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const coach = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.Coach.cs'), 'utf8');
const rule = readFileSync(join(root, 'Assets/Scripts/Engine/Coaching/PostHandWinScreen.cs'), 'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

function slice(source, startNeedle, endNeedle, label) {
  const start = source.indexOf(startNeedle);
  assert(start >= 0, label + ': missing ' + startNeedle);
  const end = source.indexOf(endNeedle, start + startNeedle.length);
  assert(end > start, label + ': missing ' + endNeedle);
  return source.slice(start, end);
}

const hold = slice(
  home,
  'Hold on the win/lose banner',
  'while (token == _loopToken && !_skipRequested)',
  'result hold',
);
const autoOpen = slice(
  coach,
  'private async Task OpenCoachAfterHand()',
  'private void NoteCoachHandReady()',
  'OpenCoachAfterHand',
);

assert(
  hold.includes('_awaitingNextHand = true'),
  'result hold still waits for NEXT HAND',
);
assert(
  home.includes('banner-amount'),
  'win certificate still renders the dollar amount',
);

// A win and a loss both stay on their result window. The coach button on
// that window is how the player asks for the review.
const refusesOpen =
  /if\s*\(\s*!PostHandWinScreen\.MayAutoOpenCoach\s*\(/.test(autoOpen)
  || /if\s*\(\s*PostHandWinScreen\.MayAutoOpenCoach\s*\(/.test(autoOpen);

assert(
  refusesOpen,
  'the result hold auto-opens the poker coach (OpenCoachAfterHand, ' +
    'unconditional). The window is set in that same turn and .coach-open ' +
    'hides .banner and .victory-carousel, so the result never appears. ' +
    'Gate the open with PostHandWinScreen.MayAutoOpenCoach.',
);

const may = rule.match(/public static bool MayAutoOpenCoach[\s\S]*?return\s+false\s*;/);
assert(
  may && !/return\s+true\s*;/.test(may[0]),
  'MayAutoOpenCoach still returns true for a loss (first two hands, or ' +
    'every hand). Hand Review then covers the pot window before NEXT HAND.',
);

console.log('win-amount-before-coach: OK');
