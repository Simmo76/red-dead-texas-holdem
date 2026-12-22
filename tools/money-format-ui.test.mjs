// Player-facing chip amounts must use VictoryScreen.FormatMoney (or
// FormatGrouped) so thousands get commas. Run: node tools/money-format-ui.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const slice = readFileSync(
  join(root, 'Web/CinematicPoker.Web/Components/SliceActionButton.razor'),
  'utf8',
);
const scene = readFileSync(
  join(root, 'Web/CinematicPoker.Web/wwwroot/js/poker-scene.js'),
  'utf8',
);
const advisor = readFileSync(
  join(root, 'Assets/Scripts/Engine/Coaching/LiveCoachAdvisor.cs'),
  'utf8',
);
const outcome = readFileSync(
  join(root, 'Assets/Scripts/Engine/Coaching/HandOutcomeExplainer.cs'),
  'utf8',
);

const homeSites = [
  ['hud pot', 'VictoryScreen.FormatMoney(Round.PotTotal)'],
  ['win banner', 'VictoryScreen.FormatMoney(_bannerAmount.Value)'],
  ['stack plaque', 'VictoryScreen.FormatMoney(ShownActionStack(0))'],
  ['slider tooltip', 'VictoryScreen.FormatMoney(_sliderValue)'],
  ['actor stack', 'VictoryScreen.FormatMoney(ShownStack(actor.Seat))'],
  ['street bet status', 'VictoryScreen.FormatMoney(s.CommittedThisStreet)'],
];

for (const [label, needle] of homeSites) {
  assert(home.includes(needle), `Home.razor: ${label} uses FormatMoney`);
}
assert(
  /ShownActionStack\(int seat\)[\s\S]*ShownStack\(seat\)/.test(home),
  'Home.razor: the action-bar stack still formats the live ShownStack',
);

assert(
  !/\$@Round\.PotTotal/.test(home),
  'Home.razor: pot is not bare $@Round.PotTotal',
);
assert(
  !/\$@_bannerAmount/.test(home),
  'Home.razor: banner is not bare $@_bannerAmount',
);
assert(
  !/\$@_sliderValue/.test(home),
  'Home.razor: slider is not bare $@_sliderValue',
);
assert(
  !/`\$\$\{[^V]/.test(home) && !/\$\{statusResult\}  ·  \$\{_bannerAmount/.test(home),
  'Home.razor: status line money uses FormatMoney',
);
assert(
  !/`bet \$\$\{s\.CommittedThisStreet\}`/.test(home)
    && !/"bet \$\{s\.CommittedThisStreet\}"/.test(home),
  'Home.razor: bet status uses FormatMoney',
);

assert(
  (slice.match(/VictoryScreen\.FormatMoney\(amount\)/g) || []).length >= 2,
  'SliceActionButton: amount + aria use FormatMoney',
);

assert(/function formatMoney\(amount\)/.test(scene), 'poker-scene.js: formatMoney helper');
assert(
  /line\s*=\s*formatMoney\(seat\.stack\)/.test(scene),
  'poker-scene.js: seat nameplate uses formatMoney',
);

assert(
  advisor.includes('VictoryScreen.FormatMoney(legal.CallAmount)'),
  'LiveCoachAdvisor: CALL label uses FormatMoney',
);
assert(
  advisor.includes('VictoryScreen.FormatMoney(to)'),
  'LiveCoachAdvisor: BET/RAISE labels use FormatMoney',
);
assert(
  !/"CALL \$" \+ legal\.CallAmount/.test(advisor),
  'LiveCoachAdvisor: CALL is not bare string concat',
);

assert(
  outcome.includes('VictoryScreen.FormatGrouped(hand.HeroNet)'),
  'HandOutcomeExplainer: ChipDetail nets use FormatGrouped',
);
assert(
  outcome.includes('VictoryScreen.FormatGrouped(returned)'),
  'HandOutcomeExplainer: uncalled return uses FormatGrouped',
);

console.log('money-format-ui: OK');
