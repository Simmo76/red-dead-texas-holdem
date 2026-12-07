// Painted pill / plaque labels must stay inside their art.
//
// Failure mode (Gallery "Poker Coach Feedback"): a nine-slice pill is given
// a width cap or flex-shrink so it clears another control, but the label
// keeps nowrap + a fixed font-size and paints past the gold ends.
//
// Contract for every text-on-art pill that can shrink below its intrinsic
// label width:
//   1. container-type: inline-size on the pill (size container), AND
//   2. label-child font-size uses cqi (usually via clamp) — not on the
//      size container itself (cyclic; type never shrinks), AND
//   3. no text-overflow ellipsis/clip on player-facing verbs — scale until
//      the full phrase fits (max-width: 100% on the label is fine).
//
// Pills that always size to content (width: max-content, no shrink) are OK
// without cqi — the art grows with the words.
//
// Run: node tools/pill-label-fit.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const certCss = readFileSync(
  join(root, 'Web/CinematicPoker.Web/wwwroot/css/certified-victor.css'),
  'utf8',
);
const previewCss = readFileSync(join(root, 'tools/settings-preview/css/app.css'), 'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

function ruleBody(source, selector) {
  const re = new RegExp(
    `${selector.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}\\s*\\{([\\s\\S]*?)\\n\\}`,
  );
  const m = re.exec(source);
  assert(m, `missing rule ${selector}`);
  return m[1];
}

function hasCqiFont(block) {
  return /font-size:\s*clamp\([^;]*cqi/i.test(block) || /font-size:\s*[^;]*cqi/i.test(block);
}

function canShrink(block) {
  return (
    /flex:\s*1\s+1\s+0/.test(block)
    || /max-width:\s*(?!none)/.test(block)
    || /width:\s*\d/.test(block)
  );
}

function sizesToContent(block) {
  return /width:\s*max-content/.test(block) && !/flex:\s*1\s+1\s+0/.test(block);
}

// ---------- Gallery certificate Export / Coach (the reported bug) ----------
const galleryBtn = ruleBody(
  css,
  '.game3d.banner-victory .victory-carousel-slide .banner.victory-cert-slide .cert-plaque-btn',
);
assert(canShrink(galleryBtn), 'gallery cert pills are width-capped / flex-shrunk');
assert(
  /container-type:\s*inline-size/.test(galleryBtn),
  'gallery cert pills are size containers for cqi type',
);
assert(
  !hasCqiFont(galleryBtn),
  'cqi font-size must not sit on the size container (cyclic; type never shrinks)',
);
const galleryLabel = ruleBody(
  css,
  '.game3d.banner-victory .victory-carousel-slide .banner.victory-cert-slide .cert-btn-label',
);
assert(
  /font-size:\s*clamp\(6\.5px,\s*8cqi/.test(galleryLabel),
  'gallery cert labels scale with cqi on the child so the full phrase fits',
);
assert(
  !/text-overflow:\s*(clip|ellipsis)/.test(galleryLabel),
  'gallery cert labels must fit by scaling, not by clipping Feedback',
);
assert(
  /overflow:\s*visible/.test(galleryLabel),
  'gallery cert labels stay visible (no clip box hiding Feedback)',
);
assert(
  previewCss.includes('8cqi') && previewCss.includes('cert-btn-label'),
  'settings-preview CSS keeps gallery pill label fit in sync',
);

// Base certified-victor pills size to content; do not require cqi there.
const baseCertBtn = ruleBody(
  certCss,
  '.victory-carousel-slide .banner.victory-cert-slide .cert-plaque-btn',
);
assert(
  sizesToContent(baseCertBtn) || /width:\s*max-content/.test(baseCertBtn),
  'default cert pills grow with the label (max-content)',
);

// Landscape media must not reintroduce a fixed font-size that wins over the
// gallery cqi clamp for .game3d.banner-victory (lower-specificity override is OK).
const landscapeFont = /@media \(max-height: 500px\) and \(orientation: landscape\)[\s\S]*?\.victory-carousel-slide \.banner\.victory-cert-slide \.cert-plaque-btn\s*\{[^}]*font-size:\s*calc\(var\(--cert-btn-h\)/.test(
  certCss,
);
assert(
  landscapeFont,
  'certified-victor landscape still sets a default cert pill font-size',
);
assert(
  /\.game3d\.banner-victory \.victory-carousel-slide \.banner\.victory-cert-slide \.cert-plaque-btn/.test(
    css,
  ),
  'gallery override stays more specific than the landscape default font-size',
);

// ---------- Hand Review coach actions (SEE KEY DECISION / HIGHLIGHT) ----------
const coachAct = ruleBody(css, 'button.coach-act');
assert(canShrink(coachAct), 'coach-act shares the review row (flex shrink)');
assert(
  /container-type:\s*inline-size/.test(coachAct),
  'coach-act is a size container so long labels can use cqi',
);
// Hand-review override (not the shared advice chrome .coach-act-text at 22px).
assert(
  /\.coach-act-text\s*\{[^}]*font-size:\s*clamp\(11px,\s*7cqi,\s*15px\)/.test(css),
  'hand-review coach-act-text scales with cqi inside the capsule',
);

// View Certificate is max-content (matches NEXT); fixed type is fine.
const viewCert = ruleBody(css, '.coach-corner .coach-view-cert');
assert(
  /width:\s*max-content/.test(viewCert) && /container-type:\s*normal/.test(viewCert),
  'View Certificate sizes to its label instead of a collapsing size container',
);

// ---------- Live advice / coach sliced capsules ----------
assert(
  /\.ai-advice-action\.v-pill-sliced \.v-pill-text,\s*\n\.coach-act\.v-pill-sliced \.v-pill-text\s*\{[\s\S]*?padding-left:\s*calc\(var\(--pill-h\)/.test(
    css,
  ),
  'sliced v-pill text is inset from the curved gold caps',
);

// ---------- Action-bar slice buttons: label art, not DOM text ----------
assert(
  /button\.act\.slice-btn \.slice-label\s*\{[\s\S]*?height:\s*calc\(var\(--action-btn-h\)/.test(css),
  'slice-btn verbs are plaque art sized to the button height',
);
// Amounts on Call/All-in are covered by plaque-amt-clearance.test.mjs.

// ---------- Guard: shrinking nowrap text pills need a fit strategy ----------
// Scan app.css for button-ish rules that both shrink and nowrap without cqi /
// overflow containment. Keep the selector allow-list tight so chrome chrome
// (tooltips, meters) is not forced into pill policy.
const risky = [];
const blockRe = /([^{}]+)\{([^{}]+)\}/g;
let m;
while ((m = blockRe.exec(css))) {
  const sel = m[1].replace(/\s+/g, ' ').trim();
  const body = m[2];
  // Only hosts that carry a text label on painted art — not mid strips,
  // stats rows, or decorative children.
  if (
    !/(cert-plaque-btn|button\.coach-act\b|\.coach-act\.|ai-advice-action\.v-pill\b|v-pill-sliced\b)/.test(
      sel,
    )
  ) {
    continue;
  }
  if (/v-pill-(mid|cap|frame|stat|bg)\b/.test(sel)) continue;
  const shrink = /flex:\s*1\s+1\s+0/.test(body) || /max-width:\s*calc\(/.test(body);
  if (!shrink) continue;
  const fit =
    hasCqiFont(body)
    || /container-type:\s*inline-size/.test(body)
    || /overflow:\s*hidden/.test(body)
    || /width:\s*max-content/.test(body);
  // Known hosts assert fit on a sibling label rule above; skip them here.
  if (/button\.coach-act\b|\.cert-plaque-btn\b/.test(sel)) continue;
  if (!fit) risky.push(sel.slice(0, 120));
}

assert(
  risky.length === 0,
  `shrinking pill selectors need a label-fit strategy (cqi / overflow / max-content):\n  - ${risky.join('\n  - ')}`,
);

// Explicit cross-check: if gallery pills shrink, coach-act must keep cqi text
// so a future copy-paste of "flex: 1 1 0" without clamp fails here too.
assert(
  /flex:\s*1\s+1\s+0/.test(coachAct)
    && /\.coach-act-text\s*\{[^}]*clamp\(11px,\s*7cqi,\s*15px\)/.test(css),
  'any flex-shrinking coach capsule must keep cqi-scaled label text',
);

console.log('pill-label-fit: OK (gallery cert, coach-act, v-pill, slice art)');
