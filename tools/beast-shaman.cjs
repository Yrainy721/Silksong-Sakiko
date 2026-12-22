'use strict';
// Body clocks and polygons come from the local game export. All knots are for
// the single white rapier. They are independent of the old dual-sword poses.
const assert=require('node:assert/strict');
const {moonCut}=require('./moon-cuts.cjs');
const ref=['','NormalSlashObject','AlternateSlashObject','UpSlashObject','DownSlashObject',
 '', 'WallSlashObject','DashStab','','ChargeSlash','','Spin','Spin'];
const extreme=(r,id,dim=0,sign=1)=>{
 const p=r[ref[id]],paths=p.poly.length?p.poly:p.parts[0].poly;
 return paths.flat().reduce((a,b)=>sign*a[dim]>sign*b[dim]?a:b);
};
function beast(r,rage){
 const a=extreme(r,1),b=extreme(r,2),high=extreme(r,3,1,-1),
  wall=extreme(r,6,0,-1),run=extreme(r,7),low=extreme(r,7,1);
 assert(high[1]<-188&&wall[0]<-210&&low[1]>145&&a[1]>30&&b[1]>30);
 // Both crescent tips travel downwards. The backswing is deeper before the
 // second diagonal. Do not exchange the two shapes when frenzy starts.
 if(rage)assert(a[0]-b[0]>45);
 const slash=(alt,p,goal)=>{
  // Begin and end in the same low guard. The first cell is dark:
  // circle out past the shoulder before cutting THROUGH the lit rim.
  // Read the rear of the alternate light and the front of the normal
  // one separately. The second rage graphic extends well past its hit.
  const early=p.frames[1].ink.sides,late=p.frames[3].ink.sides;
  const crown=early[1],rim=early[2],heel=late[3];
  const high=Math.max(rage?-170:-124,crown[1]-(alt?14:21));
  const edge=Math.min(rim[0],goal[0]*.75);
  const low=Math.min(88,heel[1]);
  assert(!p.frames[0].ink&&crown[0]<0&&heel[1]>0&&goal[0]>edge);
  if(alt)return [
   [0,142,68,0],[.34,89,-40,.04],[.83,crown[0]-3,high,.21],
   [1.22,-23,high+5,.37],[1.75,edge,rim[1]-12,.64],
   [2.17,goal[0]*.92,goal[1]*.68,.94],[2.53,...goal],
   [2.93,Math.min(heel[0],goal[0]*.94),low,.9],
   [3.38,112,90,.49],[3.79,78,85,.12],[4.56,105,73,0],
   [5.76,137,68,0],[6.5,142,68,0]];
  return [
   [0,142,68,0],[.33,121,-48,.04],[.84,crown[0]+6,high,.23],
   [1.19,8,high+6,.38],[1.57,edge,rim[1]-9,.63],
   [2.01,goal[0]*.93,goal[1]*.51,.94],[2.53,...goal],
   [3.1,Math.min(heel[0],goal[0]*.94),low,.88],
   [3.54,136,91,.52],[4.03,92,87,.11],[4.92,116,76,0],
   [5.91,140,68,0],[6.5,142,68,0]];
 };
 // Up starts behind the shoulder. The shoulder turns first and the hand
 // passes in depth as the sword crosses the short axis of the arc.
 const under=r.UpSlashObject.frames[2].ink.sides[0];
 const plan={
  SlashAlt:[1,slash(false,r.NormalSlashObject,a)],
  Slash:[2,slash(true,r.AlternateSlashObject,b)],
  UpSlash:[3,[[0,126,-13,0],[.71,85,-47,.06],[1.34,6,-62,.22],
   [1.89,under[0]*.68,-25,.56],[2.43,rage?-123:-98,-88,.78],
   [3.06,-42,-166,.94],[3.83,...high],[4.34,rage?137:93,-165,.84],
   [4.96,139,-82,.4],[5.81,114,-14,.08],[7,133,16,0]]],
  'Wall Slash':[6,[[0,-116,-48,0],[.7,-131,-76,.27],
   [1.37,-169,-18,.68],[2.17,...wall],[2.97,wall[0]*.93,102,.73],
   [3.54,-151,78,.42],[4.72,-139,26,0],[6.8,-167,41,0]]],
  // Match the drawn-back guard at takeoff. Preserve the native front
  // and lower contact marks, then curl the unlit point under the wrist.
  'Dash Attack Slash':[7,[[0,134,-96,.12],[.43,rage?183:168,-25,.56],
   [.85,rage?222:204,54,.88],[1.27,...run],[1.94,...low,.92],
   [2.48,153,143,.59],[3.04,112,96,.27],[3.53,102,74,.10],
   [4.12,113,58,0],[4.8,122,42,0]]]
 };
 if(!rage){
  const hit=extreme(r,9);
  // The same aura can survive different contacts. Use the player's keys
  // for the double cut and the three contacts of the moving needle art.
  plan.Slash_Charged=[9,[[0,119,6,0],[1,82,-63,0],[1.72,156,-59,.32],
    [2.43,213,-13,.85],[3,...hit],[3.72,164,84,.6],[4.38,99,16,.08],
    [4.94,139,-77,.22],[5.52,211,-16,.83],[6,...hit],[6.74,178,86,.56],
    [7.6,99,39,.08],[9,136,19,0]],false];
  plan['NeedleArt Dash']=[9,[[0,136,-58,.16],[1,...hit],[1.88,160,70,.43],
    [2.68,119,-47,.13],[3.41,186,-24,.68],[4,...hit],[4.65,154,63,.5],
    [5.07,155,-37,.35],[5.54,215,5,.88],[6,...hit],[6.81,160,61,.4],[8,132,14,0]],false];
 }
 return plan;
}
function shaman(r,tip){
 const a=extreme(r,1),b=extreme(r,2),up=extreme(r,3,1,-1),down=extreme(r,4,1),
  wall=extreme(r,6,0,-1),run=extreme(r,7),charged=extreme(r,9);
 assert(a[1]>0&&b[1]<0&&down[1]>171&&up[1]<-95&&charged[0]>260);
 assert(r.NormalSlashObject.frames.slice(0,2).every(f=>!f.ink)&&r.NormalSlashObject.frames[2].ink);
 return {
  SlashAlt:moonCut(false,tip,a,r.NormalSlashObject),
  Slash:moonCut(true,tip,b,r.AlternateSlashObject),
  UpSlash:[3,[[0,130,-11,0],[1.38,104,-43,.11],[2.07,74,-86,.67],
   [3.18,...up],[3.82,-4,-121,.79],[4.55,-37,-100,.54],[5.87,12,-82,.14],
   [7.64,93,-46,0],[9.46,124,3,0],[11.67,137,17,0]]],
  'Wall Slash':[6,[[0,-128,-22,0],[1.12,-111,-46,.11],[2.36,...wall],
   [3.3,-138,65,.59],[5.12,-115,54,.14],[7.62,-139,21,0],[11.67,-166,43,0]]],
  DownSlash:[4,[[0,113,-20,0],[1.52,128,32,.21],[2.72,95,113,.75],
   [4.33,...down],[5.02,24,179,.95],[6.7,47,147,.54],[9.8,101,98,.14],
   [12.4,129,51,0],[15.56,135,26,0]]],
  'Dash Attack Slash':[7,[[0,116,-62,0],[1.32,147,-24,.33],[2.22,189,8,.84],
   [3.29,...run],[4.3,207,43,.72],[5.54,157,60,.28],[7.33,119,38,0],[10,137,18,0]]],
  Slash_Charged:[9,[[0,124,6,0],[1.16,99,-28,0],[2.24,103,-86,.04],
   [3.17,170,-130,.28],[3.75,257,-102,.84],[4.12,...charged],[4.85,242,25,.58],
   [5.83,161,68,.17],[6.89,107,57,0],[9.1,119,18,0],[11,138,11,0],[13,137,21,0]],false]
 };
}
// Unwrapped degrees through every native cell including repeated drawings.
// Grind loops at the boundary. A rebound, unlike a grind, ends upright.
const turns={
 'SpinBall':[0,66,141,217,289,360],
 'SpinBall Grind':[50,170,290,410],
 'SpinBall Rebound':[66,141,217,289,360],
 'Dash SpinBall':[0,62,137,257,377,497,617,737,857,977,1097,1217,1326,1440],
 'SpinBall Rage':[0,59,120,180,240,300,360],
 'SpinBall Grind Rage':[60,180,300,420],
 'SpinBall Rebound Rage':[240,280,320,352,360]
};
function extend(meta,ranges,index,append,tip){
 const byId={3:'Beast',4:'Shaman',5:'Rage'},styles={
  Beast:beast(ranges.Warrior,false),Shaman:shaman(ranges.Shaman,tip),Rage:beast(ranges.Rage,true)
 };
 const totals={Beast:0,Shaman:0,Rage:0};
 for(const [id,name,route,count,fps,lib] of index){
  const key=byId[id],c=meta.clips.find(x=>x.library===lib&&x.name===name);
  assert(key&&c&&c.totalFrames===count&&c.fps===fps,name);
  totals[key]++;
  const style=styles[key][name],refName=ref[route];
  if(turns[name]){
   const p=(route===12?ranges.Rage:ranges.Warrior).Spin;
   const arc=turns[name],poly=p.poly[0];
   assert((route===11||route===12)&&arc.length===count+1&&poly.length===8);
   assert(arc.every((a,i)=>!i||a>arc[i-1]&&a-arc[i-1]<=121));
   append(key,c,route,refName,null,null,null,{arc,poly});
  }else if(style){
   const [path,knots,clock=true,arm]=style;
   assert.equal(route,path,name);
   const p=ranges[key==='Beast'?'Warrior':key][refName];
   append(key,c,route,refName,knots,clock?{effect:p.effect,rate:p.fps,start:0}:null,null,null,{arm});
  }else{
   // Recovery has no new disc. It must not restart the previous light.
   assert(!route||key==='Shaman'&&name==='Downspike Recovery'&&route===4,name);
   const move=/^(?:BindCharge|Rage Bind)/.test(name)?'Bind':
    /^(?:Rage Idle|Taunt)/.test(name)?'Charge':
    /Recover|Bounce|Launch/.test(name)?'Recovery':/Antic|Leap/.test(name)?'LungePrep':null;
   assert(move,name);
   append(key,c,0,null,null,null,move);
  }
 }
 assert.deepEqual(totals,{Beast:31,Shaman:15,Rage:5});
}
module.exports={extend};
