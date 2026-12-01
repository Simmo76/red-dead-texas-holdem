// Poker coach advice pill uses Dead Man's Hand plaque chrome:
// pot stadium plaque (collapsed), victory background (open),
// stat_pill slices for the action, victory title divider.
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
assert(
  razor.includes('img/victory/ui/stat_pill_slices/left.png')
    && razor.includes('img/victory/ui/stat_pill_slices/middle.png')
    && razor.includes('img/victory/ui/stat_pill_slices/right.png'),
  'action row uses victory stat_pill slices',
);
assert(
  razor.includes('img/victory/ui/title_divider.png'),
  'open advice uses the victory title divider',
);
assert(
  razor.includes('ai-advice-plate-body') && razor.includes('POKER <span>COACH</span> ADVICE'),
  'advice pill markup still uses the plate body + title',
);
assert(
  css.includes('Ornate Dead Man\'s Hand plaque chrome')
    || css.includes('Ornate Dead Man'),
  'advice-pill chrome design note is present',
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
