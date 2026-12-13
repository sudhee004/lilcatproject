// Offline 3D character renderer. All parts rotate in the same depth-buffered scene.
const sharp = require('sharp');
const fs = require('fs');
const path = require('path');
const tabby=process.argv.includes('--tabby');
const model=tabby?require('./tabby.cjs'):null;
const {sin,cos,PI,sqrt,min,max,abs,pow,round,floor,ceil} = Math;
const tau=2*PI;
const clamp = x=>min(1,max(0,x));
const on = x=>clamp(x)*clamp(x)*(3-2*clamp(x));
const color = n=>[n>>16,(n>>8)&255,n&255];
const ink=color(0x211b2b), black=color(0x383645), white=color(0xfffcf4), cream=color(0xffeee4);
const pink=color(0xff8f99),red=color(0xf53451),gold=color(0xffbb37),lit=color(0xffffff);
const add=(a,b)=>[a[0]+b[0],a[1]+b[1],a[2]+b[2]];
const mul=(a,b)=>[a[0]*b,a[1]*b,a[2]*b];
const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const unit=a=>mul(a,1/(Math.hypot(...a)||1));
const mix=(a,b,t)=>add(mul(a,1-t),mul(b,t));
const identity = p=>p;
function orientation(yaw=0,pitch=0,roll=0){
  const a=cos(yaw),b=sin(yaw),c=cos(pitch),d=sin(pitch),e=cos(roll),f=sin(roll);
  return ([x,y,z])=>{
    const u=e*x-f*y,v=e*y+f*x,w=c*z+d*v;
    return [a*u+b*w,c*v-d*z,-b*u+a*w];
  };
}
function frame(action,index,count,width=640) {
  const height=width*3/4;
  const phase=index/count;
  const t=phase*tau;
  const buffer=Buffer.alloc(width*height*4);
  const depth=new Float32Array(width*height).fill(-2000);
  const coat=tabby?new Float32Array(width*height*2):null;
  const active=name=>name===action;
  const walk=active('walk'), rise=active('climb'), fly=active('jump'), drop=active('fall');
  const nap=active('sleep')?1:active('curl')?on(index/(count-1)):0;
  const feed=active('eat'), bowl=active('hungry')||feed, happy=active('heart'), play=active('play');
  const wave=active('wave'), held=active('held');
  const wash=active('groom')?sin(phase*PI)**.6:0;
  const stretch=active('stretch')?sin(phase*PI)**1.6:0;
  const purr=active('purr')?sin(phase*PI)**.4:0;
  const spin=active('spin'), turn=active('turn');
  const pivot=active('pivot')?on(index/(count-1)):rise?1:0;
  const yAngle= spin?-tau*on(index/(count-1)):turn?-1.24*on(index/(count-1)):walk?-1.24:pivot?-2.64*pivot:fly?-.95:drop?-.55:nap*.48-.88*stretch;
  const breath=sin(t*2);
  const stride=sin(t*2);
  const motion=active('idle')?.075*sin(t):0;
  const yOffset=happy?-(tabby?21:38)*abs(sin(t)):walk?-8*abs(stride):rise?-5*abs(stride):nap*16;
  const orientationBody=orientation(yAngle);
  const view=orientation(0,-.085,0);
  const camera=p=>add(view(orientationBody(p)),[400,yOffset-4,0]);
  const direction=n=>view(orientationBody(n));
  const size=width/800;
  function project(v,n,c,spec){
    const p=camera(v);
    const [nx,ny,nz]=direction(n);
    if(tabby){
      const fur=spec<0;
      const diffuse=clamp(-.34*nx-.58*ny+.74*nz);
      const light=.69+.32*diffuse+.08*max(0,ny);
      const sheen=fur?0:spec*pow(clamp(.27*nx-.43*ny+.86*nz),23);
      const rim=pow(1-abs(nz),2.5)*(17+max(0,nx)*24);
      return [p[0]*size,p[1]*size,p[2],min(255,c[0]*light+rim+sheen+5),
        min(255,c[1]*light+rim*.72+sheen+1),min(255,c[2]*light+rim*.28+sheen+1),
        fur,nx,ny];
    }
    const light=clamp(-.39*nx-.68*ny+.61*nz);
    const edge=clamp(1-abs(nz));
    const smooth=.70+.35*light+.046*max(0,ny);
    const specular=spec*pow(clamp(-.215*nx-.38*ny+.899*nz),24);
    const rim=(16+max(0,nx)*26)*edge*edge;
    const ambient=clamp(.55+ny*.7);
    return [p[0]*size,p[1]*size,p[2],
      min(255,c[0]*smooth+rim+specular+ambient*6),
      min(255,c[1]*smooth+rim*.82+specular+4),
      min(255,c[2]*smooth+rim*1.16+specular+ambient*15)];
  }
  function triangle(a,b,c){
    const ax=a[0],ay=a[1], bx=b[0],by=b[1],cx=c[0],cy=c[1];
    const det=(by-cy)*(ax-cx)+(cx-bx)*(ay-cy);
    if(abs(det)<.00001) return;
    const x0=max(0,ceil(min(ax,bx,cx))),x1=min(width-1,floor(max(ax,bx,cx)));
    const y0=max(0,ceil(min(ay,by,cy))),y1=min(height-1,floor(max(ay,by,cy)));
    for(let y=y0;y<=y1;y++){
      for(let x=x0;x<=x1;x++){
        const u=((by-cy)*(x-cx)+(cx-bx)*(y-cy))/det;
        const v=((cy-ay)*(x-cx)+(ax-cx)*(y-cy))/det;
        const w=1-u-v;
        if(u<-.0001||v<-.0001||w<-.0001)continue;
        const z=a[2]*u+b[2]*v+c[2]*w;
        const pixel=y*width+x;
        if(depth[pixel]>=z)continue;
        depth[pixel]=z;
        if(tabby){
          coat[pixel*2]=a[6]?a[7]*u+b[7]*v+c[7]*w:3;
          coat[pixel*2+1]=a[6]?a[8]*u+b[8]*v+c[8]*w:0;
        }
        for(let channel=0;channel<3;channel++){
          buffer[4*pixel+channel]=round(a[channel+3]*u+b[channel+3]*v+c[channel+3]*w);
        }
        buffer[4*pixel+3]=255;
      }
    }
  }
  function mesh(cols,rows,point) {
    let last;
    for(let j=0;j<=rows;j++){
      const row=[];
      for(let i=0;i<=cols;i++){
        row.push(point(i/cols,j/rows));
        if(i&&j){
          triangle(last[i-1],last[i],row[i]);
          triangle(last[i-1],row[i],row[i-1]);
        }
      }
      last=row;
    }
  }
  function sphere(origin,rad,paint,rotate=identity,steps=20,shine=6) {
    const [rx,ry,rz]=rad;
    mesh(steps,Math.ceil(steps*.6),(u,v)=>{
      const phi=(v-.5)*PI;
      const x=sin(u*tau)*cos(phi), y=sin(phi), z=cos(u*tau)*cos(phi);
      const p=rotate([rx*x,ry*y,rz*z]);
      const n=rotate(unit([x/rx,y/ry,z/rz]));
      return project(add(origin,p),n,typeof paint==='function'?paint(x,y,z):paint,shine);
    });
  }
  function curve(points,radius,paint,segs=16,sides=9,furry=false){
    const line=u=>{
      const q=1-u;
      return add(add(mul(points[0],q*q*q),mul(points[1],3*q*q*u)),add(mul(points[2],3*u*u*q),mul(points[3],u*u*u)));
    };
    const rad=u=>typeof radius==='function'?radius(u):radius;
    let normal=[0,0,1];
    let center,axis;
    mesh(sides,segs,(u,v)=>{
      if(u===0){
        center=line(v);
        const tangent=unit(add(line(v+.001),mul(line(v-.001),-1)));
        if(v===0 && abs(tangent[2])>.91) normal=[1,0,0];
        axis=unit(cross(tangent,normal));
        normal=cross(axis,tangent);
      }
      const n=add(mul(axis,sin(tau*u)),mul(normal,cos(tau*u)));
      return project(add(center,mul(n,rad(v))),n,typeof paint==='function'?paint(u,v):paint,furry?-1:4);
    });
    for(const s of [0,1]) {
      const r=rad(s);
      sphere(line(s),[r,r,r],typeof paint==='function'?paint(0,s):paint,identity,sides,furry?-1:4);
    }
  }

  if(tabby) {
    const ctx={curve,sphere,mesh,project,orientation,stretch,nap,walk,t,breath,play,rise,fly,drop,
      pivot,held,wave,happy,wash,stride,purr,feed,active,index,phase,spin,turn};
    model.torso(ctx);
    model.head(ctx);
  } else {
  // Rounded haunches, jointed legs and a curled, black tail.
  const curl=27*sin(t)+purr*29*cos(t*2);
  const tailX=nap?165:walk?95:195+48*pivot;
  curve([[38,459-52*stretch,-52],[190,556-170*stretch,-120],[tailX+curl,430-185*stretch,-146],[tailX,nap?460:353+curl+127*pivot-130*stretch,-137-50*stretch]],
    u=>25-3*u,black,30,20);
  sphere([0,418+nap*23-35*stretch,0],[104+nap*30,106-nap*27,92+stretch*45],
    (a,b,c)=>mix(black,white,on((c-.17-.23*sin(4*b)+.2*a)*14)),identity,80);
  for(const s of [-1,1]) {
    const cycle=(walk||rise)?s*stride:0;
    const swing=walk ? cycle*37:0;
    const bend=walk?max(0,-s*cos(t*2))*26:rise?cycle*31:0;
    sphere([s*73,465+nap*10-53*stretch,-26-30*stretch],[48,49,53],s>0?black:white,identity,28);
    const back=[s*69,502-bend,-39-swing];
    curve([[s*66,442,-18],[s*70,451,-16],add(back,[0,-17,7]),back],24,white);
    sphere(back,[34,24,40],cream,identity,24);
    const waving=s===1 && wave;
    const reach=pivot|| (fly?.72:drop?.6:0);
    let foot=[s*45,501-(walk?max(0,s*cos(t*2))*25:0),67+swing];
    if(waving) foot=[146+24*stride,382+6*breath,121];
    if(happy||held) foot=[s*122,375+18*stride,105];
    if(pivot) foot=mix(foot,[s*161,236-cycle*66,142],pivot);
    else if(reach) foot=[s*(94+reach*20),385-reach*(119+cycle*49),114+reach*43];
    if(s===1 && play)foot=[84+21*stride,465-abs(20*stride),102];
    if(nap)foot=[s*43,504,118];
    if(stretch)foot=[s*56,502,67+174*stretch];
    if(wash && s==1)foot=mix(foot,[61+22*cos(3*t),340-54*max(0,sin(3*t)),184],wash);
    curve([[s*49,391,39],[s*64,405,53],add(foot,[0,-6,-10]),foot],27,white);
    const showPaws=waving||held||happy||drop;
    sphere(foot,[35,showPaws?38:25,33],white,identity,28);
    if(showPaws){
      sphere(add(foot,[0,8,31]),[16,12,5],pink);
      for(const j of [-1,0,1]) sphere(add(foot,[17*j,-16+abs(j)*6,27]),[6,8,5],pink);
    } else {
      for(const j of [-1,1]) curve([[-1,3,33],[-1,9,32],[-1,16,29],[0,19,24]].map(p=>add(foot,add(p,[j*9,0,0]))),1.35,color(0xcabfc3),7,6);
    }
  }
  sphere([0,364,0],[100,29,97],red,identity,42,14);
  sphere([0,400,95],[23,23,23],gold,identity,30,68);
  sphere([0,407,117],[5,5,3],ink);
  curve([[-20,397,107],[-8,394,123],[8,394,123],[20,397,107]],2.6,color(0x8e5625));

  const headCenter=[-nap*19+wash*16+14*purr*sin(t*2),244+2.8*breath+nap*109+(feed?58+17*stride:0)+(play?18:0)+stretch*95+wash*(24+12*sin(t*3))-8*purr,31+nap*18+(walk?27:0)+stretch*98];
  const headRotate=orientation(motion+(walk?.28:0)+(play?.2:0)+wash*.14,feed?-.38:nap?-.12:held?.14:purr*.13-wash*.18,
       (wave?-.08:0)+.035*sin(t)+nap*(-.16)+happy*.07*breath+wash*.19+purr*.16*sin(t*2));
  const hp=p=>add(headCenter,headRotate(p));
  const headSphere=(c,r,paint,n=22,shine=5)=>sphere(hp(c),r,paint,headRotate,n,shine);
  const headCurve=(p,r,c)=>curve(p.map(hp),r,c);
  const hx=171,hy=132,hz=139;
  const front=(x,y)=>hz*sqrt(max(0,1-(x/hx)**2-(y/hy)**2));
  function facePaint(a,b,c){
    if(c<0) return b>.84?cream:black;
    const streak=.078+max(0,b+.28)*.19+.78*pow(max(0,b+.014),2.25);
    const v=b-.43+.1*a*a;
    const pale=on(max((streak-abs(a))*39,v*34));
    const cheek=clamp(1-((abs(a)-.655)**2/.044+(b-.366)**2/.02));
    return mix(mix(black,white,pale),pink,.84*cheek*cheek);
  }
  headSphere([0,0,0],[hx,hy,hz],facePaint,154,5);
  for(const s of [-1,1]){
    // Tapered pinnae with recessed inner ear and rounded rims.
    const twitch=(s===1?on(1-abs(phase-.58)*10):0)*13;
    mesh(54,32,(u,v)=>{
      const angle=u*tau;
      const taper=pow(max(0,1-v),.71);
      const dx=sin(angle),dz=cos(angle);
      const p=[s*(104+26*v+v*twitch)+dx*62*taper,-51-136*v+v*twitch,2+dz*52*taper+17*v];
      const inner=dz>.59 && v<.845 && v>.072 && abs(dx)<.7-.24*v;
      if(inner) p[2]-=10*taper*(1-abs(dx));
      const n=unit([dx,-.32,dz]);
      return project(hp(p),headRotate(n),inner?mix(color(0xffb9aa),color(0xe67781),v):black,3);
    });
    const ex=69*s,ey=8,ez=front(ex,ey);
    const blink=active('idle') && index>=20 && index<=22;
    if(happy||nap>.5||blink||feed||purr>.2||wash>.22||stretch>.4){
      const curveY=happy||purr>.2?-19:16;
      headCurve([[ex-29,ey,front(ex-29,ey)+4],[ex-13,ey+curveY,ez+10],[ex+13,ey+curveY,ez+10],[ex+29,ey,front(ex+29,ey)+4]],5.3,ink);
    }else{
      const eyeTurn=orientation(.34*s);
      const turnEye=p=>headRotate(eyeTurn(p));
      const centre=[ex,ey,ez-3];
      const eyePart=(offset,r,paint,shine=0)=>sphere(hp(add(centre,eyeTurn(offset))),r,paint,turnEye,34,shine);
      eyePart([0,0,0],[41,49,18],ink);
      eyePart([0,2,3],[38,45,18],(x,y,z)=>mix(color(0x241929),color(0xffbd51),on((y-.08)*1.15)),13);
      eyePart([0,-4,10],[30,37,14],color(0x161222),9);
      eyePart([-12,-22,22],[11,12,4],lit,44);
      eyePart([13,-10,24],[5,5,3],lit,36);
      eyePart([15,21,18],[4,4,3],lit,12);
    }
    headCurve([[ex-12,-50,front(ex-12,-50)+1],[ex-4,-56,front(ex,-55)+6],[ex+2,-55,front(ex,-55)+6],[ex+11,-54,front(ex+11,-54)+1]],2.7,color(0x756d81));
    for(const line of [0,1]){
      const yy=39+line*13;
      headCurve([[s*125,yy,front(125,yy)+2],[s*145,yy-4,86],[s*163,yy-6+line*8,79],[s*187,yy-7+line*15,73]],2.15,ink);
    }
    headSphere([s*19,54,123],[24,17,11],white);
    headCurve([[0,53,137],[9*s,68,140],[23*s,68,132],[29*s,54,133]],2.7,ink);
  }
  if(happy||wave||held||play||active('hungry')){
    headSphere([0,72,122],[16,17,6],ink);
    headSphere([0,79,128],[10,7,3],pink);
  }
  if(wash>.2) headSphere([6,70+6*cos(t*3),134],[12,13,7],pink);
  if(stretch>.38) headSphere([0,79,128],[16,23*stretch,6],ink);
  headSphere([0,44,137],[12,8,7],color(0xf17789),24,33);
  headSphere([-3,41,144],[4,2,1],cream,12);
  }
  if(play) sphere([129+30*stride,476-15*abs(stride),126],[40,40,40],
    (a,b,c)=>sin((a+b)*18)>.55?color(0xff9286):red,identity,60);
  if(bowl){
    const px=feed?0:137;
    sphere([px,495,134],[79,30,61],color(0x58c5ce),identity,40);
    sphere([px,478,134],[78,14,61],color(0x9aebdb),identity,40);
    for(let k=-2;k<=2;k++) sphere([px+k*22,467+abs(k)*3,147],[17,14,17],color(0xb66439));
  }
  if(tabby)model.finish(buffer,coat,depth,width,height,size);
  else for(let j=1;j<height-1;j++)for(let i=1;i<width-1;i++){
    const k=j*width+i;
    const z=depth[k];
    if(z< -1900)continue;
    const difference=z-min(depth[k-1],depth[k+1],depth[k-width],depth[k+width]);
    const shade=difference>900?.55:difference>34?.8:1;
    if(shade<1)for(let ch=0;ch<3;ch++)buffer[k*4+ch]*=shade;
  }
  let image=sharp(buffer,{raw:{width,height,channels:4}});
  if(nap>.7||happy) {
    const icons=happy?
      '<path d="M0 24C-50 -5 -20 -38 0 -16C19 -38 50 -5 0 24" fill="#f64766" stroke="#91223e" stroke-width="4"/>':
      '<path d="M-17 -18H17L-17 18H17" stroke="#6c6192" stroke-width="8" fill="none" stroke-linejoin="round" stroke-linecap="round"/>';
    const base=happy?131:270;
    image=image.composite([{input:Buffer.from('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 800 600" width="'+width+'" height="'+height+'"><g transform="translate(597 '+(base+breath*9)+')">'+icons+'</g><g transform="translate('+(happy?175:638)+' '+(base-64+breath*8)+') scale(.7)">'+icons+'</g></svg>')}]);
  }
  return image.png().toBuffer();
}

