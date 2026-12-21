'use strict';
// Only registration data, expressed in the untrimmed Unity sprite rectangle.
// These are body cells, not timelines. A held/skipped cell belongs to the game.
// The two long slash streaks have different PPU and never enter this table.
const assert=require('node:assert/strict');
const bodies=[
  ['Hornet_parry_stab_cross_slash','CrossCut',28,[
    ["0000",1637,319,902,182],
    ["0006",1637,319,826,165]
  ]],
  ['BA_hornet_dummy_','Angel',28,[
    ["01",381,249,158,91],
    ["02",381,249,151,102],
    ["03",687,542,310,243],
    ["04",687,542,310,242],
    ["05",687,542,310,242]
  ]],
  ['lense_death_','Angel',30,[
    ["01",306,321,201,131],
    ["02",306,321,201,132],
    ["03",306,321,201,132],
    ["04",306,321,202,132]
  ]],
  ['BA_hornet_death_final_','Angel',30,[
    ["01",454,409,266,202],
    ["02",422,318,254,152],
    ["03",406,296,244,145]
  ]],
  ['Beast_Slash_Hornet','SilkCatch',24,[
    ["0000",306,321,180,145],
    ["0001",306,321,180,144],
    ["0002",306,321,180,144],
    ["0003",306,321,181,144]
  ]],
  ['Frost_Death','Crystal',12,[
    ["0000",306,321,123,129],
    ["0001",306,321,119,133],
    ["0002",306,321,117,137],
    ["0003",306,321,116,140],
    ["0004",306,321,115,141],
    ["0005",306,321,115,141],
    ["0006",306,321,115,142],
    ["0007",306,321,115,141],
    ["0008",306,321,115,142],
    ["0009",306,321,115,142],
    ["0010",306,321,110,126]
  ]],
  ['Hornet_Cloakless_Frost_Death','Crystal',12,[
    ["0000",306,321,126,133],
    ["0001",306,321,122,135],
    ["0002",306,321,114,139],
    ["0003",306,321,114,139],
    ["0004",306,321,115,139],
    ["0005",306,321,115,140]
  ]],
  ['Hornet_death','Fatal',16,[
    ["0000",306,321,110,125],
    ["0001",306,321,107,129],
    ["0002",306,321,105,133],
    ["0003",306,321,104,136],
    ["0004",306,321,146,104],
    ["0005",306,321,188,140],
    ["0006",306,321,192,137],
    ["0007",306,321,195,135],
    ["0008",306,321,190,139]
  ]],
  ['cursed_death','Fatal',15,[
    ["0000",491,471,224,207],
    ["0001",491,471,227,219],
    ["0002",491,471,211,220],
    ["0003",491,471,238,179],
    ["0004",491,471,293,206],
    ["0005",491,471,287,210],
    ["0006",491,471,294,206],
    ["0007",491,471,284,212]
  ]],
  ['heart_death_hornet','HeartBreak',15,[
    ["0000",866,301,432,156],
    ["0001",866,301,453,149],
    ["0002",866,301,472,150],
    ["0003",866,301,399,144],
    ["0004",866,301,405,145],
    ["0005",866,301,405,145],
    ["0006",866,301,404,145]
  ]]
];
function combatPictures(source){
 const pictures=[],keys=new Set();
 for(const [name,move,fps,rows] of bodies){
   const frames=[],pins=[];
   for(const [suffix,w,h,x,y] of rows){
     const id=name+suffix;
     assert(!keys.has(id)&&x>0&&x<w&&y>0&&y<h,id);
     keys.add(id);
     if(source[id]){
       const data=source[id];
       assert.deepEqual([data[2],data[3],data[8],data[9],...data[10]],[w,h,64,[.5,.5],x,y],id);
     }
     frames.push(id);pins.push([w,h,x,y]);
   }
   pictures.push({name,move,stage:'SpriteRenderer',dagger:false,route:0,frames,
     fps,wrap:2,loop:0,rect:pins[0].slice(0,2),pins});
 }
 assert.equal(keys.size,59);
 return pictures;
}
module.exports={combatPictures};
