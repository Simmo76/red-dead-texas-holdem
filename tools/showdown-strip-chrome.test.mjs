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

const name = css.slice(css.indexOf('.showdown-name {'), css.indexOf('.showdown-name-text'));
assert(name.includes('pot-plaque.png'), 'showdown name uses the pot stadium pill');
assert(/width:\s*max-content/.test(name), 'showdown name pill grows with the words');
assert(!/text-overflow:\s*ellipsis/.test(name), 'showdown name is not clipped with ellipsis');

const nameText = css.slice(css.indexOf('.showdown-name-text {'), css.indexOf('.showdown-cards'));
assert(/font-family:\s*Georgia/.test(nameText), 'showdown name uses the plaque serif');
assert(/font-weight:\s*800/.test(nameText), 'showdown name type is extra bold');
assert(/linear-gradient/.test(nameText), 'showdown name uses chrome-gold type');
assert(/background-clip:\s*text/.test(nameText), 'chrome fill is clipped to the letters');

assert(
  !/showdown-name" style="color:@SeatColor/.test(home),
  'Home.razor: showdown name uses plaque CSS, not seat-color inline',
);
assert(home.includes('showdown-name-text'), 'Home.razor: name type is a child of the pill');

console.log('showdown-strip-chrome: OK');