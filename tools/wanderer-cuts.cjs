'use strict';
// The normal slash actually plays SlashAlt; the game has already switched
// altAttack by the time it asks the animator for the clip. The two 25 Hz
// trails vanish in opposite quadrants. Work in the player's local +Y-down.
const assert=require('node:assert/strict');
function pair(ranges){
 const keys={};
 for(const [name,object,fx] of [
  ['SlashAlt','NormalSlashObject','SlashEffect'],
  ['Slash','AlternateSlashObject','SlashEffectAlt']
 ]){
  const track=ranges[object],second=name==='Slash';
  const [first,trail,end,blank]=track.frames.map(f=>f.ink);
  assert.equal(track.effect,fx);assert.equal(track.fps,25);
  assert(first&&trail&&end&&!blank&&track.angle===0);
  const edge=track.poly.flat().reduce((a,b)=>b[0]>a[0]?b:a);
  assert(Math.hypot(first.sides[2][0]-edge[0],first.sides[2][1]-edge[1])<3);
  const [x,y]=edge;
  const [,ry]=trail.sides[2], [lx,ly]=end.sides[2];
  const [ox,oy]=track.pos.map(a=>-a*64);
  // Paired cuts are projected arcs, not a set of straight thrusts to the
  // fading *right* edge of the effect. Store contact, centre of the band,
  // end of the follow-through, then the short recovery and optional settle.
  // Native reach has already peaked on tick zero. Do not repeat that peak.
  assert(second?ry<y&&ly<ry:ry>y&&ly>ry);
  assert(second?lx>120&&lx<135:lx>70&&lx<85);
  const back=second?[-101,-41]:[-98,42];
  const band=[(x+back[0])/2,second?ly-13.5:ly+6.5];
  const poses=[[x,y,1],[...band,.42],[...back,0],
    ...(second?[[119,-2,0],[132,8,0]]:[[131,35,0]])];
  keys[name]=poses.map(([a,b,w])=>[a,b,w,(a-ox)*w,0,0,(b-oy)*w]);
 }
 // Local collider axes rotate with the attack, and alternate sweeps
 // reflect Y. Longclaw must affect the point, never the glove.
 function controls(track,poses){
  const [ox,oy]=track.pos,c=Math.cos(track.angle),s=Math.sin(track.angle);
  return poses.map(([a,b,w])=>{
   const x=a+64*ox,y=b+64*oy,dx=(x*c+y*s)*w,dy=(-x*s+y*c)*w;
   return [a,b,w,c*dx,s*dx,-s*dy,c*dy];
  });
 }
 const up=ranges.UpSlashObject;
 const [top,mid,last,blank]=up.frames.map(f=>f.ink&&f.ink.sides[1]);
 const cap=up.poly.flat().filter(p=>p[1]<top[1]+3);
 assert(up.effect==='SlashEffect'&&up.fps===25&&cap.length===2&&!blank);
 assert(top[1]<mid[1]&&mid[1]<last[1]&&top[0]>mid[0]&&mid[0]>last[0]);
 const x=(cap[0][0]+cap[1][0])*.5,y=Math.min(cap[0][1],cap[1][1]);
 assert(Math.hypot(x-top[0],y-top[1])<3);
 // Trail over the crown, fold the elbow on the far side and return on
 // a shallower arc. Keep the upper endpoint on the live hit volume.
 keys.UpSlash=controls(up,[[x,y,1],[...mid,1],[...last,1],[55,-85,0],[137,-6,0]]);
 for(const alt of [false,true]){
  const track=ranges[alt?'DashStabAlt':'DashStab'];
  const [spark,flash,tail]=track.frames.map(f=>f.ink.sides);
  const edge=track.poly.flat().reduce((a,b)=>b[0]>a[0]?b:a);
  const start=spark[alt?3:1],end=tail[alt?1:3];
  assert(track.effect==='DashStabEffect'&&track.fps===25);
  assert(alt?start[1]>edge[1]&&edge[1]>end[1]:start[1]<edge[1]&&edge[1]<end[1]);
  assert(Math.hypot(edge[0]-flash[2][0],edge[1]-flash[2][1])<10);
  keys[alt?'Wanderer Dash Attack Alt':'Wanderer Dash Attack']=controls(track,
   [[...start,1],[...spark[2],1],[...edge,1],[...end,1],alt?[136,5,0]:[134,30,0]]);
 }
 return keys;
}
module.exports={pair};
