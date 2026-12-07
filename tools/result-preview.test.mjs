// ?resultpreview=1 deep link for the opponent pot window (burgundy + gold).
// Run: node tools/result-preview.test.mjs
import { readFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const home = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');
const css = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/css/app.css'), 'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

assert(home.includes('resultpreview=1'), 'Home.razor: ?resultpreview=1 hook present');
assert(home.includes('ShowResultPreview'), 'Home.razor: fixture paints the opponent result');
assert(home.includes('banner-result-bg'), 'Home.razor: plaque bitmap is in the result window');
assert(home.includes('img/victory/ui/background.png'), 'Home.razor: result uses the shared burgundy plaque');
assert(home.includes('img/result/frame.png'), 'Home.razor: winning hand uses the gold frame');
assert(home.includes('img/result/crown.png'), 'Home.razor: winning hand uses the crown');
assert(home.includes('img/result/glow.png'), 'Home.razor: winning hand uses the glow');
assert(home.includes('img/result/shine.png'), 'Home.razor: the winning hand has a sunburst');
assert(
  /if \(seat\.Seat == 0\)[\s\S]{0,200}result-shine/.test(home),
  'Home.razor: the sunburst is only rendered when the player wins',
);
assert(
  !/if \(seat\.Winner\)[\s\S]{0,120}result-shine/.test(home.replace(/@\*[\s\S]*?\*@/g, '')),
  'Home.razor: an NPC win does not show the rotating sunburst',
);
assert(home.includes('img/result/board-frame.png'), 'Home.razor: contributing board cards use the gold frame');
assert(home.includes('img/result/divider.png'), 'Home.razor: neighbouring hands are divided');
assert(home.includes('resultpreview=multi'), 'Home.razor: ?resultpreview=multi hooks a three-way showdown');
assert(
  /Every seat that stayed to showdown[\s\S]{0,900}foreach \(ShowdownRow row in _showdownView/.test(home),
  'Home.razor: ResultHands includes every river survivor, not only one rival',
);
assert(
  /\.banner-result-hands\.count-3\s*\{[^}]*--result-card-w:/.test(css)
    && /\.banner-result-hands\.count-4[\s\S]{0,200}--result-card-w:/.test(css),
  'css: three or more hands shrink so they share the plaque row',
);
assert(home.includes('result-hand-rank'), 'Home.razor: each hand shows its rank');
assert(home.includes('View Certificate'), 'Home.razor: a win offers the certificate');
assert(home.includes('ViewCertificate'), 'Home.razor: the certificate button opens the gallery');
assert(home.includes('ShowResultCoachButton'), 'Home.razor: a loss still offers Poker Coach Feedback');
assert(home.includes('ResultUsedBoardCards'), 'Home.razor: contributing board cards are chosen from the hand');
assert(home.includes('WonByFolds'), 'Home.razor: a fold still shows the undealt board');
assert(home.includes('deck.Position'), 'Home.razor: the fold runout is the next cards in the deck');
assert(home.includes('result-board-card'), 'Home.razor: board cards can be marked');
assert(home.includes('banner-result-stage'), 'Home.razor: result contents sit in a zoom stage');
assert(home.includes('banner-result-sheet'), 'Home.razor: result contents can scale inside the stage');
assert(
  /!_viewingCertificate && _playerWonPot[\s\S]{0,1200}View Certificate/.test(home),
  'Home.razor: View Certificate is only offered when the player won',
);
assert(home.includes('split the pot'), 'Home.razor: a chopped pot is not awarded to one player');
assert(home.includes('POT SPLIT'), 'Home.razor: a shared pot says it was split');
assert(css.includes('.banner.banner-result'), 'css: opponent result drops the dark panel');
assert(css.includes('.banner-result-bg'), 'css: plaque fills the result window');
assert(css.includes('.banner-result-stage'), 'css: result stage clips the zoomed sheet');
assert(
  !/banner-result-body \{ padding: 60px/.test(css)
    && !/\.banner-result-body \{ padding: 70px/.test(css),
  'css: the result sheet is not dropped below a tall top gap',
);
const zoomJs = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/js/poker-result-zoom.js'), 'utf8');
assert(zoomJs.includes('function topTy()'), 'zoom: a short result sheet pins to the top of the window');
const indexHtml = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/index.html'), 'utf8');
assert(indexHtml.includes('poker-result-zoom.js'), 'index.html: result pinch zoom is loaded');
assert(
  /if \(seat\.Winner\)[\s\S]{0,900}result-frame/.test(home),
  'Home.razor: the gold frame is only rendered on a winning hand',
);
assert(css.includes('object-fit: contain'), 'css: result art is not stretched');
assert(
  home.includes('img/ui/btn-view-certificate.png'),
  'Home.razor: View Certificate uses the supplied plaque art',
);
assert(
  home.includes('img/ui/btn-poker-coach-feedback.png'),
  'Home.razor: Poker Coach Feedback uses the supplied plaque art',
);
assert(
  existsSync(join(root, 'Web/CinematicPoker.Web/wwwroot/img/ui/btn-view-certificate.png')),
  'asset: View Certificate plaque exists',
);
assert(
  existsSync(join(root, 'Web/CinematicPoker.Web/wwwroot/img/ui/btn-poker-coach-feedback.png')),
  'asset: Poker Coach Feedback plaque exists',
);
assert(
  /\.actionbar button\.act\.plaque\.result-certificate[\s\S]{0,900}--result-btn-h:\s*calc\(var\(--action-btn-h\) \* 1\.2\)/.test(css)
    && /\.actionbar button\.act\.plaque\.cert-coach[\s\S]{0,500}--result-btn-img-h:\s*199/.test(css)
    && /\.actionbar button\.act\.plaque\.result-certificate img[\s\S]{0,200}height:\s*100%/.test(css),
  'css: certificate and coach buttons match NEXT HAND height and keep their aspect',
);
assert(
  /\.banner\.banner-result \.banner-line\s*\{[^}]*font-size:\s*clamp\(28px/.test(css)
    && /\.banner\.banner-result \.banner-reason\s*\{[^}]*font-size:\s*clamp\(24px/.test(css)
    && /\.banner\.banner-result \.cert-board-label\s*\{[^}]*font-size:\s*clamp\(22px/.test(css),
  'css: pot line, fold line, and ON THE BOARD are twice as large',
);
assert(
  /\.banner\.banner-result \.cert-board-label\s*\{[^}]*margin-bottom:\s*18px/.test(css),
  'css: ON THE BOARD clears the board cards below it',
);
assert(
  /_showdownPreview && _showdownView\.Count > 0/.test(home),
  'Home.razor: live play skips the old YOU-vs-NPC compare strip',
);
assert(
  !home.includes('_pendingFocusSeat')
    && !home.includes('focusReveal')
    && !home.includes('FirstOpponentRevealSeat'),
  'Home.razor: showdown no longer flies the camera onto a revealed hand',
);
const sceneJs = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/js/poker-scene.js'), 'utf8');
assert(
  !sceneJs.includes('focusReveal') && !sceneJs.includes('seatCardZoom'),
  'poker-scene.js: the reveal close-up helper is gone',
);
assert(
  !home.includes('Tap NEXT HAND when you\'ve seen the result'),
  'Home.razor: the pulsing Tap NEXT HAND cue is gone',
);
assert(
  /\.actionbar \.review-hand\.cert-coach\s*\{[^}]*animation:\s*none/.test(css),
  'css: the result coach plaque does not pulse',
);
assert(
  /An NPC-only win stays quiet[\s\S]{0,900}PlayVictory\(\)/.test(home),
  'Home.razor: victory music plays only when the player wins',
);
assert(
  /\.result-hand-rank\s*\{[^}]*text-transform:\s*uppercase/.test(css),
  'css: hand ranks under the cards are uppercase',
);
assert(
  /\.banner\.banner-result\s*\{[\s\S]*?z-index:\s*20/.test(css),
  'css: the result plaque paints over the toolbar and the action buttons',
);
assert(
  /\.topbar\s*\{[\s\S]*?z-index:\s*10/.test(css),
  'css: the toolbar stays under the result plaque',
);
assert(
  home.includes('class="banner banner-result" @onclick:stopPropagation="true"'),
  'Home.razor: a tap on the result plaque does not pass through',
);
assert(css.includes('img/result/name-pill.png'), 'css: names sit on the gold name pill');
assert(
  /\.result-hand-name\s*\{[^}]*width:\s*max-content/.test(css)
    && !/\.result-hand\.is-winner \.result-hand-name\s*\{[^}]*min-width/.test(css),
  'css: the name pill grows and shrinks with the name',
);
assert(
  /\.result-hand-name,\s*\.result-hand\.is-winner \.result-crown\s*\{[^}]*translateY\(calc\(var\(--result-hand-gap\) \+ var\(--result-face-gap\) - 3px\)\)/.test(css),
  'css: both name pills sit on the frame stroke and clear the cards',
);
assert(
  !css.includes('result-card-flow') && !css.includes('result-sheen') && !css.includes('result-card-arrive'),
  'css: the board cards under the result do not animate',
);
assert(
  /@keyframes result-shine-spin[\s\S]*?rotate\(360deg\)/.test(css)
    && /\.result-shine\s*\{[^}]*animation:\s*result-shine-spin 12s/.test(css),
  'css: the winning sunburst rotates at half speed',
);
assert(
  /@media \(prefers-reduced-motion:\s*reduce\)\s*\{[^}]*\.result-shine\s*\{[^}]*animation:\s*none/.test(css),
  'css: the sunburst holds still when motion is reduced',
);
assert(
  /\.banner\.banner-result \.result-faces \.hud-card\s*\{[^}]*width:\s*calc\(var\(--result-card-w\) \* 0\.68\)/.test(css),
  'css: hole cards sit inside the gold frame',
);
assert(home.includes('actionbar-right'), 'Home.razor: result buttons share the bottom row');
assert(
  !home.includes('banner-result-actions'),
  'Home.razor: certificate and coach are not inside the plaque',
);

console.log('result-preview: OK');
