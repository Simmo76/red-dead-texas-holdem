#!/usr/bin/env node
// Hand Review labels under the hole cards must show the full character name.
// A 92px cap with ellipsis turned "Frankie Fast-Hand" into "Frankie Fast-H…".
// Run: node tools/coach-player-name.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const previewCss = readFileSync(join(root, 'tools/settings-preview/css/app.css'), 'utf8');
const razor = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

function ruleBody(source, selector) {
  const re = new RegExp(
    `${selector.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}\\s*\\{([\\s\\S]*?)\\n\\}`,
  );
  const m = re.exec(source);
  assert(m, `missing rule ${selector}`);
  return m[1];
}

const longest = [
  'Frankie Fast-Hand',
  'Charlie Cold-Iron',
  'Jordan Dust-Knuckle',
  'Morgan Cage-Breaker',
  'Quinn Dead-Ringer',
];
assert(longest.every((name) => name.length >= 16), 'fixture covers the long table handles');

for (const [label, source] of [
  ['app.css', css],
  ['settings-preview css', previewCss],
]) {
  const name = ruleBody(source, '.coach-player-name');
  const hand = ruleBody(source, '.coach-player-hand');
  assert(
    !/text-overflow:\s*ellipsis/.test(name) && !/overflow:\s*hidden/.test(name),
    `${label}: coach player names must not clip with an ellipsis`,
  );
  assert(
    !/max-width:\s*92px/.test(name),
    `${label}: coach player names are not capped at the two-card width`,
  );
  assert(
    !/white-space:\s*nowrap/.test(name),
    `${label}: a handle wider than the review card can wrap instead of clipping`,
  );
  assert(
    /max-width:\s*100%/.test(name) && /overflow-wrap:\s*break-word/.test(name),
    `${label}: the full handle stays inside the card and can break if the panel is narrow`,
  );
  assert(
    /max-width:\s*100%/.test(hand) && /flex:\s*0\s+0\s+auto/.test(hand),
    `${label}: each shown hand grows with its name and wraps onto the next row`,
  );
}

assert(
  razor.includes('class="coach-player-name"') && razor.includes('@playerHand.Label'),
  'Hand Review still paints the seat label under the hole cards',
);

console.log('coach-player-name: full handles stay visible');
