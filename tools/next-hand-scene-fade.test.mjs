// NEXT HAND must fade the scene out, deal under cover, then fade back in
// so the player can tell the hand ended and a new one started.
//
// Run: node tools/next-hand-scene-fade.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

function slice(source, startNeedle, endNeedle, label) {
  const start = source.indexOf(startNeedle);
  assert(start >= 0, label + ': missing ' + startNeedle);
  const end = source.indexOf(endNeedle, start + startNeedle.length);
  assert(end > start, label + ': missing ' + endNeedle);
  return source.slice(start, end);
}

assert(
  home.includes('class="hand-transition-veil'),
  'Home.razor: hand-transition-veil markup',
);
assert(
  home.includes('AwaitHandSceneFadeOut') && home.includes('AwaitHandSceneFadeIn'),
  'Home.razor: fade-out and fade-in helpers',
);
assert(
  home.includes('HandTransitionFadeMs'),
  'Home.razor: fade duration constant matched to CSS',
);

const deal = slice(
  home,
  'bool fadeBetweenHands = false;',
  'await DrainEvents(token);',
  'between-hand deal',
);

assert(
  deal.includes('fadeBetweenHands = true'),
  'skip-to-next-hand path requests the scene fade',
);
assert(
  deal.includes('fadeBetweenHands = !tableSettled'),
  'NEXT HAND after a result requests the scene fade (not bust CONTINUE)',
);
assert(
  deal.includes('await AwaitHandSceneFadeOut(token)'),
  'fade-out runs before StartHand',
);
assert(
  /_game\.StartHand\(\)/.test(deal),
  'StartHand still deals after the hold',
);
assert(
  deal.includes('await AwaitHandSceneFadeIn(token)'),
  'fade-in runs after HandStarted under the veil',
);
assert(
  deal.indexOf('AwaitHandSceneFadeOut') < deal.indexOf('_game.StartHand()')
    && deal.indexOf('_game.StartHand()') < deal.indexOf('AwaitHandSceneFadeIn'),
  'order: fade out → StartHand → fade in',
);
assert(
  deal.includes('Peek() is HandStarted'),
  'HandStarted is applied while veiled so the old banner is gone',
);

assert(
  /\.hand-transition-veil\s*\{[^}]*opacity:\s*0/.test(css),
  'css: veil starts transparent',
);
assert(
  /\.hand-transition-veil\.opaque\s*\{[^}]*opacity:\s*1/.test(css),
  'css: .opaque brings the curtain in',
);
assert(
  /\.hand-transition-veil\s*\{[^}]*transition:\s*opacity\s+1\.05s/.test(css),
  'css: 1050ms opacity transition',
);
assert(
  home.includes('HandTransitionFadeMs = 1050'),
  'Home.razor: fade delay matches the 1.05s CSS transition',
);
assert(
  /prefers-reduced-motion:\s*reduce[\s\S]*?\.hand-transition-veil[\s\S]*?transition:\s*none/.test(css),
  'css: reduced motion skips the curtain transition',
);

console.log('next-hand-scene-fade: OK');
