// Settings panel: sliced artwork, live labels, and the existing handlers.
// Run: node tools/settings-panel.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const razor = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const frame = readFileSync(join(root, 'Web/CinematicPoker.Web/Components/SettingsPlateFrame.razor'), 'utf8');
const slices = join(root, 'Web/CinematicPoker.Web/wwwroot/img/settings/slices');

function pngSize(name) {
  const buf = readFileSync(join(slices, name));
  assert(buf.toString('ascii', 1, 4) === 'PNG', `${name} is not a PNG`);
  return { w: buf.readUInt32BE(16), h: buf.readUInt32BE(20) };
}

const metrics = {
  name_input: { cap: 68, h: 237 },
  selector: { cap: 98, h: 173 },
  selected: { cap: 101, h: 178 },
  save: { cap: 74, h: 189 },
  restart: { cap: 74, h: 180 },
  utility: { cap: 72, h: 178 },
};

for (const [kind, m] of Object.entries(metrics)) {
  const left = pngSize(`${kind}_left.png`);
  const right = pngSize(`${kind}_right.png`);
  const center = pngSize(`${kind}_center.png`);
  assert(left.w === m.cap && right.w === m.cap, `${kind} cap width`);
  assert(left.h === m.h && right.h === m.h && center.h === m.h, `${kind} slice height`);
  assert(css.includes(`--cap: ${m.cap}`) && css.includes(`--src-h: ${m.h}`), `${kind} cap scale in css`);
}

assert(frame.includes('@(Kind)_left.png'), 'frame uses the left slice');
assert(frame.includes('@(Kind)_center.png'), 'frame uses the center slice');
assert(frame.includes('@(Kind)_right.png'), 'frame uses the right slice');
assert(css.includes('width: calc(var(--plate-h) * var(--cap) / var(--src-h))'), 'caps scale with height');

assert(razor.includes('role="dialog"'), 'settings is a dialog');
assert(razor.includes('aria-modal="true"'), 'settings blocks the page');
assert(razor.includes('id="settings-title"'), 'accessible title');
assert(razor.includes('@SoundSummary'), 'sound label is live');
assert(!razor.includes('POST-HAND COACH'), 'settings has no post-hand coach row');
assert(!razor.includes('CycleCoachMode'), 'settings has no coach mode control');
assert(razor.includes('@DifficultyNames[_difficulty]'), 'difficulty label is live');
assert(razor.includes('_quickMode ? "QUICK PLAY" : "CINEMATIC"'), 'pace label is live');
assert(razor.includes('@onclick="SaveSettingsName"'), 'save handler');
assert(razor.includes('@onclick="ToggleMode"'), 'pace handler');
assert(razor.includes('@onclick="CycleDifficulty"'), 'difficulty handler');
assert(razor.includes('@onchange="OnTableSceneChanged"'), 'scene handler');
assert(razor.includes('@onclick="CopyDebugLog"'), 'copy log handler');
assert(razor.includes('@onclick="ExportFromSettings"'), 'export handler');
assert(razor.includes('GALLERY OF WINS'), 'settings has a gallery button');
assert(!razor.includes('VIEW WINS'), 'gallery opens from one button, not a settings row');
const galleryBtn = razor.indexOf('@onclick="OpenVictoryGalleryFromSettings"');
const closeBtn = razor.indexOf('aria-hidden="true"><path d="M6 6l12 12M18 6L6 18"');
assert(galleryBtn >= 0 && closeBtn > galleryBtn, 'gallery button sits above CLOSE');
assert(razor.includes('@onclick="OpenVictoryGalleryFromSettings"'), 'gallery handler');
assert(razor.includes('@onclick="CloseVictoryGalleryBrowse"'), 'gallery browse can return to the table');
assert(razor.includes('No wins recorded yet.'), 'empty gallery explains that a pot win is stored there');
assert(razor.includes('@onclick="RestartFromSettings"'), 'restart handler');
assert(razor.includes('@onclick="LeaveTable"'), 'guest leave handler');
assert(razor.includes('@onclick="CloseSettings"'), 'close handler');
assert(!razor.includes('>SCA<'), 'example name is not hardcoded');
assert(!razor.includes('>ALL OFF<'), 'example sound value is not hardcoded');
assert(!razor.includes('>HARD<'), 'example difficulty is not hardcoded');

for (const file of ['background.png', 'settings_header.png', 'dropdown_arrow.png', 'row_divider.png']) {
  const buf = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/img/settings', file));
  assert(buf.toString('ascii', 1, 4) === 'PNG', `${file} is not a PNG`);
}

console.log('settings-panel: OK');
