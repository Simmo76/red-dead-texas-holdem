// Acceptance for the Fold / Call / Raise / All-in slice buttons.
// Guards the contracts from the button pass: one shared height, one letter
// size, no top diamond, thousands-separated amounts, and a landscape row
// that stays on an iPhone for an opening stack. Larger comma amounts can
// run past the screen; the action bar then pans under a thumb.
// Run: node tools/slice-action-button.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');
const razor = readFileSync(join(root, 'Web/CinematicPoker.Web/Components/SliceActionButton.razor'), 'utf8');
const buttons = join(root, 'Web/CinematicPoker.Web/wwwroot/img/ui/buttons');

function pngSize(name) {
  const buf = readFileSync(join(buttons, name));
  assert(buf.toString('ascii', 1, 4) === 'PNG', `${name} is not a PNG`);
  return { w: buf.readUInt32BE(16), h: buf.readUInt32BE(20) };
}

function lastBlock(source, header) {
  const start = source.lastIndexOf(header);
  assert(start >= 0, `missing ${header}`);
  const open = source.indexOf('{', start);
  let depth = 0;
  for (let i = open; i < source.length; i++) {
    if (source[i] === '{') depth++;
    else if (source[i] === '}') {
      depth--;
      if (depth === 0) return source.slice(open + 1, i);
    }
  }
  throw new Error(`unclosed ${header}`);
}

function rule(block, selector) {
  const found = block.match(new RegExp(`${selector}\\s*\\{([^}]+)\\}`));
  assert(found, `missing ${selector}`);
  return found[1];
}

function num(block, pattern, label) {
  const found = block.match(pattern);
  assert(found, `missing ${label}`);
  return Number(found[1]);
}

const rootRule = css.match(/:root\s*\{([^}]+)\}/);
assert(rootRule, 'css: :root present');
assert(
  /--action-btn-h:\s*76px/.test(rootRule[1]),
  'css: desktop buttons stay 76px; phone scaling belongs in the landscape query',
);
assert(
  /button\.act\.plaque\.ff\s*\{[^}]*--ff-scale:\s*1\.2/.test(css)
  && /button\.act\.plaque\.ff img\s*\{[^}]*height:\s*calc\(var\(--ff-h\)\s*\*\s*var\(--ff-img-h\)\s*\/\s*var\(--ff-body-h\)\)/.test(css),
  'css: Skip and Next Hand capsules are 1.2× the shared action button height',
);

const heights = [...css.matchAll(/--action-btn-h:\s*([^;]+)/g)].map((m) => m[1].trim());
assert(
  heights[heights.length - 1].startsWith('clamp('),
  'css: the last button height is the landscape clamp, so a later fixed height cannot undo it',
);

const sliceBtn = rule(css, 'button\\.act\\.slice-btn');
assert(/min-height:\s*0/.test(sliceBtn), 'css: slice buttons can shrink to the shared height on iOS');
const sliceCap = rule(css, 'button\\.act\\.slice-btn \\.slice-cap');
assert(
  /height:\s*var\(--action-btn-h\)/.test(sliceCap) && /max-height:\s*var\(--action-btn-h\)/.test(sliceCap),
  'css: slice caps use the shared height, so iOS cannot paint the PNG file size',
);
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
assert(
  /Kind="check"/.test(home) && /Kind="bet"/.test(home),
  'Home: Check and Bet use SliceActionButton like Fold and All-in',
);
assert(
  !/action-check\.png/.test(home) && !/bet-cap/.test(home),
  'Home: Check/Bet no longer use the old full-plaque or hybrid bet markup',
);

