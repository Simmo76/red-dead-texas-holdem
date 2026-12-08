// Folded chairs must stay opaque grey furniture under the ghost body.
// Translucent OIT chairs lose the body's depth prepass and vanish, so the
// sitter reads as floating. Run: node tools/folded-chair-visible.test.mjs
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

const foldFn = scene.match(/function updateChairFold\(chair, weight\) \{[\s\S]*?\n\}/);
assert(foldFn, 'updateChairFold is defined');
const body = foldFn[0];

assert(body.includes('m.depthWrite = true'),
  'folded chairs keep depthWrite so the body peel cannot erase them');
assert(!/m\.depthWrite = !ghost/.test(body),
  'folded chairs must not disable depthWrite while ghosted');
assert(body.includes('wantTransparent = !!m.userData.keepTransparent'),
  'fold does not force chair materials into the transparent pass');
assert(!body.includes('fade = w * 0.45'),
  'folded chairs do not alpha-fade (opaque grey mute only)');
assert(body.includes("m.opacity = m.userData.baseOpacity ?? 1"),
  'folded chair opacity stays at the material base');
assert(body.includes('uChairGrey'),
  'folded chairs still get the greyscale mute');

assert(!scene.includes('chair.userData.ghostParts'),
  'chairs do not attach OIT depth peels (those caused missing seats)');
assert(scene.includes('chair.userData.chairMeshes'),
  'chair mesh list is kept for shadow/renderOrder restore');
assert(scene.includes('No OIT depth peels on chairs'),
  'seat setup documents why chair peels stay off');

console.log('folded-chair-visible.test.mjs: ok');
