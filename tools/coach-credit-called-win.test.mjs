// Hand Review must credit a river call the player already made, including
// after a raise, and must not label that credit ONE THING TO TRY.
// ?coachpreview=1&coachcallwin=1 opens the photographed trips hand.
// Run: node tools/coach-credit-called-win.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const razor = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const coach = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.Coach.cs'), 'utf8');
const service = readFileSync(join(root, 'Assets/Scripts/Engine/Coaching/HandReviewService.cs'), 'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

assert(
  razor.includes('_coachReview.LessonHeading'),
  'Hand Review binds the lesson kicker from the review',
);
assert(
  !razor.includes('>ONE THING TO TRY</p>'),
  'the lesson kicker is no longer a hard-coded ONE THING TO TRY',
);
assert(
  /_coachPreviewCallWin\s*=\s*uri\.Contains\("coachcallwin=1"/.test(coach),
  'coachcallwin=1 is the preview hook',
);
assert(
  coach.includes('CoachFixtures.TripsCallAfterRaiseWin()'),
  'coachcallwin=1 reviews the turn-raise river-call win',
);
assert(
  service.includes('WHAT WENT WELL') && service.includes('YOUR CALL'),
  'a credited call uses a heading other than ONE THING TO TRY',
);

console.log('coach-credit-called-win: OK');
