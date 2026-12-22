// Bottom action row: when stack names or Call / All-in amounts run past the
// screen, the bar pans sideways and a gold thumb shows the scroll position.
// Run: node tools/actionbar-thumb-scroll.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const index = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/index.html'), 'utf8');
const js = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/js/poker-actionbar-scroll.js'), 'utf8');

const bar = css.match(/(?:^|\n)\.actionbar\s*\{([^}]+)\}/);
assert(bar, 'css: .actionbar rule present');
assert(/overflow-x:\s*auto/.test(bar[1]), 'css: action bar scrolls sideways');
assert(/overflow-y:\s*hidden/.test(bar[1]), 'css: action bar does not grow a vertical scrollbar');
assert(/min-width:\s*0/.test(bar[1]) && /max-width:\s*100%/.test(bar[1]), 'css: action bar stays as wide as the screen');
assert(/touch-action:\s*pan-x/.test(bar[1]), 'css: a thumb can pan the action bar');
assert(/-webkit-overflow-scrolling:\s*touch/.test(bar[1]), 'css: iOS momentum scrolling stays on');

assert(/\.actionbar-scroll-thumb\s*\{/.test(css), 'css: gold scroll thumb is styled');
assert(/\.actionbar-scroll\[hidden\]\s*\{[^}]*display:\s*none/.test(css), 'css: the thumb hides when the row fits');
assert(
  /\.game3d\.banner-victory \.hud-bottom \.actionbar\s*\{[^}]*overflow:\s*visible/.test(css),
  'css: victory NEXT HAND is not clipped by the scrollport',
);

assert(/class="actionbar-scroll"/.test(home), 'Home: thumb rail sits under the action bar');
assert(home.includes('actionbarpreview=1'), 'Home: ?actionbarpreview=1 opens the overflowing action row');
assert(home.includes('ActionbarPreviewChips = 120828'), 'Home: preview paints a long player amount');
assert(/actionbar-scroll-thumb/.test(home), 'Home: thumb handle is in the rail');
assert(/poker-actionbar-scroll\.js/.test(index), 'index: action-bar scroll script is loaded');
assert(/scrollLeft/.test(js) && /actionbar-scroll-thumb/.test(js), 'script: thumb tracks and drives the bar');
assert(/pointerdown/.test(js), 'script: the thumb can be dragged');

console.log('actionbar-thumb-scroll: OK');
