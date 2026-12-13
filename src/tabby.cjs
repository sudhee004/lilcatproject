// Coat and geometry for an orange classic tabby. Drawn on the same animated rig.
const {sin,cos,abs,pow,sqrt,max,min,exp,PI,round}=Math;
const color=n=>[n>>16,(n>>8)&255,n&255];
const coat=color(0xffac47), light=color(0xffce7d), stripe=color(0xb55019), dark=color(0x853613);
const chin=color(0xffedd1), cream=color(0xffdfa4), toe=color(0xffd188);
const iris=color(0xd7883b),ink=color(0x29191a),pink=color(0xee9189),lip=color(0x66311d);
const clamp=x=>min(1,max(0,x));
const smooth=x=>clamp(x)*clamp(x)*(3-2*clamp(x));
const mix=(a,b,w)=>[a[0]+(b[0]-a[0])*w,a[1]+(b[1]-a[1])*w,a[2]+(b[2]-a[2])*w];
const scale=(p,w)=>[p[0]*w,p[1]*w,p[2]*w];
const add=(a,b)=>[a[0]+b[0],a[1]+b[1],a[2]+b[2]];
const unit=a=>scale(a,1/(Math.hypot(...a)||1));
const spot=(x,y)=>exp(-x*x-y*y);
const band=(x,width)=>smooth(1.5-abs(x)/max(.001,width)*1.45);
const ring=x=>smooth((cos(x)-.02)*1.4);
const id=p=>p;
function face(a,b,c){
  const x=abs(a),y=b;
  const base=mix(coat,light,.28+.22*sin(9*x+3*y));
  if(c<0) {
    const mask=ring((a+.05*sin(b*8))*19)*smooth((.73-y)*2);
    return mix(coat,stripe,mask*.74);
  }
  const brow=spot((x-.39)/.29,(y+.25)/.39);
  const mouth=spot(x/.58,(y-.38)/.41);
  const bib=smooth((y-.45+.14*(1-x))*4);
  let p=mix(base,chin,max(.84*brow,.8*mouth,bib*.94));
  const w=x+.011*sin(18*y+9*x)+.006*sin(38*x+22*y);
  const m=max(
    band(w,.085)*smooth((-y-.31)*3),
    band(w-(.117-.21*(y+.44)),.073)*smooth((-y-.25)*4),
    band(w-(.20-.59*(y+.37)),.088)*smooth((-y-.30)*3.8),
    band(w-(.42-.66*(y+.42)),.07)*smooth((-y-.36)*3.9));
  const cheek=max(band(y+.18+.28*(x-.83),.060),band(y-.075+.34*(x-.77),.07),
               band(y-.275+.25*(x-.72),.052),band(y-.43+.23*(x-.72),.04))*smooth((x-.5)*3.1);
  p=mix(p,stripe,clamp(m*.90+cheek*.72));
  const socket=spot((x-.385)/.24,(y+.045)/.28);
  p=mix(p,dark,smooth((socket-.22)*3)*.69);
  return p;
}
function body(x,y,z) {
  const chest=smooth((z-.54-abs(y+.3)*.19+.04*cos(y*15))*4.25);
  const hoops=ring(17*y+2*z+sin(z*7+.7*y))*.76;
  const back=ring(16*x+1.1*sin(5*y));
  return mix(mix(coat,stripe,hoops+smooth(-z*2)*(back*.78-hoops)),cream,chest*.94);
}
function torso(ctx) {
  const {curve,sphere,mesh,project,orientation,stretch,nap,walk,t,breath,play,rise,fly,drop,
    pivot,held,wave,happy,wash,stride,purr,feed}=ctx;
  const curl=18*sin(t)+purr*14*cos(2*t);
  const tailUp=walk||rise||fly||drop||held||happy||stretch>0;
  const tail=tailUp?
     [[0,440-67*stretch,-80],[60,510,-195],[176+curl,447-120*stretch,-155],[148+curl,322+25*sin(t)-95*stretch,-175]]:
     [[28,441,-71],[192+curl*.58,431,-84],[170+curl*.7,520,107],[100+curl,501+4*sin(t),132]];
  curve(tail,u=>28-7*u,(_,u)=>mix(mix(light,stripe,ring(u*PI*11+.47)*.85),stripe,smooth((u-.88)*11)),90,24,true);
  const furBody=(x,y,z)=>scale(body(x,y,z),1-.24*smooth((-y-.37)*2));
  sphere([0,399+nap*18-27*stretch,-15],[95+nap*27,118-nap*17,99+stretch*44],furBody,id,76,-1);
  for (const s of [-1,1]) {
    const cycle=(walk||rise)?s*stride:0;
    const swing=walk?cycle*43:0;
    const bend=walk?max(0,-s*cos(t*2))*30:rise?cycle*31:0;
    sphere([s*73,445+nap*7-50*stretch,-33-21*stretch],[46,67,62],(x,y,z)=>mix(coat,stripe,.58*ring(y*10+z*2+x*s*2)),id,48,-1);
    const back=[s*75,501-bend,-27-swing];
    curve([[s*65,414,-28],[s*75,435,-27],add(back,[0,-17,8]),back],23,(_,u)=>mix(coat,stripe,ring(17*u)*.67),28,18,true);
    sphere(back,[30,22,35],toe,id,28,-1);
    const waving=s===1 && wave;
    const reach=pivot||(fly?.72:drop?.6:0);
    let foot=[s*38,505-(walk?max(0,s*cos(t*2))*28:0),83+swing];
    if(waving)foot=[141+21*stride,321+7*breath,101];
    if(happy||held)foot=[s*126,348+18*stride,99];
    if(pivot)foot=mix(foot,[s*143,221-cycle*53,126],pivot);
    else if(reach)foot=[s*(91+reach*21),363-reach*(118+cycle*40),103+reach*42];
    if(s===1 && play)foot=[84+23*stride,468-abs(24*stride),102];
    if(nap)foot=[s*39,501,123];
    if(stretch)foot=mix(foot,[s*49,502,215],stretch);
    if(wash && s===1)foot=mix(foot,[55+20*cos(3*t),307-62*max(0,sin(3*t)),166],wash);
    const legPaint=(angle,u)=>{
      const bar=ring((u+.029*cos(angle*2*PI)+.01*sin(angle*PI*4))*24+.3);
      return scale(mix(mix(coat,stripe,bar*.72),toe,smooth((u-.8)*5)),.84+u*.16);
    };
    const lift=clamp((449-foot[1])/128);
    curve([[s*45,362,50],[s*(51+lift*35),397-lift*71,65],add(foot,[4*s,-37+lift*51,-9]),foot],
      u=>33-10*u+2*cos(u*PI*2),legPaint,48,24,true);
    const showPads=waving||held||happy||drop;
    sphere(foot,[31,showPads?35:23,32],toe,id,32,-1);
    if(showPads) {
      sphere(add(foot,[0,7,29]),[15,12,5],pink);
      for(const j of [-1,0,1])sphere(add(foot,[17*j,-15+abs(j)*5,25]),[6,7,4],pink);
    } else {
      for(const j of [-1,0,1])sphere(add(foot,[16*j,5,17-3*abs(j)]),[13,17,19],toe,id,24,-1);
      for(const j of [-1,1])curve([[0,-7,30],[0,0,36],[0,12,34],[0,19,26]].map(p=>add(foot,add(p,[8*j,0,0]))),1.05,color(0xbb783b));
    }
  }
  // Shaped leather collar and a small round brass tag under the chin.
  if(nap<.5 && stretch<.44){
    sphere([0,310,2],[86,53,79],(x,y,z)=>mix(coat,cream,max(0,z)),id,50,-1);
    mesh(72,12,(u,v)=>{
      const a=u*2*PI,b=(v-.5)*PI;
      const radius=87+3*cos(b);
      const p=[sin(a)*radius,320+10*cos(a)+sin(b)*13,cos(a)*radius];
      const n=unit([sin(a)*cos(b),sin(b),cos(a)*cos(b)]);
      const leather=mix(color(0xe74649),color(0xa11231),.68*pow(sin(b),6));
      return project(p,n,leather,20);
    });
    const shift=sin(2*t)*(walk?10:1.4);
    const tagX=-3+shift;
    sphere([tagX,344,93],[5,12,5],color(0xb47418),id,22,48);
    sphere([tagX,362,97],[22,22,8],color(0xa96714),id,36,74);
    sphere([tagX,362,100],[20,20,8],color(0xffbc39),id,36,62);
    sphere([tagX,362,105],[16,16,4],color(0xfaa928),id,32,20);
    sphere([tagX-7,353,110],[4,3,1],chin,id,16,50);
  }
}
function head(ctx) {
  const {curve,sphere,mesh,project,orientation,stretch,nap,walk,t,breath,play,rise,fly,drop,
         pivot,held,wave,happy,wash,stride,purr,feed,active,index,phase,spin,turn}=ctx;
  const hc=[-nap*13+wash*9+purr*12*sin(t*2),206+2*breath+nap*160+(feed?106+18*stride:0)+
      (play?38:0)+stretch*144+wash*(54+8*sin(t*3))-purr*9,22+nap*32+(walk?29:0)+stretch*94+(feed?51:0)];
  const glance=active('idle')?-.26+.09*sin(t):walk?.26:wave?-.12:play?.22:0;
  const pitch=(feed?-.64:nap?-.14:held?.17:purr*.17-wash*.19)+(active('idle')?.15:0);
  const rot=orientation(glance+wash*.2,pitch,(wave?-.105:.045)+.032*sin(t)-nap*.19+purr*.16*sin(2*t)+wash*.18);
  const hp=p=>add(hc,rot(p));
  const ball=(p,r,c,n=20,k=6)=>sphere(hp(p),r,c,rot,n,k);
  const line=(pts,r,c,steps=12)=>curve(pts.map(hp),r,c,steps,7);
  const rx=136,ry=115,rz=120;
  const front=(x,y)=>rz*sqrt(max(0,1-(x/rx)**2-(y/ry)**2));
  ball([0,0,0],[rx,ry,rz],face,156,-1);
  const blink=active('idle') && index>=20 && index<=22;
  const closed=happy||nap>.5||blink||feed||purr>.2||wash>.22||stretch>.4;
  for(const s of [-1,1]){
    const twitch=(s===1?smooth(1-abs(phase-.56)*10):0)*15;
    mesh(80,42,(u,v)=>{
      const a=2*PI*u,dx=sin(a),dz=cos(a);
      const taper=pow(max(0,1-v),.67);
      const p=[s*(74+v*(32+twitch))+dx*56*taper,-39-133*v+v*twitch,-3+dz*45*taper+11*v];
      const edge=abs(dx+.09*s)+v*.18;
      const inner=smooth((.76-edge)*12)*smooth((v-.15)*8)*smooth((.91-v)*13)*smooth(dz*10);
      p[2]-=inner*16*taper*(1-abs(dx));
      const n=unit([dx*(1-inner*1.5),-.36,dz]);
      const rim=mix(stripe,light,smooth((.94-edge)*6)*smooth((.99-v)*13)*smooth(dz*3));
      const fuzz=.12*max(0,sin(v*76+dx*6))*abs(dx);
      const skin=mix(color(0xa5533b),color(0xffbf92),.35+.31*v+fuzz+.28*abs(dx));
      return project(hp(p),rot(n),mix(rim,skin,inner),-1);
    });
    const ex=52*s,ey=-9,ez=front(ex,ey);
    if(closed){
      const y=happy||purr>.24?-15:13;
      line([[ex-27,ey,front(ex-27,ey)+3],[ex-15,ey+y,ez+9],[ex+15,ey+y,ez+9],[ex+27,ey,front(ex+27,ey)+3]],3.8,ink);
    }else{
      const tilt=orientation(.31*s,-.04);
      const sphereEye=(offset,r,c,k=0)=>sphere(hp(add([ex,ey,ez-3],tilt(offset))),r,c,p=>rot(tilt(p)),44,k);
      sphereEye([0,0,0],[35,35,14],color(0x3c2015),1);
      sphereEye([0,0,2],[32.7,32.3,15],(x,y,z)=>{
        const shine=.77*smooth((y+.69)*.67)+.12*abs(x)+.07*sin(48*Math.atan2(x,y));
        return mix(color(0x49240f),iris,shine);
      },12);
      sphereEye([-1.7*s,-2.1,7],[27.5,27.4,13],(x,y,z)=>mix(color(0x120d0e),color(0x33242a),.39*smooth(-2*y-.6)+.18*smooth(y*2-.85)),4);
      sphereEye([10,-13,17],[5.7,6.1,2.7],color(0xfffff8),46);
      sphereEye([4,-19,16],[2.2,2.4,2],chin,22);
      sphereEye([-13,11,17],[1.7,1.8,1.5],color(0xffddb3),12);
    }
    // Cream whisker pads, dotted follicles and fine tapered whiskers.
    ball([s*18,42,111],[26,21,15],chin,40,-1);
    for(const j of [0,1,2]){
      const h=37+j*7;
      line([[s*29,h,121],[s*69,h-6+3*j,136],[s*115,h-14+11*j,115],[s*(158-j*5),h-21+j*24,62]],
           u=>1.04-.88*u,color(0xffedc6),18);
      ball([s*(22+4*(j%2)),h+1,126],[1.3,1.05,1.1],color(0xb27649),10);
    }
    line([[0,47,128],[s*6,56,129],[s*15,57,124],[s*22,50,124]],1.62,lip);
  }
  if(happy||wave||held||play||active('hungry')){
    ball([0,58,114],[12,13,6],ink);
    ball([0,64,119],[8,6,3],pink);
  }
  if(wash>.2)ball([5,54+5*cos(t*3),125],[11,13,6],pink);
  if(stretch>.38)ball([0,62,113],[15,20*stretch,6],ink);
  line([[0,34,127],[0,38,128],[0,42,128],[0,48,128]],1.52,lip);
  mesh(36,19,(u,v)=>{
    const a=u*2*PI,n=unit([sin(a),v-.45,cos(a)]);
    const r=(1-v)**.72*min(1,sqrt(v)*3.7);
    return project(hp([12*r*sin(a),23+15*v,124+6*r*cos(a)]),rot(n),mix(color(0xdc7964),color(0x8f443b),v),13);
  });
  ball([-3,26,130],[3,1,1],color(0xffb898),12);
}
// Soft contact shadows in the depth pass. Comb fine strands in the
// projected direction of the fur without painting over nearer surfaces.
function finish(buf,coat,depth,w,h,scale) {
  const step=max(1,round(7*scale)),far=max(1,round(15*scale));
  const neighbors=[1,-1,-w,w,step,-step,-step*w,step*w,far*w,-far*w,far,-far,
    step*(w-1),-step*(w-1),step*(w+1),-step*(w+1)];
  const count=w*h;
  for(let k=w+1;k<count-w-1;k++) {
    const z=depth[k];
    if(z<-1900)continue;
    let occlusion=0;
    for(let j=0;j<16;j++){
      const diff=depth[k+neighbors[j]]-z;
      if(diff>7 && diff<160)occlusion+=min(1,(diff-7)*.056);
    }
    const edge=min(depth[k-1],depth[k+1],depth[k+w],depth[k-w]);
    const brightness=(1-occlusion*.034)*(edge<-1900?.62:edge<z-22?.88:1);
    buf[k*4]*=brightness;buf[k*4+1]*=brightness;buf[k*4+2]*=brightness;
  }
  const sample=Buffer.from(buf);
  for(let k=w+1;k<count-w-1;k++){
    if(depth[k]<-1900 || coat[k*2]>2)continue;
    let hash=Math.imul(k^(k>>>13),0x45d9f3b);
    hash=Math.imul(hash^(hash>>>16),0x45d9f3b);
    hash=(hash^(hash>>>16))>>>0;
    if((hash&7)>3)continue;
    const nx=coat[k*2],ny=coat[k*2+1];
    const r=((hash>>>8)&255)/255;
    const dr=(((hash>>>16)&255)/255-.5);
    const contrast=.876+.26*(hash>>>24)/255;
    const dx=(nx*1.22+dr*.45),dy=ny*.94+.26-dr*.31;
    const n=round((2.1+r*4.8)*scale);
    for(let i=0;i<n;i++){
      const j=k+round(dx*i)+round(dy*i)*w;
      if(j<0||j>=count||depth[j]>depth[k]+5||coat[j*2]>2)break;
      const a=(.75-.51*i/n);
      const to=j*4,from=k*4;
      if(!sample[to+3]){
        for(let c=0;c<3;c++)buf[to+c]=min(255,sample[from+c]*contrast);
        buf[to+3]=max(buf[to+3],round(204*a));
      } else {
        for(let c=0;c<3;c++)buf[to+c]=min(255,buf[to+c]*(1-a)+sample[from+c]*contrast*a);
      }
    }
  }
}
module.exports={head,torso,finish};
