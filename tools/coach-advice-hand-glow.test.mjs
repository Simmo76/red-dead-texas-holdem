// Live Poker Coach why-copy rings the hole-card ranks and the named
// holding, and those words throb with the same gold pulse as the cards.
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import assert from 'node:assert/strict';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const markup = readFileSync(
  join(root, 'Assets/Scripts/Engine/Coaching/CoachHighlightMarkup.cs'),
  'utf8',
);
const advisor = readFileSync(
  join(root, 'Assets/Scripts/Engine/Coaching/LiveCoachAdvisor.cs'),
  'utf8',
);

assert(
  home.includes('AdviceHighlighted(_advice.RationaleLead)')
    && home.includes('AdviceHighlighted(_advice.RationaleDetail)'),
  'Home.razor: why lead and detail render highlighted hand phrases',
);
assert(
  home.includes('ai-advice-hot') && home.includes('SegmentLive'),
  'Home.razor: highlighted advice spans use the live hand markup',
);
assert(
  home.includes('hand-glow') && home.includes('advice-hand-glow'),
  'Home.razor: open advice marks the hole cards that the copy names',
);
assert(
  markup.includes('SegmentLive') && markup.includes('LivePhrases'),
  'CoachHighlightMarkup: live advice phrases come from the hole cards and hand name',
);
assert(
  advisor.includes('FillHandHighlights') && advisor.includes('HighlightCodes'),
  'LiveCoachAdvisor: advice carries the hole cards the plaque should ring',
);
assert(
  css.includes('@keyframes advice-hand-text-glow')
    && css.includes('@keyframes advice-hand-card-glow'),
  'app.css: advice text and hole cards share a throb',
);
assert(
  /\.ai-advice-hot\s*\{[^}]*animation:\s*advice-hand-text-glow\s+1\.7s/.test(css)
    && /\.hud-card\.hand-glow\s*\{[^}]*animation:\s*advice-hand-card-glow\s+1\.7s/.test(css)
    && css.includes('.hud-board.advice-hand-glow .hud-hole .hud-card.hand-glow'),
  'app.css: advice glow and hole-card glow use the same 1.7s pulse',
);
assert(
  /prefers-reduced-motion:\s*reduce[\s\S]*\.ai-advice-hot[\s\S]*animation:\s*none/.test(css),
  'app.css: reduced motion keeps a steady advice glow',
);
