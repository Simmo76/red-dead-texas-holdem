// The busted-player game over screen is the painted plaque, with hit
// targets on the Restart and Export Stats pills.
// Run: node tools/game-over-panel.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

assert(
  home.includes('img/game-over/panel.png'),
  'Home.razor: game-over plaque art wired',
);
assert(
  /_humanLost && !_isGuest[\s\S]*?game-over-restart[\s\S]*?StartSession/.test(home),
  'Home.razor: Restart hit target calls StartSession',
);
assert(
  /game-over-export[\s\S]*?OpenExportPanel/.test(home),
  'Home.razor: Export Stats hit target opens the export panel',
);
assert(
  home.includes('aria-label="Restart"') && home.includes('aria-label="Export stats"'),
  'Home.razor: painted buttons keep accessible names',
);
assert(home.includes('overpreview=1'), 'Home.razor: ?overpreview=1 hook present');
assert(
  /\.game-over-restart\s*\{[^}]*left:\s*24\.8%/.test(css),
  'css: Restart hit target is positioned on the plaque',
);
assert(
  /\.game-over-export\s*\{[^}]*top:\s*72\.4%/.test(css),
  'css: Export Stats hit target is positioned on the plaque',
);
assert(
  home.includes('btn-sit-new-table.png'),
  'Home.razor: table-win actions still wired',
);

console.log('game-over-panel: OK');
