// Pure layout math for 3D community/hole cards on the felt (importable in Node).
export const BOARD_W = 0.205;
export const CARD_FACE_ASPECT = 190 / 140;
export const FELT_CARD_X_GAP = 0.022;
export const FELT_CARD_ROW_GAP = 0.050;
export const BOARD_FELT_Z = 0.08;

export function flatCardDepth(w = BOARD_W) {
  return w * CARD_FACE_ASPECT;
}

export function tableCardRowSpacing(w = BOARD_W) {
  return w + FELT_CARD_X_GAP;
}

// Centre Z for the player's flat pair: south of the board for board zoom
// (toward the hero) and north for overhead (keeps the cluster off the rail).
export function holeFlatRowZ(southOfBoard) {
  const d = flatCardDepth(BOARD_W);
  const gap = FELT_CARD_ROW_GAP;
  return southOfBoard ? BOARD_FELT_Z + d + gap : BOARD_FELT_Z - d - gap;
}

/** World X centre for card index `i` in a row of `n` cards. */
export function rowCardCenterX(i, n, w = BOARD_W) {
  const spacing = tableCardRowSpacing(w);
  return (i - (n - 1) / 2) * spacing;
}

/** Half extents for a flat face-up card on the felt (yaw = 0). */
export function flatCardHalfExtents(w = BOARD_W) {
  return { halfX: w / 2, halfZ: flatCardDepth(w) / 2 };
}

/** Axis-aligned overlap test on the felt (X/Z). */
export function feltCardsOverlap(ax, az, bx, bz, w = BOARD_W) {
  const { halfX, halfZ } = flatCardHalfExtents(w);
  return Math.abs(ax - bx) < 2 * halfX - 1e-9 && Math.abs(az - bz) < 2 * halfZ - 1e-9;
}

/** Edge-to-edge Z separation between board row centre and hole row centre. */
export function rowEdgeGapZ(boardCenterZ, holeCenterZ, w = BOARD_W) {
  const { halfZ } = flatCardHalfExtents(w);
  if (holeCenterZ >= boardCenterZ) {
    return holeCenterZ - halfZ - (boardCenterZ + halfZ);
  }
  return boardCenterZ - halfZ - (holeCenterZ + halfZ);
}