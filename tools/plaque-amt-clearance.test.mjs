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
  /class="act plaque call"[\s\S]*?action-call-word\.png[\s\S]*?class="plaque-amt"[\s\S]*?action-call-diamond\.png[\s\S]*?action-call-star\.png/.test(home),
  'Home.razor: Call is the word, amount, diamond and star on the plaque',
);
assert(
  /class="act plaque allin"[\s\S]*?action-allin-word\.png[\s\S]*?class="plaque-amt"[\s\S]*?action-allin-star\.png[\s\S]*?action-allin-chips\.png/.test(home),
  'Home.razor: All-in is the word, amount, star and chips on the plaque',
);
assert(!/action-call\.png\?/.test(home), 'Home.razor: Call no longer uses the single fixed plaque');
assert(/action-allin-banner\.png/.test(css), 'css: all-in plaque uses the separate banner');
assert(/border-image-slice:\s*0 226 0 226 fill/.test(css), 'css: all-in banner grows from the middle');
assert(/button\.act\.plaque\.allin \.plaque-amt\s*\{[^}]*justify-content:\s*center/.test(css), 'css: all-in amount is centered in the open field');
assert(/button\.act\.plaque\.allin \.allin-word\s*\{[^}]*1855 \/ 415/.test(css), 'css: ALL-IN letters keep their own aspect');

assert(/action-call-banner\.png/.test(css), 'css: call plaque uses the separate banner');
assert(/border-image-slice:\s*0 184 0 184 fill/.test(css), 'css: call banner grows from the middle');
assert(/button\.act\.plaque\.call \.plaque-amt\s*\{[^}]*justify-content:\s*center/.test(css), 'css: call amount is centered in the open field');
assert(/button\.act\.plaque\.call \.call-word\s*\{[^}]*701 \/ 201/.test(css), 'css: CALL letters keep their own aspect');

assert(/action-call-banner\.png/.test(previewCss), 'call-pill-preview uses the separate banner');
assert(/action-call-word\.png/.test(previewHtml), 'call-pill-preview shows the word beside the amount');
assert(/action-fold-word\.png/.test(home) && /action-fold-banner\.png/.test(css), 'Fold is split into banner, word, diamond and star');
assert(/action-raise-word\.png/.test(home) && /action-raise-banner\.png/.test(css), 'Raise is split into banner, word, diamond and star');

const actionBarJs = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/js/poker-actionbar.js'), 'utf8');
const indexHtml = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/index.html'), 'utf8');
assert(/class="actionbar-slot"/.test(home), 'Home.razor: action row sits in a measured slot');
assert(/zoom:\s*var\(--actionbar-fit\)/.test(css), 'css: the action row scales with --actionbar-fit');
assert(/getBoundingClientRect/.test(actionBarJs), 'poker-actionbar.js fits from the real button edges');
assert(/poker-actionbar\.js/.test(indexHtml), 'index.html loads the action-bar fitter');

console.log('plaque-amt-clearance: OK (amount inside stretched call/all-in)');
