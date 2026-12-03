// Guards the Winner Takes All action footer: pinned at the bottom of the
// plaque frame (under the stats, mock layout) while upper content scrolls,
// with equal tiles slightly taller than the stat pills.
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
  /\.win-plaque-body > \.win-actions-slot > \.win-actions-bar\s*\{[^}]*flex-wrap:\s*wrap/s.test(shortLandscape[1]),
  'css: short-landscape win-actions-bar keep flex-wrap: wrap',
);
assert(
  !/\.win-plaque-body > \.win-actions-slot > \.win-actions-bar\s*\{[^}]*flex-wrap:\s*nowrap/s.test(shortLandscape[1]),
  'css: short-landscape win-actions-bar must not use nowrap (crushes buttons)',
);

assert(
  /\.win-plaque-body > \.win-actions-slot > \.win-actions-bar \.act\.win-action\s*\{[^}]*height:\s*13\.5cqh/s.test(css),
  'css: win-action buttons are slightly taller than 11cqh stat pills',
);
assert(
  /\.win-plaque-body > \.win-actions-slot > \.win-actions-bar \.act\.win-action\s*\{[^}]*flex:\s*1 1 0/s.test(css),
  'css: win-action buttons share equal flex width with the stats columns',
);
assert(
  /\.win-plaque-body > \.win-actions-slot > \.win-actions-bar\s*\{[^}]*gap:\s*10px/s.test(css),
  'css: win-actions-bar gap matches .win-stats',
);
assert(
  /\.win-plaque-body > \.win-actions-slot > \.win-actions-bar \.act\.win-action img\s*\{[^}]*object-fit:\s*fill/s.test(css),
  'css: win-action art fills the equal tile (no taller middle button)',
);
assert(
  /\.win-plaque-body > \.win-actions-slot > \.win-actions-bar \.victory-shot-status\s*\{[^}]*flex:\s*1 0 100%/s.test(css),
  'css: status line still forces its own flex row',
);

assert(
  /\.win-celebration-scroll\s*\{[^}]*overflow-y:\s*auto/s.test(css),
  'css: plaque content scrolls inside win-celebration-scroll',
);
assert(
  /\.win-plaque-body > \.win-actions-slot\s*\{[^}]*flex:\s*0 0 auto/s.test(css),
  'css: win-actions-slot is pinned outside the scroll region',
);
assert(
  /\.win-plaque-body > \.win-actions-slot > \.win-actions-bar\s*\{[^}]*touch-action:\s*manipulation/s.test(css),
  'css: win-actions-bar blocks pinch-zoom gestures',
);
assert(
  !/\.win-plaque-body > \.win-actions-slot > \.win-actions-bar\s*\{[^}]*transform:\s*scale\(/s.test(css),
  'css: win-actions-bar must not use transform scale (breaks mock proportions)',
);

assert(
  home.includes('win-plaque-body') &&
    home.includes('win-celebration-scroll') &&
    home.includes('win-actions-slot'),
  'Home.razor: plaque body with scroll region and pinned actions wired',
);
assert(
  /win-plaque-body[\s\S]*?win-celebration-scroll[\s\S]*?win-plaque-content[\s\S]*?win-actions-slot[\s\S]*?win-actions-bar/.test(home),
  'Home.razor: actions sit under scroll content inside the plaque body',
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
assert(
  home.includes('SnapshotVictoryRoster()'),
  'Home.razor: table-win freezes seated names onto the plaque',
);
assert(
  home.includes('class="win-roster"') && home.includes('win-roster-frame'),
  'Home.razor: Winner Takes All shows the framed table roster',
);
assert(
  /player\.Seat == winnerSeat \|\| player\.IsHuman/.test(
    readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.Victory.cs'), 'utf8'),
  ),
  'Home.Victory.cs: THE TABLE omits the winning / human seat',
);
assert(
  home.includes('VictoryRosterText'),
  'Home.razor: roster renders joined rival names as one text block',
);
assert(
  readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.Victory.cs'), 'utf8')
    .includes('string.Join(" · ", _victoryRoster)'),
  'Home.Victory.cs: roster joins rival names with middots',
);
assert(
  /\.win-roster-names\s*\{[^}]*font-size:\s*clamp\(14px/s.test(css),
  'css: roster names keep a phone-readable 14px floor',
);
assert(
  /\.win-roster-names\s*\{[^}]*text-align:\s*center/s.test(css),
  'css: roster names wrap as centered text (no orphan leading middot)',
);
assert(
  /\.win-roster-frame\s*\{[^}]*border:\s*2\.5px solid #e6c36a/s.test(css),
  'css: roster uses a gold-framed plaque matching the panel',
);
assert(
  /win-celebration-scroll[\s\S]*?win-roster[\s\S]*?win-actions-slot/.test(home),
  'Home.razor: roster is pinned between scroll content and action buttons',
);
assert(
  /\.overlay-box\.table-win:has\(\.win-roster\)\s*\{[^}]*920px/s.test(css),
  'css: plaque widens when THE TABLE is present',
);

console.log('table-win-actions: OK');
