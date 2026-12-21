'use strict';
// One articulated stage-wing, the loose ribbon tied to its root, and two
// soft note shapes. Co-ordinates are in character pixels, positive Y down.
const {canvas,assert}=require('./model.cjs');
const zlib=require('node:zlib');
const W=1664,H=384;
function engrave(stave=true){
 const sheet=canvas.createCanvas(W,H),c=sheet.getContext('2d');
 c.lineCap='round';c.lineJoin='round';
 const path=d=>new canvas.Path2D(d);
 const fill=(d,col)=>{c.fillStyle=col;c.fill(typeof d==='string'?path(d):d)};
 const line=(d,col,w)=>{c.strokeStyle=col;c.lineWidth=w;c.stroke(typeof d==='string'?path(d):d)};
 const grad=(x,y,u,v,stops)=>{
  const g=c.createLinearGradient(x,y,u,v);
  for(const [t,col] of stops)g.addColorStop(t,col);
  return g;
 };
 const ink='#100f1c',jet='#171526',shadow='#19192c',thread='#7985ad';
 // Slot one spans local (-4,-94) to (184,46). Reserve the right-hand
 // strip for the back rig and keep the old body atlas exactly as it was.
 c.save();c.translate(12+4*3,6+94*2.625);c.scale(3,2.625);
 const edge='M178 -11 C160 -32 140 -25 135 11 C121 -10 98 -6 88 30 C73 6 53 11 42 35';
 const silk=path(edge+' Q23 13 1 8 L1 0 C26 -8 42 -19 53 -40 C62 -57 69 -68 86 -70 C123 -76 164 -56 178 -11Z');
 const fabric=grad(96,-68,109,31,[[0,'#161426e0'],[.19,'#24223cc5'],[.55,'#37436a99'],[.77,'#43527b8a'],[1,'#191c34cf']]);
 fill(silk,fabric);
 c.save();c.clip(silk);
 // Graded folds gather at the knuckle and open toward the hanging lace.
 // Keeping the middle panes translucent makes terrain readable behind them.
 const fold=grad(55,-51,83,22,[[0,'#09091889'],[.7,'#11112862'],[1,'#23234128']]);
 const sheen=grad(72,-57,96,21,[[0,'#c2bdf708'],[.57,'#87a6e444'],[1,'#8296e011']]);
 for(const d of [
  'M3 4 Q49 -6 84 -64 C69 -23 36 2 42 36Z',
  'M87 -65 C78 -27 51 8 62 19 Q43 17 41 39 Q49 -9 87 -65Z',
  'M88 -67 C88 -27 71 5 89 29 L96 31 Q93 21 98 8 Q85 -11 88 -67Z',
  'M89 -66 C108 -34 130 -11 135 15 L142 7 Q134 -16 89 -66Z',
  'M91 -66 C129 -47 161 -28 176 -12 L163 -38 Q122 -58 91 -66Z'
 ])fill(d,fold);
 for(const d of [
  'M29 -3 Q57 -16 81 -57 Q61 -15 29 -3Z',
  'M50 11 Q69 -11 85 -56 C76 -19 63 2 50 11Z',
  'M83 -40 C83 -17 74 -6 79 16 Q61 6 83 -40Z',
  'M91 -56 Q102 -18 114 0 Q94 -10 91 -56Z',
  'M96 -57 C124 -33 124 -19 129 -9 Q114 -24 96 -57Z',
  'M108 -56 Q145 -37 158 -26 Q147 -24 108 -56Z'
 ])fill(d,sheen);
 // Five fine, low-contrast threads woven into the shadow side of the
 // curtain. The glyph positions in Stage follow this exact cubic.
 const staff=grad(53,-20,151,-39,[[0,'#a1b7da00'],[.22,'#96abd02c'],[.64,'#abc2e234'],[.88,'#a6bbd91e'],[1,'#a1b7da00']]);
 if(stave)for(let j=-2;j<=2;j++){
  c.save();c.translate(0,j*2.23);line('M51 -17 C79 -44 117 -15 151 -39',staff,.53);c.restore();
 }
 // Three separate lace hems. Each short loop follows the local tangent
 // of its own Bezier scallop and stays inside the sheet's silhouette.
 const arcs=[
  [[178,-11],[160,-32],[140,-25],[135,11]],
  [[135,11],[121,-10],[98,-6],[88,30]],
  [[88,30],[73,6],[53,11],[42,35]]
 ];
 function curve(a,t){
  const q=1-t;
  return [0,1].map(j=>q*q*q*a[0][j]+3*q*q*t*a[1][j]+3*q*t*t*a[2][j]+t*t*t*a[3][j]);
 }
 line(edge,'#121220ed',14);
 line(edge,'#495279da',9.3);
 line(edge,'#181629',7.6);
 for(const a of arcs){
  for(let i=1;i<=7;i++){
   const t=i/8,[x,y]=curve(a,t),[u,v]=curve(a,t+.006);
   c.save();c.translate(x,y);c.rotate(Math.atan2(v-y,u-x));
   line('M-3.35 3.3 Q0 9.2 3.35 3.3','#131325ef',1.25);
   fill('M0 5.3 Q-2.35 7.1 0 8.9 Q2.35 7.1 0 5.3','#252439d9');
   if(i%2===0)fill('M0 1.4 L.9 2.55 L0 3.7 L-.9 2.55Z','#8794bfad');
   c.restore();
  }
 }
 // Deep tucks under three raised, tapering fingers.
 const fingers=[
  ['M88 -67 C109 -46 132 -26 135 11','M90 -66 Q131 -31 135 11 C126 -19 108 -40 84 -63Z'],
  ['M87 -67 C93 -38 82 -2 88 30','M84 -65 Q92 -41 84 2 Q83 19 88 30 C76 3 88 -27 84 -65Z'],
  ['M85 -67 C67 -41 49 -10 42 35','M80 -61 C66 -31 46 -3 42 35 Q42 -8 80 -61Z']
 ];
 for(const [spine,d] of fingers){
  fill(d,'#1211249a');
  line(spine,ink,3.65);line(spine,'#393557',2.05);
  c.save();c.translate(-.54,-.16);line(spine,'#82799f97',.62);c.restore();
 }
 c.restore();
 line(silk,ink,1.8);
 // Black plum horn plates share the face's cool reflected light. The
 // elbow, metacarpal and outer claw are articulated at separate pivots.
 const rail=path('M0 1 C31 -7 40 -29 52 -45 C62 -59 67 -67 80 -71 Q86 -78 97 -73 C137 -73 171 -47 178 -11 C159 -42 137 -59 94 -62 Q85 -63 79 -58 C68 -48 64 -38 55 -28 C38 -8 24 2 2 8Z');
 fill(rail,grad(53,-65,70,-21,[[0,'#494267'],[.46,'#2a263f'],[1,jet]]));
 c.save();c.clip(rail);
 fill('M0 5 Q37 -12 56 -40 Q81 -75 94 -68 Q155 -63 179 -11 L168 0 L95 -53 Q82 -56 59 -22 L8 19Z',shadow);
 for(const [d,col] of [
  ['M23 -16 L41 -33 L47 -28 L37 -16Z','#423956'],
  ['M40 -30 L55 -50 L60 -39 L48 -27Z','#635375'],
  ['M53 -48 L70 -66 L70 -55 L60 -41Z','#373655'],
  ['M67 -63 L83 -75 L79 -63 L71 -54Z','#524868'],
  ['M96 -75 L115 -73 L108 -66 L96 -66Z','#5e4d70'],
  ['M116 -73 L137 -66 L128 -61 L109 -65Z','#383452'],
  ['M137 -66 L155 -54 L146 -52 L129 -60Z','#675473'],
  ['M154 -54 L171 -34 L161 -38 L147 -50Z','#373653']
 ])fill(d,col);
 line('M41 -31 L48 -26 L47 -16 M54 -47 L61 -40 L60 -31 M68 -62 L71 -54 L74 -47 M111 -73 L107 -65 L109 -60 M132 -67 L126 -60 L127 -56 M151 -57 L143 -53 L141 -47 M165 -42 L157 -40 L155 -34','#120f21df',1.32);
 line('M30 -15 C49 -30 61 -63 82 -68 M95 -70 Q137 -68 158 -45','#a597ba',.93);
 c.restore();line(rail,ink,1.85);
 // Small horn rising out of the wrist. Two facets curve back toward the tip.
 const hook=path('M75 -62 C80 -76 89 -85 103 -86 Q91 -78 92 -67 L86 -61 L79 -59Z');
 fill(hook,'#211c33');line(hook,ink,1.65);
 fill('M78 -65 Q84 -80 100 -85 Q90 -79 88 -70 L84 -66Z','#605375');
 line('M80 -70 Q88 -81 98 -84','#a197bb',.8);
 fill('M77 -62 L81 -70 L89 -73 L97 -69 L95 -62 L86 -57Z','#1c192e');
 line('M77 -62 L81 -70 L89 -73 L97 -69 L95 -62 L86 -57Z',ink,1.4);
 fill('M79 -63 L83 -69 L89 -71 L95 -68 L88 -65Z','#544766');
 fill('M84 -62 L87 -68 L91 -65 L90 -61 L86 -60Z','#33375e');
 line('M48 -30 Q58 -37 62 -46 M94 -63 Q124 -61 145 -49',thread,.75);
 // A recessed gold ferrule and a narrow swept point, with no bloom.
 fill('M166 -27 L172 -31 Q177 -24 178 -11 L175 -14Z','#805533');
 fill('M168 -27 L171 -29 L177 -14Z','#dab36a');
 line('M166 -27 L172 -31','#12121e',1.05);
 line('M167 -25 L172 -28','#f8d69a',.82);
 line('M172 -27 Q176 -20 178 -11','#110e1b',1.12);
 c.restore();

 // A narrow forked grosgrain ribbon under each root. Its trailing edge has
 // an independent response. It never makes a second, rounded lower lobe.
 c.save();c.translate(620,80);c.scale(3,3);
 const tie=path('M0 0 C20 4 35 21 46 38 Q59 56 86 52 L77 60 L83 66 Q56 67 41 48 C27 30 19 16 1 11Z');
 fill(tie,grad(15,6,74,59,[[0,ink],[.37,'#393a62'],[.62,'#1c1c35'],[.9,'#3f486b'],[1,'#191a32']]));
 line(tie,ink,1.65);
 line('M11 7 Q30 15 45 40 Q59 60 82 54','#8a99c6b0',.92);
 line('M41 46 Q57 66 78 64','#757fab',.75);
 fill('M36 35 Q52 55 68 57 Q50 58 36 35Z','#8899bd7e');
 fill('M22 18 Q32 28 43 49 Q29 46 22 18Z','#171729');
 line('M10 10 C28 25 30 46 56 68','#161527',2.2);
 line('M10 10 C28 25 30 46 56 68','#848db8',.68);
 fill('M56 65 L60 70 L58 76 L54 71Z','#141222');
 fill('M56.5 67 L58.2 70 L57.5 73 L55.6 70Z','#8394bd');
 c.restore();

 for(let k=0;k<2;k++){
  c.save();c.translate(1064,24+104*k);c.scale(4,4);
  c.fillStyle='#a7b7db';c.beginPath();c.ellipse(5.55,15.15,3.33,2.14,-.39,0,2*Math.PI);c.fill();
  line('M8.05 14.5 L8.05 2.7','#a7b7db',1.27);
  if(k)fill('M7.45 2.4 Q16.5 6.5 11.4 11.6 Q13.1 7.5 7.45 5.8Z','#a7b7db');
  c.restore();
 }
 return sheet;
}

