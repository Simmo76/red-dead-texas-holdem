// Static acceptance: octagon + saloon title use shared wordmark / Tap overlays.
// Run: node tools/intro-title-overlays.test.mjs
import { readFileSync, existsSync, statSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

const img = (name) => join(root, `Web/CinematicPoker.Web/wwwroot/img/${name}`);
for (const name of ['intro-splash.jpg', 'intro-splash-street.jpg', 'intro-title.png', 'intro-tap.png']) {
  assert(existsSync(img(name)), `missing ${name}`);
  assert(statSync(img(name)).size > 10_000, `${name} looks empty`);
}

const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');

// Street gets the street art class; overlays are not gated off for street.
assert(
  home.includes('intro-splash-art @(_tableScene == "street" ? "street" : "")'),
  'Home.razor: street class on splash art',
);
assert(home.includes('class="intro-title-mark"'), 'Home.razor: intro-title-mark');
assert(home.includes('class="intro-tap-mark"'), 'Home.razor: intro-tap-mark');
assert(
  !/@(if|switch).*street[\s\S]{0,200}intro-title-mark/.test(home),
  'Home.razor: title mark must not be street-gated off',
);
assert(home.includes('src="img/intro-title.png'), 'Home.razor: shared intro-title.png');
assert(home.includes('src="img/intro-tap.png'), 'Home.razor: shared intro-tap.png');
assert(home.includes('scene=street'), 'Home.razor: ?scene=street opens the octagon title');
assert(home.includes('scene=saloon'), 'Home.razor: ?scene=saloon opens the saloon title');

assert(css.includes('intro-splash-street.jpg'), 'css: street splash asset');
assert(css.includes('1819 / 865') || css.includes('1819/865'), 'css: street art aspect 1819×865');
assert(
  /\.intro-splash-art\.street\s+\.intro-title-mark\s*\{[^}]*top:\s*38%/.test(css),
  'css: street title top ~38%',
);
assert(
  /\.intro-splash-art\.street\s+\.intro-tap-mark\s*\{[^}]*top:\s*84%/.test(css),
  'css: street tap top ~84% (clears title)',
);
assert(
  !/\.intro-splash-art\.street::before/.test(css),
  'css: no soft veil on street splash art',
);
assert(
  !/\.intro-splash-art\.street[\s\S]{0,120}filter:\s*blur/.test(css),
  'css: street splash must not use blur fill',
);
assert(
  /@keyframes intro-tap-breathe\s*\{[\s\S]*brightness\(1\.22\)[\s\S]*drop-shadow\(0 0 18px rgba\(255, 220, 120, 1\)\)/.test(css),
  'css: Tap to Play glow brightens at the pulse peak',
);
assert(
  /@media \(prefers-reduced-motion: reduce\)\s*\{[\s\S]*\.intro-tap-mark\s*\{[\s\S]*animation:\s*none/.test(css),
  'css: Tap to Play glow stays still when reduced motion is requested',
);

console.log('intro-title-overlays: OK (shared plaques, street spacing, clean backdrop)');
