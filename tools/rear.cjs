'use strict';
const {rearModel,rig,assert,pose,canvas}=require('./model.cjs');

// The downloaded back view has its own hierarchy, attachment order and UVs.
// Bind once to the Idle deforms. Store only animated bone transforms, not
// rendered frames. Keep all indices in this rig separate from the front.
function createBack(getLayer,measure) {
 const back=rearModel(),bones=back.data.bones;
 assert.equal(back.data.version,'3.8.99');assert.equal(bones.length,236);
 const bind=pose(back,'Idle',0), shapes=[], pack=[], frames=[];
 const live=s=>s.drawOrder.filter(o=>o.attachment&&o.bone.active&&o.color.a>.0001&&o.attachment.type!==4);
 const order=live(bind).map(o=>o.data.index);
 const pieces=rig.drawList(bind);
 assert.equal(pieces.length,order.length);
 let error=0;
 for(const [j,id] of order.entries()){
  const slot=bind.slots[id],poly=pieces[j];
  assert.equal(slot.attachment.name,poly.name);
  if(poly.name==='C_Weapon_A')continue;
  assert(!poly.name.startsWith('C_Weapon')&&!slot.attachment.clipping);
  const part=getLayer(slot,poly,10);
  part.mask=0;
  shapes.push(part);
  const r=poly.region;
  pack.push({part,r,w:r.rotate?r.height:r.width,h:r.rotate?r.width:r.height});
 }
 for(let f=0;f<=120;f++){
  const a=pose(back,'Idle',f/30);
  assert.deepEqual(live(a).map(o=>o.data.index),order);
  const frame=rig.drawList(a);
  let k=0;
  for(const layer of shapes){
    if(frame[k].name==='C_Weapon_A')k++;
    assert.equal(frame[k].name,layer.k);
    error=Math.max(error,measure(layer,a.slots[layer.s],frame[k++].xy));
  }
  frames.push(a.bones.map(({matrix:m})=>[m.a,m.b,m.c,m.d,m.tx,m.ty]));
 }
 assert(error<.001,'rear bind '+error);
 assert.equal(shapes.length,67);
 // Shelf-pack only the visible attachments in the unused right side of
 // the wing strip. No front, wing or music UVs have to change.
 let x=1150,y=3,row=0;
 for(const a of pack.sort((a,b)=>b.h-a.h)){
  if(x+a.w+2>=1664){y+=row;x=1150;row=0;}
  a.x=x;a.y=y;
  for(const v of a.part.bits){
   const du=v.u*416-a.r.x,dv=(1-v.v)*416-a.r.y;
   assert(du>=-.01&&du<=a.w+.01&&dv>=-.01&&dv<=a.h+.01,a.part.k);
   v.u=(x+du)/1664;v.v=1-(y+dv)/2048;
  }
  x+=a.w+4;row=Math.max(row,a.h+4);
 }
 assert(y+row<383);
 const info={bones:bones.length,layers:shapes.length,samples:frames.length,bindError:error};
 async function sheet(){
  const src=await canvas.loadImage(back.file);
  assert(src.width===388&&src.height===388);
  return ctx=>{
   ctx.save();ctx.imageSmoothingEnabled=false;
   for(const {x,y,r,w,h} of pack)ctx.drawImage(src,r.x,r.y,w,h,x,y,w,h);
   ctx.restore();
  };
 }
 function write({u,str,byte,f,writeLayer}){
  u(bones.length);u(shapes.length);u(frames.length);
  for(const b of bones)str(b.name);
  for(const a of shapes)writeLayer(a);
  // Only matrices that move need a full track. The original topology
  // remains available including parent controls for future poses.
  for(const b of bones){
   const m=frames[0][b.index];
   const varying=frames.some(frame=>frame[b.index].some((v,j)=>Math.abs(v-m[j])>1e-6));
   byte(+varying);
   if(varying)for(const row of frames)row[b.index].forEach(f);
   else m.forEach(f);
  }
 }
 return {info,sheet,write};
}
module.exports={createBack};
