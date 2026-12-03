// Guards the Winner Takes All footer: Export / Sit New / Export Stats sit
// under the plaque gold frame; THE TABLE scrolls with the plaque content.
// Run: node tools/table-win-actions.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const victory = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.Victory.cs'), 'utf8');
const engine = readFileSync(
  join(root, 'Assets/Scripts/Engine/Coaching/VictoryScreen.cs'),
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
  /\.overlay-box\.table-win > \.win-actions-slot > \.win-actions-bar\s*\{[^}]*flex-wrap:\s*wrap/s.test(shortLandscape[1]),
  'css: short-landscape win-actions-bar keep flex-wrap: wrap',
);
assert(
  !/\.overlay-box\.table-win > \.win-actions-slot > \.win-actions-bar\s*\{[^}]*flex-wrap:\s*nowrap/s.test(shortLandscape[1]),
  'css: short-landscape win-actions-bar must not use nowrap (crushes buttons)',
);

assert(
  /\.overlay-box\.table-win > \.win-actions-slot > \.win-actions-bar \.act\.win-action\s*\{[^}]*aspect-ratio:\s*var\(--win-action-ratio\)/s.test(css),
  'css: win-action tiles lock height to Sit New Table ratio from column width',
);
assert(
  /\.overlay-box\.table-win > \.win-actions-slot > \.win-actions-bar \.act\.win-action\s*\{[^}]*height:\s*auto/s.test(css),
  'css: win-action buttons use height:auto (ratio-driven, not a fixed squash height)',
);
assert(
  !/\.overlay-box\.table-win > \.win-actions-slot > \.win-actions-bar \.act\.win-action\s*\{[^}]*height:\s*56px/s.test(css),
  'css: win-action buttons must not use a fixed 56px height',
);
assert(
  /\.overlay-box\.table-win > \.win-actions-slot > \.win-actions-bar \.act\.win-action\s*\{[^}]*flex:\s*1 1 0/s.test(css),
  'css: win-action buttons share equal flex width with the stats columns',
);
assert(
  /\.overlay-box\.table-win > \.win-actions-slot > \.win-actions-bar\s*\{[^}]*gap:\s*10px/s.test(css),
  'css: win-actions-bar gap matches .win-stats',
);
assert(
  /\.overlay-box\.table-win > \.win-actions-slot > \.win-actions-bar \.act\.win-action img\s*\{[^}]*object-fit:\s*fill/s.test(css),
  'css: win-action art fills the ratio-matched tile',
);
assert(
  /\.overlay-box\.table-win > \.win-actions-slot > \.win-actions-bar \.victory-shot-status\s*\{[^}]*flex:\s*1 0 100%/s.test(css),
  'css: status line still forces its own flex row',
);

assert(
  /\.win-celebration-scroll\s*\{[^}]*overflow-y:\s*auto/s.test(css),
  'css: plaque content scrolls inside win-celebration-scroll',
);
assert(
  /\.overlay-box\.table-win > \.win-actions-slot\s*\{[^}]*flex:\s*0 0 auto/s.test(css),
  'css: win-actions-slot is pinned under the plaque frame',
);
assert(
  /\.overlay-box\.table-win\s*\{[^}]*--win-actions-h:\s*clamp\(/s.test(css),
  'css: table-win reserves height for the under-frame action row',
);
assert(
  /\.overlay-box\.table-win > \.win-actions-slot > \.win-actions-bar\s*\{[^}]*touch-action:\s*manipulation/s.test(css),
  'css: win-actions-bar blocks pinch-zoom gestures',
);
assert(
  !/\.overlay-box\.table-win > \.win-actions-slot > \.win-actions-bar\s*\{[^}]*transform:\s*scale\(/s.test(css),
  'css: win-actions-bar must not use transform scale (breaks mock proportions)',
);

assert(
  home.includes('win-plaque-body') &&
    home.includes('win-celebration-scroll') &&
    home.includes('win-actions-slot'),
  'Home.razor: plaque body with scroll region and under-frame actions wired',
);
assert(
  /win-celebration-scroll[\s\S]*?win-plaque-content[\s\S]*?win-roster[\s\S]*?<\/div>\s*<\/div>\s*<\/div>\s*<\/div>\s*<div class="win-actions-slot"/.test(home),
  'Home.razor: THE TABLE scrolls inside the plaque; actions sit below the border',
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
  /player\.Seat == winnerSeat \|\| player\.IsHuman/.test(victory),
  'Home.Victory.cs: THE TABLE omits the winning / human seat',
);
assert(
  home.includes('VictoryRosterRows') && home.includes('win-roster-row'),
  'Home.razor: roster renders fixed design-sheet rows',
);
assert(
  /RosterRows\(/.test(engine),
  'VictoryScreen: RosterRows helper splits 5 rivals as 3+2',
);
assert(
  /\.win-roster-row\s*\{[^}]*color:\s*#e6d3a4/s.test(css) &&
    /\.win-roster-row\s*\{[^}]*letter-spacing:\s*0\.08cqh/s.test(css),
  'css: roster names match the HANDS / RIVALS / BIGGEST POT label style',
);
assert(
  !/\.win-roster-row\s*\{[^}]*text-overflow:\s*ellipsis/s.test(css),
  'css: roster names must not ellipsize when the plaque is wide enough',
);
assert(
  /\.win-roster-frame\s*\{[^}]*border:\s*2\.5px solid #e6c36a/s.test(css),
  'css: roster uses a gold-framed plaque matching the panel',
);
assert(
  /\.overlay-box\.table-win:has\(\.win-roster\)\s*\{[^}]*960px[^}]*1377 \/ 1053/s.test(css),
  'css: roster plaque keeps native 1377×1053 width-from-height sizing',
);
assert(
  !/\.win-plaque:has\(\.win-plaque-bg\):has\(\.win-roster\)\s*\{[^}]*aspect-ratio:\s*1377 \/ 1280/s.test(css),
  'css: roster must not flatten the painted frame aspect (stretches pills)',
);

console.log('table-win-actions: OK');