const kinds = ['check', 'bet', 'call', 'fold', 'raise', 'allin'];
const labelR = {};
for (const kind of kinds) {
  const block = rule(css, `button\\.act\\.slice-btn\\.${kind}`);
  assert(!/\bheight\s*:/.test(block), `css: ${kind} must use the shared button height`);
  labelR[kind] = num(block, /--label-r:\s*([\d.]+)/, `${kind} --label-r`);
  for (const part of ['left_cap', 'right_cap', 'stretch_middle', 'text', 'bottom_ornament']) {
    const size = pngSize(`${kind}_${part}.png`);
    assert(size.h > 0 && size.w > 0, `art: ${kind}_${part}.png present`);
  }
}
const ratios = kinds.map((kind) => labelR[kind]);
assert(
  Math.max(...ratios) - Math.min(...ratios) <= 0.01,
  `css: action words must be the same size (label ratios ${ratios.join(', ')})`,
);
assert(
  Math.max(...ratios) <= 0.47 && Math.min(...ratios) >= 0.4,
  'css: action words stay a little under half the button, and still readable',
);

assert(
  !razor.includes('slice-orn top'),
  'SliceActionButton: the top diamond is not rendered',
);
assert(
  /button\.act\.slice-btn \.slice-orn\.top\s*\{[^}]*display:\s*none/.test(css),
  'css: a leftover top ornament stays hidden',
);
assert(
  razor.includes('slice-orn bot'),
  'SliceActionButton: the bottom suit mark stays',
);
assert(
  (razor.match(/VictoryScreen\.FormatMoney\(amount\)/g) || []).length >= 2,
  'SliceActionButton: the amount and its aria label use FormatMoney commas',
);
assert(
  /button\.act\.slice-btn \.slice-mid\s*\{[^}]*margin:\s*0\s+-\d+px/.test(css),
  'css: the stretch middle overlaps the caps so the rail does not split',
);

const phone = lastBlock(css, '@media (max-height: 500px) and (orientation: landscape)');
const heightClamp = phone.match(/--action-btn-h:\s*clamp\(\s*([\d.]+)px\s*,\s*([\d.]+)vw\s*,\s*([\d.]+)px\s*\)/);
assert(heightClamp, 'css: landscape button height is clamp(min, vw, max)');
const hMin = Number(heightClamp[1]);
const hVw = Number(heightClamp[2]);
const hMax = Number(heightClamp[3]);
assert(hMax <= 48 && hMin <= 36, 'css: landscape buttons stay well under the old 58px phone height');

const padRule = rule(phone, 'button\\.act\\.slice-btn');
const pad = padRule.match(
  /padding:\s*0\s+calc\(var\(--action-btn-h\)\s*\*\s*([\d.]+)\)\s+0\s+calc\(var\(--action-btn-h\)\s*\*\s*([\d.]+)\)/,
);
assert(pad, 'css: landscape slice padding scales with the button');
const padSum = Number(pad[1]) + Number(pad[2]);
assert(padSum < 1.02, 'css: landscape side padding is tighter than the desktop 0.50 + 0.52');

const stack = rule(phone, '\\.actionbar > \\.hud-stack');
assert(/flex:\s*0\s+0\s+max-content/.test(stack), 'css: landscape stack flex-basis follows the name');
assert(/width:\s*max-content/.test(stack), 'css: landscape stack may grow with the name');
assert(/max-width:\s*none/.test(stack), 'css: landscape stack is not hard-capped short of the name');
assert(!/%/.test(stack), 'css: landscape stack pad is not a percentage of the action bar');
const stackClamp = stack.match(/min-width:\s*clamp\(\s*([\d.]+)px\s*,\s*([\d.]+)vw\s*,\s*([\d.]+)px\s*\)/);
assert(stackClamp, 'css: landscape stack min-width is clamped');
const stackMin = Number(stackClamp[1]);
const stackVw = Number(stackClamp[2]);
const stackMax = Number(stackClamp[3]);

const bar = rule(phone, '\\.actionbar');
const barGap = num(bar, /gap:\s*([\d.]+)px/, 'landscape actionbar gap');
const barPad = num(bar, /padding-left:\s*([\d.]+)px/, 'landscape actionbar padding-left')
  + num(bar, /padding-right:\s*([\d.]+)px/, 'landscape actionbar padding-right');
