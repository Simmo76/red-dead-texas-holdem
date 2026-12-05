// A pot the player won must leave the win-amount certificate up until the
// player leaves it. The hand-compare strip must not advance into the poker
// coach on its own.
//
// Player report: from the "And the pot goes to…" strip, with no tap, the
// game opens the poker coach and there is no screen showing the amount.
// Auto-open inside the result hold: 209c573 (2026-10-25). .coach-open hides
// .victory-carousel (1e9c283, 2026-11-20), so that same turn never paints
// the amount. 5c62358 (2026-12-03) removed Back to Table, so Next Hand deals
// and the certificate cannot be brought back.
//
// The table still auto-opens today. This check stays red until
// OpenCoachAfterHand refuses a player win (or the hold skips the call).
// PostHandWinScreen.MayAutoOpenCoach is the rule.
//
// Run: node tools/win-amount-before-coach.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const coach = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.Coach.cs'), 'utf8');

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

// Losses may still auto-open. A player win must not: the certificate is
// the screen, and the coach button on it is how they ask for the review.
const refusesWin =
  /if\s*\(\s*_playerWonPot\s*\)\s*return\s*;/.test(autoOpen)
  || /if\s*\(\s*!_playerWonPot\s*\)[\s\S]{0,240}OpenCoachAfterHand\s*\(/.test(hold)
  || /if\s*\(\s*PostHandWinScreen\.MayAutoOpenCoach\s*\(/.test(autoOpen)
  || /if\s*\(\s*!PostHandWinScreen\.MayAutoOpenCoach\s*\(/.test(autoOpen);

assert(
  refusesWin,
  'a player win auto-opens the poker coach from the result hold ' +
    '(OpenCoachAfterHand, unconditional). The certificate is set in that ' +
    'same turn and .coach-open hides .victory-carousel, so the amount never ' +
    'appears. Refuse the open when _playerWonPot, or gate it with ' +
    'PostHandWinScreen.MayAutoOpenCoach.',
);

console.log('win-amount-before-coach: OK');
