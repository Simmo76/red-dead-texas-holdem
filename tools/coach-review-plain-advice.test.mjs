// Hand Review priced lessons must tell a new player what to do, in chance-of-
// winning language. Equity, break-even, and "our estimate" are not practical
// advice on the review card.
// ?coachpreview=1&coachshortcall=1 opens the weak turn-call review.
// Run: node tools/coach-review-plain-advice.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const coach = readFileSync(join(root, 'Assets/Scripts/Engine/Coaching/DecisionCoach.cs'), 'utf8');
const razor = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const preview = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.Coach.cs'), 'utf8');
const fixtures = readFileSync(join(root, 'Assets/Scripts/Engine/Coaching/CoachFixtures.cs'), 'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

assert(
  coach.includes('You should have folded '),
  'DecisionCoach: a short call tells the player they should have folded',
);
assert(
  coach.includes('Your chance of winning was about '),
  'DecisionCoach: priced lessons name the chance of winning',
);
assert(
  coach.includes('This call paid if you won about ') && coach.includes('% of the time.'),
  'DecisionCoach: a right call says the needed percent was a chance of winning',
);
assert(
  !coach.includes('you only needed about ') && !coach.includes('calling needed about '),
  'DecisionCoach: a needed percent must say it was a chance of winning, not a bare percent',
);
assert(
  !coach.includes('% equity to break even') && !coach.includes('assuming no further betting'),
  'DecisionCoach: review copy must not recite equity or break-even',
);
assert(
  !coach.includes('at a favourable price'),
  'DecisionCoach: a right call is not described as a favourable price',
);
assert(
  razor.includes('Chance of winning:') && razor.includes('Needed to win:'),
  'Home.razor: key decision uses chance-of-winning labels',
);
assert(
  !razor.includes('Estimated share:') && !razor.includes('Break-even:'),
  'Home.razor: key decision must not label equity or break-even',
);
assert(
  /_coachPreviewShortCall\s*=\s*uri\.Contains\("coachshortcall=1"/.test(preview),
  'coachshortcall=1 is the preview hook',
);
assert(
  preview.includes('CoachFixtures.ShortTurnCall()') && fixtures.includes('ShortTurnCall()'),
  'coachshortcall=1 reviews the weak turn call',
);

console.log('coach-review-plain-advice: OK');
