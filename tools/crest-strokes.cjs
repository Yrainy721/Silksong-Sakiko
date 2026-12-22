'use strict';
// Blade paths are authored in the player's local plane (64 px/unit, +Y down).
// Each knot stores [time in the effect's own cells, X, Y, reach weight].
// A clock is optional. A missing light leaves the native body clock in charge.
const assert=require('node:assert/strict');
const knight='Knight',scythe='Hornet CrestWeapon Scythe Anim';
const peak=(points,axis,sign=1)=>points.reduce((a,b)=>sign*a[axis]>sign*b[axis]?a:b);
function hunter(r){
 const normal=r.NormalSlashObject,alt=r.AlternateSlashObject,up=r.UpSlashObject;
 const wall=r.WallSlashObject,run=r.DashStab,down=r.DownSlashObject;
 const rim=o=>peak(o.poly.flat(),0);
 const high=peak(up.poly.flat(),1,-1),low=peak(down.poly.flat(),1);
 const side=peak(wall.poly.flat(),0,-1);
 const [first,last]=r.ChargeSlash.parts.map(rim);
 const [a,b]=[normal,alt].map(rim);
 const band=normal.frames[1].ink.sides[3],rise=alt.frames[1].ink.sides[1];
 const lowEnd=normal.frames[2].ink.sides[0],highEnd=alt.frames[2].ink.sides[0];
 const back=up.frames[3].ink.sides[1],point=rim(run);
 assert(a[0]>190&&b[0]>190&&lowEnd[0]<-140&&highEnd[0]<-130);
 assert(lowEnd[1]>0&&highEnd[1]<0&&high[1]<-192&&back[0]<-75);
 assert(low[0]>0&&low[1]>130&&side[0]<-215&&first[0]>last[0]);
 // Cross the top of the head (or rise from the near hem) within the
 // first lit cell. Keep both native furthest points before cell 1.
 return {
  SlashAlt:[1,'NormalSlashObject',[
   [0,-51,-82,.16],[.28,68,-76,.48],[.53,163,-44,.88],[.78,...a],
   [1,178,56],[1.29,...band,.88],[1.53,11,85,.57],
   [1.90,-97,49,.75],[2.26,...lowEnd,.86],[2.63,-141,25,.51],
   [3.18,-49,62,.06],[3.62,43,70,0],[4.25,96,63,0],[5,109,68,0]]],
  Slash:[2,'AlternateSlashObject',[
   [0,-63,56,.18],[.29,65,86,.48],[.52,153,73,.89],[.76,...b],
   [1,179,-5],[1.27,115,-43],[1.62,...rise,.71],
   [2.04,-118,-46,.85],[2.39,...highEnd,.83],[2.73,-123,-23,.45],
   [3.18,-47,-35,.05],[3.72,54,-26,0],[4.32,101,26,0],[5,109,68,0]]],
  UpSlash:[3,'UpSlashObject',[
   [0,133,-37,.05],[.97,68,-113,.5],[1.63,49,-171,.9],[2,...high],
   [2.43,-61,-172],[2.90,-100,-91],[3.15,...back],[3.71,-108,34,.91],
   [4,-103,66,.58],[4.66,-34,52,.1],[5.47,67,58,0],[6.21,130,20,0],[7,136,8,0]]],
  'Wall Slash':[6,'WallSlashObject',[
   [0,side[0]+8,9],[.83,...side],[1.33,-225,49],[1.94,-151,83,.68],
   [2.66,-105,54,.21],[3.34,-135,30,0],[4.52,-184,15,0],[5.84,-174,43,0]]],
  'Dash Attack':[7,'DashStab',[
   [0,...point],[.63,223,27],[1.34,218,26],[2,204,25,.91],
   [2.92,178,26,.5],[3.89,154,32,.1]]],
  // A dive holds the *same* endpoint across the two repeating cells.
  DownSpike:[4,'DownSlashObject',[[0,...low],[4,...low]],false],
  // Two damage children fire at different times. The looping NA Charged
  // Effect is the charge aura, not a timeline for either of these thrusts.
  Slash_Charged:[9,'ChargeSlash',[
   [0,138,-31,0],[1.16,109,-57,0],[2.28,112,-77,0],[3,238,-59,.45],
   [3.79,...first],[4.25,...first],[5.05,279,61,.75],[5.88,176,51,.28],
   [6.36,183,35,.34],[7,...last],[7.37,...last],[8.08,221,-64,.58],
   [9,158,-39,.2],[10,138,2,0],[11.6,128,29,0],[13,134,28,0]],false]
 };
}
function mark(track,[t,a,b,w=1]){
 // Rotate to the actual attack's axes before stretching. This matters
 // for the reflected wall cut, the pitched lunge and the rotated up cut.
 const [ox,oy]=track.pos,c=Math.cos(track.angle),s=Math.sin(track.angle);
 const x=a+64*ox,y=b+64*oy,dx=(x*c+y*s)*w,dy=(-x*s+y*c)*w;
 return [t,a,b,w,c*dx,s*dx,-s*dy,c*dy];
}
function create(meta,ranges,reference,extra,sea,weapons,tip){
 const out=[];
 function append(crest,c,route,ref,keys,fx,action,wheel,calibration){
  assert(c&&c.totalFrames===c.frames.length&&c.frames.length<120);
  const name=c.name,move=action||(route?'Attack':name.includes('Recover')?'Recovery':'LungePrep');
  const w={crest,name,move,route,frames:c.frames.map(f=>f.sprite),fps:c.fps,loop:c.loop,wrap:c.wrap};
  assert(w.frames.every(f=>f&&f.length<180));
  if(wheel){
   const p=(route===12?ranges.Rage:ranges.Warrior).Spin;
   w.profile={scale:p.scale,pos:p.pos,long:true};
   w.wheel=wheel;
  }else if(route){
   const p=calibration?.profile||ranges[crest==='Beast'?'Warrior':crest][ref],light=fx&&fx.effect||'';
   const rate=light?fx.rate:c.fps,start=light?fx.start:0;
   const parts=calibration?.parts||(crest==='Hunter'&&route===9?p.parts.map(v=>peak(v.poly.flat(),0)[0]):[0,0]);
   const ratio=Array.isArray(p.long)?p.long.map((v,j)=>v/p.scale[j]):[0,0];
   assert(p&&p.scale.every(v=>Math.abs(v)>.25)&&rate>0);
   if(light){
    assert.equal(light,p.clock?.clip||p.effect);
    assert.equal(rate,p.clock?.fps||p.fps);
   }
   const lit=light?(p.clock?5:p.frames.reduce((n,f,i)=>f.ink?i+1:n,0)):0;
   assert(!light||lit>0);
   const aim=p.pivot?{...p,pos:p.pivot}:p;
   const knots=keys.map(row=>mark(aim,row));
   assert(knots.length>=2&&knots.length<64&&knots[0][0]<=-start*rate/c.fps+.01);
   assert(knots.every((row,j)=>row.every(Number.isFinite)&&(!j||row[0]>knots[j-1][0])));
   w.profile={scale:p.scale,pos:p.pos,long:!!p.long};
   w.curve={light,rate,start,lit,ratio,parts,knots};
   if(crest==='Shaman'&&(route===1||route===2)){
    const arm=calibration.arm;
    assert(arm.length===knots.length&&arm.every(row=>row.length===4&&row.every(Number.isFinite)));
    w.curve.arm=arm;
   }
  }else assert(action||/Antic|Recover/.test(name),name);
  out.push(w);
 }
 const find=(lib,name)=>meta.clips.find(c=>c.library===lib&&c.name===name);
 const attacks=hunter(ranges.Hunter);
 for(const [n,[route,ref,knots,clock=true]] of Object.entries(attacks)){
  const p=ranges.Hunter[ref];
  append('Hunter',find(knight,n),route,ref,knots,clock?{rate:p.fps,effect:p.effect,start:0}:null);
 }
 for(const n of ['Dash Attack Antic','Dash Attack Antic Short','Dash Attack Antic Long','Dash Attack Recover','DownSpike Antic','Downspike Recovery'])
  append('Hunter',find(knight,n),0);
 // Reuse only the calibrated light positions and timing. All sleeve,
 // hand, weight transfer and recovery poses are specific to Sakiko.
 for(const [,name,route,count,fps,lib,,ref,,fx] of reference){
  assert.equal(lib,name==='Wall Slash'?knight:scythe);
  const c=find(lib,name);
  assert.deepEqual([c.frames.length,c.fps],[count,fps],name);
  if(name==='DownSpike Old'){
   const p=peak(ranges.Reaper.DownSlashObject.poly.flat(),1);
   append('Reaper',c,4,'DownSlashObject',[[0,...p],[4,...p]],null);
  }else append('Reaper',c,route,ref,fx?.knots,fx);
 }
 assert.deepEqual(out.filter(w=>w.crest==='Hunter').map(w=>w.frames.length),[5,5,7,7,3,4,13,4,1,3,2,3,4]);
 assert.equal(out.filter(w=>w.crest==='Reaper').length,18);
 assert.equal(out.filter(w=>w.route).length,17);
 require('./beast-shaman.cjs').extend(meta,ranges,extra,append,tip);
 require('./final-crests.cjs').extend(meta,sea,ranges,weapons,append);
 return out;
}
function write({light,rate,start,lit,ratio,parts,knots,arm},{str,byte,f}){
 str(light);f(rate);f(start);byte(lit);
 ratio.forEach(f);parts.forEach(f);
 byte(knots.length);for(const k of knots)k.forEach(f);
 if(arm)for(const row of arm)row.forEach(f);
}
module.exports={create,write};