// Pack a new illustrated strip above the original unmodified RGBA rows.
// Its last scanline is transparent black, so even an Up/Paeth-filtered
// first character scanline still sees the original zero reference.
function atlas(original,packBack,guard){
 assert(original.readUInt32BE(16)===W&&original.readUInt32BE(20)===1664);
 assert(original[24]===8&&original[25]===6&&!original[28]);
 const sheet=engrave(),ctx=sheet.getContext('2d');
 if(packBack)packBack(ctx);
 const rgba=ctx.getImageData(0,0,W,H).data;
 // Transpose only the small central cloth patch into the spare column.
 // The jump and glide meshes share everything else including the rib edges.
 const blank=engrave(false).getContext('2d').getImageData(150,116,360,124).data;
 for(let y=0;y<124;y++)for(let x=0;x<360;x++){
  const a=4*(y*360+x),b=4*((x+8)*W+917+y);
  assert.equal(rgba[b+3],0,'jump fabric overlaps another attachment');
  for(let k=0;k<4;k++)rgba[b+k]=blank[a+k];
 }
 const pitch=W*4+1,rows=Buffer.alloc(pitch*H),blocks=[],idat=[];
 for(let y=0;y<H-1;y++)rows.set(rgba.subarray(y*W*4,(y+1)*W*4),y*pitch+1);
 const chunk=(type,bytes)=>{
  const out=Buffer.alloc(12+bytes.length);out.writeUInt32BE(bytes.length);out.write(type,4);
  bytes.copy(out,8);out.writeUInt32BE(zlib.crc32(out.subarray(4,-4)),out.length-4);return out;
 };
 blocks.push(original.subarray(0,8));
 for(let i=8;i<original.length;){
  const len=original.readUInt32BE(i),type=original.toString('ascii',i+4,i+8);
  const payload=original.subarray(i+8,i+8+len);
  if(type==='IHDR'){
   const header=Buffer.from(payload);header.writeUInt32BE(1664+H,4);blocks.push(chunk(type,header));
  }else if(type==='IDAT')idat.push(payload);
  else if(type==='IEND'){
   const body=zlib.inflateSync(Buffer.concat(idat));assert.equal(body.length,1664*pitch);
   if(guard)guard.stamp(body);
   blocks.push(chunk('IDAT',zlib.deflateSync(Buffer.concat([rows,body]),{level:6})));
   blocks.push(chunk('IEND',Buffer.alloc(0)));break;
  }else if(['sRGB','gAMA','cHRM','iCCP','pHYs'].includes(type))blocks.push(chunk(type,payload));
  i+=len+12;
 }
 return Buffer.concat(blocks);
}
module.exports={atlas,engrave};
