// Gallery of Wins: certificate centred on the viewport; NEXT HAND hugs the
// bottom-right corner. Layout math that forbids overlap under notch-right
// (upside-down landscape) lives in tools/hud-edge-clearance.test.mjs.
// Run: node tools/victory-gallery-next-lane.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const razor = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

const blockStart = css.indexOf('.game3d.banner-victory {');
assert(blockStart >= 0, 'banner-victory token block present');
const blockEnd = css.indexOf('\n}', blockStart);
const bannerVictory = css.slice(blockStart, blockEnd);

assert(
  bannerVictory.includes('--victory-next-lane'),
  'banner-victory defines NEXT plaque metrics for multi-win nav width',
);
assert(
  /--victory-next-plaque-w:\s*calc\(var\(--victory-next-plaque-h\)\s*\*\s*1024\s*\/\s*313\)/.test(
    bannerVictory,
  ),
  'lane width tracks the 1.2× action-nexthand art aspect ratio',
);
assert(
  /--victory-next-edge:\s*min\(10px,\s*env\(safe-area-inset-right/.test(bannerVictory),
  'NEXT caps the phantom landscape safe-area so it sits near the right edge',
);
assert(
  /html\.notch-right \.game3d\.banner-victory\s*\{[^}]*--victory-next-edge:\s*max\(10px,\s*env\(safe-area-inset-right/.test(
    css,
  ),
  'a right-side housing still insets NEXT past the sensor strip',
);

const carouselRule = /\.game3d\.banner-victory \.victory-carousel \{[\s\S]*?\n\}/.exec(css);
assert(carouselRule, 'banner-victory carousel override present');
assert(
  carouselRule[0].includes('top: var(--victory-stack-top)'),
  'carousel is pinned between top plaque and bottom chrome',
);
assert(
  carouselRule[0].includes('bottom: var(--victory-stack-bottom)'),
  'carousel clears the bottom edge for certificate actions',
);
assert(
  carouselRule[0].includes('transform: translateX(-50%)'),
  'carousel stays horizontally centred',
);
assert(
  !carouselRule[0].includes('victory-next-lane) / 2'),
  'carousel is not shifted left off centre',
);

const coverflowRule = /\.game3d\.banner-victory \.victory-carousel-coverflow \{[\s\S]*?\n\}/.exec(
  css,
);
assert(coverflowRule, 'banner-victory coverflow override present');
assert(
  coverflowRule[0].includes('2 * var(--victory-next-lane)'),
  'certificate max size clears the NEXT lane on both orientations (incl. notch-right)',
);
assert(
  /\.game3d\.banner-victory \.victory-carousel-slide \{[\s\S]*?width: var\(--victory-cert-w\)/.test(
    css,
  ),
  'gallery slides hard-cap to the lane width (not min-content)',
);
assert(
  /\.game3d\.banner-victory \.victory-carousel-track[\s\S]*?grid-template-columns: minmax\(0, 1fr\)/.test(
    css,
  ),
  'gallery track columns cannot grow past the viewport for wide action pills',
);
assert(
  /\.game3d\.banner-victory \.victory-carousel-slide \.banner\.victory-cert-slide[\s\S]*?width: 100%/.test(
    css,
  ),
  'gallery certificate frame cannot outgrow the lane-capped viewport',
);
assert(
  /\.game3d\.banner-victory \.victory-carousel-slide \.banner\.victory-cert-slide \.cert-plaque-btn[\s\S]*?max-width:\s*calc\(\(100% - 8px\) \/ 2\)/.test(
    css,
  ),
  'gallery Export / Coach pills share the capped card instead of stretching it',
);
assert(
  /\.game3d\.banner-victory \.victory-carousel-slide \.banner\.victory-cert-slide \.cert-btn-label[\s\S]*?8cqi/.test(
    css,
  ),
  'gallery pill type scales on the label child (Poker Coach Feedback fits, not clipped)',
);
assert(
  /@media \(max-height: 500px\) and \(orientation: landscape\)[\s\S]*?\.game3d\.banner-victory \.victory-carousel-coverflow[\s\S]*?2 \* var\(--victory-next-lane\)/.test(
    css,
  ),
  'short landscape keeps the NEXT-lane width cap',
);
assert(
  coverflowRule[0].includes('440px'),
  'certificate width cap stays readable without spanning the whole table',
);
assert(
  !/^\s*380px,/m.test(coverflowRule[0]),
  'certificate width is not stuck at the old 380px cap',
);
assert(
  bannerVictory.includes('--victory-cert-h-max-fit'),
  'banner-victory caps certificate height to the stack band',
);
assert(
  bannerVictory.includes('--victory-viewport-h: 100dvh'),
  'gallery height uses dynamic viewport on iOS',
);
const galleryViewportRule = /\.game3d\.banner-victory \.victory-carousel-viewport[\s\S]*?\n\}/.exec(
  css,
);
assert(galleryViewportRule, 'banner-victory gallery viewport override present');
assert(
  galleryViewportRule[0].includes('overflow: visible'),
  'gallery viewport must not clip the active certificate (cover-flow 3D)',
);
assert(
  /\.game3d\.banner-victory \.victory-carousel-slide\.victory-carousel-slide-active[\s\S]*?translateZ\(0\)/.test(
    css,
  ),
  'banner-victory flattens the centred slide so perspective does not shave the frame',
);
assert(
  /\.game3d\.banner-victory \.victory-carousel-slide \.banner\.victory-cert-slide[\s\S]*?overflow: hidden/.test(
    css,
  ),
  'gallery card still contains scrollable certificate overflow',
);
assert(
  coverflowRule[0].includes('--victory-cert-h: var(--victory-cert-h-max-fit)'),
  'certificate height fills the stack band (no inner clamp)',
);
assert(
  razor.includes('else if (_victoryGalleryPreview)'),
  'victory gallery preview boots an idle table so NEXT shares the stack band',
);
assert(
  razor.includes('cert-plaque-bg') && razor.includes('victory-cert-body'),
  'plaque bitmap is a banner sibling of the scrollable certificate body',
);
assert(
  css.includes('.game3d.banner-victory .victory-carousel-slide .banner.victory-cert-slide > .cert-plaque-bg'),
  'gallery plaque covers the full card including Export actions',
);
assert(
  css.includes('.game3d.banner-victory .victory-carousel-track'),
  'gallery carousel track fills the stack band height',
);
assert(
  /\.game3d\.banner-victory \.victory-carousel-slide \.banner\.victory-cert-slide[\s\S]*?height: 100%/.test(
    css,
  ),
  'gallery card stretches to the carousel viewport height',
);
assert(
  css.includes('.game3d.banner-victory .victory-carousel-slide .banner.victory-cert-slide .victory-cert-actions'),
  'gallery pins certificate action row inside the capped card',
);

const actionRight = /\.game3d\.banner-victory \.hud-bottom \.actionbar-right \{[\s\S]*?\n\}/.exec(
  css,
);
assert(actionRight, 'banner-victory actionbar-right override present');
assert(
  actionRight[0].includes('right: var(--victory-next-edge)'),
  'NEXT HAND hugs the screen edge via --victory-next-edge',
);
assert(
  actionRight[0].includes('bottom: env(safe-area-inset-bottom'),
  'NEXT HAND hugs the bottom screen edge',
);
assert(actionRight[0].includes('z-index: 25'), 'NEXT stacks above the certificate');

assert(razor.includes('victorygallery=1'), 'Home.razor: ?victorygallery=1 deep link');
assert(razor.includes('OpenVictoryGalleryFromSettings'), 'Settings can open the stored victory carousel');
assert(razor.includes('_galleryBrowse'), 'gallery browse is separate from a live pot win');
assert(css.includes('.game3d.gallery-browse .gallery-back'), 'gallery browse shows a back control');
assert(razor.includes('victorygallery=quick'), 'Home.razor: ?victorygallery=quick deep link');
assert(
  razor.includes('PrepareVictoryGalleryPreview'),
  'victorygallery preview skips table boot and opens the carousel',
);
assert(
  razor.includes('bool showCoach = _victoryGalleryPreview'),
  'gallery preview still shows Poker Coach Feedback without a saved hand',
);
assert(
  !razor.includes('offset == 0);'),
  'gallery slide markup must not emit a stray semicolon',
);
assert(
  bannerVictory.includes('--victory-cert-btn-h: calc(var(--action-btn-h) * 1.2)'),
  'certificate buttons use the same height as the NEXT pill',
);
assert(
  !bannerVictory.includes('min(34px'),
  'certificate buttons are not stuck at the 34px cap',
);
assert(
  razor.includes('SeedVictoryGalleryPreviewIfEmpty'),
  'victorygallery seeds sample certificates when the gallery store is empty',
);
assert(
  css.includes('.game3d.victory-gallery-preview #poker-canvas'),
  'gallery preview hides the canvas until the 3D scene is needed',
);

console.log('victory-gallery-next-lane: OK');