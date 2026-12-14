// Live "What would AI do?" why-block: skim lead + teaching detail, scrollable
// so longer copy fits the plaque. Thin folds must not claim a "bad price".
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import assert from 'node:assert/strict';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const advisor = readFileSync(
  join(root, 'Assets/Scripts/Engine/Coaching/LiveCoachAdvisor.cs'),
  'utf8',
);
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
  advisor.includes('LiveCoachRationale.FacingFold'),
  'LiveCoachAdvisor: facing-bet fold uses LiveCoachRationale',
);
assert(
  advisor.includes('LiveCoachRationale.FacingCall'),
  'LiveCoachAdvisor: facing-bet call uses LiveCoachRationale',
);
assert(
  advisor.includes('LiveCoachRationale.FacingRaise'),
  'LiveCoachAdvisor: facing-bet raise uses LiveCoachRationale',
);
assert(
  advisor.includes('LiveCoachFacingPolicy.Decide'),
  'LiveCoachAdvisor: facing-bet action uses LiveCoachFacingPolicy',
);
assert(
  home.includes('LiveCoachAdvisor.Advise'),
  'Home.razor: live panel calls LiveCoachAdvisor.Advise',
);
assert(
  advisor.includes('LiveCoachFacingPolicy.FacingRaiseTarget')
    && advisor.includes('AceKingCheapPreflop')
    && advisor.includes('CheapPreflopContinue'),
  'LiveCoachAdvisor: pot-add raise size + cheap preflop continue (AK raise, KT call)',
);
assert(
  !home.includes('2.2 + MaxAggression * 1.3')
    && !advisor.includes('2.2 + Aggression * 1.3'),
  'Advisor/Home: must not keep the ×3 CurrentBet raise ladder',
);
assert(
  rationale.includes('boardCards >= 5')
    && rationale.includes('five board cards'),
  'LiveCoachRationale: river check never invents a free card',
);
assert(
  advisor.includes('LiveCoachFacingPolicy.ValueRaiseEquityFloor')
    || home.includes('LiveCoachFacingPolicy.ValueRaiseEquityFloor'),
  'Advisor/Home: documents the value-raise equity floor',
);
assert(
  advisor.includes('LiveCoachRationale.UnopenedBet'),
  'LiveCoachAdvisor: unopened bet uses LiveCoachRationale',
);
assert(
  advisor.includes('LiveCoachHandNarration.From')
    || advisor.includes('HandContext('),
  'LiveCoachAdvisor: postflop lessons get a named hand context',
);
assert(
  rationale.includes('You have ')
    && rationale.includes('WithHand'),
  'LiveCoachRationale: lessons prepend You have <holding>',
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
  rationale.includes('barely clears break-even'),
  'LiveCoachRationale: thin fold names the thin edge',
);
assert(
  rationale.includes('paying you back often enough'),
  'LiveCoachRationale: short fold explains the pot price',
);
assert(
  rationale.includes('cushion'),
  'LiveCoachRationale: thin fold detail teaches the pro cushion',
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
