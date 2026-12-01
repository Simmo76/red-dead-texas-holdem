// Coach review panel keeps the simple glass chrome — not the embossed
// burgundy plaque used by Settings and Winner Takes All.
// Run: node tools/coach-panel-chrome.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const razor = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');

function ruleBlock(selector) {
  const re = new RegExp(
    `${selector.replace('.', '\\.')}\\s*\\{([\\s\\S]*?)\\n\\}`,
  );
  const m = css.match(re);
  assert(m, `missing ${selector} rule`);
  return m[1];
}

const panel = ruleBlock('.coach-panel');
const key = ruleBlock('.coach-key-panel');

for (const [name, block] of [
  ['.coach-panel', panel],
  ['.coach-key-panel', key],
]) {
  assert(
    /border:\s*1px solid rgba\(196,\s*164,\s*96/.test(block),
    `${name} keeps the thin gold hairline border`,
  );
  assert(
    /background:\s*rgba\(/.test(block),
    `${name} keeps a translucent rgba fill (not a plaque bitmap)`,
  );
  assert(
    !/background(?:-image)?:\s*url\(/.test(block),
    `${name} must not use a plaque background image`,
  );
  assert(
    !/box-shadow:[^;]*0 0 0 7px/.test(block),
    `${name} must not use the multi-ring embossed plaque shadow`,
  );
}

assert(
  css.includes('Coach review card: keep the flat glass chrome'),
  'coach chrome design note is present',
);

const coachMarkup = razor.slice(
  razor.indexOf('class="coach-layer'),
  razor.indexOf('coach-key-panel') > 0
    ? razor.indexOf('id="coach-key-decision"') + 80
    : razor.length,
);

assert(razor.includes('class="coach-panel"'), 'coach panel markup exists');
assert(
  !/<section class="coach-panel"[\s\S]*?settings-panel-bg/.test(razor),
  'coach panel must not host the settings plaque bitmap',
);
assert(
  !/<section class="coach-panel"[\s\S]*?win-plaque-bg/.test(razor),
  'coach panel must not host the victory plaque bitmap',
);
assert(
  !coachMarkup.includes('img/settings/background.png'),
  'coach layer must not load settings/background.png',
);
assert(
  !coachMarkup.includes('img/victory/ui/background.png'),
  'coach layer must not load victory plaque background.png',
);

console.log('coach-panel-chrome: OK');
