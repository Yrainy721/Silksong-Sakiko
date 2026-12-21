'use strict';
// Local artwork for the near arm. X points toward the opponent, Y toward the
// ground. The shoulder is the origin, the centre of the fist is a sword socket.
// Width, folds, finger overlap, pommel clearance and the silhouette are inked
// here, offline. No mirror or IK branch is chosen for the wrist in Unity.
const {canvas,assert}=require('./model.cjs');
const frames=[
 // elbow, fist, edge, reach, roll toward camera, pressure
 [11,16, 34,10, 44,110,.18,0],  // 0 gather
 [18,11, 44, 1, 62,103,.68,0],  // 1 rotate into guard
 [22, 6, 50,-4, 74, 99,1,0],   // 2 set
 [20, 9, 49,-2, 70,100,1,0],   // 3 supported guard
 [17,10, 44,-2, 73, 99,1,.7],  // 4 spring
 [13,12, 40, 0, 75, 96,1,1],   // 5 arrest
 [21,10, 48, 1, 37,111,.35,0], // 6 uncoil
 [ 7,18, 32,14, 26,119,.06,0], // 7 recover
 [21, 8, 49,-1, 68,101,1,0]    // 8 breathe
];
const mapping={
 'Parry Stance':[0,1,2,3,3], 'Parry Stance Ground':[0,1,2,3,3],
 'Parry Ready':[0,1,2,3,3,8,3], 'Parry Clash':[5,4,6],
 'Parry Recover':[3,0,7], 'Parry Recover Ground':[3,0,7]
};
const R=Math.PI/180;
function pen(c){
 const edge='#12101a';
 c.lineCap='round';c.lineJoin='round';
 const path=s=>new canvas.Path2D(s);
 function fill(s,col,stroke=null,w=1.3){
   const a=path(s);c.fillStyle=col;c.fill(a);
   if(stroke){c.lineWidth=w;c.strokeStyle=stroke;c.stroke(a)}
 }
 const line=(s,col,w=1)=>{c.lineWidth=w;c.strokeStyle=col;c.stroke(path(s))};
 const grad=(x,y,xx,yy,...cols)=>{
  const g=c.createLinearGradient(x,y,xx,yy);
  for(let i=0;i<cols.length;i++)g.addColorStop(i/(cols.length-1),cols[i]);
  return g;
 };
 return {edge,fill,line,grad};
}
function sleeve(c,a,b,draw){
 c.save();c.translate(...a);
 const dx=b[0]-a[0],dy=b[1]-a[1];
 c.rotate(Math.atan2(dy,dx));c.scale(Math.hypot(dx,dy)/22,1);
 draw();c.restore();
}
function arm(c,f){
 const [ex,ey,gx,gy,degrees]=f;
 const {edge,fill,line,grad}=pen(c),E=[ex,ey],G=[gx,gy];
 // A short dark velvet sleeve with an overlapping shoulder petal. The
 // exposed strip between it and the gauntlet keeps the elbow readable.
 sleeve(c,[0,0],E,()=>{
  fill('M-4 -5 Q0 -8 7 -6 L22 -5.3 Q27 -5 27.5 0 Q27 6 21 6 L0 6 Q-8 5 -4 -5Z',grad(0,-5,0,6,'#756962','#4e4546','#30292b'),edge,1.55);
  fill('M-4 -7 Q2 -10 8 -8 L14 -6.8 Q11 -1 14.2 6.6 L4 8 Q0 11 -5 7 Q-10 4 -8 -2Z',grad(-7,-6,9,6,'#555263','#2a2931','#17181e'),edge,1.45);
  fill('M-5 -6 Q1 -7 7 -6 L3 -.1 L-1 1.4 L-3 -3Z','#444451');
  fill('M-4 -2 L-.7 -2.4 L.5 -5 L1.2 -2.5 L4 -.8 L1.4 .3 L1 3 L-.8 1Z','#91a4b9');
  line('M-3.7 -2.4 L-.7 -3 L.3 -4.4','#d7d8e7',.83);
  line('M6 -6.6 Q4 0 7 6.6','#14121c',1.45);
  line('M7 -5.6 L6.9 -1.4','#777687',.82);
  line('M12 -5 Q10.3 -.2 12 5.2','#484958',.95);
 });
 sleeve(c,E,G,()=>{
  fill('M-4 -5 Q-.6 -8 4 -6.6 L19 -5.7 L21 5.4 L4 6.7 Q-2 8 -4 4 Q-8 -.3 -4 -5Z',grad(2,-6,1,6,'#503f44','#27212a','#141219'),edge,1.4);
  fill('M.1 -5.9 L15 -5.5 L15 5 L1.4 5.9 Q-.7 2 .1 -5.9Z',grad(0,-6,0,6,'#cfaaa4','#ffebdf','#ffe9de','#d8b1ae'),edge,1.08);
  fill('M-5 -5 Q-1 -8.7 3 -7 L5 -6 Q3 0 5 6.1 L-1 7 Q-6 6 -6 1Z',grad(0,-7,0,6,'#514d5d','#2e2c36','#17171b'),edge,1.2);
  line('M-4.1 -3 Q-1 -6.4 1 -5.6 L3.7 -4','#85869a',1.22);
  line('M-4.6 -.1 L-1 .3 L2 3.7','#121019',1);
  // Turn the seam and the satin highlight with the advancing palm.
  c.save();c.translate(.2,-.46*f[6]);c.rotate(.105*f[6]);
  fill('M8.8 -7.8 L17 -7 Q15 -1 17.3 6.7 L9.5 8.4 Q7.3 4.1 8.8 -7.8Z',grad(10,-7,10,6,'#403c45','#24222d','#17161c'),edge,1.42);
  line('M9.5 -6.2 L11.6 -3.6 M10.1 1.5 L12.6 5.8','#55515c',.86);
  c.translate(0,2.4*f[6]);
  line('M9 -2.9 Q11 -2 15.8 -2.45','#111018',1.21);
  line('M9.4 -3.8 L12 -3.4','#8c8793',.62);
  c.restore();
 });
  // The wrist enters the heel of the near (right) palm from the left.
  // The axis through the grip points toward the index finger and basket.
  // Palm and cuff are behind the actual weapon. The fingers have their
  // own transparent layer. This is NOT a flipped embroidered back.
  c.save();c.translate(gx,gy);c.rotate((degrees-90)*R);
  const roll=f[6],t=1-roll;
  fill('M-10.9 -3.5 Q-10 -7.6 -5.6 -8.2 Q-.2 -10.7 5.1 -8.9 L8 -6.7 L8 5.7 L4.5 8.4 L-2.9 9.1 Q-8.5 8.6 -10 4.7Z',
    grad(-9,-8,4,9,'#786461','#55484a','#3c3236','#201e27'),edge,1.34);
  // Fold of the little-finger pad and two seams in the leather, which
  // roll into sight before the index finger settles over the grip.
  fill('M-9.4 -4 Q-7 -7.7 -1.4 -8.4 L-.7 -6 Q-2 -4.5 -5.1 -3.3 L-9 -1Z','#635356');
  line('M-8.1 -4.8 Q-5.1 -7.2 -2.5 -7.3','#97858a',.83);
  line('M-2.7 -4 Q-5.2 -2 -5.7 .8 M-1.7 -2 L-1.9 2.7','#28232c',.92);
  fill('M-9.6 1.4 L-6.7 -.8 L-4 1.7 L-1 5.7 L-3.8 8 L-7.3 6.7Z','#473b41');
  if(t>0){
   c.save();c.translate(-6.8,0);c.scale(.16+.7*t,.95);
   fill('M-1 -7.3 Q2.4 -8.3 4 -7 L3 3 L-3 5 Q-6 -2 -1 -7.3Z','#453b41');
   line('M-1 -4 L0 -.2 L-2.2 1.2','#897881',.78);
   c.restore();
  }
  c.restore();
}
// The handle lies about 1.1 px to the right of the material grip point.
// Leave a slender reveal along this axis. The index sits nearest the
// basket, the shorter little finger nearest the end cap, on both facings.
function fingers(c,f){
 const {edge,fill,line,grad}=pen(c),roll=f[6],load=f[7];
 c.save();c.rotate((f[4]-90)*R);
 const side=1-roll;
 c.translate(-.35*load-.65*side,0);
 const digits=[
  [ -7.1,  1.24, 7.28,1.74,-.20],  // little
  [ -3.3,  1.85, 9.0, 2.03,-.33],  // ring
  [   .9,   .74, 9.68,2.18,-.48],  // middle
  [  5.3, -1.22, 9.21,2.25,-.72]   // index
 ];
 for(const [y,x,r,h,slope] of digits){
  const l=x+side*(y<1?1.1:.3)-load*.26;
  c.save();c.translate(0,y);c.rotate(.06*side);
  c.beginPath();
  c.moveTo(l+.94,-h+.18);
  c.bezierCurveTo(l+2,-h+.24,r-3,-h+slope,r-1.36,-h+.22);
  c.quadraticCurveTo(r+.44,-h+.65,r+.06,.53);
  c.quadraticCurveTo(r-.1,h-.02,r-1.97,h+.14);
  c.lineTo(l+1.6,h+.24);
  c.bezierCurveTo(l-.81,h-.24,l-1.17,-h+.89,l+.94,-h+.18);
  c.closePath();
  c.fillStyle=grad(0,-h,0,h,'#786262','#5c4c4c','#43373b','#2c2632');
  c.fill();c.strokeStyle=edge;c.lineWidth=1.12;c.stroke();
  // A broken ridge, rather than a light stripe around the whole finger.
  c.beginPath();c.moveTo(l+1.34,-h+1.04);c.lineTo(r-2.66,-h+.75);
  c.strokeStyle='#a49394';c.lineWidth=.78;c.stroke();
  c.beginPath();c.moveTo(r-2.74,-h+.68);c.lineTo(r-2.22,.49);
  c.strokeStyle='#362c32';c.lineWidth=.77;c.stroke();
  c.restore();
 }
 // Opposing thumb: from the palm heel, over the tips of the index
 // and middle fingers. Do not draw a pale bare thumb on a leather glove.
 c.translate(.6*side,.55*side);
 fill('M-9.1 2.4 Q-8.6 .3 -6 .2 Q-4 -.1 -2.9 1.9 L-1.6 3.5 L1.5 1.2 Q4.4 -.4 5.25 1.98 Q5.9 3.4 4.45 4.77 L-.4 8.79 Q-3 10.44 -6.48 8.03 Q-9.49 6.22 -9.1 2.4Z',
   grad(-7,1,-1,9,'#705d5c','#5b4b4a','#44373b','#2b2731'),edge,1.27);
 fill('M-5.5 2 L-2.2 4.42 L1.3 1.9 Q3.95 .32 4.22 2.17 L1.23 4.94 L-2.7 6.45Z','#6a5758');
 line('M-7.6 2.1 Q-6.2 .6 -4.8 1.8 M-.6 3.9 L2.05 1.96 Q3.4 1.04 4 2.04','#ac9390',.86);
 line('M-2.1 4.13 L-.51 6.03','#31252c',.94);
 c.restore();
}

