// Guards the Winner Takes All action footer: pinned under the plaque scroll
// region, matched to the plaque width with equal 3:1 tiles, so Export
// Certificate's status line cannot crush Sit New Table / Export Stats and
// plaque scroll / pinch cannot move the buttons.
// Run: node tools/table-win-actions.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

const shortLandscape = css.match(
  /@media \(orientation: landscape\) and \(max-height: 500px\) \{([\s\S]*?)\n\}/,
);
assert(shortLandscape, 'css: short-landscape table-win media query present');
assert(
  /\.overlay\.win-celebration > \.win-actions-slot > \.win-actions-bar\s*\{[^}]*flex-wrap:\s*wrap/s.test(shortLandscape[1]),
  'css: short-landscape win-actions-bar keep flex-wrap: wrap',
);
assert(
  !/\.overlay\.win-celebration > \.win-actions-slot > \.win-actions-bar\s*\{[^}]*flex-wrap:\s*nowrap/s.test(shortLandscape[1]),
  'css: short-landscape win-actions-bar must not use nowrap (crushes buttons)',
);

assert(
  /\.overlay\.win-celebration > \.win-actions-slot > \.win-actions-bar \.act\.win-action\s*\{[^}]*aspect-ratio:\s*3\s*\/\s*1/s.test(css),
  'css: win-action buttons share an equal 3:1 aspect',
);
assert(
  /\.overlay\.win-celebration > \.win-actions-slot > \.win-actions-bar \.act\.win-action\s*\{[^}]*flex:\s*1 1 0/s.test(css),
  'css: win-action buttons share equal flex width',
);
assert(
  /\.overlay\.win-celebration > \.win-actions-slot > \.win-actions-bar \.act\.win-action img\s*\{[^}]*object-fit:\s*fill/s.test(css),
  'css: win-action art fills the equal tile (no taller middle button)',
);
assert(
  /\.overlay\.win-celebration > \.win-actions-slot > \.win-actions-bar \.victory-shot-status\s*\{[^}]*flex:\s*1 0 100%/s.test(css),
  'css: status line still forces its own flex row',
);

assert(
  /\.win-celebration-scroll\s*\{[^}]*overflow-y:\s*auto/s.test(css),
  'css: plaque scrolls inside win-celebration-scroll',
);
assert(
  /\.overlay\.win-celebration\s*\{[^}]*overflow:\s*hidden/s.test(css),
  'css: win-celebration itself does not scroll (actions stay put)',
);
assert(
  !/\.overlay\.win-celebration > \.win-actions-slot > \.win-actions-bar\s*\{[^}]*transform:\s*scale\(/s.test(css),
  'css: win-actions-bar must not use transform scale (breaks plaque alignment)',
);
assert(
  /\.overlay\.win-celebration > \.win-actions-slot > \.win-actions-bar\s*\{[^}]*touch-action:\s*manipulation/s.test(css),
  'css: win-actions-bar blocks pinch-zoom gestures',
);
assert(
  /\.overlay\.win-celebration > \.win-actions-slot\s*\{[^}]*flex:\s*0 0 auto/s.test(css),
  'css: win-actions-slot is pinned outside the scroll region',
);
assert(
  /\.overlay\.win-celebration > \.win-actions-slot\s*\{[^}]*760px/s.test(css),
  'css: win-actions-slot matches the plaque max width',
);

assert(
  home.includes('win-celebration-scroll') &&
    home.includes('win-actions-slot') &&
    home.includes('win-actions-bar'),
  'Home.razor: plaque scroll region and pinned action slot wired',
);
assert(
  /win-celebration-scroll[\s\S]*?overlay-box table-win[\s\S]*?win-actions-slot[\s\S]*?win-actions-bar/.test(home),
  'Home.razor: win-actions-slot is a sibling under the scroll region, not inside the plaque',
);
assert(
  home.includes('_banner != null && !_sessionOver'),
  'Home.razor: hide hand-result banners under session-over celebration',
);
assert(
  home.includes('btn-sit-new-table.png'),
  'Home.razor: Sit new table plaque wired',
);
assert(home.includes('winpreview=1'), 'Home.razor: ?winpreview=1 hook present');
assert(
  /NoteWinPreviewFromUrl\(\)[\s\S]*?_introStarted = true/.test(home),
  'Home.razor: winpreview skips splash on first paint',
);
assert(
  /else if \(_winPreview\)[\s\S]*?StartSessionCore\(run: false\)/.test(home),
  'Home.razor: winpreview opens mock WTA before scene wait',
);

console.log('table-win-actions: OK');
