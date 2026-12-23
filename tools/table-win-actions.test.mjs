// Guards the Winner Takes All action footer: pinned at the bottom of the
// plaque frame (under the stats, mock layout) while upper content scrolls,
// with equal tiles slightly taller than the stat pills.
// Run: node tools/table-win-actions.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const shot = readFileSync(
  join(root, 'Web/CinematicPoker.Web/wwwroot/js/poker-screenshot.js'),
  'utf8',
);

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
  /\.win-plaque-body > \.win-actions-slot > \.win-actions-bar \.act\.win-action\s*\{[^}]*height:\s*calc\(var\(--plaque-u\) \* 13\.5\)/s.test(css),
  'css: win-action buttons use the plaque unit',
);
assert(
  /background_slices\/top\.png/.test(home) &&
    /background_slices\/middle\.png/.test(home) &&
    /background_slices\/bottom\.png/.test(home),
  'Home.razor: plaque frame is a vertical three-slice so it can grow',
);
assert(
  /\.win-plaque:has\(\.win-plaque-bg\)\s*\{[^}]*aspect-ratio:\s*auto/s.test(css) &&
    /\.win-plaque:has\(\.win-plaque-bg\)\s*\{[^}]*height:\s*auto/s.test(css) &&
    /\.win-plaque:has\(\.win-plaque-bg\) \.win-plaque-body\s*\{[^}]*calc\(var\(--plaque-u\) \* 5\)/s.test(css),
  'css: plaque height follows the column and the bottom rail clears the last line',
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
const victory = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.Victory.cs'), 'utf8');
assert(
  home.includes('VictoryHaulArt') && home.includes('VictoryHaulFallback'),
  'Home.razor: haul banner follows the table world',
);
assert(
  victory.includes('rides_off_with.png') && victory.includes('RIDES OFF WITH'),
  'Home.Victory.cs: saloon haul stays rides off with',
);
assert(
  victory.includes('exits_the_cage_with.png') && victory.includes('EXITS THE CAGE WITH'),
  'Home.Victory.cs: octagon haul is exits the cage with',
);
assert(
  /VictoryOctagonHaul => _tableScene == "street"/.test(victory),
  'Home.Victory.cs: cage haul copy is used on the street scene',
);
assert(home.includes('win-table-panel'), 'Home.razor: THE TABLE roster panel on plaque');
assert(
  /win-table-panel[\s\S]*?THE TABLE/.test(home),
  'Home.razor: THE TABLE heading in roster panel',
);
assert(
  /NoteWinPreviewFromUrl\(\)[\s\S]*?_introStarted = true/.test(home),
  'Home.razor: winpreview skips splash on first paint',
);
assert(
  /else if \(_winPreview\)[\s\S]*?StartSessionCore\(run: false\)/.test(home),
  'Home.razor: winpreview opens mock WTA before scene wait',
);

assert(
  /\.win-plaque\.win-plaque-exporting/.test(css),
  'css: export pass unscrolls plaque content',
);
assert(
  shot.includes("root.querySelector('.win-celebration-scroll')") &&
    shot.includes('growPlaqueForExport'),
  'poker-screenshot: export expands scroll and grows plaque height',
);

console.log('table-win-actions: OK');
