// The actor plaque already says THINKING. The faded action-bar sentence
// ("Billie Quickdraw is thinking…") must not come back.
// Run: node tools/thinking-status-line.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

assert(
  !/_statusLine\s*=\s*\$?"[^"]*is thinking/.test(home),
  'Home.razor: action bar must not be assigned an "is thinking" sentence',
);
assert(
  home.includes('ClearThinkingStatusLine()'),
  'Home.razor: opponent turns clear the faded thinking sentence',
);
assert(
  /ClearThinkingStatusLine\(\)[\s\S]*?StateHasChanged\(\);[\s\S]*?await PacedDelay\(ThinkTimeMs/.test(home),
  'Home.razor: NPC think beat clears the line before the pause',
);
assert(
  /private async Task RunRemoteTurn[\s\S]*?ClearThinkingStatusLine\(\)/.test(home),
  'Home.razor: remote turns clear the line',
);
assert(
  /private void AfterGuestStep\(\)[\s\S]*?ClearThinkingStatusLine\(\)/.test(home),
  'Home.razor: guest spectating clears the line',
);
assert(
  /!string\.IsNullOrWhiteSpace\(_statusLine\)[\s\S]{0,80}<div class="waiting">@_statusLine<\/div>/.test(home),
  'Home.razor: empty status does not render the faded waiting line',
);
assert(
  home.includes('actor-status-label">THINKING'),
  'Home.razor: actor plaque still reads THINKING',
);
assert(home.includes('thinkingpreview=1'), 'Home.razor: ?thinkingpreview=1 hook present');
assert(home.includes('ShowThinkingPreview'), 'Home.razor: thinking preview deals to an opponent on the clock');
assert(
  /else if \(_thinkingPreview\)[\s\S]*?ShowThinkingPreview\(\);\s*run = false/.test(home),
  'Home.razor: thinking preview does not start the live run loop',
);

console.log('thinking-status-line: OK');
