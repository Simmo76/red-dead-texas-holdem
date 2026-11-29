// Static acceptance: Call/All-in amount pills hang below plaque verbs.
// Run: node tools/plaque-amt-clearance.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const previewCss = readFileSync(join(root, 'tools/call-pill-preview/css/preview.css'), 'utf8');

assert(
  /class="act plaque call"[\s\S]*?class="plaque-amt"/.test(home),
  'Home.razor: Call plaque has plaque-amt',
);
assert(
  /class="act plaque allin"[\s\S]*?class="plaque-amt"/.test(home),
  'Home.razor: All-in plaque has plaque-amt',
);

const baseRule = css.match(/button\.act\.plaque\s+\.plaque-amt\s*\{([^}]+)\}/);
assert(baseRule, 'css: plaque-amt rule present');
const bottomMatch = baseRule[1].match(/bottom:\s*(-?\d+)px/);
assert(bottomMatch, 'css: plaque-amt has bottom offset');
const bottomPx = Number(bottomMatch[1]);
assert(
  bottomPx <= -10,
  `css: plaque-amt bottom must clear CALL/ALL-IN (got ${bottomPx}px, need <= -10px)`,
);

const padMatch = css.match(/:root\s*\{[^}]*--actionbar-bottom-pad:\s*(\d+)px/);
assert(padMatch, 'css: --actionbar-bottom-pad defined on :root');
const padPx = Number(padMatch[1]);
assert(
  padPx >= Math.abs(bottomPx),
  `css: actionbar-bottom-pad (${padPx}px) must cover hung pill (${bottomPx}px)`,
);

assert(
  /transform:\s*scale\(\s*0\.9\s*,\s*0\.78\s*\)/.test(baseRule[1]),
  'css: plaque-amt must squash vertically (scale X,Y)',
);
assert(
  /padding:\s*0\s+7px/.test(baseRule[1]),
  'css: plaque-amt vertical padding must be tight (0 7px)',
);
assert(
  /line-height:\s*1\.05/.test(baseRule[1]),
  'css: plaque-amt line-height must be tightened',
);

const compactAmt = css.match(
  /button\.act\.plaque\s+\.plaque-amt\s*\{[^}]*bottom:\s*(-?\d+)px[^}]*font-size:\s*24px/,
) || css.match(
  /button\.act\.plaque\s+\.plaque-amt\s*\{[^}]*font-size:\s*24px[^}]*bottom:\s*(-?\d+)px/,
);
assert(compactAmt, 'css: compact plaque-amt bottom present');
const compactBottom = Number(compactAmt[1]);
assert(
  compactBottom <= -10,
  `css: compact plaque-amt bottom must clear verbs (got ${compactBottom}px)`,
);
assert(
  /--actionbar-bottom-pad:\s*18px/.test(css),
  'css: compact actionbar pad covers hung compact pill',
);

const previewBottom = previewCss.match(/button\.act\.plaque\s+\.plaque-amt\s*\{[^}]*bottom:\s*(-?\d+)px/);
assert(previewBottom, 'call-pill-preview: plaque-amt bottom present');
assert(
  Number(previewBottom[1]) === bottomPx,
  `call-pill-preview bottom (${previewBottom[1]}px) must match app.css (${bottomPx}px)`,
);

console.log(`plaque-amt-clearance: OK (bottom ${bottomPx}px, pad ${padPx}px)`);
