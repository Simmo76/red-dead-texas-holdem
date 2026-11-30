// Static acceptance: Call and All-in amounts sit inside the 3-slice buttons.
// Bottom ornaments may hang past the capsule; the action-bar pad must cover
// the lowest hang at each button height.
// Run: node tools/plaque-amt-clearance.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const preview = readFileSync(join(root, 'tools/call-pill-preview/index.html'), 'utf8');
const previewCss = readFileSync(join(root, 'tools/call-pill-preview/css/preview.css'), 'utf8');

assert(
  /<SliceActionButton Kind="call"[^>]*\bAmount=/.test(home),
  'Home.razor: Call uses a slice button with a runtime amount',
);
assert(
  /<SliceActionButton Kind="allin"[^>]*\bAmount=/.test(home),
  'Home.razor: All-in uses a slice button with a runtime amount',
);
assert(
  /<SliceActionButton Kind="fold"/.test(home) && !/<SliceActionButton Kind="fold"[^>]*\bAmount=/.test(home),
  'Home.razor: Fold is a slice button without a baked amount',
);
assert(
  /<SliceActionButton Kind="raise"/.test(home) && !/<SliceActionButton Kind="raise"[^>]*\bAmount=/.test(home),
  'Home.razor: Raise is the word only; the player chooses the size',
);
assert(
  /<SliceActionButton Kind="bet"/.test(home) && !/<SliceActionButton Kind="bet"[^>]*\bAmount=/.test(home),
  'Home.razor: Bet is the word only; the player chooses the size',
);
assert(
  /<SliceActionButton Kind="check"/.test(home) && !/<SliceActionButton Kind="check"[^>]*\bAmount=/.test(home),
  'Home.razor: Check is a slice button without a baked amount',
);

assert(
  /button\.act\.slice-btn \.slice-cap\s*\{[^}]*height:\s*var\(--action-btn-h\)[^}]*width:\s*auto/.test(css),
  'css: caps use the shared button height, not the PNG file size',
);
assert(
  /button\.act\.slice-btn \.slice-mid\s*\{[^}]*background-repeat:\s*no-repeat[^}]*background-size:\s*100% 100%/.test(css),
  'css: middle stretches across the gap at the button height',
);
assert(
  /button\.act\.slice-btn \.slice-orn\.top\s*\{[^}]*translateX\(\s*-50%\s*\)/.test(css)
    && /button\.act\.slice-btn \.slice-orn\.bot\s*\{[^}]*translateX\(\s*-50%\s*\)/.test(css),
  'css: ornaments stay horizontally centered',
);
const amtRule = css.match(/button\.act\.slice-btn \.slice-amt[^{]*\{([^}]+)\}/);
assert(amtRule, 'css: slice-amt rule present');
assert(
  !/position:\s*absolute/.test(amtRule[1]),
  'css: amount stays in the button face, not a hung badge',
);
assert(
  /border-radius:/.test(amtRule[1]) && /background:\s*rgba\(8,\s*3,\s*1,\s*0\.62\)/.test(amtRule[1]),
  'css: amount sits in a rounded semi-transparent box',
);

function num(block, name) {
  const m = block.match(new RegExp(`--${name}:\\s*(-?[\\d.]+)`));
  assert(m, `css: missing --${name}`);
  return Number(m[1]);
}

const baseBtn = css.match(/button\.act\.slice-btn\s*\{([^}]+)\}/);
assert(baseBtn, 'css: slice-btn rule present');
const defaults = {
  botAt: num(baseBtn[1], 'bot-at'),
  botR: num(baseBtn[1], 'bot-r'),
  botMass: num(baseBtn[1], 'bot-mass'),
};

function hangFraction(kind) {
  const block = css.match(new RegExp(`button\\.act\\.slice-btn\\.${kind}\\s*\\{([^}]+)\\}`));
  assert(block, `css: missing slice-btn.${kind}`);
  const botAt = /--bot-at:/.test(block[1]) ? num(block[1], 'bot-at') : defaults.botAt;
  const botR = /--bot-r:/.test(block[1]) ? num(block[1], 'bot-r') : defaults.botR;
  const botMass = /--bot-mass:/.test(block[1]) ? num(block[1], 'bot-mass') : defaults.botMass;
  return botAt - 1 + botR * (1 - botMass);
}

const maxHang = Math.max(...['call', 'fold', 'raise', 'allin'].map(hangFraction));
assert(maxHang > 0, 'css: a bottom ornament hangs below the capsule');

const rootH = num(css.match(/:root\s*\{([^}]+)\}/)[1], 'action-btn-h');
const rootPad = num(css.match(/:root\s*\{([^}]+)\}/)[1], 'actionbar-bottom-pad');
assert(
  rootPad >= Math.ceil(maxHang * rootH - 1e-6),
  `css: actionbar pad ${rootPad}px must cover ornament hang ${maxHang * rootH}px`,
);

const browserPad = css.match(/display-mode:\s*browser\)\s*\{[^}]*--actionbar-bottom-pad:\s*(\d+)px/);
assert(browserPad, 'css: browser actionbar pad present');
assert(
  Number(browserPad[1]) >= Math.ceil(maxHang * rootH - 1e-6),
  `css: browser pad ${browserPad[1]}px must cover ornament hang at ${rootH}px`,
);

assert(
  /class="act slice-btn call"[\s\S]*?class="slice-amt"/.test(preview),
  'call-pill-preview: shows the slice Call button with an amount',
);
assert(
  /button\.act\.slice-btn \.slice-amt\s*\{/.test(previewCss),
  'call-pill-preview: styles the in-button amount',
);
assert(
  !/plaque-amt/.test(preview) && !/plaque-amt/.test(previewCss),
  'call-pill-preview: no longer uses the hung amount badge',
);

console.log(`slice-button-clearance: OK (hang ${maxHang.toFixed(3)} of height, pad ${rootPad}px)`);
