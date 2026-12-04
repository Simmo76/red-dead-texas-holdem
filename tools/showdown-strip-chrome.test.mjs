// Hand-compare strip uses Dead Man's Hand plaque chrome: burgundy fill +
// embossed multi-ring gold border (same vocabulary as coach / settings).
// Run: node tools/showdown-strip-chrome.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');

const start = css.indexOf('.showdown-strip');
assert(start >= 0, '.showdown-strip rule present');
const brace = css.indexOf('{', start);
const end = css.indexOf('\n}', brace);
const strip = css.slice(brace, end);

assert(/border:\s*3px solid #e6c36a/.test(strip), 'embossed gold border');
assert(/background-color:\s*#4a1219/.test(strip), 'burgundy leather fill');
assert(/linear-gradient\(180deg,\s*#7a242c/.test(strip), 'burgundy vertical wash');
assert(/0 0 0 9px #c6a15a/.test(strip), 'outer gold plaque ring');

assert(home.includes('showdown-strip'), 'Home.razor: hand-compare strip markup');

console.log('showdown-strip-chrome: OK');