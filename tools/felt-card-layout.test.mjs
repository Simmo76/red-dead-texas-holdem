// Unit tests for felt-card-layout.js (3D table card spacing on the baize).
// Run: node tools/felt-card-layout.test.mjs
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import {
  BOARD_W,
  BOARD_FELT_Z,
  FELT_CARD_ROW_GAP,
  FELT_CARD_X_GAP,
  flatCardDepth,
  tableCardRowSpacing,
  holeFlatRowZ,
  rowCardCenterX,
  feltCardsOverlap,
  rowEdgeGapZ,
} from '../Web/CinematicPoker.Web/wwwroot/js/felt-card-layout.js';

const __dirname = dirname(fileURLToPath(import.meta.url));
const root = join(__dirname, '..');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

function approx(a, b, eps = 1e-6) {
  return Math.abs(a - b) <= eps;
}

assert(approx(tableCardRowSpacing(), BOARD_W + FELT_CARD_X_GAP), 'row spacing');
assert(approx(flatCardDepth(), BOARD_W * (190 / 140)), 'flat depth');

// Neighbours in a row must not overlap (full five-card board).
for (let n = 1; n <= 5; n++) {
  for (let i = 0; i < n - 1; i++) {
    const ax = rowCardCenterX(i, n);
    const bx = rowCardCenterX(i + 1, n);
    assert(!feltCardsOverlap(ax, BOARD_FELT_Z, bx, BOARD_FELT_Z), `board row n=${n} i=${i}`);
    assert(approx(bx - ax, tableCardRowSpacing()), 'adjacent spacing');
  }
}

// Hero pair on the same row must not overlap.
assert(!feltCardsOverlap(
  rowCardCenterX(0, 2), holeFlatRowZ(true),
  rowCardCenterX(1, 2), holeFlatRowZ(true),
), 'flat hole pair');

for (const south of [false, true]) {
  const holeZ = holeFlatRowZ(south);
  const gap = rowEdgeGapZ(BOARD_FELT_Z, holeZ);
  assert(gap >= FELT_CARD_ROW_GAP - 1e-6, `board/hole Z gap south=${south} (${gap})`);
  // Any hole card aligned under a board card still clears in Z.
  for (let bi = 0; bi < 5; bi++) {
    for (let hi = 0; hi < 2; hi++) {
      const bx = rowCardCenterX(bi, 5);
      const hx = rowCardCenterX(hi, 2);
      assert(!feltCardsOverlap(bx, BOARD_FELT_Z, hx, holeZ), `board ${bi} vs hole ${hi} south=${south}`);
    }
  }
}

// Regression: old overhead layout stacked rows (0.08 vs 0.30 centres).
const legacyHoleZ = 0.30;
assert(
  rowEdgeGapZ(BOARD_FELT_Z, legacyHoleZ) < FELT_CARD_ROW_GAP,
  'legacy hole Z should fail gap policy',
);

const scene = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/js/poker-scene.js'), 'utf8');
assert(scene.includes("from './felt-card-layout.js'"), 'poker-scene imports felt-card-layout');
assert(scene.includes('layoutFlatHoleOnFelt(flatSouth)'), 'per-frame flat layout respects board zoom vs overhead');
assert(scene.includes('tableCardRowSpacing(BOARD_W)'), 'board uses shared row spacing');

const bake = readFileSync(join(root, 'tools/card-front/bake_parchment_faces.py'), 'utf8');
assert(bake.includes('def deepen_ink('), 'parchment bake deepens suit ink');

console.log('felt-card-layout: OK');