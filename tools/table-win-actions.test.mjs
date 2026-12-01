// Guards the Winner Takes All action footer so Export Certificate's status
// line cannot crush Sit New Table / Export Stats on landscape phones.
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
  /\.overlay-box\.table-win \.overlay-actions\s*\{[^}]*flex-wrap:\s*wrap/s.test(shortLandscape[1]),
  'css: short-landscape overlay-actions keep flex-wrap: wrap',
);
assert(
  !/\.overlay-box\.table-win \.overlay-actions\s*\{[^}]*flex-wrap:\s*nowrap/s.test(shortLandscape[1]),
  'css: short-landscape overlay-actions must not use nowrap (crushes buttons)',
);

assert(
  /\.overlay-box\.table-win \.overlay-actions \.act\.win-action\s*\{[^}]*min-width:\s*72px/s.test(css),
  'css: win-action buttons keep a non-zero min-width',
);
assert(
  /\.overlay-box\.table-win \.victory-shot-status\s*\{[^}]*flex:\s*1 0 100%/s.test(css),
  'css: status line still forces its own flex row',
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