const groupGap = num(
  rule(phone, '\\.actionbar-left,\\s*\\.actionbar-right'),
  /gap:\s*([\d.]+)px/,
  'landscape group gap',
);

const face = rule(css, 'button\\.act\\.slice-btn \\.slice-face');
const faceGap = num(face, /gap:\s*calc\(var\(--action-btn-h\)\s*\*\s*([\d.]+)\)/, 'face gap');
const faceMin = num(face, /min-width:\s*calc\(var\(--action-btn-h\)\s*\*\s*([\d.]+)\)/, 'face min-width');
const amtRule = css.match(/button\.act\.slice-btn \.slice-amt[^{]*\{([^}]+)\}/);
assert(amtRule, 'css: slice-amt rule present');
assert(
  /display:\s*inline-flex/.test(amtRule[1]) && /align-items:\s*center/.test(amtRule[1]),
  'css: the amount chip is centred on the button midline',
);
assert(!/position:\s*absolute/.test(amtRule[1]), 'css: slice amount stays in the button face');
const amtEm = num(amtRule[1], /font-size:\s*calc\(var\(--action-btn-h\)\s*\*\s*([\d.]+)\)/, 'amount font');
assert(Math.abs(amtEm - 0.38) < 0.001, `css: amount size tracks --action-btn-h (got ${amtEm})`);
assert(/font-weight:\s*700/.test(amtRule[1]), 'css: amount numerals are bold');
assert(/-webkit-text-stroke:\s*0\.45px currentColor/.test(amtRule[1]), 'css: amount stroke thickens Georgia bold');
assert(/background:\s*rgba\(8,\s*3,\s*1,\s*0\.62\)/.test(amtRule[1]), 'css: amount background is semi-transparent');
assert(/border:\s*1px solid #e8c56a/.test(amtRule[1]), 'css: amount has a slim gold outline');
assert(/border-radius:\s*999px/.test(amtRule[1]), 'css: amount is a capsule, round on both ends');
const amtPadEm = 2 * num(amtRule[1], /padding:\s*[\d.]+em\s+([\d.]+)em/, 'amount horizontal padding');
// The serif amount is about half an em per character, measured from a 40px
// row (Fold 90, Call $26 128, Raise 106, All-in $1,000 154).
const charEm = 0.5;

const aspects = Object.fromEntries(kinds.map((kind) => {
  const size = pngSize(`${kind}_text.png`);
  return [kind, size.w / size.h];
}));

function buttonHeight(viewport) {
  return Math.min(hMax, Math.max(hMin, (hVw / 100) * viewport));
}

function buttonWidth(kind, height, amount, sidePad) {
  const label = aspects[kind] * labelR[kind] * height;
  let faceWidth = label;
  if (amount) {
    const em = amtEm * height;
    // 1px gold outline on each side.
    faceWidth += faceGap * height + (amount.length * charEm + amtPadEm) * em + 2;
  }
  return sidePad * height + Math.max(faceWidth, faceMin * height);
}

function stackWidth(viewport) {
  return Math.min(stackMax, Math.max(stackMin, (stackVw / 100) * viewport));
}

function rowWidth(viewport, callAmount, raiseAmount, allInAmount) {
  const height = buttonHeight(viewport);
  return stackWidth(viewport)
    + buttonWidth('fold', height, null, padSum)
    + buttonWidth('call', height, callAmount, padSum)
    + buttonWidth('raise', height, raiseAmount, padSum)
    + buttonWidth('allin', height, allInAmount, padSum)
    + barGap * 2
    + groupGap * 2
    + barPad;
}

// Painted at height 40 with side padding 0.34 + 0.36 of the height:
// Fold 90, Call $26 128, Raise 106, All-in $1,000 154. The letter and
// amount math has to stay at least that wide, independent of the phone
// padding, or the fit check could pass on an optimistic model.
const paintedPad = 0.7;
assert(buttonWidth('fold', 40, null, paintedPad) >= 90, 'model: Fold is at least the painted width');
assert(buttonWidth('call', 40, '$26', paintedPad) >= 128, 'model: Call $26 is at least the painted width');
assert(buttonWidth('raise', 40, null, paintedPad) >= 106, 'model: Raise is at least the painted width');
assert(buttonWidth('allin', 40, '$1,000', paintedPad) >= 154, 'model: All-in $1,000 is at least the painted width');

const phones = [
  { name: 'iPhone SE landscape', width: 667 },
  { name: 'iPhone 13 landscape', width: 844 },
];
// Raise is null: the button is the word only. The player sets the size.
for (const phone of phones) {
  const shown = rowWidth(phone.width, '$26', null, '$1,000');
  assert(
    shown <= phone.width - 16,
    `${phone.name}: Fold/Call/Raise/All-in row is ${shown.toFixed(0)}px in a ${phone.width}px screen`,
  );
  const wide = rowWidth(phone.width, '$1,000', null, '$20,828');
  // Opening stacks still fit. A grown stack such as $20,828 can be wider
  // than the phone; the scroll contract lives in actionbar-thumb-scroll.
  if (wide > phone.width) {
    assert(
      /overflow-x:\s*auto/.test(css) && !/actionbar-scroll-thumb/.test(css),
      `${phone.name}: ${wide.toFixed(0)}px row needs sideways pan without a slider track`,
    );
  }
}

const hangPad = num(bar, /--actionbar-bottom-pad:\s*([\d.]+)px/, 'landscape ornament pad');
assert(
  hangPad >= Math.ceil(0.325 * hMax - 1e-6),
  'css: landscape pad still clears the bottom chips at the tallest phone button',
);
assert(
  /padding-bottom:\s*max\(\s*var\(--actionbar-bottom-pad\)\s*,\s*env\(safe-area-inset-bottom/.test(phone),
  'css: landscape bottom pad is the chip clearance or the home indicator, not both stacked',
);
assert(
  /@media \(not \(display-mode:\s*standalone\)\) and \(max-height:\s*500px\) and \(orientation:\s*landscape\)\s*\{[^}]*padding-bottom:\s*var\(--actionbar-bottom-pad\)/.test(css),
  'css: the website does not add the home-indicator inset under the buttons',
);
assert(
  /html\.notch-left \.actionbar\s*\{[^}]*padding-left:\s*4px/.test(phone)
    && /html\.notch-right \.actionbar\s*\{[^}]*safe-area-inset-right/.test(phone),
  'css: left notch keeps the stack near the edge; right notch clears All-in',
);
assert(
  num(bar, /padding-left:\s*([\d.]+)px/, 'landscape actionbar padding-left') === 4,
  'css: landscape stack sits 4px from the left edge',
);
// iPhone 13 mini / X is 812px wide and a right-side housing eats ~47px.
// Left notch no longer adds that gutter (stack stays at 4px).
const notched = rowWidth(812, '$26', null, '$1,000') - 10 + 47;
assert(
  notched <= 812,
  `notched iPhone: opening row is ${notched.toFixed(0)}px once the housing side is inset`,
);
const notchedWide = rowWidth(812, '$1,000', null, '$20,828') - 10 + 47;
if (notchedWide > 812) {
  assert(
    /overflow-x:\s*auto/.test(css),
    `notched iPhone: ${notchedWide.toFixed(0)}px grown row must pan sideways`,
  );
}

console.log(
  `slice-action-button: OK (SE ${rowWidth(667, '$26', null, '$1,000').toFixed(0)}px, `
  + `13 ${rowWidth(844, '$26', null, '$1,000').toFixed(0)}px)`,
);
