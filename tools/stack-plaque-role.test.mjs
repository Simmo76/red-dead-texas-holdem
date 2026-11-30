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

const stackRule = css.match(/\.actionbar\s*>\s*\.hud-stack\s*\{([^}]+)\}/);
assert(stackRule, 'css: actionbar hud-stack rule');
assert(/--stack-min-w:\s*calc\(var\(--stack-h\)\s*\*\s*2117\s*\/\s*580\)/.test(stackRule[1]), 'css: rounded plaque floors width to artwork aspect');
assert(/width:\s*max-content/.test(stackRule[1]), 'css: plate grows with name and $');
assert(/font-size:\s*calc\(var\(--stack-h\)\s*\*\s*0\.72\)/.test(stackRule[1]), 'css: name/$ scale with plaque height');
assert(/font-weight:\s*700/.test(stackRule[1]), 'css: stack plate type is bold');
assert(/background:\s*transparent;/.test(stackRule[1]), 'css: plate art is painted by ::before, not a stretched background');

const frameRule = css.match(/\.actionbar\s*>\s*\.hud-stack::before\s*\{([^}]+)\}/);
assert(frameRule, 'css: 9-slice ::before frame for the stack plaque');
assert(/border-image-slice:\s*103\s+290\s+113\s+560\s+fill/.test(frameRule[1]), 'css: stack plaque slices keep caps and medallion fixed');
assert(/border-image-repeat:\s*stretch/.test(frameRule[1]), 'css: only the middle felt stretches');

assert(/left:\s*calc\(var\(--stack-h\)\s*\*\s*0\.13\)/.test(css), 'css: role puck is anchored to the fixed left cap');

const nameRule = css.match(/\.actionbar\s*>\s*\.hud-stack\s+\.hud-stack-name\s*\{([^}]+)\}/);
assert(nameRule, 'css: actionbar hud-stack-name rule');
assert(/font-size:\s*1em/.test(nameRule[1]), 'css: player name is full plate size');
assert(/font-weight:\s*700/.test(nameRule[1]), 'css: player name is bold');
assert(/-webkit-text-stroke:/.test(nameRule[1]), 'css: player name uses hairline stroke weight');

const amtRule = css.match(/\.actionbar\s*>\s*\.hud-stack\s+b\s*\{([^}]+)\}/);
assert(amtRule, 'css: actionbar hud-stack amount rule');
assert(/font-weight:\s*800/.test(amtRule[1]), 'css: $ amount is extra bold');
assert(/-webkit-text-stroke:/.test(amtRule[1]), 'css: $ amount uses hairline stroke weight');

for (const name of ['chip-dealer.png', 'chip-small-blind.png', 'chip-big-blind.png', 'stack-plaque.png']) {
  assert(
    existsSync(join(root, `Web/CinematicPoker.Web/wwwroot/img/ui/${name}`)),
    `missing img/ui/${name}`,
  );
}

console.log('stack-plaque-role: OK');