// Through the camera axis, the basket is seen end-on. The original
// side drawing is almost edge-on here. Ink the return of its gold ribs
// and the bevel at the blade socket, without painting another hand.
function cup(){
 const img=canvas.createCanvas(120,120),c=img.getContext('2d');
 c.translate(60,60);c.scale(3.75,3.75);
 const {edge,line,fill,grad}=pen(c);
 for(let j=0;j<6;j++){
  c.save();c.rotate(j*Math.PI/3);
  const n=j%2===0?1:.84;c.scale(n,n);
  const rib='M-1.5 -1.1 Q-6.25 -8 -1.3 -10.35 Q.1 -11.8 0 -13.85 Q2.65 -10.8 3.2 -8.2 Q4.15 -4.55 1 -2';
  line(rib,edge,3.04);
  line(rib,grad(-4,0,4,0,'#eddeae','#a28243','#e6cf89','#8a6e3b'),1.54);
  line('M-2.6 -6.7 Q-2.7 -9.3 -.2 -10.45','#fff5cd',.77);
  c.restore();
 }
 fill('M-5.9 -.2 L-3 -4.3 L.1 -5.3 L3.7 -3.3 L5.3 .3 L3 4 L-.5 5.3 L-4.8 3Z',
   grad(-3,-5,2,6,'#ffeeb6','#a18445','#d7bb79','#60482e'),edge,1.15);
 fill('M-3.7 0 L0 -3.3 L3.7 0 L0 3.6Z','#b6c7ce',edge,1.06);
 fill('M-2.7 -.1 L0 -2.6 L2.65 -.1 L.1 .65Z','#fffef1');
 return img.getContext('2d').getImageData(0,0,120,120).data;
}

