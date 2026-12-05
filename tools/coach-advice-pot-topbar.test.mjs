// When live poker coach advice is open, the pot plaque moves beside the
// logo on the top bar so it stays visible above the advisor card.
// Run: node tools/coach-advice-pot-topbar.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const css = readFileSync(
  join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'),
  'utf8',
);
const coachCs = readFileSync(
  join(root, 'Web/CinematicPoker.Web/Pages/Home.Coach.cs'),
  'utf8',
);
const razor = readFileSync(
  join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'),
  'utf8',
);

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

assert(
  coachCs.includes('CoachAdvicePanelOpen ? " coach-advice-open"'),
  'GameRootClass toggles coach-advice-open from CoachAdvicePanelOpen',
);
assert(
  razor.includes('private bool CoachAdvicePanelOpen'),
  'CoachAdvicePanelOpen still derives from open live advice',
);
assert(
  /\.game3d\.coach-advice-open\s+\.topbar-left\s*\{[\s\S]*flex-direction:\s*row/.test(
    css,
  ),
  'coach-advice-open lays the brand row horizontally',
);
assert(
  css.includes('.game3d.coach-advice-open .topbar-left .hud-pot'),
  'pot plaque styles still target the topbar slot when advice is open',
);
assert(
  css.includes('.game3d.coach-advice-open .hud-meters'),
  'actor column drops under the shorter logo-only stack when advice is open',
);

console.log('coach-advice-pot-topbar: OK');