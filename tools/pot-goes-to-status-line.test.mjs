// The faded "And the pot goes to…" beat line on the felt must stay gone.
// The showdown strip and result banner already carry that beat.
// Run: node tools/pot-goes-to-status-line.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

assert(
  !/_statusLine\s*=\s*"And the pot goes to/.test(home),
  'Home.razor: pot-award beat must not assign "And the pot goes to…"',
);
assert(
  !/PotAwarded\s*=>\s*"And the pot goes to/.test(home),
  'Home.razor: PendingBeatStatus must not return "And the pot goes to…"',
);

const pending = home.match(
  /private static string PendingBeatStatus\(PokerEvent next\)[\s\S]*?_ => null/,
);
assert(pending, 'Home.razor: PendingBeatStatus still present');
assert(
  !/PotAwarded/.test(pending[0]),
  'Home.razor: PendingBeatStatus must not speak for PotAwarded',
);
assert(
  /FlopDealt or TurnDealt or RiverDealt => "Dealing…"/.test(pending[0]),
  'Home.razor: dealing beat status remains',
);
assert(
  /ShowdownStarted => "Showdown!"/.test(pending[0]),
  'Home.razor: showdown beat status remains',
);

assert(
  /!string\.IsNullOrWhiteSpace\(_statusLine\)[\s\S]{0,80}<div class="waiting">@_statusLine<\/div>/.test(home),
  'Home.razor: empty status does not render the faded waiting line',
);

console.log('pot-goes-to-status-line: OK');
