// Capture one before/after still for a graphical What to Test task.
// The web app must already be running (dotnet run, port 5181).
//
//   npm install --prefix /tmp/pw playwright-core
//   NODE_PATH=/tmp/pw/node_modules node tools/appstore/capture-what-to-test.mjs \
//     --base http://127.0.0.1:5181 --task <id> --label before|after
//
// --preview overrides the manifest query (use play:advice, play:bet, or play:thinking
// when that commit has no deep link). --seed-win stores a sample pot win so
// ?victorygallery=1 can paint the certificate on builds that do not seed it.
// Writes
// tools/appstore/what-to-test/shots/<id>/<label>.jpg
import { mkdirSync, readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { createRequire } from 'node:module';

const require = createRequire(import.meta.url);
const { chromium } = require('playwright-core');

const here = dirname(fileURLToPath(import.meta.url));
const root = join(here, '..', '..');

function arg(name, fallback = '') {
  const i = process.argv.indexOf(name);
  return i >= 0 && process.argv[i + 1] ? process.argv[i + 1] : fallback;
}

const base = arg('--base', 'http://127.0.0.1:5181').replace(/\/$/, '');
const taskId = arg('--task');
const label = arg('--label');
if (!taskId || (label !== 'before' && label !== 'after')) {
  console.error('usage: capture-what-to-test.mjs --base URL --task <id> --label before|after');
  process.exit(1);
}

const manifest = JSON.parse(readFileSync(join(here, 'what-to-test-tasks.json'), 'utf8'));
const task = manifest.tasks.find((t) => t.id === taskId);
if (!task) {
  console.error(`unknown task ${taskId}`);
  process.exit(1);
}
const preview = arg('--preview', task.preview || '');
const ready = arg('--ready', task.ready || 'body');
const settle = Number(arg('--settle', String(task.settleMs ?? 700)));
const seedWin = process.argv.includes('--seed-win');

const outDir = join(root, 'tools/appstore/what-to-test/shots', taskId);
const outFile = join(outDir, `${label}.jpg`);
mkdirSync(outDir, { recursive: true });

const chrome = process.env.CHROME_PATH || '/usr/local/bin/google-chrome';

async function pauseAtMidpoint(page) {
  await page.evaluate(() => {
    for (const anim of document.getAnimations()) {
      const timing = anim.effect && anim.effect.getTiming ? anim.effect.getTiming() : null;
      const dur = timing && typeof timing.duration === 'number' ? timing.duration : 0;
      anim.pause();
      if (dur > 0) anim.currentTime = dur / 2;
    }
  });
}

async function shot(page) {
  await pauseAtMidpoint(page);
  await page.screenshot({ path: outFile, type: 'jpeg', quality: 68 });
  console.log('wrote', outFile);
}

async function openPreview(page) {
  const url = `${base}/?${preview}`;
  await page.goto(url, { waitUntil: 'domcontentloaded', timeout: 120000 });
  await page.waitForSelector(ready, { timeout: 120000 });
  await page.waitForTimeout(settle);
  const stillThere = await page.locator(ready).first().isVisible().catch(() => false);
  if (!stillThere) throw new Error(`selector ${ready} disappeared before the shot`);
  await shot(page);
}

async function dismissIntro(page) {
  const intro = page.locator('.intro-overlay');
  if (!(await intro.count())) return;
  if (!(await intro.first().isVisible().catch(() => false))) return;
  await intro.first().click({ timeout: 5000 }).catch(() => {});
  await intro.first().waitFor({ state: 'hidden', timeout: 20000 }).catch(() => {});
}

async function playUntil(page, mode) {
  await page.goto(`${base}/`, { waitUntil: 'domcontentloaded', timeout: 120000 });
  await page.waitForTimeout(800);
  await dismissIntro(page);
  const deadline = Date.now() + (mode === 'win' ? 420000 : 180000);
  while (Date.now() < deadline) {
    if (await page.locator('.intro-overlay').first().isVisible().catch(() => false)) {
      await dismissIntro(page);
      continue;
    }
    if (mode === 'advice') {
      const advised = page.locator('button.act.coach-advised');
      if (await advised.count() && await advised.first().isVisible().catch(() => false)) {
        await page.waitForTimeout(600);
        await shot(page);
        return;
      }
      const collapsed = page.locator('.ai-advice.collapsed');
      if (await collapsed.count() && await collapsed.first().isVisible().catch(() => false)) {
        await collapsed.first().click({ timeout: 3000 }).catch(() => {});
        await page.waitForTimeout(1500);
        continue;
      }
    } else if (mode === 'bet') {
      const bet = page.locator('.actionbar .act.bet, .actionbar .act.raise');
      if (await bet.count() && await bet.first().isVisible().catch(() => false)) {
        await bet.first().click({ timeout: 3000 }).catch(() => {});
        await page.waitForSelector('.slider-tooltip', { timeout: 8000 }).catch(() => {});
        const coach = page.locator('.ai-advice.collapsed');
        if (await coach.count() && await coach.first().isVisible().catch(() => false)) {
          await coach.first().click({ timeout: 3000 }).catch(() => {});
          await page.waitForTimeout(400);
        }
        const input = page.locator('.slider-control input[type="range"]');
        const box = await input.boundingBox().catch(() => null);
        if (box) {
          const y = box.y + box.height / 2;
          await page.mouse.move(box.x + 16, y);
          await page.mouse.down();
          await page.mouse.move(box.x + box.width * 0.22, y, { steps: 8 });
          await page.waitForTimeout(200);
        }
        await shot(page);
        await page.mouse.up().catch(() => {});
        return;
      }
      const check = page.locator('.actionbar .act.check');
      const call = page.locator('.actionbar .act.call');
      if (await check.first().isVisible().catch(() => false)) {
        await check.first().click({ timeout: 2000 }).catch(() => {});
      } else if (await call.first().isVisible().catch(() => false)) {
        await call.first().click({ timeout: 2000 }).catch(() => {});
      } else {
        const next = page.locator('.actionbar .ff-next');
        if (await next.first().isVisible().catch(() => false)) {
          await next.first().click({ timeout: 2000 }).catch(() => {});
        }
      }
    } else if (mode === 'thinking') {
      const showing = await page.evaluate(() => {
        const el = document.querySelector('.waiting');
        if (!el) return '';
        const r = el.getBoundingClientRect();
        const style = getComputedStyle(el);
        if (r.width < 40 || r.height < 8 || style.display === 'none' || style.visibility === 'hidden' || Number(style.opacity) === 0) return '';
        return /thinking/i.test(el.innerText) ? el.innerText : '';
      }).catch(() => '');
      if (showing) {
        await shot(page);
        const still = await page.evaluate(() => {
          const el = document.querySelector('.waiting');
          return el && /thinking/i.test(el.innerText) ? el.innerText : '';
        }).catch(() => '');
        if (still) return;
      }
    } else if (mode === 'win') {
      const won = await page.evaluate(() => {
        const nodes = document.querySelectorAll('.banner, .banner-line, .banner-amount, .victory-carousel, .victory-gallery-plaque');
        return [...nodes].some((n) => /YOU WON/i.test(n.textContent || ''));
      }).catch(() => false);
      const certVisible = await page.locator('.victory-gallery-plaque, .banner-amount').first().isVisible().catch(() => false);
      if (won && certVisible) {
        await page.waitForTimeout(700);
        await shot(page);
        return;
      }
      const coach = page.locator('.coach-panel');
      if (won && await coach.first().isVisible().catch(() => false)) {
        await page.waitForTimeout(800);
        await shot(page);
        return;
      }
      if (await coach.first().isVisible().catch(() => false)) {
        const next = page.locator('.coach-layer .coach-next, .coach-panel button:has-text("NEXT")');
        if (await next.first().isVisible().catch(() => false)) {
          await next.first().click({ timeout: 2000 }).catch(() => {});
        } else {
          await page.keyboard.press('Escape').catch(() => {});
        }
        await page.waitForTimeout(600);
        continue;
      }
      const check = page.locator('.actionbar .act.check');
      const call = page.locator('.actionbar .act.call');
      if (await check.first().isVisible().catch(() => false)) {
        await check.first().click({ timeout: 2000 }).catch(() => {});
      } else if (await call.first().isVisible().catch(() => false)) {
        await call.first().click({ timeout: 2000 }).catch(() => {});
      } else {
        const next = page.locator('.actionbar .ff-next');
        if (await next.first().isVisible().catch(() => false)) {
          await next.first().click({ timeout: 2000 }).catch(() => {});
        }
      }
    }
    await page.waitForTimeout(400);
  }
  throw new Error(`timed out waiting to capture play:${mode}`);
}

const browser = await chromium.launch({
  executablePath: chrome,
  headless: true,
  args: [
    '--use-gl=angle', '--use-angle=swiftshader',
    '--enable-unsafe-swiftshader', '--no-sandbox',
    '--disable-dev-shm-usage', '--hide-scrollbars',
  ],
});
const context = await browser.newContext({
  viewport: { width: 1280, height: 720 },
  deviceScaleFactor: 1,
});
await context.addInitScript((seed) => {
  localStorage.setItem('cinematic-poker-player-name', 'Jake');
  localStorage.setItem('cinematic-poker-table-scene', 'saloon');
  localStorage.setItem('cinematic-poker-board-hint-seen', '1');
  if (seed) {
    localStorage.setItem('dead-mans-hand-wins-v1', JSON.stringify([{
      version: 1,
      handNumber: 44,
      capturedAtUtcMs: Date.now(),
      playerName: 'Jake',
      amount: 340,
      headline: 'YOU WON — everyone folded.',
      holeCards: 'Qc 4s',
      boardCards: '',
      coachHandId: '',
      coachHeading: '',
      coachWhyWon: '',
      coachLesson: '',
    }]));
  }
}, seedWin);
const page = await context.newPage();
page.setDefaultTimeout(30000);
try {
  if (preview === 'play:advice') await playUntil(page, 'advice');
  else if (preview === 'play:bet') await playUntil(page, 'bet');
  else if (preview === 'play:thinking') await playUntil(page, 'thinking');
  else if (preview === 'play:win') await playUntil(page, 'win');
  else if (preview) await openPreview(page);
  else throw new Error(`task ${taskId} has no preview`);
} finally {
  await browser.close();
}
