// The victory certificate does not print the Poker Coach "why you won" window.
// That note stays in Hand Review, opened from Poker Coach Feedback.
// Run: node tools/certificate-no-why-won.test.mjs
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const root = new URL('..', import.meta.url).pathname;
const razor = readFileSync(join(root, 'Web/CinematicPoker.Web/Pages/Home.razor'), 'utf8');

function assert(cond, msg) {
  if (!cond) throw new Error(msg);
}

const start = razor.indexOf('private RenderFragment RenderVictoryBanner(');
assert(start >= 0, 'RenderVictoryBanner present');
const end = razor.indexOf('private static string FormatVictoryDate', start);
assert(end > start, 'RenderVictoryBanner end');
const banner = razor.slice(start, end);

assert(!banner.includes('cert-why'), 'certificate does not render the why-you-won window');
assert(!banner.includes('cert-coach-slot'), 'certificate does not reserve a coach slot on the plaque');
assert(!banner.includes('cert-coach-copy'), 'certificate does not render the why-you-won description');
assert(!banner.includes('cert-coach-kicker'), 'certificate does not render the why-you-won heading');
assert(!banner.includes('cert-coach-label'), 'certificate does not render the poker coach label on the plaque');
assert(!banner.includes('WHY YOU WON'), 'certificate copy does not include WHY YOU WON');
assert(!banner.includes('POKER COACH'), 'certificate plaque does not include the POKER COACH label');
assert(
  banner.includes('Poker Coach Feedback'),
  'Poker Coach Feedback stays on the certificate actions',
);
assert(banner.includes('cert-headline'), 'the hand line stays on the certificate');
assert(banner.includes('ON THE BOARD'), 'the board stays on the certificate');

console.log('certificate-no-why-won: OK');
