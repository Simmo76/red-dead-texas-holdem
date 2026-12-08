// Folded chairs stay in the OIT ghost pipeline with an opaque grey underlay
// so seats still read through the body (double-fade was washing them out).
// Run: node tools/folded-chair-visible.test.mjs
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const __dirname = dirname(fileURLToPath(import.meta.url));
const root = join(__dirname, '..');
const scene = readFileSync(
  join(root, 'Web/CinematicPoker.Web/wwwroot/js/poker-scene.js'),
  'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

assert(scene.includes('const GHOST_CHAIR_PEEL_ORDER = 1'),
  'chair peels draw first (opaque order 1)');
assert(scene.includes('const GHOST_CHAIR_COLOR_ORDER = 2'),
  'chair colour draws before body peels');
assert(scene.includes('const GHOST_BODY_PEEL_ORDER = 3'),
  'body peels defer past chair colour');
assert(scene.includes('const GHOST_BODY_COLOR_ORDER = 4'),
  'body colour draws after deferred body peels');

assert(scene.includes('deferToTransparent: true'),
  'body peels join the transparent queue so chair colour can land first');
assert(scene.includes('chair.userData.ghostParts'),
  'folded chairs keep OIT depth peels');
assert(scene.includes('chair.userData.underlays'),
  'folded chairs keep an opaque grey underlay for through-body readability');
assert(scene.includes('function chairUnderlayMaterial'),
  'underlay materials are defined');

// Chair peels must stay opaque (default ghostDepthMaterial). Only body peels
// pass deferToTransparent: true — deferring chairs would put peels after colour.
const chairPeelBlock = scene.match(
  /for \(const src of chairMeshes\) \{[\s\S]*?ghostParts\.push/);
assert(chairPeelBlock, 'chair peel setup loop is present');
assert(!chairPeelBlock[0].includes('deferToTransparent'),
  'chair peels must not defer into the transparent queue');

const foldFn = scene.match(/function updateChairFold\(chair, weight\) \{[\s\S]*?\n\}/);
assert(foldFn, 'updateChairFold is defined');
const body = foldFn[0];
assert(body.includes('fade = w * 0.2'),
  'chair OIT fade stays milder than the body (avoid double-fade washout)');
assert(!body.includes('fade = w * 0.45'),
  'chair must not reuse the full body 45% fade');
assert(body.includes('m.depthWrite = !ghost'),
  'chair colour yields depthWrite to its peel while ghosted');
assert(body.includes('GHOST_CHAIR_COLOR_ORDER'),
  'chair colour uses the shared OIT render order');
assert(body.includes('underlays'),
  'updateChairFold toggles the opaque underlay');
assert(body.includes('uChairGrey'),
  'folded chairs still get the greyscale mute');

console.log('folded-chair-visible.test.mjs: ok');
