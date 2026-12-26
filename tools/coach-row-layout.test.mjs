// Live Poker Coach row / window: left edge matches the stack plaque, and
// the coach paints above the table, the top bar, and the bet slider.
// Run: node tools/coach-row-layout.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import assert from 'node:assert/strict';

const root = new URL('..', import.meta.url).pathname;
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const index = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/index.html'), 'utf8');

assert(
  /#poker-canvas\s*\{[^}]*z-index:\s*0/.test(css),
  'table canvas stays in a lower stacking slot than the HUD',
);
assert(
  /\.hud-bottom:has\(\.ai-advice\)\s*\{[^}]*z-index:\s*18/.test(css),
  'coach stack sits above the top bar (8) and the result banner slot',
);
assert(
  /\.ai-advice\s*\{[^}]*z-index:\s*4/.test(css)
    && /\.ai-advice\s*\{[^}]*position:\s*relative/.test(css),
  'coach row paints above the bet slider inside the bottom stack',
);
assert(
  /\.hud-bottom:has\(\.slider-panel\) \.ai-advice:not\(\.collapsed\)\s*\{[^}]*--ai-advice-actionbar-reserve:[^}]*--slider-plaque-h/.test(css),
  'open coach window reserves the taller raise-slider bar so it stays on screen',
);
assert(
  /\.coach-layer\s*\{[^}]*z-index:\s*24/.test(css),
  'Hand Review stays above the live coach stack',
);
assert(index.includes('css/app.css?v=137'), 'stylesheet cache key bumped for the coach layout');

console.log('coach-row-layout: ok');
