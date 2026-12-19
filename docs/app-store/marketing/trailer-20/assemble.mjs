// Assemble the 20s trailer from talk plates + stills via ffmpeg (no nested video).
import { spawnSync } from 'child_process';
import { writeFileSync, mkdirSync, copyFileSync } from 'fs';
import { join } from 'path';

const ROOT = '/tmp/trailer20';
const OUT = join(ROOT, 'dead-mans-hand-trailer-20s.mp4');
const PARTS = join(ROOT, 'parts');
mkdirSync(PARTS, { recursive: true });

function run(args) {
  const r = spawnSync('ffmpeg', args, { encoding: 'utf8' });
  if (r.status !== 0) {
    console.error(args.join(' '));
    console.error(r.stderr.slice(-2000));
    process.exit(1);
  }
}

function stillClip(img, sec, out, mode = 'in', caption = null) {
  // Ken Burns still → 1280x720 @30fps
  const z = mode === 'out'
    ? `zoompan=z='1.14-0.04*on/($frames)':x='iw/2-(iw/zoom/2)':y='ih/2-(ih/zoom/2)':d=$frames:s=1280x720:fps=30`
    : mode === 'shake'
      ? `zoompan=z='1.12':x='iw/2-(iw/zoom/2)+8*sin(on/3)':y='ih/2-(ih/zoom/2)+5*cos(on/4)':d=$frames:s=1280x720:fps=30`
      : `zoompan=z='1.04+0.08*on/($frames)':x='iw/2-(iw/zoom/2)':y='ih/2-(ih/zoom/2)':d=$frames:s=1280x720:fps=30`;
  const frames = Math.round(sec * 30);
  const zf = z.replaceAll('$frames', String(frames));
  let vf = `scale=1600:900:force_original_aspect_ratio=increase,crop=1600:900,${zf}`;
  if (caption) {
    const esc = caption.replace(/:/g, '\\:').replace(/'/g, "\u2019");
    vf += `,drawtext=fontfile=/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf:text='${esc}':fontsize=36:fontcolor=0xefe3c8:x=(w-text_w)/2:y=h*0.72:borderw=3:bordercolor=black@0.75`;
  }
  vf += ',format=yuv420p';
  run([
    '-y', '-loop', '1', '-i', img,
    '-vf', vf,
    '-t', String(sec), '-an', '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-preset', 'fast', '-crf', '18',
    out,
  ]);
}

function titleCard(text, sec, out, color = '0xefe3c8') {
  // Simple black card with centered drawtext
  const esc = text.replace(/:/g, '\\:').replace(/'/g, "\u2019");
  run([
    '-y', '-f', 'lavfi', '-i', `color=c=black:s=1280x720:d=${sec}:r=30`,
    '-vf', `drawtext=fontfile=/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf:text='${esc}':fontsize=42:fontcolor=${color}:x=(w-text_w)/2:y=(h-text_h)/2:borderw=2:bordercolor=black@0.6`,
    '-t', String(sec), '-an', '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-preset', 'fast', '-crf', '18',
    out,
  ]);
}

function trimTalk(src, sec, out) {
  run([
    '-y', '-i', src,
    '-vf', 'fps=30,scale=1280:720:flags=lanczos,format=yuv420p',
    '-t', String(sec), '-an', '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-preset', 'fast', '-crf', '18',
    out,
  ]);
}

function endCard(sec, out) {
  const fontB = '/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf';
  const fontR = '/usr/share/fonts/truetype/dejavu/DejaVuSerif.ttf';
  const t1 = join(PARTS, 'end-title.txt');
  const t2 = join(PARTS, 'end-sub.txt');
  const t3 = join(PARTS, 'end-pledge.txt');
  const t4 = join(PARTS, 'end-cta.txt');
  writeFileSync(t1, "DEAD MAN'S HAND");
  writeFileSync(t2, "TEXAS HOLD'EM POKER");
  writeFileSync(t3, 'FREE  ·  OFFLINE  ·  NO REAL-MONEY BETS');
  writeFileSync(t4, 'PLAY NOW');
  const filters = [
    `drawtext=fontfile=${fontB}:textfile=${t1}:fontsize=64:fontcolor=0xe8c87a:x=(w-text_w)/2:y=160:borderw=2:bordercolor=black`,
    `drawtext=fontfile=${fontR}:textfile=${t2}:fontsize=22:fontcolor=0xd8c49a:x=(w-text_w)/2:y=250`,
    `drawtext=fontfile=${fontB}:textfile=${t3}:fontsize=20:fontcolor=0xe8c87a:x=(w-text_w)/2:y=420`,
    `drawtext=fontfile=${fontB}:textfile=${t4}:fontsize=28:fontcolor=0xfff6e8:box=1:boxcolor=0xc8372d:boxborderw=14:x=(w-text_w)/2:y=520`,
  ].join(',');
  run([
    '-y', '-f', 'lavfi', '-i', `color=c=0x0a0806:s=1280x720:d=${sec}:r=30`,
    '-vf', filters,
    '-t', String(sec), '-an', '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-preset', 'fast', '-crf', '18',
    out,
  ]);
}

console.log('building parts…');
titleCard('SOMEWHERE OUT WEST…', 1.15, join(PARTS, '01-open.mp4'));
trimTalk(join(ROOT, 'talks/jake.mp4'), 3.2, join(PARTS, '02-jake.mp4'));
stillClip(join(ROOT, 'shots/saloon-crop.jpg'), 1.5, join(PARTS, '03-saloon.mp4'), 'in', "THERE'S A CARD GAME");
trimTalk(join(ROOT, 'talks/max.mp4'), 3.2, join(PARTS, '04-max.mp4'));
stillClip(join(ROOT, 'shots/ai-crop.jpg'), 1.2, join(PARTS, '05-ai.mp4'), 'out', 'STUCK? ASK THE AI');
trimTalk(join(ROOT, 'talks/table.mp4'), 2.3, join(PARTS, '06-table.mp4'));
stillClip(join(ROOT, 'shots/rough-crop.jpg'), 1.45, join(PARTS, '07-rough.mp4'), 'shake', 'SOME PLAY ROUGH');
trimTalk(join(ROOT, 'talks/alex.mp4'), 2.95, join(PARTS, '08-alex.mp4'));
stillClip(join(ROOT, 'shots/win-crop.jpg'), 1.2, join(PARTS, '09-win.mp4'), 'in', 'WINNER TAKES THE POT');
endCard(1.85, join(PARTS, '10-end.mp4'));

const list = [
  '01-open', '02-jake', '03-saloon', '04-max', '05-ai',
  '06-table', '07-rough', '08-alex', '09-win', '10-end',
].map((n) => `file '${join(PARTS, n + '.mp4')}'`).join('\n');
writeFileSync(join(PARTS, 'list.txt'), list);

const silent = join(ROOT, 'silent20.mp4');
run([
  '-y', '-f', 'concat', '-safe', '0', '-i', join(PARTS, 'list.txt'),
  '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-preset', 'fast', '-crf', '18',
  '-t', '20', silent,
]);

run([
  '-y', '-i', silent, '-i', join(ROOT, 'master20.wav'),
  '-map', '0:v:0', '-map', '1:a:0',
  '-c:v', 'copy', '-c:a', 'aac', '-b:a', '192k',
  '-shortest', '-movflags', '+faststart', OUT,
]);

console.log('FINAL', OUT);
