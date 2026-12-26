'use strict';
// Compile the supplied base rig's Special timeline. Keep topology, eye masks,
// slot swaps and per-frame deform vertices. No rendered frames or audio.
const {casual,pose,rig,root,p,fs,assert}=require('./model.cjs');
const {deflateRawSync}=require('node:zlib');
assert.equal(casual.data.bones.length,334);
const fps=30, last=Math.round(fps*casual.data.findAnimation('Special').duration);
assert.equal(last,583);
const png=fs.readFileSync(casual.file);
assert.equal(png.readUInt32BE(16),736);assert.equal(png.readUInt32BE(20),736);
const shapes=[],index=new Map(),frames=[];
let stride=0,head0;
for(let f=0;f<=last;f++){
  const s=pose(casual,'Special',f/fps), list=rig.drawList(s);
  const slots=s.drawOrder.filter(x=>x.attachment&&x.bone.active&&x.color.a>.0001&&[0,2].includes(x.attachment.type));
  assert.equal(slots.length,list.length);
  const maskIds=new Map(),layers=[];
  function record(key,xy,uv,tri,rgba,mask=-1){
    if(!index.has(key)){
      index.set(key,shapes.length);
      shapes.push({offset:stride,n:xy.length/2,uv,tri,mask});
      stride+=xy.length;
    }
    const id=index.get(key);
    assert.equal(shapes[id].mask,mask);assert.equal(shapes[id].n*2,xy.length);
    assert.equal(shapes[id].tri.length,tri.length);
    layers.push({id,xy,rgba});
    return id;
  }
  for(const [i,o] of list.entries()){
    const reg=o.region,uv=[];
    for(let j=0;j<o.uv.length;j+=2){
      const x=o.uv[j],y=o.uv[j+1];
      uv.push((reg.x+(reg.rotate?y:x))/736,1-(reg.y+(reg.rotate?reg.width-x:y))/736);
    }
    if(o.clip&&!maskIds.has(o.clip)){
      const side=o.name.split('_')[1];
      maskIds.set(o.clip,record('mask'+side,o.clip,new Array(o.clip.length).fill(0),[],[1,1,1,1]));
    }
    const slot=slots[i];
    assert.equal(slot.attachment.name,o.name);
    record(slot.data.index+'_'+o.name,o.xy,uv,o.tri,o.rgba,o.clip?maskIds.get(o.clip):-1);
  }
  const head=s.findBone('F_Head').matrix,pitch=Math.atan2(head.b,head.a)*180/Math.PI;
  if(f===0)head0=pitch;
  frames.push({layers,pitch:pitch-head0,closed:!list.some(o=>o.name==='F_L_Eyelid_U')});
}
assert(shapes.length<255&&stride<8000);
const bytes=Buffer.alloc(16*1024*1024);let at=0;
function u8(x){bytes.writeUInt8(x,at++);}
function u16(x){at=bytes.writeUInt16LE(x,at);}
function real(x){assert(Number.isFinite(x));at=bytes.writeFloatLE(x,at);}
u16(frames.length);u16(stride);u8(shapes.length);
for(const o of shapes){
  u16(o.n);u16(o.tri.length);u8(o.mask+1);
  for(const v of o.uv)real(v);
  for(const t of o.tri){assert(t<o.n);u16(t);}
}
const prev=new Int16Array(stride);
for(const frame of frames){
  real(frame.pitch);u8(frame.closed?1:0);u8(frame.layers.length);
  const delta=new Int16Array(stride);
  for(const {id,xy,rgba} of frame.layers){
    u8(id);
    for(const v of rgba)u8(Math.round(Math.min(1,Math.max(0,v))*255));
    const offset=shapes[id].offset;
    for(let i=0;i<xy.length;i++){
      const j=offset+i,z=Math.round(xy[i]*32);
      assert(z>=-32768&&z<=32767);
      delta[j]=z-prev[j];prev[j]=z;
    }
  }
  Buffer.from(delta.buffer).copy(bytes,at);at+=delta.byteLength;
}
const stream=deflateRawSync(bytes.subarray(0,at),{level:9});
const header=Buffer.alloc(12);
header.write('SKL1');header.writeInt32LE(png.length,4);header.writeInt32LE(at,8);
const out=Buffer.concat([header,png,stream]);
fs.writeFileSync(p.join(root,'assets','Special.skl'),out);
console.log('Special',frames.length,'samples',shapes.length,'shapes',stride/2,'vertices',out.length,'bytes');
