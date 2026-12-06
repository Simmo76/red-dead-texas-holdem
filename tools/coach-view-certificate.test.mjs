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

const corner = slice(razor, 'class="coach-corner"', '<section class="coach-panel"', 'coach corner');
assert(
  /@if\s*\(\s*CoachCanViewCertificate\s*\)/.test(corner),
  'VIEW CERTIFICATE must be omitted when the main player did not win',
);
assert(corner.includes('VIEW CERTIFICATE'), 'the button label is VIEW CERTIFICATE');
assert(
  corner.includes('@onclick="ViewVictoryCertificate"'),
  'the button returns to the certificate',
);
assert(
  corner.includes('coach-view-cert') && corner.includes('bet_left_cap.png'),
  'VIEW CERTIFICATE uses the gold bet capsule',
);
assert(
  corner.indexOf('coach-view-cert') < corner.indexOf('class="coach-next'),
  'VIEW CERTIFICATE sits to the left of Next Hand',
);

const actions = slice(razor, 'class="coach-actions"', 'class="coach-foot"', 'coach actions');
assert(
  !actions.includes('VIEW CERTIFICATE'),
  'VIEW CERTIFICATE stays outside the review window',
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
  /\.coach-corner\s*\{[^}]*right:/.test(css) && /\.coach-corner\s*\{[^}]*bottom:/.test(css),
  'the certificate and Next Hand share the corner under the review',
);
assert(
  /\.coach-corner \.coach-view-cert\s*\{[^}]*--pill-h:\s*calc\(var\(--action-btn-h\) \* 1\.2\)/.test(css),
  'VIEW CERTIFICATE matches the Next Hand plaque height',
);
assert(
  /\.coach-corner \.coach-act-text\s*\{[^}]*font-size:\s*calc\(var\(--pill-h\) \* 0\.42\)/.test(css),
  'VIEW CERTIFICATE lettering fills the plaque',
);
assert(
  !/\.coach-corner \.coach-act-text\s*\{[^}]*15px/.test(css),
  'VIEW CERTIFICATE is not capped at the small panel label size',
);
assert(
  /\.coach-layer:has\(\.coach-view-cert\):not\(\.key-open\) \.coach-panel\s*\{[^}]*min-width:\s*100%/.test(css),
  'the review window stretches to the View Certificate left edge',
);

console.log('coach-view-certificate: OK');
