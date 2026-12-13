// Live "What would AI do?" why-block: skim lead + teaching detail, scrollable
// so longer copy fits the plaque. Thin folds must not claim a "bad price".
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import assert from 'node:assert/strict';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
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
  home.includes('LiveCoachFacingPolicy.Decide'),
  'Home.razor: facing-bet action uses LiveCoachFacingPolicy',
);
assert(
  home.includes('LiveCoachFacingPolicy.FacingRaiseTarget')
    && home.includes('AceKingCheapPreflop'),
  'Home.razor: pot-add raise size + Ace-King cheap-preflop refuse-fold',
);
assert(
  !home.includes('2.2 + MaxAggression * 1.3'),
  'Home.razor: must not keep the ×3 CurrentBet raise ladder',
);
assert(
  rationale.includes('boardCards >= 5')
    && rationale.includes('five board cards'),
  'LiveCoachRationale: river check never invents a free card',
);
assert(
  home.includes('LiveCoachFacingPolicy.ValueRaiseEquityFloor'),
  'Home.razor: documents the value-raise equity floor',
);
assert(
  home.includes('LiveCoachRationale.UnopenedBet'),
  'Home.razor: unopened bet uses LiveCoachRationale',
);
assert(
  home.includes('RationaleLead') && home.includes('RationaleDetail'),
  'Home.razor: advice stores lead + detail paragraphs',
);
assert(
  home.includes('ai-advice-why-lead') && home.includes('ai-advice-why-detail'),
  'Home.razor: renders lead and detail paragraphs',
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
  rationale.includes('struct CoachLesson') || rationale.includes('readonly struct CoachLesson'),
  'LiveCoachRationale: CoachLesson carries lead + detail',
);
assert(
  rationale.includes('versus random cards')
    && rationale.includes('who chose to put money in'),
  'LiveCoachRationale: thin fold explains random equity vs a betting hand',
);
assert(
  rationale.includes('paying you back often enough'),
  'LiveCoachRationale: short fold explains the pot price',
);
assert(
  rationale.includes('bottom pair, middle pair'),
  'LiveCoachRationale: thin fold names weak holdings overrated by random equity',
);
assert(
  !rationale.includes('bad price'),
  'LiveCoachRationale: never claims bad price on a thin fold',
);
assert(
  /\.ai-advice:not\(\.collapsed\)\s+\.ai-advice-plate\s*\{[^}]*overflow-y:\s*scroll/.test(css),
  'css: open plate is the vertical scrollport for the whole coach window',
);
assert(
  /\.ai-advice:not\(\.collapsed\)\s*\{[^}]*--ai-advice-top-gap/.test(css),
  'css: open advice keeps a top safe gap under the screen edge',
);
assert(
  preview.includes('ai-advice-why-lead') && preview.includes('ai-advice-why-detail'),
  'coach advice preview shows lead + detail paragraphs',
);

console.log('coach-practical-rationale: ok');
