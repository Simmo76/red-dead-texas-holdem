// ?resultpreview=1 deep link for the opponent pot window (burgundy + gold).
// Run: node tools/result-preview.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

assert(home.includes('resultpreview=1'), 'Home.razor: ?resultpreview=1 hook present');
assert(home.includes('ShowResultPreview'), 'Home.razor: fixture paints the opponent result');
assert(home.includes('banner-result-bg'), 'Home.razor: plaque bitmap is in the result window');
assert(home.includes('img/victory/ui/background.png'), 'Home.razor: result uses the shared burgundy plaque');
assert(css.includes('.banner.banner-result'), 'css: opponent result drops the dark panel');
assert(css.includes('.banner-result-bg'), 'css: plaque fills the result window');
assert(
  /\.banner\.banner-result \.cert-coach\.coach-act[\s\S]*?width:\s*max-content/.test(css),
  'css: result coach uses a content-sized sliced pill',
);
assert(
  home.includes('v-pill-sliced fold')
    && home.includes('coach-act-text">Poker Coach Feedback<'),
  'Home.razor: result coach uses fold plaque chrome + shiny gold label',
);

console.log('result-preview: OK');
