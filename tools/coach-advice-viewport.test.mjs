// Open Poker Coach Advice must never clip under the top of the screen.
// Cap height so the gold top sits ~10px below the top (plus safe-area);
// the plate body scrolls for content that would run off the bottom.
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
  /max-height:\s*calc\(100(?:dv|v)h/.test(openAdvice[1]),
  'css: open advice max-height is viewport-relative',
);
assert(
  openAdvice[1].includes('--ai-advice-actionbar-reserve')
    && openAdvice[1].includes('--action-btn-h'),
  'css: open advice reserves space for the action bar below',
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
  /touch-action:\s*pan-y/.test(openBody[1]),
  'css: open plate-body allows finger pan',
);

const why = css.match(/\.ai-advice-why\s*\{([\s\S]*?)\n\}/);
assert(why, 'css: .ai-advice-why rule missing');
assert(
  !/max-height:/.test(why[1]) && !/overflow-y:\s*auto/.test(why[1]),
  'css: why-block no longer owns a nested max-height scroll (plate-body scrolls)',
);

assert(
  home.includes('ai-advice-plate-body')
    && home.includes('@onwheel:stopPropagation'),
  'Home.razor: plate-body keeps wheel pan from bubbling while open',
);
assert(
  home.includes('ai-advice-lesson') && home.includes('ToggleAdviceLesson'),
  'Home.razor: why-copy lives in a secondary collapsible lesson group',
);

console.log('coach-advice-viewport: ok');
