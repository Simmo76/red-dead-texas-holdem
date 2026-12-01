// Poker coach advice pill shares HUD glass chrome with actor-card /
// table-chat — warm fill, gold-dim hairline, 12px radius, Georgia + gold
// header. Not the embossed Settings / victory plaque treatment.
// Run: node tools/coach-advice-pill-chrome.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const razor = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');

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

const plate = ruleBlockContaining('.ai-advice-plate', 'background:');
const title = ruleBlockContaining('.ai-advice-title', 'letter-spacing');
const actor = ruleBlockContaining('.actor-card', 'background:');
const chat = ruleBlockContaining('.table-chat', 'background:');

assert(
  /background:\s*rgba\(12,\s*10,\s*8,\s*0\.86\)/.test(plate),
  '.ai-advice-plate fill matches .actor-card glass chrome',
);
assert(
  /background:\s*rgba\(12,\s*10,\s*8,\s*0\.86\)/.test(actor),
  '.actor-card still uses the shared glass fill (reference)',
);
assert(
  /border:\s*1px solid var\(--gold-dim\)/.test(plate),
  '.ai-advice-plate keeps the gold-dim hairline border',
);
assert(
  /border:\s*1px solid var\(--gold-dim\)/.test(actor),
  '.actor-card still uses gold-dim hairline (reference)',
);
assert(
  /border:\s*1px solid var\(--gold-dim\)/.test(chat),
  '.table-chat still uses gold-dim hairline (reference)',
);
assert(
  /border-radius:\s*12px/.test(plate),
  '.ai-advice-plate uses the 12px HUD window radius',
);
assert(
  /border-radius:\s*12px/.test(actor) && /border-radius:\s*12px/.test(chat),
  'actor-card and table-chat still use 12px radius',
);
assert(
  !/background(?:-image)?:\s*url\(/.test(plate),
  '.ai-advice-plate must not use a plaque background image',
);
assert(
  /font-family:\s*Georgia/.test(title),
  '.ai-advice-title uses Georgia like other HUD windows',
);
assert(
  /font-weight:\s*bold/.test(title),
  '.ai-advice-title is bold like .table-chat-heading',
);
assert(
  /color:\s*var\(--gold\)/.test(title),
  '.ai-advice-title uses gold like other window headers',
);
assert(
  css.includes('Same glass chrome as the other HUD windows'),
  'advice-pill chrome design note is present',
);
assert(
  razor.includes('ai-advice-plate') && razor.includes('POKER <span>COACH</span> ADVICE'),
  'advice pill markup still uses the plate + title',
);

console.log('coach-advice-pill-chrome: OK');
