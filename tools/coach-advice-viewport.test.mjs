// Open Poker Coach Advice must never clip under the top of the screen.
// The plate-body owns a definite max-height scrollport so finger-pan works
// (max-height on a row-flex parent alone does not create a scroll child).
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

const openBody = css.match(
  /\.ai-advice:not\(\.collapsed\)\s+\.ai-advice-plate-body\s*\{([\s\S]*?)\n\}/,
);
assert(openBody, 'css: open plate-body rule missing');
assert(
  /overflow-y:\s*auto/.test(openBody[1]),
  'css: open plate-body is the vertical scrollport',
);
assert(
  /max-height:\s*(var\(--ai-advice-scroll-max\)|calc\(100(?:dv|v)h)/.test(openBody[1]),
  'css: open plate-body has a definite max-height (required for touch scroll)',
);
assert(
  /touch-action:\s*pan-y/.test(openBody[1]),
  'css: open plate-body allows finger pan',
);
assert(
  /-webkit-overflow-scrolling:\s*touch/.test(openBody[1]),
  'css: open plate-body uses momentum scrolling on iOS',
);

const why = css.match(/\.ai-advice-why\s*\{([\s\S]*?)\n\}/);
assert(why, 'css: .ai-advice-why rule missing');
assert(
  !/max-height:/.test(why[1]) && !/overflow-y:\s*auto/.test(why[1]),
  'css: why-block no longer owns a nested max-height scroll (plate-body scrolls)',
);

assert(
  home.includes('ai-advice-plate-body')
    && home.includes('@onwheel:stopPropagation')
    && home.includes('@onpointerdown:stopPropagation'),
  'Home.razor: plate-body keeps wheel/pointer pan from bubbling while open',
);
assert(
  home.includes('OnAdviceChipClick'),
  'Home.razor: only the collapsed chip opens advice (open plate stays scrollable)',
);
assert(
  home.includes('ai-advice-lesson') && home.includes('ToggleAdviceLesson'),
  'Home.razor: why-copy lives in a secondary collapsible lesson group',
);
assert(
  /ai-advice-lesson-head[\s\S]*ToggleAdviceLesson/.test(home),
  'Home.razor: only the lesson head toggles collapse so text can finger-pan',
);

console.log('coach-advice-viewport: ok');
