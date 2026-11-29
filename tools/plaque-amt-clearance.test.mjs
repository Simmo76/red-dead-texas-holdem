// Call and All-in amounts sit to the right of the verb, inside a plaque
// that stretches with the label the same way the stack plate does.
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
const previewHtml = readFileSync(join(root, 'tools/call-pill-preview/index.html'), 'utf8');

assert(
  /class="act plaque call"[\s\S]*?class="plaque-sizer"[\s\S]*?class="plaque-amt"/.test(home),
  'Home.razor: Call amount follows a sizer so it sits to the right of the verb',
);
assert(
  /class="act plaque allin"[\s\S]*?class="plaque-sizer"[\s\S]*?class="plaque-amt"/.test(home),
  'Home.razor: All-in amount follows a sizer so it sits to the right of the verb',
);
assert(!/action-call\.png/.test(home), 'Home.razor: Call no longer uses a fixed img');
assert(!/action-allin\.png/.test(home), 'Home.razor: All-in no longer uses a fixed img');

assert(/background-size:\s*100% 100%/.test(css), 'css: call/all-in plaque stretches to the button box');
assert(/width:\s*max-content/.test(css), 'css: call/all-in width follows the amount');
assert(/--verb:\s*0\.78/.test(css), 'css: call keeps the amount to the right of CALL');
assert(/--verb:\s*0\.86/.test(css), 'css: all-in keeps the amount to the right of ALL-IN');

assert(
  /button\.act\.plaque\.call \.plaque-amt,\s*button\.act\.plaque\.allin \.plaque-amt\s*\{[^}]*position:\s*relative/.test(css),
  'css: amount is in flow inside the plaque',
);
assert(
  !/button\.act\.plaque\.call \.plaque-amt,\s*button\.act\.plaque\.allin \.plaque-amt\s*\{[^}]*bottom:\s*-/.test(css),
  'css: amount is not hung below the plaque',
);

assert(/background-size:\s*100% 100%/.test(previewCss), 'call-pill-preview stretches like the app');
assert(/plaque-sizer/.test(previewHtml), 'call-pill-preview shows the amount beside the verb');

console.log('plaque-amt-clearance: OK (amount inside stretched call/all-in)');
