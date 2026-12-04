// ?showdownpreview=1 deep link for hand-compare strip QA on branch previews.
// Run: node tools/showdown-preview.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

assert(home.includes('showdownpreview=1'), 'Home.razor: ?showdownpreview=1 hook present');
assert(/_showdownPreview[\s\S]*CanFastForward/.test(home), 'Home.razor: showdown preview enables fast-forward chrome');
assert(home.includes('ShowShowdownPreview'), 'Home.razor: fixture populates compare strip');
assert(home.includes('Charlie Cold-Iron'), 'Home.razor: design-sheet winner in fixture');

console.log('showdown-preview: OK');