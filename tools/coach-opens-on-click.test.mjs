// Hand Review opens only from a click on Poker Coach Feedback.
// A saved Post-hand Coach mode cannot open it or hide the button.
// Run: node tools/coach-opens-on-click.test.mjs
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

const afterHand = slice(
  coach,
  'private Task OpenCoachAfterHand()',
  'private void NoteCoachHandReady()',
  'OpenCoachAfterHand',
);
assert(
  !/OpenCoachReview\s*\(/.test(afterHand),
  'a finished hand still opens Hand Review by itself',
);

const load = slice(
  coach,
  'private async Task LoadCoachPersistence()',
  'private async Task BindCoachEscape()',
  'LoadCoachPersistence',
);
assert(
  !/loadMode/.test(load),
  'a saved Post-hand Coach mode is still applied',
);
assert(/loadHistory/.test(load), 'hand history is still loaded');

const canReview = slice(coach, 'private bool CanReview =>', 'private CompletedHandRecord ReviewableHand', 'CanReview');
assert(!/CoachMode\.Off/.test(canReview), 'CanReview still hides the button when the old mode was Off');

const openReview = slice(
  coach,
  'public async Task OpenCoachReview()',
  'CompletedHandRecord hand = _coachPreview',
  'OpenCoachReview',
);
assert(!/CoachMode\.Off/.test(openReview), 'OpenCoachReview still refuses a saved Off mode');

assert(
  /class="act ff review-hand cert-coach coach-act v-pill v-pill-sliced fold"[\s\S]*?@onclick="OpenCoachReview"/.test(home),
  'the opponent result window is missing Poker Coach Feedback',
);
assert(
  home.includes('fold_left_cap.png')
    && home.includes('fold_stretch_middle.png')
    && /coach-act-text">Poker Coach Feedback</.test(home),
  'result Poker Coach Feedback must use the fold capsule and shiny gold label',
);
assert(
  home.includes('Poker Coach Feedback'),
  'Poker Coach Feedback label is missing',
);

const pace = home.indexOf('id="settings-pace-label"');
const difficulty = home.indexOf('id="settings-difficulty-label"');
assert(pace >= 0 && difficulty > pace, 'DIFFICULTY should follow PACE in Settings');
assert(
  !home.slice(pace, difficulty).includes('POST-HAND COACH'),
  'Post-hand Coach is still between PACE and DIFFICULTY',
);

console.log('coach-opens-on-click: OK');
