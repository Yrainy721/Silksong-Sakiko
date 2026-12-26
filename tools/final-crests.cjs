'use strict';
// Calibration for Sakiko's single rapier. All endpoints are in hero space,
// forward/right and down, 64 px per unit. An ink cell is a sampling clock,
// never a request to advance the game animation.
const assert=require('node:assert/strict');
const groups={6:'Architect',7:'Witch',8:'Seafarer',9:'PoweredDash',10:'OldDrill',11:'OldLash'};
const owner={6:'Toolmaster',7:'Witch',8:'Seafarer',9:'Toolmaster',10:'Toolmaster',11:'Witch'};
const tears={'Slash Tear':[18,'Tear'],'SlashAlt Tear':[19,'AltTear'],
 'UpSlash Tear':[20,'UpTear'],'Downstab Tear':[21,'DownTear'],'Dash Attack Tear':[22,'DashTear']};
function support(p,axis=0,sign=1,part=0){
 const poly=p.poly?.length?p.poly:p.parts[part].poly;
 return poly.flat().reduce((a,b)=>sign*a[axis]>=sign*b[axis]?a:b);
}
function point(p,r){
 return r===3?support(p,1,-1):r===6?support(p,0,-1):
        [4,13,14].includes(r)?support(p,1):support(p);
}
const guard=[157,61];
function architect(n,r,p,count){
 const tip=point(p,r);
 const hit=(t,k=1)=>[t,...tip,k];
 const [x,y]=tip;
 // Drilling is a narrow thrust. Keep the tip on the line, including
 // continued contact and a change to the stronger collider mid-stroke.
 if(n.startsWith('Drill Grind')){
  return [hit(0),[count*.5,x-3,y-2,.98],hit(count)];
 }
 if(n==='DownSpike Recovery')return [hit(0),[.75,x*.94,y*.90,.85],
    [1.9,109,103,.39],[2.85,146,87,.12],[4,...guard,0]];
 switch(r){
 // Match the leading point of the painted thrust. Alt lights one cell earlier.
 case 1:return [[0,130,57,0],[.52,163,60,.24],[1.04,242,44,.90],hit(1.93),
   [2.96,252,45],[3.61,256,45,.99],[4.48,226,36,.74],[5.25,173,19,.24],[6.85,...guard,0]];
 case 2:return [[0,146,42,0],[.9,91,-27,.03],[1.54,149,-19,.24],[2.06,245,20,.87],
   hit(2.82),[3.58,254,20],[4.38,258,21,.99],[5.43,229,27,.72],[6.27,174,51,.25],[7.1,...guard,0]];
 case 3:return [[0,144,45,0],[.85,116,-37,.04],[1.58,63,-135,.38],
   [2.08,17,-206,.92],hit(2.94),[3.59,17,-216],[4.41,18,-219,.98],[5.37,24,-190,.72],
   [6.15,77,-103,.24],[7.2,149,38,0]];
 case 4:case 13:case 14:{
   const end=r===14?6.55:3.55;
   return [[0,x*.91,y*.91,.84],hit(.5),[end-.64,x+3,y-1],hit(end),[end+1.1,x-4,y-4,.94]];
 }
 case 6:return [[0,-110,4,.21],[.84,-198,24,.75],hit(1.5),[3.13,x,34],
    [4.25,-217,27,.85],[5.25,-145,35,.29]];
 case 7:case 15:{
   const k=r===15?1:0;
   return [[0,x-28,y+9,.74],hit(.48),[1.45+k,k?252:242,y+3],[2.49+k,k?253:242,y+3],
     [3.6+k,x-16,y+15,.81],[4.7+k,145,53,.2]];
 }
 case 9:return [[0,152,45,.04],[1.8,95,26,.02],[3.55,124,22,.11],
   [4.35,297,21,.61],hit(5.03),[6.2,x,27],[7.35,x-23,29,.95],
   [8.3,260,37,.6],[9.45,153,24,.16],[11,...guard,0]];
 default:throw Error(n);
 }
}
function witch(n,r,p,count){
 const [x,y]=point(p,r);
 const hit=t=>[t,x,y];
 if(n==='DownSpike Recovery')return [[0,130,151,.72],[1,129,106,.44],[2.7,148,77,.14],[4,...guard,0]];
 // The return stroke runs on the other side of the body. Both lash
 // directions share the grip; no second weapon is introduced.
 if(r===1||r===2||r===6){
   const sign=r===6?-1:1,flip=r===2?-1:1;
   return [[0,sign*145,33,.06],[1.17,sign*71,flip*51,.08],
    [2.2,sign*-57,flip*108,.11],[2.93,sign*46,flip*146,.34],
    [3.58,sign*(r===2?135:162),flip*66,.69],hit(4.37),
    [4.88,sign*216,-flip*54,.86],[5.55,sign*65,-flip*105,.44],
    [6.31,sign*-21,-flip*73,.17],[7.24,sign*85,8,.05],[8,sign*148,54,0]];
 }
 switch(r){
 case 3:return [[0,143,57,.05],[1.51,84,114,.05],[2.53,166,63,.26],
  [3.55,130,-97,.72],hit(4.43),[4.94,-5,-193,.85],[5.62,-78,-102,.47],
  [6.35,-15,-96,.24],[7.34,115,-29,.02]];
 case 4:case 13:return [[0,-73,76,.41],[.58,-47,158,.71],[1.45,x-19,y-9,.98],
  hit(2.14),[3.48,136,150,.76],[4.32,163,102,.49],[6,146,67,.1]];
 case 7:return [[0,25,-90,.32],[.54,148,-61,.66],hit(1.33),
  [2.19,244,39,.96],[3,158,72,.43]];
 case 8:return [[0,91,86,.44],[.72,180,46,.74],hit(1.36),
  [2.32,168,-71,.86],[3.32,-54,-65,.35],[4.3,105,26,.05]];
 case 9:{
   const loop=n.endsWith('_Loop'),[bx,by]=support(p,0,1,1);
   const core=[[0,94,69,.24],[.83,249,50,.8],[1.36,x,y],[2.14,92,-115,.82],
    [2.91,-248,-47,.85],[3.55,-135,35,.8],[4.07,132,73,.81],
    [4.65,bx,by],[5.26,214,45,.81],[6,94,69,.24]];
   return loop?core:[[0,152,56,0],...core.map(([t,...a])=>[t+1,...a]),[8,119,57,.06]];
 }
 case 16:return [[0,119,47,.13],[1.24,203,79,.91],[2.22,48,132,.8],
   [3.3,-224,93,.89],[4.16,-105,-92,.65],[5.02,-177,-166,.85],
   [5.69,-79,-216,.95],[6.23,75,-171,.8],[7,152,38,.17]];
 default:throw Error(n);
 }
}
function seafarer(n,r,p,count){
 // Hook holds the last point, not the centre of the returning effect.
 // A rip then loads the shoulder on that same line before drawing across.
 if(r>=18){
   switch(r){
   case 18:return [[0,220,7,.84],[.62,238,6,.97],[1.47,173,14,.82],
      [2.28,113,46,.64],[2.97,64,78,.41],[3.64,21,86,.25],[4.49,81,81,.14],[6,...guard,0]];
   case 19:return [[0,230,34,.84],[.62,244,33,.97],[1.43,178,6,.78],
      [2.33,109,-47,.57],[3.28,33,-91,.35],[4.08,68,-93,.23],[4.82,126,-51,.13],[6,...guard,0]];
   case 20:return [[0,23,-232,.84],[.55,20,-256,.97],[1.47,38,-153,.78],
      [2.39,71,-37,.53],[3.43,106,85,.31],[4.52,146,98,.17],[6,...guard,0]];
   case 21:return [[0,-3,222,.84],[.5,-1,240,.96],[1.48,2,181,.74],
      [2.37,38,103,.56],[3.52,119,12,.33],[4.43,116,-46,.18],[6,...guard,0]];
   case 22:return [[0,229,85,.87],[.64,246,84,.97],[1.7,165,62,.77],
      [2.51,113,8,.5],[3.48,62,-58,.34],[4.52,84,-77,.23],[5.54,132,-24,.09],[7,...guard,0]];
   }
 }
 const [x,y]=point(p,r),hit=t=>[t,x,y];
 if(n.endsWith(' Hook')){
   const end=r===3?[23,-232]:r===4?[-3,222]:r===7?[229,85]:r===1?[230,34]:[220,7];
   return [hit(0),[count*.27,x*.99,y*.99,.98],[count*.79,...end,.86],[count,...end,.84]];
 }
 switch(r){
 case 1:return [[0,152,54,0],[1.16,98,76,.03],[2.24,131,65,.13],[2.76,199,45,.58],
   [3.03,248,38,.92],hit(3.51),[4.32,231,37,.83],[5.17,182,21,.46],[6,149,47,0]];
 case 2:return [[0,155,41,0],[1.17,83,-38,.03],[2.12,117,-53,.13],[2.75,197,-14,.56],
   [3.04,234,5,.91],hit(3.51),[4.35,217,5,.83],[5.19,168,20,.45],[6,...guard,0]];
 case 6:return [[0,-98,38,0],[1.7,-131,57,.06],[2.74,-194,48,.48],
   [3.08,-244,36,.93],hit(3.56),[4.35,-221,31,.85],[5.4,-169,22,.45],[7.9,-110,52,0]];
 case 3:return [[0,148,56,0],[1.36,132,26,.04],[2.2,91,-92,.17],
   [2.72,45,-198,.59],[3.07,22,-259,.94],hit(3.52),[4.39,22,-242,.87],
   [5.42,6,-195,.57],[6.46,38,-96,.19],[7.95,...guard,0]];
 case 4:return [[0,10,208,.78],hit(.47),[1.42,0,236,.96],[2.26,4,227,.89],[3,7,212,.78]];
 case 7:return [[0,219,72,.81],hit(.5),[1.43,251,87,.96],[2.54,199,81,.76],[3,185,75,.69]];
 case 9:return [[0,107,13,.12],[1.32,76,-36,.16],[2.45,169,-120,.53],
   [3.64,242,-187,.86],hit(4.44),[5.21,371,-30,.98],[6.04,291,170,.94],
   [6.83,153,169,.69],[7.66,75,96,.37],[8.71,110,49,.18],[10,...guard,0]];
 default:throw Error(n);
 }
}
// The short preparatory cells between latch and tear are still loaded.
// Preserve projection until the native tear or a real cancellation.
const tension={'Slash Tear Antic':[2,'AlternateSlashObject',[220,7]],
 'SlashAlt Tear Antic':[1,'NormalSlashObject',[230,34]],
 'Dash Attack Tear Antic':[7,'DashStab',[229,85]]};