const clips={idle:32,wave:24,heart:24,held:14,walk:16,turn:9,spin:32,pivot:7,jump:12,fall:12,climb:16,play:24,hungry:24,eat:32,curl:9,sleep:32,groom:42,purr:32,stretch:32};
module.exports={frame,clips};
if(require.main===module) (async()=>{
  const dir=__dirname;
  if(process.argv.includes('--samples')){
    const names=['idle','wave','walk','climb','spin','sleep','play','held','heart','groom','purr','stretch'];
    const items=[];
    for(const [i,name] of names.entries()){
      const drawing=await frame(name,name==='spin'||i>8?16:3,clips[name],480);
      items.push({input:await sharp(drawing).resize(320,240).png().toBuffer(),left:i%3*320,top:floor(i/3)*240});
    }
    await sharp({create:{width:960,height:960,channels:3,background:'#ffeede'}}).composite(items).png().toFile(path.join(dir,'sample.png'));
    return;
  }
  const chunks=[];
  function integer(n){const bin=Buffer.alloc(4);bin.writeInt32LE(n);chunks.push(bin);}
  for(const [name,count] of Object.entries(clips)){
    chunks.push(Buffer.from([name.length]),Buffer.from(name));
    integer(count);
    for(let i=0;i<count;i++){
      const raw=await frame(name,i,count);
      const png=await sharp(raw).resize(368,276).png({compressionLevel:2}).toBuffer();
      integer(png.length);chunks.push(png);
    }
    console.log('Rendered',name);
  }
  const yarn=fs.readFileSync(path.join(dir,'yarn.png'));
  chunks.push(Buffer.from([4]),Buffer.from('ball'));
  integer(1);integer(yarn.length);chunks.push(yarn);
  fs.writeFileSync(path.join(dir,tabby?'tabby.dat':'kitten3d.dat'),Buffer.concat(chunks));
})().catch(e=>{console.error(e);process.exitCode=1});
