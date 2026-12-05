// Build the static before/after page linked from TestFlight What to Test.
// Run: node tools/appstore/build-what-to-test-gallery.mjs
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
export const GALLERY_URL = 'https://simmo76.github.io/red-dead-texas-holdem/what-to-test/';

export function parseSections(notes) {
  const sections = [];
  let current = null;
  for (const line of notes.replace(/\r\n/g, '\n').split('\n')) {
    const match = line.match(/^(\d+)\.\s+(.+)$/);
    if (match) {
      if (current) sections.push(current);
      current = { n: Number(match[1]), title: match[2], body: [] };
    } else if (current && !/^Before and after:/i.test(line)) {
      current.body.push(line);
    }
  }
  if (current) sections.push(current);
  return sections;
}

function escapeHtml(value) {
  return value
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

export function renderGallery(notes, manifest) {
  const sections = parseSections(notes);
  const articles = manifest.tasks.map((task, index) => {
    const section = sections[index];
    const title = section ? `${section.n}. ${section.title}` : task.id;
    const steps = section
      ? section.body.join('\n').trim()
      : '';
    const pictures = task.graphical
      ? `<div class="pair">
        <figure>
          <figcaption>Before</figcaption>
          <img src="shots/${escapeHtml(task.id)}/before.jpg" alt="Before: ${escapeHtml(section?.title || task.id)}">
        </figure>
        <figure>
          <figcaption>After</figcaption>
          <img src="shots/${escapeHtml(task.id)}/after.jpg" alt="After: ${escapeHtml(section?.title || task.id)}">
        </figure>
      </div>`
      : '<p class="nopic">No picture for this item.</p>';
    return `    <article id="${section?.n || index + 1}">
      <h2 id="${escapeHtml(task.id)}">${escapeHtml(title)}</h2>
      <p class="steps">${escapeHtml(steps)}</p>
      ${pictures}
    </article>`;
  }).join('\n');

  return `<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>What to test — before and after</title>
  <style>
    body { margin: 0; background: #1a120c; color: #f4efe2; font: 17px/1.45 Georgia, "Times New Roman", serif; }
    main { max-width: 1100px; margin: 0 auto; padding: 24px 16px 64px; }
    h1 { font-size: 1.55rem; margin: 0 0 8px; }
    .lead { margin: 0 0 8px; color: #e6d7c3; }
    article { margin: 28px 0 36px; padding-top: 18px; border-top: 1px solid rgba(230, 197, 106, 0.35); }
    h2 { font-size: 1.2rem; margin: 0 0 8px; }
    .steps { white-space: pre-wrap; margin: 0 0 14px; color: #e6d7c3; }
    .pair { display: grid; grid-template-columns: 1fr 1fr; gap: 12px; }
    figure { margin: 0; }
    figcaption { font: 600 12px/1.2 system-ui, sans-serif; letter-spacing: 0.14em; text-transform: uppercase; color: #e6c36a; margin: 0 0 6px; }
    img { width: 100%; height: auto; display: block; background: #000; border-radius: 8px; }
    .nopic { color: #cbbfaa; }
    @media (max-width: 720px) { .pair { grid-template-columns: 1fr; } }
  </style>
</head>
<body>
  <main>
    <h1>What to test — before and after</h1>
    <p class="lead">Each pair matches a numbered item in this TestFlight build. Before is the screen just before that change. After is the change itself.</p>
${articles}
  </main>
</body>
</html>
`;
}

function main() {
  const notes = readFileSync(join(here, 'what-to-test.txt'), 'utf8');
  const manifest = JSON.parse(readFileSync(join(here, 'what-to-test-tasks.json'), 'utf8'));
  const html = renderGallery(notes, manifest);
  const out = join(here, 'what-to-test', 'index.html');
  mkdirSync(dirname(out), { recursive: true });
  writeFileSync(out, html);
  console.log(`wrote ${out}`);
}

if (process.argv[1] && fileURLToPath(import.meta.url) === process.argv[1]) main();
