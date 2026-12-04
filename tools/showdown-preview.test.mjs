// ?showdownpreview=1 deep link for hand-compare plaque QA on branch previews.
// Run: node tools/showdown-preview.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

assert(home.includes('showdownpreview=1'), 'Home.razor: ?showdownpreview=1 hook present');
assert(home.includes('ShowShowdownPreview'), 'Home.razor: showdown preview fixture');
assert(home.includes('data-seat-count'), 'Home.razor: seat count on showdown strip');
assert(home.includes('two pair'), 'Home.razor: sample hand label in preview');

console.log('showdown-preview: OK');