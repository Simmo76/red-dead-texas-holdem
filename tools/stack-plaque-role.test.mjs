// Seat 0's dealer/blind puck lives on the bottom stack plaque; the floating
// actor window is only for opponents. Run: node tools/stack-plaque-role.test.mjs
import { readFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');

assert(home.includes('ShowActorCard'), 'Home.razor: ShowActorCard gate');
assert(home.includes('HudActor.Seat != 0'), 'Home.razor: actor card skips local seat 0');
assert(home.includes('HumanRoleChip'), 'Home.razor: HumanRoleChip on stack plaque');
assert(home.includes('hud-stack-role'), 'Home.razor: role puck class on stack plaque');
assert(home.includes('ShowActorCard && !ActorCardUnderPot'), 'Home.razor: hand-rail actor card uses ShowActorCard');
assert(home.includes('ActorCardUnderPot && ShowActorCard'), 'Home.razor: under-pot actor card uses ShowActorCard');

assert(css.includes('.actionbar > .hud-stack .hud-stack-role'), 'css: stack plaque role puck rule');
assert(css.includes('position: absolute'), 'css: role puck is absolutely placed on the plaque');

for (const name of ['chip-dealer.png', 'chip-small-blind.png', 'chip-big-blind.png', 'stack-plaque.png']) {
  assert(
    existsSync(join(root, `Web/CinematicPoker.Web/wwwroot/img/ui/${name}`)),
    `missing img/ui/${name}`,
  );
}

console.log('stack-plaque-role: OK');
