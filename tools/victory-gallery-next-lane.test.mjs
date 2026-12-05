// Gallery of Wins keeps the NEXT HAND pill in a dedicated right lane so it
// cannot overlap the certificate carousel.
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
  'banner-victory defines a right lane for the NEXT plaque',
);
assert(
  /--victory-next-plaque-w:\s*calc\(var\(--victory-next-plaque-h\)\s*\*\s*1812\s*\/\s*574\)/.test(
    bannerVictory,
  ),
  'lane width tracks the 1.2× action-nexthand art aspect ratio',
);

const carouselRule = /\.game3d\.banner-victory \.victory-carousel \{[\s\S]*?\n\}/.exec(css);
assert(carouselRule, 'banner-victory carousel override present');
assert(
  carouselRule[0].includes('translateX(calc(-50% - var(--victory-next-lane) / 2))'),
  'carousel shifts left to clear the NEXT lane',
);

const coverflowRule = /\.game3d\.banner-victory \.victory-carousel-coverflow \{[\s\S]*?\n\}/.exec(
  css,
);
assert(coverflowRule, 'banner-victory coverflow override present');
assert(
  coverflowRule[0].includes('--victory-next-lane'),
  'certificate width respects the NEXT lane',
);

const actionRight = /\.game3d\.banner-victory \.hud-bottom \.actionbar-right \{[\s\S]*?\n\}/.exec(
  css,
);
assert(actionRight, 'banner-victory actionbar-right override present');
assert(
  actionRight[0].includes('right: var(--victory-next-edge)'),
  'NEXT HAND hugs the screen edge via --victory-next-edge',
);

assert(razor.includes('victorygallery=1'), 'Home.razor: ?victorygallery=1 deep link');
assert(
  razor.includes('SeedVictoryGalleryPreviewIfEmpty'),
  'victorygallery seeds sample certificates when the gallery store is empty',
);

console.log('victory-gallery-next-lane: OK');