// ?showdownpreview=1 deep link for hand-compare strip QA on branch previews.
// Run: node tools/showdown-preview.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

assert(home.includes('showdownpreview=1'), 'Home.razor: ?showdownpreview=1 hook present');
assert(home.includes('showdownsolo=1'), 'Home.razor: ?showdownsolo=1 hook present');
assert(/_showdownPreview[\s\S]*CanFastForward/.test(home), 'Home.razor: showdown preview enables fast-forward chrome');
assert(home.includes('ShowShowdownPreview'), 'Home.razor: fixture populates compare strip');
assert(home.includes('ShowShowdownSoloPreview'), 'Home.razor: solo fixture for one-seat strip QA');
assert(home.includes('Charlie Cold-Iron'), 'Home.razor: design-sheet winner in fixture');
assert(/showdown-strip.*\? "solo"/.test(home), 'Home.razor: solo class when one seat in strip');
assert(css.includes('.showdown-strip.solo'), 'css: solo strip centers one seat');
assert(home.includes('ShowStepwiseSkip'), 'Home.razor: showdown compare hides redundant Skip');

console.log('showdown-preview: OK');