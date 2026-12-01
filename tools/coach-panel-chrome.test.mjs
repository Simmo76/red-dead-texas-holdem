// Coach review panel uses the Settings / Winner Takes All plaque chrome:
// burgundy leather fill and embossed multi-ring gold border.
// Run: node tools/coach-panel-chrome.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const razor = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');

assert(
  css.includes('.coach-panel,\n.coach-key-panel') ||
    css.includes('.coach-panel,\r\n.coach-key-panel'),
  'coach panels share a chrome rule',
);

const sharedStart = css.indexOf('.coach-panel,\n.coach-key-panel');
const sharedAlt = css.indexOf('.coach-panel,\r\n.coach-key-panel');
const start = sharedStart >= 0 ? sharedStart : sharedAlt;
assert(start >= 0, 'shared coach chrome selector present');
const brace = css.indexOf('{', start);
const end = css.indexOf('\n}', brace);
const shared = css.slice(brace, end);

assert(/border:\s*3px solid #e6c36a/.test(shared), 'embossed gold border');
assert(/background-color:\s*#4a1219/.test(shared), 'burgundy leather fill');
assert(/linear-gradient\(180deg,\s*#7a242c/.test(shared), 'burgundy vertical wash');
assert(/0 0 0 9px #c6a15a/.test(shared), 'outer gold plaque ring');
assert(/0 0 0 7px #2a100e/.test(shared), 'dark plaque ring');

assert(/\.coach-name\s*\{[\s\S]*?font-family:\s*'Rye'/.test(css), 'coach name uses Rye');
assert(
  /\.coach-section-title\s*\{[\s\S]*?font-family:\s*Georgia/.test(css),
  'section title uses Georgia',
);
assert(
  /\.coach-kicker\s*\{[\s\S]*?font-family:\s*Georgia/.test(css),
  'kickers use Georgia',
);
assert(
  /\.coach-mark\s*\{[\s\S]*?#e6c36a/.test(css),
  'coach marks use gold medallion fill',
);

assert(razor.includes('class="coach-panel"'), 'coach panel markup exists');
assert(razor.includes('class="coach-key-panel"'), 'key decision panel markup exists');

console.log('coach-panel-chrome: OK');
