'use strict';
// Body-only registration in source pixels. The scene controls all timing,
// including repeated frames, invisible intervals and independent effects.
const assert=require('node:assert/strict');
const extra={
  death_cutscene_hornet0000:[381,249,213,137],
  death_cutscene_hornet0001:[381,249,211,137],
  death_cutscene_hornet0005:[381,249,227,142],
  hornet_heart_grab_land0000:[381,249,201,179],
  hornet_heart_grab_land0001:[381,249,202,167],
  hornet_heart_grab_land0002:[381,249,204,139],
  hornet_heart_grab_land0003:[381,249,204,139],
  hornet_heart_grab_land0004:[381,249,203,139],
  hornet_heart_grab_land0005:[381,249,203,136],
  hornet_heart_grab_land0006:[381,249,203,136],
  hornet_heart_grab_land0007:[381,249,203,137],
  hornet_heart_grab_land0008:[381,249,203,137],
  hornet_heart_grab_land0009:[381,249,203,136],
  hornet_heart_grab_land0010:[381,249,204,145],
  hornet_heart_grab_land0011:[381,249,178,122],
  hornet_heart_grab_land0012:[381,249,170,113],
  hornet_heart_grab_land0013:[381,249,191,72],
  weaver_hornet_sew0000:[381,249,201,162],
  weaver_hornet_sew0001:[381,249,201,164],
  weaver_hornet_sew0002:[381,249,199,164],
  weaver_hornet_sew0003:[381,249,198,164],
  weaver_hornet_sew0004:[381,249,197,163],
  weaver_hornet_sew0005:[381,249,199,162],
  weaver_hornet_sew_ending0000:[375,299,195,200],
  weaver_hornet_sew_ending0001:[375,299,194,194],
  weaver_hornet_sew_ending0002:[375,299,192,190],
  weaver_hornet_sew_ending0003:[375,299,189,154],
  weaver_hornet_sew_ending0004:[375,299,190,154],
  weaver_hornet_sew_ending0005:[375,299,191,156],
  weaver_hornet_sew_ending0006:[375,299,186,165],
  weaver_hornet_sew_ending0007:[375,299,174,151],
  weaver_hornet_sew_ending0008:[375,299,164,150],
  weaver_hornet_sew_ending0009:[375,299,172,115]
};
const tracks=[
 ['Hornet_red_memory_fall','RedFall',15,5],
 ['Hornet_red_memory_beast_watch','BeastMemory',12,7],
 ['hornet_red_memory_beast_end','BeastMemory',12,9],
 ['red_memory_palace_hornet','Palace',11,20],
 ['hornet_root_transform','Roots',13,10],
 ['weaver_hornet_idle','Sewing',12,6],
 ['weaver_hornet_sew','Sewing',12,6],
 ['weaver_hornet_sew_ending','Sewing',12,10],
 ['death_cutscene_hornet','Hive',15,3],
 ['hornet_heart_grab_land','Hive',14,14],
 ['Hornet_Ritual','Ritual',12,28],
 ['Hornet_Ritual_hazed','Ritual',12,6],
 ['Hornet_Ritual_end','Ritual',12,10]
];
function memories(source){
 const images=new Map(Object.entries(extra));
 for(const [name,[g,i,w,h,l,t,r,b,ppu,pivot,centre]] of Object.entries(source)){
   if(!tracks.some(v=>v[0]===g))continue;
   assert.deepEqual([ppu,pivot],[64,[.5,.5]]);
   assert(!images.has(name));images.set(name,[w,h,...centre]);
 }
 const keys=new Set();
 const rows=tracks.map(([name,move,fps,count])=>{
   const haze=name.endsWith('_hazed');
   const prefix=haze?name.slice(0,-6):name;
   const pattern=new RegExp('^'+prefix+'[0-9]{4}'+(haze?'_hazed':'')+'$');
   const frames=Array.from(images.keys()).filter(k=>pattern.test(k)).sort();
   assert.equal(frames.length,count,name);
   const pins=frames.map(k=>{
     assert(!keys.has(k),k);keys.add(k);
     const [w,h,x,y]=images.get(k);
     assert(x>0&&x<w&&y>0&&y<h,k);return [w,h,x,y];
   });
   return {name,move,stage:'SpriteRenderer',dagger:false,route:0,frames,fps,wrap:2,loop:0,
           rect:pins[0].slice(0,2),pins};
 });
 // The blank palace cell has no actor. Never substitute a new visible frame.
 assert(!keys.has('red_memory_palace_hornet0005'));
 assert.equal(images.size,134);assert.equal(keys.size,images.size);
 return rows;
}
module.exports={memories};
