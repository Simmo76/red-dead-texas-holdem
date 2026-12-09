// TestFlight "What to Test" copy and task manifest stay in sync.
// Run: node tools/what-to-test.test.mjs
import { readFileSync, statSync } from 'node:fs';
import { execSync } from 'node:child_process';
import { join } from 'node:path';
import { GALLERY_URL, renderGallery } from './appstore/build-what-to-test-gallery.mjs';

const root = new URL('..', import.meta.url).pathname;
const notesPath = join(root, 'tools/appstore/what-to-test.txt');
const manifestPath = join(root, 'tools/appstore/what-to-test-tasks.json');
const galleryPath = join(root, 'tools/appstore/what-to-test/index.html');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

function gitLog(ref, format, extra = '') {
  return execSync(
    `git -C ${JSON.stringify(root)} log ${ref} --format=${JSON.stringify(format)} ${extra}`,
    { encoding: 'utf8' },
  ).trim();
}

function git(format, extra = '') {
  return gitLog('origin/main', format, extra);
}

const notes = readFileSync(notesPath, 'utf8');
const manifest = JSON.parse(readFileSync(manifestPath, 'utf8'));

assert(notes.startsWith('What to test in this build:'), 'notes must open with the standard heading');
assert(notes.length <= 4000, `notes are ${notes.length} chars; Apple limit is 4000`);
assert(!/PR\s*#/i.test(notes), 'notes must not cite PR numbers');
assert(!/\?[a-z]+preview/i.test(notes), 'notes must not include web QA query strings');
assert(/Regression/i.test(notes) === false, 'notes must not include regression spot-check blocks');

const sections = [...notes.matchAll(/^\d+\.\s+(.+)$/gm)];
assert(sections.length === manifest.taskCount, `expected ${manifest.taskCount} numbered sections, found ${sections.length}`);
assert(manifest.tasks.length === manifest.taskCount, 'manifest taskCount must match tasks length');

assert(manifest.galleryUrl === GALLERY_URL, 'manifest galleryUrl must match the published gallery');
const galleryHtml = readFileSync(galleryPath, 'utf8');
assert(galleryHtml === renderGallery(notes, manifest), 'what-to-test/index.html is stale; run node tools/appstore/build-what-to-test-gallery.mjs');

const notesLower = notes.toLowerCase();
manifest.tasks.forEach((task, index) => {
  assert(task.id && task.merge, `task missing id or merge: ${JSON.stringify(task)}`);
  assert(typeof task.graphical === 'boolean', `task ${task.id} must set graphical true or false`);
  for (const phrase of task.mustInclude) {
    assert(notesLower.includes(phrase.toLowerCase()), `notes missing "${phrase}" for task ${task.id}`);
  }
  const shotLine = `Before and after: ${GALLERY_URL}#${index + 1}`;
  const hasShotLine = notes.split('\n').includes(shotLine);
  if (task.graphical) {
    assert(task.preview, `graphical task ${task.id} needs a preview hook`);
    assert(hasShotLine, `notes missing before/after link ${shotLine} for ${task.id}`);
    for (const label of ['before', 'after']) {
      const shot = join(root, 'tools/appstore/what-to-test/shots', task.id, `${label}.jpg`);
      const info = statSync(shot);
      const bytes = readFileSync(shot);
      assert(bytes[0] === 0xff && bytes[1] === 0xd8, `${shot} is not a JPEG`);
      assert(info.size > 8000 && info.size < 700000, `${shot} is ${info.size} bytes; keep it between 8KB and 700KB`);
    }
  } else {
    assert(!hasShotLine, `non-graphical task ${task.id} must not link a screenshot`);
  }
});

const manifestMerges = manifest.tasks.map((t) => t.merge.toLowerCase());
const headSha = process.env.WHAT_TO_TEST_HEAD_SHA?.trim();
let branchShas = [];
if (headSha) {
  try {
    branchShas = gitLog(headSha, '%h', '-n 40').split('\n').filter(Boolean);
  } catch {
    branchShas = [];
  }
}
const recentShas = [
  ...git('%h', '-n 50').split('\n').filter(Boolean),
  ...gitLog('HEAD', '%h', '-n 30').split('\n').filter(Boolean),
  ...branchShas,
];

for (const merge of manifestMerges) {
  const found = recentShas.some((h) => h.toLowerCase().startsWith(merge) || merge.startsWith(h.toLowerCase()));
  assert(found, `merge ${merge} for task not found in recent origin/main or HEAD history`);
}

const skipSubject =
  /^(TestFlight:|TestFlight notes:|Trim TestFlight|Merge pull request #|Merge branch|Docs:|CI:)/i;

/** Paths that change what the player sees or how the coach advises. */
function isPlayerFacingPath(file) {
  if (file.startsWith('Web/CinematicPoker.Web/')) return true;
  if (file.startsWith('Assets/Scripts/Engine/') && !file.includes('/Tests/')) return true;
  if (file.startsWith('Assets/') && !file.startsWith('Assets/Tests/') && !file.startsWith('Assets/Scripts/Editor/')) {
    // Art / scenes that ship in the game (not EditMode tests).
    if (/\.(unity|prefab|png|jpg|jpeg|wav|mp3|controller)$/i.test(file)) return true;
  }
  return false;
}

function commitTouchesPlayerFacing(sha) {
  const files = execSync(
    `git -C ${JSON.stringify(root)} show ${sha} --name-only --pretty=format:`,
    { encoding: 'utf8' },
  )
    .split('\n')
    .map((f) => f.trim())
    .filter(Boolean);
  return files.some(isPlayerFacingPath);
}

const playerLines = git('%h|%s', '-n 60')
  .split('\n')
  .filter(Boolean)
  .filter((line) => {
    const [sha, ...rest] = line.split('|');
    const subject = rest.join('|');
    if (skipSubject.test(subject)) return false;
    if (/algorithm logistics|test harness/i.test(subject)) return false;
    if (/TestFlight task/i.test(subject)) return false;
    if (/^Skip (CI and|harness)/i.test(subject)) return false;
    if (/what-to-test staleness/i.test(subject)) return false;
    if (/^Fix TestFlight what-to-test/i.test(subject)) return false;
    if (/^Fix TestFlight manifest/i.test(subject)) return false;
    if (/^Fix what-to-test manifest/i.test(subject)) return false;
    // Tester handouts / docs PDFs are not player-facing gameplay changes.
    if (/player handout pdf/i.test(subject)) return false;
    // CI / agent / Fastlane / notes plumbing — use paths, not subject whack-a-mole.
    if (!commitTouchesPlayerFacing(sha)) return false;
    return true;
  });

assert(playerLines.length > 0, 'could not read player-facing commits from origin/main');

const newestPlayerSha = playerLines[0].split('|')[0].toLowerCase();
const coversNewest = manifestMerges.some(
  (m) => newestPlayerSha.startsWith(m) || m.startsWith(newestPlayerSha),
);
assert(
  coversNewest,
  'what-to-test-tasks.json is stale: newest player-facing commit on main is not in the manifest. ' +
    `Update tools/appstore/what-to-test.txt and what-to-test-tasks.json (newest: ${playerLines[0]}).`,
);

console.log('what-to-test.test: ok');