// Hand Review shows View Certificate only after the main player won the pot.
// The tap puts the certificate back and does not deal the next hand.
// ?coachpreview=1&coachwin=1 opens that screen without playing to a win.
// Run: node tools/coach-view-certificate.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const razor = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const coach = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.Coach.cs'), 'utf8');
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');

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

const gate = slice(
  coach,
  'private bool CoachCanViewCertificate =>',
  'private bool CoachAtShowdown =>',
  'CoachCanViewCertificate',
);
assert(gate.includes('_playerWonPot'), 'the button must require a pot the main player won');
assert(gate.includes('_banner != null'), 'the button must require the certificate banner');
assert(gate.includes('!_sessionOver'), 'a finished table has no hand certificate to reopen');

const actions = slice(razor, 'class="coach-actions"', 'class="coach-foot"', 'coach actions');
assert(
  /@if\s*\(\s*CoachCanViewCertificate\s*\)/.test(actions),
  'VIEW CERTIFICATE must be omitted when the main player did not win',
);
assert(actions.includes('VIEW CERTIFICATE'), 'the button label is VIEW CERTIFICATE');
assert(
  actions.includes('@onclick="ViewVictoryCertificate"'),
  'the button returns to the certificate',
);
assert(
  actions.includes('coach-view-cert') && actions.includes('bet_left_cap.png'),
  'VIEW CERTIFICATE uses the gold bet capsule',
);

assert(
  /public Task ViewVictoryCertificate\(\)\s*=>\s*CloseCoach\(false\)/.test(coach),
  'View Certificate closes the review without dealing',
);

const preview = slice(coach, 'public async Task OpenCoachPreview()', 'private void PrepareCoachWinCertificate', 'OpenCoachPreview');
assert(
  preview.includes('_coachPreviewWin') && preview.includes('CoachFixtures.PairBeatsHighCard()'),
  'coachwin=1 reviews a hand the main player won',
);
assert(
  preview.includes('CoachFixtures.FlushOverTwoPair()'),
  'the plain coach preview is still a loss, with no certificate button',
);
assert(
  /_coachPreviewWin\s*=\s*uri\.Contains\("coachwin=1"/.test(coach),
  'coachwin=1 is the preview hook',
);

assert(
  actions.includes('coach-view-cert'),
  'VIEW CERTIFICATE is marked so it can share the action row',
);
assert(
  !/button\.coach-act\.coach-view-cert\s*\{[^}]*flex:\s*1 1 100%/.test(css),
  'VIEW CERTIFICATE must stay on the action row so the lesson is not pushed out of the panel',
);

console.log('coach-view-certificate: OK');
