// Folding surrenders the pot. The player-loss cue belongs to a hand the
// player stayed in and lost — showdown or all-in — not to a fold.
//
// PresentHandResult used to fire PlayPlayerLoss whenever seat 0 finished
// the hand down chips, including a fold that paid the blinds or a bet.
//
// Run: node tools/fold-skips-loss-sound.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');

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

const handStart = slice(
  home,
  'case HandStarted started:',
  'case FlopDealt flop:',
  'HandStarted',
);
assert(
  handStart.includes('_playerFoldedThisHand = false'),
  'Home.razor: a new hand clears the remembered player fold',
);

const foldCase = slice(
  home,
  'case PlayerFolded foldedEvt:',
  'case PotAwarded',
  'PlayerFolded',
);
assert(
  /foldedEvt\.Seat == 0[\s\S]*_playerFoldedThisHand = true/.test(foldCase),
  'Home.razor: the player folding is remembered for the result cue',
);

const present = slice(
  home,
  'private void PresentHandResult(HandCompleted completed)',
  'PotAwarded mainAward',
  'PresentHandResult',
);
assert(
  /if \(stackChange < 0 && !_playerFoldedThisHand\)\s*PlayPlayerLoss\(\);/.test(present),
  'Home.razor: the lose cue plays on a chip loss only when the player did not fold',
);
assert(
  present.includes('PlayPlayerLoss()'),
  'Home.razor: a showdown or all-in loss still plays the lose cue',
);
