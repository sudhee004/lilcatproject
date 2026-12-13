// Build a multi-resolution Windows icon from the same 3D model.
const fs=require('node:fs');
const path=require('node:path');
const sharp=require('sharp');
if(!process.argv.includes('--tabby'))process.argv.push('--tabby');
const {frame}=require('./render.cjs');
(async ()=>{
  const pose=await frame('spin',0,32,1200);
  const canvas=await sharp(pose).extract({left:347,top:4,width:506,height:506})
    .composite([{input:Buffer.from('<svg width="506" height="506" xmlns="http://www.w3.org/2000/svg"><ellipse cx="253" cy="242" rx="253" ry="254" fill="white"/></svg>'),blend:'dest-in'}])
    .png().toBuffer();
  const sizes=[16,24,32,48,64,128,256];
  const head=Buffer.alloc(6+16*sizes.length);
  head.writeUInt16LE(1,2);
  head.writeUInt16LE(sizes.length,4);
  let offset=head.length;
  const parts=[head];
  for(const [i,size] of sizes.entries()){
    const png=await sharp(canvas).resize(size,size).png().toBuffer(),pos=6+i*16;
    head[pos]=head[pos+1]=size&255;
    head.writeUInt16LE(1,pos+4);
    head.writeUInt16LE(32,pos+6);
    head.writeUInt32LE(png.length,pos+8);
    head.writeUInt32LE(offset,pos+12);
    parts.push(png);offset+=png.length;
  }
  fs.writeFileSync(path.join(__dirname,'Tabby.ico'),Buffer.concat(parts));
})().catch(e=>{console.error(e);process.exitCode=1;});