// Keep the atlas dimensions, wing strip and existing UVs. Only overwrite
// unused space in the *output*, outside all loaded slots and prop samples.
function vacant(shapes,w,h){
 const busy=[[1367,11,1376,21]];
 for(const s of shapes.values())if(s.idx.length){
  const u=s.bits.map(a=>1664*a.u),v=s.bits.map(a=>1664*(1-a.v));
  busy.push([Math.min(...u),Math.min(...v),Math.max(...u),Math.max(...v)]);
 }
 const out=[];
 // Fit the largest rectangles first. Allocate all of the finger overlays
 // independently, each with a transparent gutter for bilinear sampling.
 for(const [u,v,n] of [[w,h,frames.length],[98,98,frames.length],[120,120,1]]){
  const rects=[];
  finder:for(let y=1664-v-3;y>=2;y-=2)for(let x=3;x+u<1662;x+=2){
   if(busy.some(([l,t,r,b])=>x+u+4>l&&x-4<r&&y+v+4>t&&y-4<b))continue;
   busy.push([x,y,x+u,y+v]);rects.push([x,y]);
   if(rects.length===n)break finder;
  }
  if(rects.length!==n)return null;
  out.push(rects);
 }
 return out;
}
// Preserve RGB in the supplied semi-transparent texels. Undo the PNG row
// filters and reapply the original kinds after stamping the nine drawings.
function predict(mode,a,b,c){
 if(!mode)return 0;
 if(mode===1)return a;if(mode===2)return b;if(mode===3)return (a+b)>>1;
 const p=a+b-c,u=Math.abs(p-a),v=Math.abs(p-b),w=Math.abs(p-c);
 return u<=v&&u<=w?a:v<=w?b:c;
}
function filter(b,write){
 const row=1664*4+1;
 for(let j=0;j<1664;j++){
  const y=write?1663-j:j,head=y*row,mode=b[head];assert(mode<=4);
  if(!mode)continue;
  for(let n=1;n<row;n++){
   const x=write?row-n:n,i=head+x;
   const a=x>4?b[i-4]:0,up=y?b[i-row]:0,c=x>4&&y?b[i-row-4]:0;
   b[i]+=(write?-1:1)*predict(mode,a,up,c);
  }
 }
}
function prepare(shapes,words,tip,guard){
 const width=78,height=48,ox=-12,oy=-19;
 let loc,scale;
 for(scale of [3.5,3.25,3,2.75,2.5]){
  loc=vacant(shapes,Math.ceil(width*scale),Math.ceil(height*scale));if(loc)break;
 }
 assert(loc,'No unused atlas space for the guard');
 const w=Math.ceil(width*scale),h=Math.ceil(height*scale);
 const surfaces=[];
 const tiles=frames.map((v,i)=>{
  const [ex,ey,gx,gy,deg,len]=v;
  const img=canvas.createCanvas(w,h),c=img.getContext('2d');
  c.scale(scale,scale);c.translate(-ox,-oy);arm(c,v);
  const pixels=c.getImageData(0,0,w,h).data;
  for(let j=0;j<h;j++)for(let k=0;k<w;k++){
   if(pixels[(j*w+k)*4+3]>0)assert(j>=2&&k>=2&&k<w-2&&j<h-2,'guard crop '+i+' '+k+' '+j);
  }
  // Project the original white sword as a rigid hilt plus fixed blade.
  // These are the atlas artist's local coordinates in C_Weapon_A.
  const ang=deg*R,cs=Math.cos(ang),sn=Math.sin(ang);
  const a=.512*cs,b=.512*sn,d=-a,e=b;
  const tx=gx-7.51735*a+1.91579*e,ty=gy-7.51735*b+1.91579*d;
  const point=([x,y])=>[a*x+e*y+tx,b*x+d*y+ty];
  const [fx,fy]=point(tip),[hx,hy]=point(guard);
  const tipX=gx+len*cs,tipY=gy+len*sn;
  const bend=Math.atan2(gy-ey,gx-ex);
  const wx=gx-7*Math.cos(bend),wy=gy-7*Math.sin(bend);
  const [x,y]=loc[0][i],[ax,ay]=loc[1][i];
  const top=canvas.createCanvas(98,98),ink=top.getContext('2d');
  ink.translate(49,49);ink.scale(3.5,3.5);fingers(ink,v);
  const close=ink.getImageData(0,0,98,98).data;
  for(let j=0;j<98;j++)for(let k=0;k<98;k++){
   if(close[(j*98+k)*4+3])assert(j>=2&&k>=2&&j<96&&k<96,'cropped gloved finger '+i);
  }
  surfaces.push({pixels,x,y,w,h},{pixels:close,x:ax,y:ay,w:98,h:98});
  const row=[ox,oy,width,height,x/1664,1-y/1664,(x+width*scale)/1664,1-(y+height*scale)/1664,
   ex,ey,wx,wy,gx,gy,deg,Math.atan2(ey,ex)/R,bend/R,
   hx,hy,tipX,tipY,tipX-fx,tipY-fy,a,b,e,d,tx,ty];
  row.push(ax/1664,1-ay/1664,(ax+98)/1664,1-(ay+98)/1664);
  assert.equal(row.length,33);
  return {row};
 });
 const [cx,cy]=loc[2][0];
 surfaces.push({pixels:cup(),x:cx,y:cy,w:120,h:120});
 for(const [n,v] of Object.entries(mapping)){
  const q=words.find(o=>o.name===n&&o.move==='Guard');assert(q&&q.frames.length===v.length,n);
 }
 return {
  info:{count:tiles.length,layers:2,cup:true,scale,mapping},
  stamp(body){
   filter(body,false);
   for(const tile of surfaces)for(let j=0;j<tile.h;j++){
    const offset=(tile.y+j)*(1664*4+1)+1+tile.x*4;
    body.set(tile.pixels.subarray(j*tile.w*4,(j+1)*tile.w*4),offset);
   }
   filter(body,true);
  },
  write({byte,f,str}){
   byte(tiles.length);for(const t of tiles)t.row.forEach(f);
   byte(Object.keys(mapping).length);
   for(const [name,list] of Object.entries(mapping)){str(name);byte(list.length);list.forEach(byte)}
   f(cx/1664);f(1-cy/1664);
  }
 };
}
module.exports={prepare};
