// Bet-amount tooltip must paint above the coach row and the open coach
// window while the raise slider is up. The track itself stays under the
// coach so the chip still covers the rail.
// Run: node tools/slider-tooltip-stack.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import assert from 'node:assert/strict';

const root = new URL('..', import.meta.url).pathname;
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const index = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/index.html'), 'utf8');

function block(selector) {
  const escaped = selector.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
  const match = css.match(new RegExp(`(?:^|\\n)${escaped}\\s*\\{([^}]*)\\}`));
  assert(match, `missing rule ${selector}`);
  return match[1];
}

function zIndex(selector) {
  const body = block(selector);
  const match = body.match(/z-index:\s*(-?\d+)/);
  assert(match, `${selector} needs an explicit z-index`);
  return Number(match[1]);
}

const coachZ = zIndex('.ai-advice');
const tipZ = zIndex('.slider-tooltip');
const trackZ = zIndex('.slider-control::before');
const thumbZ = zIndex('.slider-thumb-symbol');
const control = block('.slider-control');

assert(!/z-index\s*:/.test(control), 'slider control must not create a stacking context that traps the amount tooltip');
assert(tipZ > coachZ, `amount tooltip (${tipZ}) must paint above the coach (${coachZ})`);
assert(trackZ < coachZ, `slider track (${trackZ}) stays under the coach (${coachZ})`);
assert(thumbZ < coachZ, `slider thumb (${thumbZ}) stays under the coach (${coachZ})`);
assert(thumbZ > trackZ, 'slider thumb stays above the track');
assert(index.includes('css/app.css?v=138'), 'stylesheet cache key bumped for the amount tooltip');

console.log('slider-tooltip-stack: ok');
