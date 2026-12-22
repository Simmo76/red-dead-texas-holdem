// Open Poker Coach Advice must never clip under the top of the screen.
// The plate itself is the finger-pan scrollport for the entire coach content.
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import assert from 'node:assert/strict';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');

const openAdvice = css.match(/\.ai-advice:not\(\.collapsed\)\s*\{([\s\S]*?)\n\}/);
assert(openAdvice, 'css: open .ai-advice rule missing');
assert(
  openAdvice[1].includes('--ai-advice-top-gap')
    && /10px/.test(openAdvice[1])
    && openAdvice[1].includes('safe-area-inset-top'),
  'css: open advice keeps a ~10px (+ safe-area) gap under the screen top',
);
assert(
  openAdvice[1].includes('--ai-advice-actionbar-reserve')
    && openAdvice[1].includes('--action-btn-h'),
  'css: open advice reserves space for the action bar below',
);
assert(
  openAdvice[1].includes('--ai-advice-scroll-max'),
  'css: open advice defines --ai-advice-scroll-max for the scrollport',
);

const openPlate = css.match(
  /\.ai-advice:not\(\.collapsed\)\s+\.ai-advice-plate\s*\{([\s\S]*?)\n\}/,
);
assert(openPlate, 'css: open plate rule missing');
assert(
  /overflow-y:\s*scroll/.test(openPlate[1]),
  'css: open plate is the vertical scrollport (entire coach content)',
);
assert(
  /max-height:\s*var\(--ai-advice-scroll-max\)/.test(openPlate[1]),
  'css: open plate has a definite max-height (required for touch scroll)',
);
assert(
  /touch-action:\s*pan-y/.test(openPlate[1]),
  'css: open plate allows finger pan',
);
assert(
  /-webkit-overflow-scrolling:\s*touch/.test(openPlate[1]),
  'css: open plate uses momentum scrolling on iOS',
);

const openBody = css.match(
  /\.ai-advice:not\(\.collapsed\)\s+\.ai-advice-plate-body\s*\{([\s\S]*?)\n\}/,
);
assert(openBody, 'css: open plate-body rule missing');
assert(
  /overflow:\s*visible/.test(openBody[1]) || !/overflow-y:\s*(auto|scroll)/.test(openBody[1]),
  'css: plate-body is not a nested scrollport (plate scrolls as one)',
);

assert(
  home.includes('ai-advice-plate-body')
    && home.includes('@onwheel:stopPropagation')
    && home.includes('@ontouchstart:stopPropagation'),
  'Home.razor: plate keeps touch/wheel from bubbling to the canvas',
);
assert(
  /ai-advice-plate-body[\s\S]*ai-advice-plate-bg[\s\S]*ai-advice-summary/.test(home),
  'Home.razor: plaque art sits inside the body so it stretches behind the lesson',
);
assert(
  /\.ai-advice-lesson\s*\{[^}]*background:\s*rgba\(42,\s*14,\s*12,\s*0\.92\)/.test(css)
    && /\.ai-advice-lesson\s*\{[^}]*border:\s*1\.5px\s+solid\s+rgba\(212,\s*175,\s*80/.test(css),
  'css: why-box burgundy fill + gold border wrap the full explanation',
);
assert(
  home.includes('OnAdviceChipClick'),
  'Home.razor: collapsed chip opens advice; open plate tap can close it',
);
assert(
  home.includes('ai-advice-summary') && home.includes('CloseOpenAdvice'),
  'Home.razor: open upper chrome closes the whole window on tap',
);
assert(
  home.includes('pokerCoachStore.adviceWasPan'),
  'Home.razor: open plate stays finger-pannable; a pan does not close the window',
);
assert(
  home.includes('ai-advice-lesson') && home.includes('ToggleAdviceLesson'),
  'Home.razor: why-copy lives in a secondary collapsible lesson group',
);
assert(
  /ai-advice-lesson-head[\s\S]*ToggleAdviceLesson/.test(home),
  'Home.razor: lesson head toggles collapse; explanation tap closes the window',
);

console.log('coach-advice-viewport: ok');
