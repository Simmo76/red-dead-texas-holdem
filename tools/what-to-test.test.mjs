// TestFlight "What to Test" copy and task manifest stay in sync.
// Run: node tools/what-to-test.test.mjs
import { readFileSync } from 'node:fs';
import { execSync } from 'node:child_process';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const notesPath = join(root, 'tools/appstore/what-to-test.txt');
const manifestPath = join(root, 'tools/appstore/what-to-test-tasks.json');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

function git(format, extra = '') {
  return execSync(
    `git -C ${JSON.stringify(root)} log origin/main --format=${JSON.stringify(format)} ${extra}`,
    { encoding: 'utf8' },
  ).trim();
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

const notesLower = notes.toLowerCase();
for (const task of manifest.tasks) {
  assert(task.id && task.merge, `task missing id or merge: ${JSON.stringify(task)}`);
  for (const phrase of task.mustInclude) {
    assert(notesLower.includes(phrase.toLowerCase()), `notes missing "${phrase}" for task ${task.id}`);
  }
}

const manifestMerges = manifest.tasks.map((t) => t.merge.toLowerCase());
const recentShas = git('%h', '-n 50').split('\n').filter(Boolean);
function prependLogShas(revision, limit = 40) {
  const log = execSync(
    `git -C ${JSON.stringify(root)} log ${revision} -n ${limit} --format=%h`,
    { encoding: 'utf8' },
  )
    .split('\n')
    .filter(Boolean);
  for (const h of log) {
    if (!recentShas.some((existing) => existing.toLowerCase() === h.toLowerCase())) {
      recentShas.unshift(h);
    }
  }
}

// PR CI: depth-1 merge checkout — branch SHAs come from the fetched head ref.
const prHead = process.env.WHAT_TO_TEST_PR_HEAD?.trim();
if (prHead) {
  try {
    prependLogShas(prHead);
  } catch {
    /* shallow or missing object */
  }
} else {
  try {
    prependLogShas('HEAD');
  } catch {
    /* detached or shallow checkout */
  }
}

for (const merge of manifestMerges) {
  const found = recentShas.some((h) => h.toLowerCase().startsWith(merge) || merge.startsWith(h.toLowerCase()));
  assert(found, `merge ${merge} for task not found in recent origin/main history`);
}

const skipSubject =
  /^(TestFlight:|Trim TestFlight|Merge pull request #|Merge branch)/i;
const playerLines = git('%h|%s', '-n 60')
  .split('\n')
  .filter(Boolean)
  .filter((line) => {
    const subject = line.split('|').slice(1).join('|');
    if (skipSubject.test(subject)) return false;
    if (/^Docs:/i.test(subject)) return false;
    if (/algorithm logistics|test harness/i.test(subject)) return false;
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