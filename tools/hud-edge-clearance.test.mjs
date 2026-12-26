// Landscape edge clearance: controls must not collide when the phone flips
// (notch-left ↔ notch-right / upside-down landscape). Pure CSS + geometry —
// no browser required so CI's run-harness picks this up.
//
// Covers:
//   - Gallery of Wins certificate vs NEXT HAND (the upside-down bug)
//   - Action-bar All-in vs right housing; stack vs left housing
//   - Settings / win-celebration overlays vs sensor strips
//   - Hand-rail clear-side rule; placeNotch orientation markers
//   - Coach portrait vs a left landscape housing (raise slider lifts it)
//
// Run: node tools/hud-edge-clearance.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const index = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/index.html'), 'utf8');
const previewCss = readFileSync(join(root, 'tools/settings-preview/css/app.css'), 'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

function rule(cssText, selector) {
  const re = new RegExp(
    `${selector.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}\\s*\\{([\\s\\S]*?)\\n\\}`,
  );
  const m = re.exec(cssText);
  assert(m, `missing rule ${selector}`);
  return m[1];
}

function phoneActionH(vw) {
  // Short-landscape :root { --action-btn-h: clamp(30px, 5.1vw, 46px); }
  return Math.min(46, Math.max(30, 0.051 * vw));
}

function nextPlaqueW(vw) {
  return phoneActionH(vw) * 1.2 * (1024 / 313);
}

function nextEdgePx(notchRight, safeRight) {
  // Default: min(10px, safe). notch-right: max(10px, safe).
  return notchRight ? Math.max(10, safeRight) : Math.min(10, safeRight);
}

function nextLanePx(vw, notchRight, safeRight) {
  return nextPlaqueW(vw) + nextEdgePx(notchRight, safeRight) + 10;
}

function galleryCertW(vw, notchRight, safeRight, { shortLandscape = true } = {}) {
  const lane = nextLanePx(vw, notchRight, safeRight);
  const vwCap = shortLandscape ? 0.5 * vw : 0.54 * vw;
  return Math.min(vwCap, 440, vw - 2 * lane);
}

function rectsOverlap(a, b, slack = 1) {
  const ox = Math.max(0, Math.min(a.right, b.right) - Math.max(a.left, b.left));
  const oy = Math.max(0, Math.min(a.bottom, b.bottom) - Math.max(a.top, b.top));
  return ox > slack && oy > slack;
}

// ---------- CSS contracts: Gallery vs NEXT ----------
const coverflow = rule(css, '.game3d.banner-victory .victory-carousel-coverflow');
assert(
  coverflow.includes('2 * var(--victory-next-lane)'),
  'gallery cert width must clear the NEXT lane on both orientations',
);
assert(
  /html\.notch-right \.game3d\.banner-victory\s*\{[^}]*--victory-next-edge:\s*max\(10px,\s*env\(safe-area-inset-right/.test(
    css,
  ),
  'notch-right restores the full right inset for NEXT',
);
assert(
  /\.game3d\.banner-victory \.victory-carousel-slide \{[\s\S]*?width: var\(--victory-cert-w\)/.test(css),
  'gallery slides hard-cap to cert width (no min-content blowout)',
);
assert(
  /\.game3d\.banner-victory \.victory-carousel-track[\s\S]*?grid-template-columns: minmax\(0, 1fr\)/.test(
    css,
  ),
  'gallery track columns cannot grow past the viewport for wide pills',
);
assert(
  /\.game3d\.banner-victory \.victory-carousel-slide \.banner\.victory-cert-slide \.cert-plaque-btn[\s\S]*?max-width:\s*calc\(\(100% - 8px\) \/ 2\)/.test(
    css,
  ),
  'Export / Coach pills share the capped card',
);
assert(
  /\.game3d\.banner-victory \.victory-carousel-slide \.banner\.victory-cert-slide \.cert-plaque-btn[\s\S]*?container-type:\s*inline-size/.test(
    css,
  ),
  'gallery pills are size containers; cqi type lives on the label child',
);
{
  const galleryLabel = rule(
    css,
    '.game3d.banner-victory .victory-carousel-slide .banner.victory-cert-slide .cert-btn-label',
  );
  assert(
    /font-size:\s*clamp\(6\.5px,\s*8cqi/.test(galleryLabel),
    'gallery pill labels scale on the child so long text fits without clipping',
  );
  assert(
    !/text-overflow:\s*(clip|ellipsis)/.test(galleryLabel),
    'gallery cert labels must not ellipsize / clip "Poker Coach Feedback"',
  );
}
assert(
  /@media \(max-height: 500px\) and \(orientation: landscape\)[\s\S]*?\.game3d\.banner-victory \.victory-carousel-coverflow[\s\S]*?2 \* var\(--victory-next-lane\)/.test(
    css,
  ),
  'short landscape keeps the NEXT-lane width cap',
);
assert(
  previewCss.includes('2 * var(--victory-next-lane)'),
  'settings-preview CSS stays in sync with gallery lane clearance',
);

// ---------- CSS contracts: other notch-aware chrome ----------
assert(
  /html\.notch-left \.actionbar\s*\{[^}]*padding-left:\s*4px/.test(css)
    && /html\.notch-right \.actionbar\s*\{[^}]*safe-area-inset-right/.test(css),
  'action bar: left notch hugs the stack; right notch clears All-in',
);
assert(
  /html\.notch-left \.settings-overlay\s*\{[^}]*safe-area-inset-left/.test(css)
    && /html\.notch-right \.settings-overlay\s*\{[^}]*safe-area-inset-right/.test(css),
  'settings overlay insets only the real housing edge',
);
assert(
  /html\.notch-left \.overlay\.win-celebration\s*\{[^}]*safe-area-inset-left/.test(css)
    && /html\.notch-right \.overlay\.win-celebration\s*\{[^}]*safe-area-inset-right/.test(css),
  'table-win celebration insets only the real housing edge',
);
assert(
  /html\.notch-left \.hud-hand-rail\s*\{[^}]*right:\s*8px/.test(css),
  'hand rail drops the phantom right inset when the housing is on the left',
);
assert(
  /@media \(max-height: 500px\) and \(orientation: landscape\)[\s\S]*?\.hud-bottom-row \{ gap: 8px; padding: 0 14px 2px 4px; \}/.test(css),
  'phone landscape coach row shares the stack plaque left edge (4px)',
);
assert(
  /html\.notch-left \.hud-bottom:has\(\.slider-panel\) \.hud-bottom-row:has\(\.ai-advice\.collapsed\)\s*\{[^}]*padding-left:\s*max\(4px,\s*env\(safe-area-inset-left/.test(css),
  'collapsed coach clears a left landscape housing only while the raise slider lifts the portrait into it',
);
assert(
  !/html\.notch-left \.hud-bottom-row:has\(\.ai-advice\.collapsed\)\s*\{[^}]*safe-area-inset-left/.test(css),
  'closed slider must not park the coach on the housing inset, right of the stack',
);
assert(
  !/html\.notch-right \.hud-bottom-row(?::has\([^)]*\))?\s*\{[^}]*safe-area-inset-left/.test(css)
    && !/html\.notch-right[\s\S]{0,80}hud-bottom-row:has\(\.ai-advice\.collapsed\)\s*\{[^}]*safe-area-inset-left/.test(css),
  'coach row must not take the phantom left inset when the housing is on the right',
);
// Pro-class landscape safe inset is 59px. The Dynamic Island itself ends
// near 48px, so parking the portrait on the safe edge clears the housing
// while the raise slider has lifted the chip into that band.
{
  const safe = 59;
  const island = 48;
  const iconLeft = Math.max(4, safe);
  assert(
    iconLeft >= island,
    `iPhone 14 Pro: lifted coach portrait starts at ${iconLeft}px, inside the ${island}px housing`,
  );
  assert(4 < island, 'sanity: the stack-aligned 4px coach inset sits under the landscape housing');
}

// placeNotch must mark both landscape flips (incl. Android 270).
assert(
  /o === 90/.test(index) && /o === -90 \|\| o === 270/.test(index),
  'index.html placeNotch marks notch-left (90) and notch-right (-90|270)',
);
assert(
  /screen\.orientation\.addEventListener\(\s*['"]change['"]/.test(index),
  'index.html refreshes notch side when orientation changes',
);

// ---------- Geometry: Gallery certificate vs NEXT HAND ----------
const phones = [
  { name: 'iPhone SE landscape', w: 667, h: 375, safe: 0 },
  { name: 'iPhone 13 mini', w: 812, h: 375, safe: 47 },
  { name: 'iPhone 14', w: 844, h: 390, safe: 47 },
  { name: 'iPhone 14 Pro Max', w: 932, h: 430, safe: 59 },
  { name: 'narrow 780', w: 780, h: 360, safe: 47 },
];

for (const phone of phones) {
  for (const notchRight of [false, true]) {
    const edge = nextEdgePx(notchRight, phone.safe);
    const plaque = nextPlaqueW(phone.w);
    const cert = galleryCertW(phone.w, notchRight, phone.safe);
    const frame = {
      left: (phone.w - cert) / 2,
      right: (phone.w + cert) / 2,
      top: 40,
      bottom: phone.h - 8,
    };
    const next = {
      left: phone.w - edge - plaque,
      right: phone.w - edge,
      top: phone.h - phoneActionH(phone.w) * 1.2,
      bottom: phone.h,
    };
    assert(
      !rectsOverlap(frame, next),
      `${phone.name} notch-${notchRight ? 'right' : 'left'}: cert (${cert.toFixed(1)}px) overlaps NEXT `
        + `(frame.right=${frame.right.toFixed(1)} next.left=${next.left.toFixed(1)})`,
    );
    // Upside-down (notch-right) must still leave a positive gap — the reported bug.
    if (notchRight && phone.safe >= 47) {
      assert(
        next.left - frame.right >= 8,
        `${phone.name} notch-right gap only ${(next.left - frame.right).toFixed(1)}px (need ≥8)`,
      );
    }
  }
}

// Regression: the old 0.12× plaque reserve fails on notch-right phones.
{
  const w = 844;
  const safe = 47;
  const plaque = nextPlaqueW(w);
  const oldCert = Math.min(0.54 * w, 440, w - 0 - 0 - 168 - plaque * 0.12);
  // Old layout let content grow past the viewport; model a ~24px blowout.
  const oldFrameRight = (w + oldCert) / 2 + 24;
  const nextLeft = w - nextEdgePx(true, safe) - plaque;
  assert(
    oldFrameRight > nextLeft,
    'sanity: legacy cert+blowout must overlap NEXT under notch-right (fixture still valid)',
  );
}

// ---------- Geometry: action-bar All-in vs right housing ----------
// Mirrors tools/slice-action-button.test.mjs row budget under a right notch.
function sliceRowWidth(vw) {
  const h = phoneActionH(vw);
  // Stack (~name) + Fold/Call/Raise/All-in; keep the same budget spirit as
  // slice-action-button: row must fit once the right housing is inset.
  const stack = h * 2.4;
  const btn = h * 2.1;
  return stack + 4 * btn + 5 * 6; // 4 gaps between 5 plaques + padding slack
}

for (const phone of [
  { name: 'iPhone 13 mini', w: 812, safe: 47 },
  { name: 'iPhone 14', w: 844, safe: 47 },
]) {
  const padRight = Math.max(10, phone.safe); // html.notch-right .actionbar
  const used = sliceRowWidth(phone.w) + padRight;
  assert(
    used <= phone.w,
    `${phone.name}: action row ${used.toFixed(0)}px must fit with right housing (${phone.w}px)`,
  );
}

console.log(
  `hud-edge-clearance: OK (${phones.length} phones × 2 notches; gallery + actionbar + overlays)`,
);
