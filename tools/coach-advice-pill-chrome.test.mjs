// Poker coach advice pill uses Dead Man's Hand plaque chrome:
// pot stadium plaque (collapsed), victory background (open),
// the matching action-button capsule for the action, victory title divider.
// Run: node tools/coach-advice-pill-chrome.test.mjs
import { readFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const razor = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const www = join(root, 'Web/CinematicPoker.Web/wwwroot');

function ruleBlockContaining(selector, needle) {
  const re = new RegExp(
    `${selector.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}\\s*\\{([\\s\\S]*?)\\n\\}`,
    'g',
  );
  let m;
  while ((m = re.exec(css)) !== null) {
    if (m[1].includes(needle)) return m[1];
  }
  throw new Error(`missing ${selector} rule containing ${needle}`);
}

const collapsedPlate = ruleBlockContaining(
  '.ai-advice.collapsed .ai-advice-plate',
  'border-image',
);
const openPlate = ruleBlockContaining(
  '.ai-advice:not(.collapsed) .ai-advice-plate',
  'border-radius',
);

assert(
  /pot-plaque\.png/.test(collapsedPlate),
  'collapsed advice title uses pot-plaque border-image',
);
assert(
  /border:\s*none/.test(openPlate),
  'open advice plate drops the CSS hairline (bitmap carries the frame)',
);
assert(
  css.includes('ai-advice-plate-bg') || razor.includes('ai-advice-plate-bg'),
  'open advice plate hosts a background image slot',
);
assert(
  razor.includes('img/victory/ui/background.png'),
  'open advice reuses victory/settings plaque background.png',
);
const adviceAction = razor.slice(
  razor.indexOf('class="ai-advice-action'),
  razor.indexOf('ai-advice-stats'),
);
assert(
  adviceAction.includes('v-pill v-pill-sliced @_advice.ActionKind')
    && adviceAction.includes('img/ui/buttons/@(_advice.ActionKind)_left_cap.png')
    && adviceAction.includes('img/ui/buttons/@(_advice.ActionKind)_stretch_middle.png')
    && adviceAction.includes('img/ui/buttons/@(_advice.ActionKind)_right_cap.png')
    && !adviceAction.includes('stat_pill_slices'),
  'advice action pill uses the matching action-button slices',
);
assert(
  razor.includes('private static string AdviceActionKind'),
  'advice maps the label onto a button kind',
);
assert(
  razor.includes('CoachAdvisedClass(') && razor.includes('coach-advised'),
  'open advice pulses the matching action-bar slice button',
);
assert(
  css.includes('button.act.slice-btn.coach-advised::before')
    && css.includes('animation: board-window-pulse'),
  'coach-advised action button reuses the board window gold pulse',
);
assert(
  css.includes('button.act.slice-btn.coach-advised {')
    && css.includes('animation: coach-advised-scale')
    && css.includes('@keyframes coach-advised-scale'),
  'coach-advised action button eases scale on the same cadence as the ring',
);
for (const kind of ['check', 'bet', 'call', 'allin', 'fold', 'raise']) {
  assert(
    css.includes(`.ai-advice-action.${kind}`),
    `advice pill sizes the ${kind} capsule from that button's caps`,
  );
}
assert(
  razor.includes('img/victory/ui/title_divider.png'),
  'open advice uses the victory title divider',
);
assert(
  razor.includes('ai-advice-plate-body') && razor.includes('POKER <span>COACH</span> ADVICE'),
  'advice pill markup still uses the plate body + title',
);
assert(
  razor.includes('WinChanceLabel') && razor.includes('CallNeedsLabel'),
  'live coach shows wins-in-10 instead of equity percentages',
);
assert(
  !razor.includes('EST. EQUITY') && !razor.includes('POT ODDS'),
  'live coach dropped equity/pot-odds jargon from the stats row',
);
assert(
  css.includes('Ornate Dead Man\'s Hand plaque chrome')
    || css.includes('Ornate Dead Man'),
  'advice-pill chrome design note is present',
);

// Readable type + room for it: keep the open plaque wide enough and
// the body / stats / rationale sizes above the pre-bump HUD values.
const basePlate = ruleBlockContaining('.ai-advice-plate', 'width:');
const plateWidth = Number((basePlate.match(/width:\s*(\d+)px/) || [])[1] || 0);
assert(plateWidth >= 360, 'open advice plate stays wide enough for larger type');

function fontSizeOf(selector) {
  const block = ruleBlockContaining(selector, 'font-size:');
  return Number((block.match(/font-size:\s*([\d.]+)px/) || [])[1] || 0);
}
assert(fontSizeOf('.ai-advice-title') >= 18, 'advice title stays at least 18px on desktop');
assert(fontSizeOf('.ai-stat') >= 17, 'advice stats stay at least 17px on desktop');
assert(fontSizeOf('.ai-advice-why') >= 19, 'advice rationale stays at least 19px on desktop');
assert(
  /\.ai-advice-stats\s*\{[^}]*flex-direction:\s*column/.test(css),
  'advice stats stack so larger type does not collide',
);

for (const rel of [
  'img/ui/pot-plaque.png',
  'img/victory/ui/background.png',
  'img/victory/ui/title_divider.png',
  'img/victory/ui/stat_pill_slices/left.png',
  'img/victory/ui/stat_pill_slices/middle.png',
  'img/victory/ui/stat_pill_slices/right.png',
]) {
  assert(existsSync(join(www, rel)), `missing asset ${rel}`);
}

console.log('coach-advice-pill-chrome: OK');
