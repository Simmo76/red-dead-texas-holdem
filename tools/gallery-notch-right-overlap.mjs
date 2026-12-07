// Optional live check: Gallery certificate vs NEXT HAND under upside-down
// landscape (html.notch-right + sensor-width right inset).
//
// CI coverage lives in tools/hud-edge-clearance.test.mjs (pure geometry + CSS
// contracts for gallery, action bar, settings, and win overlays). Use this
// script when the web app is already running and you want a DOM measurement.
//
// Requires the web app on --base (default http://127.0.0.1:5181).
//   NODE_PATH=/tmp/pw/node_modules node tools/gallery-notch-right-overlap.mjs
//   NODE_PATH=/tmp/pw/node_modules node tools/gallery-notch-right-overlap.mjs --shot /tmp/after.jpg
import { createRequire } from 'node:module';
import { mkdirSync } from 'node:fs';
import { dirname } from 'node:path';

const require = createRequire(import.meta.url);
const { chromium } = require('playwright-core');

function arg(name, fallback = '') {
  const i = process.argv.indexOf(name);
  return i >= 0 && process.argv[i + 1] ? process.argv[i + 1] : fallback;
}

const base = arg('--base', 'http://127.0.0.1:5181').replace(/\/$/, '');
const shot = arg('--shot', '');
const chrome = process.env.CHROME_PATH || '/usr/local/bin/google-chrome';

const browser = await chromium.launch({
  executablePath: chrome,
  args: ['--no-sandbox', '--disable-dev-shm-usage'],
});

const context = await browser.newContext({
  viewport: { width: 844, height: 390 },
  deviceScaleFactor: 2,
  isMobile: true,
  hasTouch: true,
});
const page = await context.newPage();

await page.goto(`${base}/?victorygallery=quick`, {
  waitUntil: 'domcontentloaded',
  timeout: 120000,
});
await page.waitForSelector('.game3d.banner-victory .act.ff-next', { timeout: 120000 });
await page.waitForSelector('.victory-cert-actions-row', { timeout: 120000 });
await page.waitForTimeout(900);

// Upside-down landscape: housing on the right, sensor-width inset (~47px).
await page.evaluate(() => {
  document.documentElement.classList.remove('notch-left');
  document.documentElement.classList.add('notch-right');
  const root = document.querySelector('.game3d.banner-victory');
  if (root) root.style.setProperty('--victory-next-edge', '47px');
});
await page.waitForTimeout(200);

const geometry = await page.evaluate(() => {
  const coach = document.querySelector(
    '.victory-carousel-slide-active .cert-plaque-btn-dark, .victory-carousel-slide-active .cert-coach',
  );
  const frame = document.querySelector('.victory-carousel-slide-active .banner.victory-cert-slide');
  const next = document.querySelector('.game3d.banner-victory .act.ff-next');
  if (!coach || !frame || !next) return { ok: false, reason: 'missing nodes' };
  const a = coach.getBoundingClientRect();
  const f = frame.getBoundingClientRect();
  const b = next.getBoundingClientRect();
  const overlapX = Math.max(0, Math.min(a.right, b.right) - Math.max(a.left, b.left));
  const overlapY = Math.max(0, Math.min(a.bottom, b.bottom) - Math.max(a.top, b.top));
  const frameOverlapX = Math.max(0, Math.min(f.right, b.right) - Math.max(f.left, b.left));
  const frameOverlapY = Math.max(0, Math.min(f.bottom, b.bottom) - Math.max(f.top, b.top));
  const cover = document.querySelector('.victory-carousel-coverflow');
  const certW = getComputedStyle(cover).getPropertyValue('--victory-cert-w');
  const nextEdge = getComputedStyle(
    document.querySelector('.game3d.banner-victory'),
  ).getPropertyValue('--victory-next-edge');
  return {
    ok: true,
    overlapX,
    overlapY,
    frameOverlapX,
    frameOverlapY,
    coach: { left: a.left, right: a.right, top: a.top, bottom: a.bottom },
    frame: { left: f.left, right: f.right, width: f.width },
    next: { left: b.left, right: b.right, top: b.top, bottom: b.bottom },
    certW: certW.trim(),
    nextEdge: nextEdge.trim(),
  };
});

if (shot) {
  mkdirSync(dirname(shot), { recursive: true });
  await page.screenshot({ path: shot, type: 'jpeg', quality: 68 });
  console.log('wrote', shot);
}

await browser.close();

console.log(JSON.stringify(geometry, null, 2));
if (!geometry.ok) {
  console.error('gallery-notch-right-overlap: missing UI');
  process.exit(1);
}
// Allow 1px subpixel collision; anything more is the phone bug again.
if ((geometry.overlapX > 1 && geometry.overlapY > 1) || (geometry.frameOverlapX > 1 && geometry.frameOverlapY > 1)) {
  console.error(
    `gallery-notch-right-overlap: FAIL coach ${geometry.overlapX.toFixed(1)}×${geometry.overlapY.toFixed(1)} frame ${geometry.frameOverlapX.toFixed(1)}×${geometry.frameOverlapY.toFixed(1)}`,
  );
  process.exit(1);
}
console.log('gallery-notch-right-overlap: OK (no overlap)');
