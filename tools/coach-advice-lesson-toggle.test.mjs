// Poker Coach Advice lesson is a secondary collapsible group. Tapping the
// head expands/collapses the why-copy without closing the plate. A tap on
// the coach portrait, the left plaque, or the explanation closes the whole
// window; a finger-pan does not. A tap outside the plate still collapses
// via the game-root dismiss (and a felt tap must not also switch into the
// overhead camera).
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import assert from 'node:assert/strict';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const coach = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.Coach.cs'), 'utf8');
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const scene = readFileSync(
  join(root, 'Web/CinematicPoker.Web/wwwroot/js/poker-scene.js'),
  'utf8',
);
const store = readFileSync(
  join(root, 'Web/CinematicPoker.Web/wwwroot/js/poker-coach-store.js'),
  'utf8',
);

assert(
  home.includes('ai-advice-lesson') && home.includes('ToggleAdviceLesson'),
  'Home.razor: lesson group uses ToggleAdviceLesson',
);
assert(
  home.includes('WHY THIS PLAY'),
  'Home.razor: lesson group has a WHY THIS PLAY head',
);
assert(
  home.includes('ai-advice-summary') && home.includes('CloseOpenAdvice'),
  'Home.razor: upper summary tap closes the whole open coach window',
);
assert(
  /private async Task OnAdviceChipClick\(\)\s*\{[\s\S]*?CloseOpenAdvice\(\);/.test(home),
  'Home.razor: open coach tap on the portrait, left plaque, or explanation closes the window',
);
assert(
  home.includes('ai-advice-why') && /class="ai-advice-why"[^>]*title="Close coach advice"/.test(home),
  'Home.razor: Why this play explanation tap closes the open coach window',
);
assert(
  !/class="ai-advice-why"[\s\S]{0,180}@onclick:stopPropagation/.test(home),
  'Home.razor: explanation tap bubbles so the open coach can close',
);
assert(
  home.includes('pokerCoachStore.adviceWasPan') && coach.includes('bindAdviceTap')
    && store.includes('bindAdviceTap') && store.includes('adviceWasPan'),
  'coach store: a finger-pan on the open coach does not count as a close tap',
);
assert(
  /private void ToggleAdviceLesson\(\)\s*\{[^}]*\}/s.test(home)
    && !/private void ToggleAdviceLesson\(\)\s*\{[^}]*pokerAudio\.button[^}]*\}/s.test(home),
  'Home.razor: lesson toggle does not double the global role=button click sound',
);
assert(
  /private async Task CloseOpenAdvice\(\)\s*\{[^}]*\}/s.test(home)
    && !/private async Task CloseOpenAdvice\(\)\s*\{[^}]*pokerAudio\.button[^}]*\}/s.test(home)
    && !/private async Task CloseOpenAdvice\(\)\s*\{[^}]*ToggleAdvice\(\)[^}]*\}/s.test(home),
  'Home.razor: upper-summary close does not double the global role=button click sound',
);
assert(
  /ai-advice-lesson-head[\s\S]*@onclick:stopPropagation="true"/.test(home),
  'Home.razor: lesson head tap does not bubble into the chip click',
);
assert(
  /class="ai-advice[^"]*"[\s\S]*@onclick:stopPropagation="true"/.test(home),
  'Home.razor: plate tap does not also hit the root dismiss',
);
assert(
  /CollapseHudBoard\([\s\S]*SetAdviceCollapsed\(true\)/.test(home),
  'Home.razor: outside tap collapses open coach advice',
);
assert(
  home.includes('DismissCoachAdviceFromFelt')
    && home.includes('setCoachAdviceOpen')
    && home.includes('SyncCoachAdviceOpenToScene'),
  'Home.razor: syncs open advice to the scene and accepts felt dismiss',
);
assert(
  scene.includes('setCoachAdviceOpen')
    && /coachAdviceOpen[\s\S]*DismissCoachAdviceFromFelt[\s\S]*setOverhead\(true\)/.test(scene),
  'poker-scene: felt tap dismisses open coach advice instead of entering overhead',
);
assert(
  css.includes('.ai-advice-lesson') && css.includes('.ai-advice-lesson-head'),
  'css: lesson group box styles present',
);
assert(
  /\.ai-advice-lesson\s*\{[^}]*background:\s*rgba\(42,\s*14,\s*12,\s*0\.92\)/.test(css)
    && /\.ai-advice-lesson\s*\{[^}]*border:\s*1\.5px\s+solid\s+rgba\(212,\s*175,\s*80/.test(css),
  'css: lesson group keeps burgundy + gold around the full explanation',
);
assert(
  css.includes('.ai-advice-lesson.collapsed .ai-advice-lesson-chevron'),
  'css: collapsed lesson rotates the chevron',
);

console.log('coach-advice-lesson-toggle: ok');