function extend(meta,sea,ranges,specs,append){
 assert.equal(meta.gameVersion,sea.gameVersion);
 assert.equal(specs.length,72);
 let sizes={};
 for(const [id,n,route,count,fps,lib,,ref] of specs){
   const crest=groups[id],family=owner[id],set=family==='Seafarer'?sea:meta;
   const data=set.clips.find(c=>c.library===lib&&c.name===n);
   assert(data&&data.totalFrames===count&&Math.abs(data.fps-fps)<.001,n);
   let c=data;
   if(n==='Revenge Slash'){
     const ids=ranges.Witch.Revenge.bodyIDs;
     assert.deepEqual(ids,[59,60,61,62,11,64,12]);
     assert.deepEqual(c.frames.map(f=>f.index),[4,6]);
     // These five cells have a collection and a valid spriteId but no
     // sprite name. Never treat them as wildcard names on another crest.
     c={...data,frames:ids.map((k,i)=>data.frames.find(f=>f.index===i)||{index:i,sprite:'@Whip/'+k})};
   }
   const [r,key]=family==='Seafarer'&&tears[n]||[route,ref];
   sizes[crest]=(sizes[crest]||0)+1;
   if(family==='Seafarer'&&tension[n]){
     const [held,slot,[x,y]]=tension[n];
     append(crest,c,held,slot,[[0,x,y,.84],[count*.53,x-5,y+2,.82],[count,x,y,.84]],null);
     continue;
   }
   if(!r){
     const act=n.startsWith('Bind')?'Bind':n.endsWith(' Charge')?'Charge':
       /Recover|Followup|Cancel/.test(n)?'Recovery':'LungePrep';
     append(crest,c,0,null,null,null,act);continue;
   }
   const p=ranges[family][key];
   const plan=family==='Toolmaster'?architect:family==='Witch'?witch:seafarer;
   const knots=plan(n,r,p,count);
   const timed=r!==9&&!n.endsWith(' Hook')&&!n.startsWith('Drill Grind')&&!n.endsWith(' Recovery');
   const light=timed?{rate:p.fps,effect:p.effect,start:0}:null;
   if(timed)assert(p.effect&&p.frames.some(f=>f.ink)&&p.fps>0,n);
   const parts=r===9?[support(p)[0],p.parts.length>1?support(p,0,1,1)[0]:0]:[0,0];
   const aim=r===9?{...p,pos:[0,0],angle:0,scale:[1,1]}:p;
   append(crest,c,r,key,knots,light,'Attack',null,{profile:aim,parts});
 }
 assert.deepEqual(sizes,{Architect:17,Witch:20,Seafarer:31,PoweredDash:1,OldDrill:2,OldLash:1});
}
module.exports={extend};
