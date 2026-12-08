// Live "What would AI do?" why-lines must teach the decision in plain
// English. The thin-fold bug claimed a "bad price" while equity sat above
// pot odds — learners who know the math get confused, and everyone else
// only sees opaque percentages.
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import assert from 'node:assert/strict';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const rationale = readFileSync(
  join(root, 'Assets/Scripts/Engine/Coaching/LiveCoachRationale.cs'),
  'utf8',
);
const preview = readFileSync(
  join(root, 'tools/coach-advice-pill-preview/index.html'),
  'utf8',
);

assert(
  home.includes('LiveCoachRationale.FacingFold'),
  'Home.razor: facing-bet fold uses LiveCoachRationale',
);
assert(
  home.includes('LiveCoachRationale.FacingCall'),
  'Home.razor: facing-bet call uses LiveCoachRationale',
);
assert(
  home.includes('LiveCoachRationale.FacingRaise'),
  'Home.razor: facing-bet raise uses LiveCoachRationale',
);
assert(
  home.includes('LiveCoachRationale.UnopenedBet'),
  'Home.razor: unopened bet uses LiveCoachRationale',
);
assert(
  !home.includes('bad price, let it go'),
  'Home.razor: must not keep the contradictory thin-fold copy',
);
assert(
  !home.includes('needs better than'),
  'Home.razor: must not compare percentages as the only fold reason',
);
assert(
  rationale.includes('barely clears break-even'),
  'LiveCoachRationale: thin fold names the thin edge',
);
assert(
  rationale.includes('paying you back often enough'),
  'LiveCoachRationale: short fold explains the pot price',
);
assert(
  !rationale.includes('bad price'),
  'LiveCoachRationale: never claims bad price on a thin fold',
);
assert(
  preview.includes('pot covers the price') || preview.includes('worth it'),
  'coach advice preview shows a practical call reason',
);

console.log('coach-practical-rationale: ok');
