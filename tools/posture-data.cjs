'use strict';
// FK response to the artist's horizontal controls. These are translation
// constraints, including the opposed LR_B weights used by the eye cut and horns.
const {battle,pose,assert}=require('./model.cjs');
function controller(name,step){
 const rest=pose(battle,'Idle',0),target=rest.findBone(name),a=target.matrix,b=target.parent.matrix;
 const det=b.a*b.d-b.b*b.c;
 const rows=[];
 function displace(t){
  return pose(battle,'Idle',0,s=>{
   const c=s.findBone(name);
   c.x+=t*(b.d*a.a-b.c*a.b)/det;
   c.y+=t*(b.a*a.b-b.b*a.a)/det;
  });
 }
 const plus=displace(step),minus=displace(-step);
 for(let i=0;i<rest.bones.length;i++){
  const p=plus.bones[i].matrix,m=minus.bones[i].matrix;
  const dx=(p.tx-m.tx)/(2*step),dy=(p.ty-m.ty)/(2*step);
  if(Math.hypot(dx,dy)<1e-6)continue;
  const gain=(dx*a.a+dy*a.b)/(a.a*a.a+a.b*a.b);
  const normal=(dy*a.a-dx*a.b)/(a.a*a.a+a.b*a.b);
  rows.push([i,gain,normal]);
 }
 const byName=n=>rows.find(r=>rest.bones[r[0]].data.name===n);
 assert(Math.abs(byName(name)[1]-1)<1e-6);
 if(name==='F_Head_LR_A'){
  assert(Math.abs(byName('F_Head_LR_B')[1]+1)<1e-6);
  assert(byName('F_Nose_CT')[1]>.007 && byName('F_Hair_F')[1]>.009);
  // A single linear response should also hold away from the neutral sample.
  const full=displace(1160);
  for(const [i,g,n] of rows){
   const u=rest.bones[i].matrix,w=full.bones[i].matrix;
   assert(Math.hypot(w.tx-u.tx-1160*(a.a*g-a.b*n),w.ty-u.ty-1160*(a.b*g+a.a*n))<.001);
  }
 }else{
  assert(byName('F_L_Arm')[1]>0&&byName('F_R_Arm')[1]<0);
 }
 return rows;
}
// Transfer waist-relative landmarks, not bone numbers or the base character's
// closed eyes. Level ground is +X, +Y below the waist, in model units.
function landmarks(s){
 const vec=(a,b)=>{const t=s.findBone('F_'+a).matrix,u=s.findBone('F_'+b).matrix;
  return [(t.tx-u.tx)*.512,(t.ty-u.ty)*.512];};
 const angle=(a,b)=>{const [x,y]=vec(a,b);return Math.atan2(y,x)*180/Math.PI;};
 const e=vec('R_Forearm','Waist'),h=vec('R_Hand','Waist');
 const turn=s.findBone('F_Head_LR_A').matrix,[x,y]=vec('Head_LR_A','Head');
 const result=[...e,...h,angle('R_Dress_Addb','R_Hand'),angle('R_Dress_Addb6','R_Dress_Addb'),
   Math.hypot(...vec('R_Arm','L_Arm')),x*turn.a+y*turn.b];
 assert(h[0]>23&&h[0]<29&&h[1]<-5&&h[1]>-9&&result[7]>270&&result[7]<285);
 return result;
}
module.exports={controller,landmarks};
