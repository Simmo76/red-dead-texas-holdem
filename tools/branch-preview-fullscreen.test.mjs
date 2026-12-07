// Branch preview links must use the fullscreen gate (no browser toolbar).
// Run: node tools/branch-preview-fullscreen.test.mjs
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

const fsPage = join(root, 'Web/CinematicPoker.Web/wwwroot/fullscreen.html');
assert(existsSync(fsPage), 'wwwroot/fullscreen.html must exist for preview links');

const html = readFileSync(fsPage, 'utf8');
assert(/id="play"/.test(html), 'fullscreen gate has a Play control');
assert(/requestFullscreen|webkitRequestFullscreen/.test(html), 'fullscreen gate requests Fullscreen API');
assert(/dmh-want-fullscreen/.test(html), 'fullscreen gate marks the session for the game boot');
assert(/Add to Home Screen/.test(html), 'iPhone tip explains Home Screen for toolbar-free play');
assert(
  /apple-mobile-web-app-capable/.test(html),
  'fullscreen gate stays installable as a Home Screen app',
);

const index = readFileSync(join(root, 'Web/CinematicPoker.Web/wwwroot/index.html'), 'utf8');
assert(
  /dmh-want-fullscreen/.test(index) && /requestFullscreen|webkitRequestFullscreen/.test(index),
  'index.html honors the fullscreen session flag on the next gesture',
);

const manifest = readFileSync(
  join(root, 'Web/CinematicPoker.Web/wwwroot/manifest.webmanifest'),
  'utf8',
);
assert(/"display"\s*:\s*"standalone"/.test(manifest), 'manifest display is standalone');
assert(
  /"display_override"\s*:\s*\[[^\]]*fullscreen/.test(manifest),
  'manifest prefers fullscreen when the browser allows it',
);

const ready = readFileSync(join(root, 'tools/branch-preview-ready.sh'), 'utf8');
assert(
  ready.includes('fullscreen.html'),
  'branch-preview-ready.sh prints the fullscreen.html preview URL',
);

const rule = readFileSync(join(root, '.cursor/rules/branch-preview.mdc'), 'utf8');
assert(
  rule.includes('fullscreen.html'),
  'branch-preview rule requires sharing the fullscreen preview URL',
);
assert(
  /Do \*\*not\*\* share only the directory URL/.test(rule),
  'branch-preview rule forbids directory-only preview links for phone playtests',
);

const deploy = readFileSync(join(root, '.github/workflows/deploy-preview.yml'), 'utf8');
assert(
  deploy.includes('fullscreen.html'),
  'deploy-preview PR comment / summary uses the fullscreen preview URL',
);

console.log('branch-preview-fullscreen: OK');
