// ?coachnextpreview=1 deep link for Hand Review + NEXT plaque QA on branch previews.
// Run: node tools/coach-next-preview.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const coach = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.Coach.cs'), 'utf8');
const fixtures = readFileSync(join(root, 'Assets/Scripts/Engine/Coaching/CoachFixtures.cs'), 'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

assert(coach.includes('coachnextpreview=1'), 'Home.Coach.cs: ?coachnextpreview=1 hook present');
assert(coach.includes('_coachPreviewNext'), 'Home.Coach.cs: preview-NEXT flag');
assert(/_coachPreviewNext[\s\S]*CoachCanAdvance/.test(coach), 'Home.Coach.cs: NEXT visible in preview-next mode');
assert(coach.includes('EveryoneFoldedWin'), 'Home.Coach.cs: fold-win fixture for preview');
assert(fixtures.includes('EveryoneFoldedWin'), 'CoachFixtures: EveryoneFoldedWin fixture');

console.log('coach-next-preview: OK');