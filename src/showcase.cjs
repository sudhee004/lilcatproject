// Run with Node, Sharp and FFmpeg. The only output is Mochi.gif.
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const { spawnSync } = require('node:child_process');
const sharp = require('sharp');
const file = name => path.join(__dirname, name);

function pack(name) {
  const bytes = fs.readFileSync(file(name));
  const poses = Object.create(null);
  let offset = 0;
  function integer() {
    const n = bytes.readUInt32LE(offset);
    offset += 4;
    return n;
  }
  while (offset < bytes.length) {
    // These packs have short ASCII pose names with a one-byte length.
    const length = bytes.readUInt8(offset++);
    const key = bytes.toString('ascii', offset, offset + length);
    offset += length;
    poses[key] = Array.from({ length: integer() }, () => {
      const size = integer();
      if (offset + size > bytes.length) throw Error('Truncated ' + name);
      offset += size;
      return bytes.subarray(offset - size, offset);
    });
  }
  return poses;
}

const width = 600, height = 245;
const canvas = Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="600" height="245">
  <rect width="600" height="245" fill="#fff6e7"/>
  <radialGradient id="shade">
    <stop stop-color="#965431" stop-opacity=".22"/>
    <stop offset="1" stop-color="#965431" stop-opacity="0"/>
  </radialGradient>
  <ellipse cx="180" cy="216" rx="84" ry="9" fill="url(#shade)"/>
  <ellipse cx="416" cy="216" rx="84" ry="9" fill="url(#shade)"/>
</svg>`);

function motion(poses) {
  function take(key, count) {
    const clip = poses[key];
    return Array.from({ length: count }, (_, i) =>
      clip[Math.round(i * (clip.length - 1) / (count - 1))]);
  }
  const curl = take('curl', 8);
  // Keep each rapid mid-spin frame, thinning only the slowest turn frames.
  const spin = poses.spin.filter((_, i) => ![1, 3, 28, 30].includes(i));
  return [
    ...take('wave', 14), ...spin, ...take('purr', 10), ...curl,
    ...take('sleep', 8).flatMap(frame => [frame, frame]), ...curl.reverse(), ...take('idle', 7)
  ];
}

async function main() {
  const left = motion(pack('tabby.dat'));
  const right = motion(pack('kitten3d.dat'));
  const background = await sharp(canvas).png().toBuffer();
  const frames = Buffer.alloc(width * height * 3 * left.length);
  async function kitten(image, x) {
    const input = await sharp(image).resize(326, height, { fit: 'fill' }).ensureAlpha().raw().toBuffer();
    return { input, raw: { width: 326, height, channels: 4 }, left: x, top: 0 };
  }
  for (let i = 0; i < left.length; i++) {
    // Offset the second cat on the same cyclic timeline to avoid a jump on repeat.
    const start = (i + 3) % left.length;
    const j = (start + right.length - 7) % right.length;
    const inputs = await Promise.all([kitten(left[start], 13), kitten(right[j], 253)]);
    const frame = await sharp(background).composite(inputs).removeAlpha().raw().toBuffer();
    frame.copy(frames, i * width * height * 3);
  }
  // A shared palette keeps the background and fine fur consistent across frames.
  const out = file('Mochi.gif');
  const result = spawnSync('ffmpeg', [
    '-nostdin', '-v', 'error', '-y', '-f', 'rawvideo', '-pix_fmt', 'rgb24',
    '-s', width + 'x' + height, '-framerate', '100/7', '-i', 'pipe:0',
    '-filter_complex', 'split[a][b];[a]palettegen=max_colors=216[p];[b][p]paletteuse=dither=none:diff_mode=rectangle',
    '-loop', '0', out
  ], { windowsHide: true, input: frames });
  if (result.error) throw result.error;
  if (result.status) throw Error(result.stderr.toString());
  const info = await sharp(out, { animated: true }).metadata();
  if (info.pages !== left.length || info.width !== width || info.pageHeight !== height || info.loop !== 0)
    throw Error('Unexpected GIF format');
  console.log(out, info.pages, 'frames,', fs.statSync(out).size, 'bytes');
}

main().catch(err => { console.error(err); process.exitCode = 1; });
