// Capture talking-head close-ups via Playwright video, then trim to H.264 plates.
import { chromium } from 'playwright-core';
import { spawnSync } from 'child_process';
import { mkdirSync, rmSync, existsSync, readdirSync, renameSync } from 'fs';
import { join } from 'path';

const OUT = '/tmp/trailer20/talks';
const BASE = 'http://127.0.0.1:8123/trailer/talk-head.html';
mkdirSync(OUT, { recursive: true });

const SHOTS = [
  {
    id: 'jake',
    // Jacob's Talk/Bet clips barely move in bust framing; CowboyGirl reads as a talking take.
    m: '/models/characters/western/CowboyGirl.glb',
    yaw: 10,
    dur: 3.4,
    who: 'BILLIE',
    line: "I must think about this...",
    tone: 'saloon',
    zoom: 0.88,
    clip: 'Talk',
  },
  {
    id: 'max',
    m: '/models/characters/western/Bandit.glb',
    yaw: -8,
    dur: 3.5,
    who: 'MAXIMILIAN',
    line: 'Fold. Bad price. Let it go.',
    tone: 'saloon',
    zoom: 0.92,
  },
  {
    id: 'table',
    m: '/models/characters/western/Sheriff.glb',
    yaw: 18,
    dur: 2.6,
    who: 'THE TABLE',
    line: "I'M ALL IN.",
    tone: 'saloon',
    zoom: 0.9,
  },
  {
    id: 'alex',
    m: '/models/characters/street/Fighter1.glb',
    yaw: -14,
    dur: 3.3,
    who: 'ALEX IRON-FIST',
    line: 'Call him. Raise him. Win it.',
    tone: 'octagon',
    zoom: 0.92,
  },
  {
    id: 'rosa',
    m: '/models/characters/western/CowboyGirl.glb',
    yaw: 6,
    dur: 2.8,
    who: 'ROSA',
    line: "Don't beat yourself up.",
    tone: 'saloon',
    zoom: 0.9,
  },
];

const browser = await chromium.launch({
  executablePath: '/usr/local/bin/google-chrome',
  headless: true,
  args: [
    '--use-gl=angle', '--use-angle=swiftshader',
    '--enable-unsafe-swiftshader', '--no-sandbox',
    '--disable-dev-shm-usage', '--hide-scrollbars',
    '--autoplay-policy=no-user-gesture-required',
  ],
});

for (const shot of SHOTS) {
  const dir = join(OUT, `raw-${shot.id}`);
  rmSync(dir, { recursive: true, force: true });
  mkdirSync(dir, { recursive: true });

  const ctx = await browser.newContext({
    viewport: { width: 1280, height: 720 },
    deviceScaleFactor: 1,
    recordVideo: { dir, size: { width: 1280, height: 720 } },
  });
  const page = await ctx.newPage();
  const qs = new URLSearchParams({
    m: shot.m,
    yaw: String(shot.yaw),
    dur: String(shot.dur),
    who: shot.who,
    line: shot.line,
    tone: shot.tone,
    zoom: String(shot.zoom),
    clip: shot.clip || 'Talk',
  });
  if (shot.nosit) qs.set('nosit', shot.nosit);
  const url = `${BASE}?${qs}`;
  console.log('capture', shot.id, url);
  await page.goto(url, { waitUntil: 'networkidle', timeout: 120000 });
  await page.waitForFunction(() => window.__ready === true, { timeout: 90000 });
  await page.waitForFunction(() => window.__done === true, { timeout: 30000 });
  await page.waitForTimeout(250);
  const webm = await page.video().path();
  await ctx.close();

  const mp4 = join(OUT, `${shot.id}.mp4`);
  // Trim lead-in: Playwright often records ~0.3–0.8s before __start equivalent;
  // our page starts animating at __ready, so keep almost all of it.
  const r = spawnSync('ffmpeg', [
    '-y', '-i', webm,
    '-an',
    '-vf', 'fps=30,scale=1280:720:flags=lanczos',
    '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-preset', 'fast', '-crf', '18',
    '-t', String(shot.dur + 0.15),
    mp4,
  ], { encoding: 'utf8' });
  if (r.status !== 0) {
    console.error(r.stderr);
    process.exit(1);
  }
  console.log('wrote', mp4);
}

await browser.close();
console.log('all talks captured');
