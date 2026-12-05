// coachpreview=1 paints NEXT HAND for layout QA but still cannot advance play.
// Run: node tools/coach-preview-next.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

const coachCs = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.Coach.cs'), 'utf8');
const razor = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');

assert(
  /CoachShowsNextButton\s*=>\s*_coachPreview\s*\|\|\s*CoachCanAdvance/.test(coachCs),
  'preview mode may paint NEXT even when advance is disabled',
);
assert(
  /CoachCanAdvance\s*=>[\s\S]*?!_coachPreview/.test(coachCs),
  'real advance still requires a live between-hands flow',
);
assert(
  /bool advance = _coachFlow\.Close\(nextHand && !_coachPreview/.test(coachCs),
  'preview NEXT dismisses without dealing',
);
assert(razor.includes('CoachShowsNextButton'), 'razor binds the preview-aware NEXT control');

console.log('coach-preview-next: OK');