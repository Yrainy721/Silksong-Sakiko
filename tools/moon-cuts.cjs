'use strict';
const {battle,pose,assert}=require('./model.cjs');
// Re-time the two supplied 30 Hz sword tracks against the 40 Hz crescent.
// Rows: effect cell, source frame, extension weight, optional projection.
// Frame 8 marks OnAttack in both clips. Compress the long rear recovery
// into the low, forward-facing grip used by this rig.
const down=[
 [0,3,0,89,69],[.44,4.04,.035],[.79,5.75,.09],[1.09,7,.16],
 [1.39,7.76,.33],[1.65,7.93,.61],[1.84,7.97,.76,109,-72],[2,8,.90],[2.28,8.2,1],
 [2.89,8.51,.79,92,69],[3.5,8.72,.51,58,83],[4.17,8.88,.25,14,91],[4.86,9.01,.09,-22,90],
 [5.57,10,0,4,89],[6.46,15,0,35,83],[7.74,21,0,72,73],
 [8.95,28,0,88,69],[10,39,0,89,69]
];
const up=[
 [0,7.39,0,89,69],[.48,7.56,.03,34,85],[.93,7.76,.12,-23,90],
 [1.31,7.87,.26,12,90],[1.68,7.96,.57,74,74],[2,8,.91],[2.28,8.48,1],
 [2.84,8.72,.80],[3.49,8.96,.53],[4.28,9.22,.22],[5.14,9.46,.08],
 [5.84,19,0,-39,-112],[6.43,21,0,9,-127],[7.05,22.45,0,93,-89],
 [7.94,24.05,0,123,-16],[8.97,26.1,0,107,49],[10,39,0,89,69]
];
const bearing=(a,b)=>Math.atan2(b.ty-a.ty,b.tx-a.tx)*180/Math.PI;
function moonCut(alt,tip,rim,light){
 const name=alt?'Combat':'Attack',rows=alt?up:down;
 const event=battle.data.findAnimation(name).timelines.flatMap(v=>v.events||[])
  .find(e=>e.data.name==='OnAttack');
 assert(event&&Math.abs(event.time*30-8)<.001);
 assert(light.fps===40&&light.frames[2].ink&&light.frames.slice(0,2).every(f=>!f.ink));
 const arm=[],knots=[];
 for(const [tick,frame,weight,px,py] of rows){
  const s=pose(battle,name,frame/30),bone=n=>s.findBone(n).matrix;
  const waist=bone('F_Waist'),top=bone('F_L_Arm'),elbow=bone('F_L_Forearm');
  const hand=bone('F_L_Hand'),blade=bone('C_Weapon_A');
  const shoulder=(top.tx-waist.tx)*.512+11;
  arm.push([frame,bearing(top,elbow),bearing(elbow,hand),shoulder]);
  // Rebuild the white blade from its UV-measured tip and the animated
  // hand, independent of any hidden source attachments or particle slots.
  const dx=blade.tx+blade.a*tip[0]+blade.c*tip[1]-hand.tx;
  const dy=blade.ty+blade.b*tip[0]+blade.d*tip[1]-hand.ty;
  const theta=Math.atan2(dy,dx),x=Math.cos(theta),y=Math.sin(theta);
  const hx=(hand.tx-waist.tx)*.512+(.512*waist.tx-5.75)*.23;
  const hy=(hand.ty-waist.ty)*.512+14;
  // The low quadrant recedes in depth, clearing the ground. The crest
  // projectile owns the range after separation, never stretch to follow it.
  let length=122;
  if(y>0)length=Math.min(length,(91-hy)/y);
  if(x>0)length=Math.min(length,(rim[0]-hx)/x);
  let goal=[hx+x*length,hy+y*length];
  if(px!==undefined)goal=[px,py];
  if(tick===2){
   // Preserve the attack event at the first lit cell while leading into
   // the measured near edge of the projectile a fraction of a cell later.
   goal=[rim[0]*.955,alt?24:-21];
  }else if(tick===2.28)goal=rim;
  knots.push([tick,...goal,weight]);
 }
 assert(arm.flat().every(Number.isFinite));
 assert(knots.every(k=>k[2]<=92&&k[1]<=rim[0]+6));
 return [alt?2:1,knots,true,arm];
}
module.exports={moonCut};
