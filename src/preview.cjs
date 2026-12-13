// Run with Node and Sharp, next to the finished kitten3d.dat sprite pack.
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const sharp = require('sharp');
const file = name => path.join(__dirname, name);
const orange = process.argv.includes('--tabby');
const prefix = orange ? 'Mochi-Tabby' : 'Mochi-3D';
const data = fs.readFileSync(file(orange?'tabby.dat':'kitten3d.dat'));
const clips = Object.create(null);
let at = 0;
function int32() {
  const n = data.readUInt32LE(at);
  at += 4;
  return n;
}
// BinaryWriter uses a 7-bit encoded byte count for each UTF-8 string.
while (at < data.length) {
  let n = 0, shift = 0, b;
  do {
    b = data.readUInt8(at++);
    n |= (b & 127) << shift;
    shift += 7;
  } while (b & 128);
  const name = data.toString('utf8', at, at + n);
  at += n;
  clips[name] = Array.from({ length: int32() }, () => {
    const size = int32();
    if (at + size > data.length) throw Error('Incomplete frame in ' + name);
    const frame = data.subarray(at, at + size);
    at += size;
    return frame;
  });
}

// Mux individual opaque frames to avoid holding a tall, uncompressed strip
// in memory. Each frame is an independent full-canvas WebP image.
function chunk(id, contents) {
  const header = Buffer.alloc(8);
  header.write(id);
  header.writeUInt32LE(contents.length, 4);
  return Buffer.concat([header, contents, Buffer.alloc(contents.length & 1)]);
}
function geometry(buf, offset, w, h) {
  buf.writeUIntLE(w - 1, offset, 3);
  buf.writeUIntLE(h - 1, offset + 3, 3);
}

async function main() {
  const { width: w, height: h } = await sharp(clips.idle[0]).metadata();
  const poses = orange?[clips.idle[0],clips.wave[6],clips.groom[16],clips.sleep[10]]:
    [clips.wave[7], clips.groom[16], clips.stretch[16], clips.sleep[10]];
  await sharp({ create: { width: w * 4, height: h + 44, channels: 3, background: '#fff6e7' } })
    .composite(poses.map((input, i) => ({ input, left: i * w, top: 22 })))
    .png().toFile(file(prefix+'.png'));

  const base = 90, rise = 84;
  const width = w + 32, height = h + base + 16;
  const backdrop = Buffer.from(`<svg width="${width}" height="${height}" xmlns="http://www.w3.org/2000/svg">
    <linearGradient id="bg" x2="0" y2="100%"><stop stop-color="#fff8ed"/>
    <stop offset="1" stop-color="#ffdfd8"/></linearGradient>
    <rect width="100%" height="100%" fill="url(#bg)"/></svg>`);
  const background = await sharp(backdrop).removeAlpha().png().toBuffer();
  const ext = Buffer.alloc(10);
  ext[0] = 2; // animation flag
  geometry(ext, 4, width, height);
  const blocks = [Buffer.from('WEBP'), chunk('VP8X', ext), chunk('ANIM', Buffer.alloc(6))];
  async function play(name, ms, { count = clips[name].length, reverse = false, y = () => base } = {}) {
    const clip = clips[name];
    for (let i = 0; i < count; i++) {
      const input = clip[reverse ? clip.length - 1 - i : i % clip.length];
      const top = Math.round(y(i / (count - 1)));
      const frame = await sharp(background).composite([{ input, top, left: 16 }])
        .webp({ lossless: true, effort: 2 }).toBuffer();
      const header = Buffer.alloc(16);
      geometry(header, 6, width, height);
      header.writeUIntLE(ms, 12, 3);
      header[15] = 2; // replace the previous image without blending
      const start = frame.indexOf('VP8L', 12);
      if (start < 0) throw Error('Missing lossless WebP frame');
      blocks.push(chunk('ANMF', Buffer.concat([header, frame.subarray(start)])));
    }
  }
  await play('idle', 60, { count: 10 });
  await play('wave', 52);
  await play('purr', 61);
  await play('groom', 62);
  await play('spin', 52);
  await play('pivot', 48);
  await play('climb', 52, { count: 32, y: t => base - rise * t });
  await play('pivot', 44, { reverse: true, y: () => base - rise });
  await play('fall', 36, { y: t => base - rise * (1 - t * t) });
  await play('curl', 64);
  await play('sleep', 80);
  await play('curl', 60, { reverse: true });
  await play('stretch', 60);
  fs.writeFileSync(file(prefix+'.webp'), chunk('RIFF', Buffer.concat(blocks)));
}
main().catch(err => { console.error(err); process.exitCode = 1; });
