// ?ffpreview=1 deep link for Skip / Next plaque QA on branch previews.
// Run: node tools/ff-buttons-preview.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

assert(home.includes('ffpreview=1'), 'Home.razor: ?ffpreview=1 hook present');
assert(
  /_ffPreview[\s\S]*CanFastForward/.test(home),
  'Home.razor: ff preview enables fast-forward chrome',
);
assert(
  home.includes('action-skip.png') && home.includes('action-nexthand.png'),
  'Home.razor: Skip and Next plaque art wired',
);
assert(
  !/action-nexthand\.png\?v=\d+" alt="Next"/.test(home),
  'Home.razor: Next plaque no longer reads as Next alone',
);
assert(
  (home.match(/action-nexthand\.png\?v=7" alt="Next hand"/g) || []).length === 2
    && home.includes('action-nexthand.png?v=7" alt="@CoachAdvanceLabel"'),
  'Home.razor: table and coach Next plaques share the Next hand art',
);

console.log('ff-buttons-preview: OK');