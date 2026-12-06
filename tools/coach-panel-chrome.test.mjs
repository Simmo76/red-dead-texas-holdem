// Coach review panel uses the victory/settings plaque bitmap (same ornate
// gold frame as Skip/Next) stretched for the tall side panel.
// Run: node tools/coach-panel-chrome.test.mjs
import { readFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const razor = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const www = join(root, 'Web/CinematicPoker.Web/wwwroot');

assert(
  css.includes('.coach-panel,\n.coach-key-panel') ||
    css.includes('.coach-panel,\r\n.coach-key-panel'),
  'coach panels share a chrome rule',
);

const sharedStart = css.indexOf('.coach-panel,\n.coach-key-panel');
const sharedAlt = css.indexOf('.coach-panel,\r\n.coach-key-panel');
const start = sharedStart >= 0 ? sharedStart : sharedAlt;
assert(start >= 0, 'shared coach chrome selector present');
const brace = css.indexOf('{', start);
const end = css.indexOf('\n}', brace);
const shared = css.slice(brace, end);

assert(/border:\s*none/.test(shared), 'CSS hairline removed (bitmap carries the frame)');
assert(css.includes('.coach-panel-bg'), 'coach panel background image slot');
assert(css.includes('.coach-panel-body'), 'coach panel insets content inside the frame');
assert(
  razor.includes('class="coach-panel-bg"') && razor.includes('img/victory/ui/background.png'),
  'coach panels host the victory plaque background',
);

assert(/\.coach-name\s*\{[\s\S]*?font-family:\s*'Rye'/.test(css), 'coach name uses Rye');
assert(
  /\.coach-section-title\s*\{[\s\S]*?font-family:\s*Georgia/.test(css),
  'section title uses Georgia',
);
assert(
  /\.coach-kicker\s*\{[\s\S]*?font-family:\s*Georgia/.test(css),
  'kickers use Georgia',
);
assert(
  /\.coach-mark\s*\{[\s\S]*?#e6c36a/.test(css),
  'coach marks use gold medallion fill',
);

assert(razor.includes('class="coach-panel"'), 'coach panel markup exists');
assert(razor.includes('class="coach-key-panel"'), 'key decision panel markup exists');

assert(existsSync(join(www, 'img/victory/ui/background.png')), 'victory plaque background exists');

function fontSizeOf(selector) {
  const block = css.match(
    new RegExp(`${selector.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}\\s*\\{([^}]+)\\}`),
  );
  assert(block, `missing ${selector}`);
  return Number((block[1].match(/font-size:\s*([\d.]+)px/) || [])[1] || 0);
}

assert(fontSizeOf('.coach-copy') >= 18, 'hand review body copy stays at least 18px on desktop');
assert(fontSizeOf('.coach-section-title') >= 22, 'hand review section title stays at least 22px on desktop');
assert(
  /\.coach-layer\s*\{[^}]*--coach-next-h:\s*52px/.test(css) &&
    /\.coach-next img\s*\{[^}]*height:\s*var\(--coach-next-h\)/.test(css),
  'coach NEXT uses compact --coach-next-h (smaller than action-bar plaques)',
);
assert(
  /\.coach-panel\s*\{[^}]*width:\s*calc\(54%/.test(css),
  'hand review panel uses the wider right-side width',
);
assert(
  /\.coach-panel:focus\s*\{[^}]*outline:\s*none/.test(css),
  'coach panel suppresses the browser default focus box',
);
assert(razor.includes('CoachShowsNextButton'), 'QA preview paints the NEXT HAND plaque');

const coachActions = razor.slice(razor.indexOf('class="coach-actions"'), razor.indexOf('class="coach-foot"'));
assert(coachActions.includes('SEE KEY DECISION'), 'key decision label stays on the button');
assert(
  coachActions.includes('coach-act v-pill v-pill-sliced call')
    && coachActions.includes('call_left_cap.png')
    && coachActions.includes('call_stretch_middle.png')
    && coachActions.includes('call_right_cap.png'),
  'SEE KEY DECISION uses the green Call capsule',
);
assert(
  coachActions.includes('CoachHighlightSlice')
    && coachActions.includes('HIGHLIGHT ON')
    && coachActions.includes('HIGHLIGHT OFF'),
  'highlight toggle keeps both labels and the sliced capsule',
);
assert(
  /CoachHighlightSlice\s*=>\s*_coachHighlight\s*\?\s*"bet"\s*:\s*"fold"/.test(
    readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.Coach.cs'), 'utf8'),
  ),
  'highlight off uses Fold and highlight on uses Bet',
);
assert(
  css.includes('button.coach-act') && css.includes('.coach-act-text'),
  'coach actions use the sliced capsule and embossed gold lettering',
);
assert(
  !/\.coach-actions \.act\.call\s*\{[^}]*#3f9f62/.test(css)
    && !/\.coach-actions \.act\.highlight\.off\s*\{[^}]*#5a1520/.test(css),
  'flat green and maroon coach pills are gone',
);

console.log('coach-panel-chrome: OK');