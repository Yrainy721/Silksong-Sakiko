'use strict';
// Only native character tracks. Body sprites can have the same names as a
// different library, so the clip name alone never selects a replacement.
const assert=require('node:assert/strict');
const sequences={
  Listen:['Turn Back Three Quarter','Turn Back Three Quarter EndToIdle','Turn Back Three Quarter End',
    'LookDown Slight','LookDown Slight End','LookingUp','Look Up Half Flinch','Idle Hurt NoNeedle',
    'Idle Hurt Talk Backward','Idle Hurt Talk','Idle Hurt Listen','Idle Hurt Talk Turn Backward',
    'Idle Hurt Talk Turn Forward','Idle Hurt Listen Backward','Hurt Talk Up','Hurt Listen Up',
    'Hurt Listen Down','Hurt Talk Down','Idle Hurt Listen Windy','Idle Hurt Talk Windy','Hurt Talk Up Windy'],
  Kneel:['Kneeling','Abyss Kneel','Abyss Kneel Idle','Abyss Kneel Turn Back','Abyss Kneel Back Idle',
    'Abyss Kneel Back Talk','Abyss Kneel to Stand','Abyss Kneel TurnToIdle','Kneel Front',
    'Kneel Front Talk','Kneel Front End','Kneel Front Hurt','Kneel Front End Hurt',
    'CollectToWound','DropToWounded'],
  Prostrate:['Prostrate','Prostrate Rise','Prostrate NoNeedle','Prostrate Rise NoNeedle',
    'ProstrateRiseToWound','FallToProstrate','ProstrateRiseToKneel','Kneel To Prostrate',
    'Prostrate Rise Slow','ProstrateRiseToKneel NoLoop'],
  Votive:['Weaver Pray','Weaver Pray Prepare','Weaver Pray Prepare Front','Weaver Pray End',
    'Collect Heart Piece','Collect Heart Piece End','Collect Memory Orb','Crest Shrine Powerup Loop',
    'Give Dress','Give Dress Idle'],
  Journey:['Bellway Call','Into Steer','Bay Ship Escape','Bay Ship Escape Land']
};
const routes=new Map();
for(const [kind,list] of Object.entries(sequences))for(const name of list){
  assert(!routes.has(name),name);routes.set(name,kind);
}
const families=new Map([
 ['Hornet NeedolinWindy','Music'],['Crest Get Anim','Shrine'],['Phantom Anim','Phantom'],
 ['Weaver WebShot Scene Anim','House'],['Belltown House Anim','House'],['Hornet Bar Anim','House'],
 ['Dice Game Anim','Dice'],['Tavern Dice Game Anim','Dice'],
 ['Coral Tendril Anim','Caught'],['Swamp Barnacle Anim','Caught'],['Mite Trap Anim','Caught'],
 ['Hornet Strung Up Anim','Caught'],['Hornet Tied Up Anim','Caught'],['Slab Cloak Scene Anim','Slab'],
 ['Lost Lace Anim','Abyss'],['Silk Boss Anim','Cradle'],['Crest Get Seafarer Anim','Voyage']
]);
const states=[...Object.keys(sequences),'Caged','Uncloaked','Shrine','Phantom','House','Dice',
    'Caught','Slab','Abyss','Cradle','Voyage','Bell','Summit','Dive','ThreadCatch',
    'CrossCut','Angel','SilkCatch','Crystal','Fatal','HeartBreak',
    'RedFall','BeastMemory','Palace','Roots','Sewing','Hive','Ritual','Captive'];
function bareKind(name,classify){
 if(name.startsWith('Caged '))return 'Caged';
 if(name==='Copy of Walljump Somersault')return 'Roll';
 if(name==='Hurt Listen Up Windy')return 'Listen';
 if(['Slash','SlashAlt','UpSlash','Wall Slash','DownSpike Antic','DownSpike','Dash Attack'].includes(name))return 'Uncloaked';
 return classify(name);
}
// SpriteRenderer sequences have no tk2d clip on the main player. Index
// the registration metadata only. No image bytes are read or packed.
function markers(source,entry,lace){
 const out=[];
 function series(move,group,rows,w,h){
   rows=rows.sort((a,b)=>a[1]-b[1]);
   assert(rows.length>0&&rows.length<120);
   rows.forEach(([s,i],j)=>assert.equal(i,j,s));
   out.push({name:group,move,stage:'SpriteRenderer',dagger:false,route:0,frames:rows.map(v=>v[0]),
              fps:1,wrap:2,loop:0,rect:[w,h]});
 }
 for(const [group,move,off] of [['diving_bell_bench_grab','Bell',1],['summit_hornet','Summit',0],['peak_needolin_look','Music',0]]){
   const rows=Object.entries(source).filter(([,o])=>o[0]===group);
   const [,,w,h]=rows[0][1];
   for(const [,x] of rows)assert.deepEqual([x[2],x[3],x[8],x[9]],[w,h,64,[.5,.5]]);
   series(move,group,rows.map(([s,v])=>[s,v[1]-off]),w,h);
 }
 for(const group of ['hornet_last_dive','hornet_last_dive_kick']){
   const rows=Object.keys(entry.metrics).filter(s=>s.slice(0,-4)===group).map(s=>[s,Number(s.slice(-4))]);
   series('Dive',group,rows,entry.width,entry.height);
 }
 const names=[...new Set(lace.grab.keys.map(row=>row[1]).filter(Boolean))].sort();
 series('ThreadCatch','black_thread_catch_hornet',names.map((s,i)=>[s,i]),lace.grab.width,lace.grab.height);
 assert.equal(out.reduce((n,c)=>n+c.frames.length,0),81);
 return out.concat(require('./combat-pictures.cjs').combatPictures(source),
                   require('./memory-pictures.cjs').memories(source));
}
module.exports={states,routes,families,bareKind,markers};
