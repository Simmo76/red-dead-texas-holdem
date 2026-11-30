// Seat 0's dealer/blind puck lives on the bottom stack plaque; the floating
// actor window is only for opponents. The plate is a 3-slice frame that grows
// with the name and $. Run: node tools/stack-plaque-role.test.mjs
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
assert(home.includes('hud-stack-frame'), 'Home.razor: 3-slice frame markup');
assert(home.includes('hud-stack-cap-l'), 'Home.razor: left cap');
assert(home.includes('hud-stack-mid'), 'Home.razor: stretch mid');
assert(home.includes('hud-stack-cap-r'), 'Home.razor: right cap');
assert(home.includes('ShowActorCard && !ActorCardUnderPot'), 'Home.razor: hand-rail actor card uses ShowActorCard');
assert(home.includes('ActorCardUnderPot && ShowActorCard'), 'Home.razor: under-pot actor card uses ShowActorCard');
assert(
  /PlayerNameMaxLength\s*=\s*6/.test(home),
  'Home.razor: player names capped at 6 chars so the stack plaque cannot blow out',
);
assert(
  /maxlength="@PlayerNameMaxLength"/.test(home),
  'Home.razor: name inputs bind maxlength to PlayerNameMaxLength',
);

const profile = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/js/poker-profile.js'), 'utf8');
assert(/MAX_NAME_LEN\s*=\s*6/.test(profile), 'poker-profile.js: persisted names clipped to 6');
assert(/function clipName/.test(profile), 'poker-profile.js: clipName helper');

const hub = readFileSync(join(root, 'Web/CinematicPoker.Server/PokerHub.cs'), 'utf8');
assert(
  /\.Take\(6\)/.test(hub),
  'PokerHub: CleanName caps guest names at 6 characters',
);

assert(css.includes('.actionbar > .hud-stack .hud-stack-role'), 'css: stack plaque role puck rule');
assert(css.includes('position: absolute'), 'css: role puck is absolutely placed on the plaque');

const stackRule = css.match(/\.actionbar\s*>\s*\.hud-stack\s*\{([^}]+)\}/);
assert(stackRule, 'css: actionbar hud-stack rule');
assert(/flex:\s*0\s+0\s+max-content/.test(stackRule[1]), 'css: plate flex-basis is max-content so the name widens it');
assert(/width:\s*max-content/.test(stackRule[1]), 'css: plate width follows name and $');
assert(/font-size:\s*calc\(var\(--stack-h\)\s*\*\s*0\.72\)/.test(stackRule[1]), 'css: name/$ scale with plaque height');
assert(/font-weight:\s*700/.test(stackRule[1]), 'css: stack plate type is bold');

assert(css.includes('.actionbar > .hud-stack .hud-stack-frame'), 'css: 3-slice frame rule');
assert(css.includes('stack-plaque-left.png'), 'css: left cap art');
assert(css.includes('stack-plaque-mid.png'), 'css: mid stretch art');
assert(css.includes('stack-plaque-right.png'), 'css: right cap art');
assert(/left:\s*calc\(var\(--stack-h\)\s*\*\s*0\.13\)/.test(css), 'css: role puck is anchored to the fixed left cap');

assert(
  !/hud-stack-name" style="color:@SeatColor/.test(home),
  'Home.razor: stack name uses shiny plaque CSS, not seat-color inline',
);

const shinyRule = css.match(
  /\.actionbar\s*>\s*\.hud-stack\s+\.hud-stack-name\s*,\s*\.actionbar\s*>\s*\.hud-stack\s+b\s*\{([^}]+)\}/,
);
assert(shinyRule, 'css: shared shiny name/$ rule');
assert(/linear-gradient/.test(shinyRule[1]), 'css: chrome-gold vertical gradient like Fold/Call glyphs');
assert(/background-clip:\s*text/.test(shinyRule[1]), 'css: gradient clipped to letter shapes');
assert(/font-weight:\s*800/.test(shinyRule[1]), 'css: plaque type is extra bold');
assert(/drop-shadow/.test(shinyRule[1]), 'css: emboss drop under chrome fill');
assert(/-webkit-text-stroke:/.test(shinyRule[1]), 'css: dark gold edge bevel on name/$');

const nameRule = css.match(/\.actionbar\s*>\s*\.hud-stack\s+\.hud-stack-name\s*\{([^}]+)\}/);
assert(nameRule, 'css: actionbar hud-stack-name rule');
assert(/max-width:\s*none\s*!important/.test(nameRule[1]), 'css: player name is not capped at 9em');

for (const name of [
  'chip-dealer.png',
  'chip-small-blind.png',
  'chip-big-blind.png',
  'stack-plaque.png',
  'stack-plaque-left.png',
  'stack-plaque-mid.png',
  'stack-plaque-right.png',
]) {
  assert(
    existsSync(join(root, `Web/CinematicPoker.Web/wwwroot/img/ui/${name}`)),
    `missing img/ui/${name}`,
  );
}

console.log('stack-plaque-role: OK');
