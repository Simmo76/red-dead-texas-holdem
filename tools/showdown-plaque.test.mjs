// Showdown hand-compare strip uses the same ornate plaque chrome as the HUD.
// Run: node tools/showdown-plaque.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');

assert(home.includes('class="showdown-strip" data-seat-count='), 'Home.razor: seat count on showdown strip');
assert(css.includes('.showdown-strip::before'), 'app.css: top plaque stud on showdown strip');
assert(css.includes('.showdown-strip[data-seat-count="2"]'), 'app.css: two-seat flex divider layout');
assert(/\.showdown-name\s*\{[^}]*font-family:\s*'Rye'/s.test(css), 'app.css: Rye on showdown names');
assert(/\.showdown-hand\s*\{[^}]*font-family:\s*Georgia/s.test(css), 'app.css: Georgia on hand labels');

console.log('showdown-plaque.test.mjs: ok');