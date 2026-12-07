// Certificate export used to crop the PNG above Export / Poker Coach while
// the plaque bitmap was still stretched over those buttons, which sliced
// off the bottom gold rail. The frame is refitted to the capture box, and
// ?certexport=1 opens straight on that picture.
//
// Run: node tools/cert-export-frame.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const shot = readFileSync(
  join(root, 'Web/CinematicPoker.Web/wwwroot/js/poker-screenshot.js'),
  'utf8',
);
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const index = readFileSync(
  join(root, 'Web/CinematicPoker.Web/wwwroot/index.html'),
  'utf8',
);

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

assert(shot.includes('function fitFrameToCapture'), 'export refits the plaque bitmap');
assert(shot.includes('function reserveRailPadding'), 'export keeps the date above the bottom rail');
const railAt = shot.indexOf('reserveRailPadding(root)');
const fitAt = shot.indexOf('fitFrameToCapture(root, captureHeight)');
assert(railAt > 0 && fitAt > railAt, 'rail clearance is reserved before the frame is fitted');
const paintAt = shot.indexOf('return capture(root, captureHeight)', fitAt);
assert(fitAt > 0 && paintAt > fitAt, 'the frame is fitted before the canvas is painted');
assert(
  shot.includes('bg.getBoundingClientRect().bottom'),
  'capture height follows the fitted frame, so the bottom rail stays inside',
);
assert(shot.includes("get('certexport') === '1'"), 'certexport=1 shows the exported certificate');
assert(shot.includes('cert-export-preview'), 'certexport=1 paints the PNG on the page');
assert(index.includes('poker-screenshot.js?v=17'), 'screenshot script cache is busted');

assert(home.includes('certexport=1'), 'Home.razor: ?certexport=1 deep link');
assert(
  /bool certExport = uri\.Contains\("certexport=1"[\s\S]{0,180}_victoryGalleryQuick = certExport/.test(home),
  'certexport=1 opens the quick gallery so the certificate is the first screen',
);

console.log('cert-export-frame: OK');
