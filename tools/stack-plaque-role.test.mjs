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
assert(
  /--stack-h:\s*var\(--action-btn-h\)/.test(stackRule[1]),
  'css: stack height tracks action button height (Fold/Call row)',
);
assert(/height:\s*var\(--stack-h\)/.test(stackRule[1]), 'css: plate height uses --stack-h');
assert(/font-size:\s*calc\(var\(--stack-h\)\s*\*\s*0\.67\)/.test(stackRule[1]), 'css: name/$ scale with plaque height');
assert(/font-weight:\s*700/.test(stackRule[1]), 'css: stack plate type is bold');

assert(
  /--slider-plaque-h:\s*var\(--action-btn-h\)/.test(css),
  'css: slider plaques share the action-button height token by default',
);
assert(
  /\.actionbar:has\(\.slider-panel\)\s*>\s*\.hud-stack\s*\{[^}]*--stack-h:\s*var\(--slider-plaque-h\)/.test(css),
  'css: bet-slider row makes the stack match Amount/Confirm/Back',
);
assert(
  /\.slider-amount\.plaque\s*\{[^}]*height:\s*var\(--slider-plaque-h\)/.test(css),
  'css: amount plaque uses --slider-plaque-h',
);
assert(
  /button\.act\.plaque\.slider-act\s*\{[^}]*height:\s*var\(--slider-plaque-h\)/.test(css),
  'css: Confirm/Back use --slider-plaque-h',
);
assert(
  !/\.actionbar\s*>\s*\.hud-stack\s*\{[^}]*--stack-h:\s*\d+px/.test(css),
  'css: stack height is never a hard-coded px that can drift from the buttons',
);

assert(css.includes('.actionbar > .hud-stack .hud-stack-frame'), 'css: 3-slice frame rule');
assert(css.includes('stack-plaque-left.png'), 'css: left cap art');
assert(css.includes('stack-plaque-mid.png'), 'css: mid stretch art');
assert(css.includes('stack-plaque-right.png'), 'css: right cap art');
assert(/left:\s*calc\(var\(--stack-h\)\s*\*\s*0\.13\)/.test(css), 'css: role puck is anchored to the fixed left cap');

assert(
  !/hud-stack-name" style="color:@SeatColor/.test(home),
  'Home.razor: stack name uses shiny plaque CSS, not seat-color inline',
);

assert(home.includes('hud-stack-amt'), 'Home.razor: stack $ uses hud-stack-amt capsule');
assert(
  home.includes('VictoryScreen.FormatMoney(ShownActionStack(0))'),
  'Home.razor: stack plaque $ uses FormatMoney commas',
);
assert(
  home.includes('VictoryScreen.FormatMoney(ShownStack(actor.Seat))'),
  'Home.razor: actor stack $ uses FormatMoney commas',
);
assert(
  !/<div class="hud-stack[^"]*"[^>]*>[\s\S]*?<b>\$@ShownStack/.test(home),
  'Home.razor: stack $ is no longer bare <b> chrome type',
);
assert(
  !/hud-stack-amt">\$@ShownStack/.test(home),
  'Home.razor: stack plaque does not print bare $@ShownStack',
);

const shinyRule = css.match(
  /\.actionbar\s*>\s*\.hud-stack\s+\.hud-stack-name\s*,\s*\.actor-card\s+\.actor-name\s*,\s*\.actor-card\s+\.actor-stack-amt\s*\{([^}]+)\}/,
);
assert(shinyRule, 'css: shared shiny name rule (stack plaque name + actor card)');
assert(css.includes('.actor-card .actor-stack-amt'), 'css: actor stack uses chrome-gold plaque type');
assert(
  !/actor-name" style="color:@SeatColor/.test(home),
  'Home.razor: actor card name uses plaque CSS, not seat-color inline',
);
assert(home.includes('actor-stack-plate'), 'Home.razor: actor stack 3-slice plaque');
assert(home.includes('actor-role-corner'), 'Home.razor: role puck on plaque corner');
assert(/linear-gradient/.test(shinyRule[1]), 'css: chrome-gold vertical gradient like Fold/Call glyphs');
assert(/background-clip:\s*text/.test(shinyRule[1]), 'css: gradient clipped to letter shapes');
assert(/font-weight:\s*800/.test(shinyRule[1]), 'css: plaque type is extra bold');
assert(/drop-shadow/.test(shinyRule[1]), 'css: emboss drop under chrome fill');
assert(/-webkit-text-stroke:/.test(shinyRule[1]), 'css: dark gold edge bevel on name');

const nameRule = css.match(/\.actionbar\s*>\s*\.hud-stack\s+\.hud-stack-name\s*\{([^}]+)\}/);
assert(nameRule, 'css: actionbar hud-stack-name rule');
assert(/max-width:\s*none\s*!important/.test(nameRule[1]), 'css: player name is not capped at 9em');

const stackAmtRule = css.match(/\.actionbar\s*>\s*\.hud-stack\s+\.hud-stack-amt\s*\{([^}]+)\}/);
assert(stackAmtRule, 'css: stack $ capsule rule present');
assert(
  /background:\s*rgba\(8,\s*3,\s*1,\s*0\.62\)/.test(stackAmtRule[1]),
  'css: stack $ uses the same dark capsule fill as Call/All-in',
);
assert(
  /border:\s*1px\s+solid\s+#e8c56a/.test(stackAmtRule[1]),
  'css: stack $ uses the same gold rim as Call/All-in',
);
assert(
  /border-radius:\s*999px/.test(stackAmtRule[1]),
  'css: stack $ capsule is fully rounded',
);
assert(
  /font-size:\s*calc\(var\(--stack-h\)\s*\*\s*0\.38\)/.test(stackAmtRule[1]),
  'css: stack $ type tracks plaque height like slice-amt',
);

const scene = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/js/poker-scene.js'), 'utf8');
assert(/function formatMoney\(amount\)/.test(scene), 'poker-scene.js: formatMoney helper');
assert(
  /line\s*=\s*formatMoney\(seat\.stack\)/.test(scene),
  'poker-scene.js: seat nameplate stack uses formatMoney',
);
assert(
  /digits\.replace\(\/\\B\(\?\=\(\d\{3\}\)\\\+\(\?!\\d\)\)\/g,\s*','\)/.test(scene)
    || scene.includes("replace(/\\B(?=(\\d{3})+(?!\\d))/g, ',')"),
  'poker-scene.js: formatMoney inserts thousands commas',
);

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
