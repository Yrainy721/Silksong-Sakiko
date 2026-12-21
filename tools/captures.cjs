'use strict';
// All coordinates are 64 px/unit, +Y down in the source cell, BEFORE the
// actor's flip. A contour is a list of [row, left, right] measurements.
// Only the interval between the two edges is replaced. The other pixels
// still belong to the game's own material (including the animated shader).
const assert=require('node:assert/strict');
function plate(c){
 const {id,box:[ox,oy,w,h],marks}=c,g=id[0],i=Number(id.slice(1));
 const visible=(x,y,roll,scale,face,cut=[],stop=null,mode=cut.length?2:1)=>{
   const edges=cut.map(([r,l,b])=>[r,Math.max(0,l),Math.min(w,b)]);
   assert([x,y,scale,roll,face].every(Number.isFinite)&&Math.abs(face)===1&&scale>0&&scale<=1.2,id);
   assert(x>=0&&x<=w&&y>=0&&y<=h,id);
   assert(mode<2||edges.length>=2,id);
   edges.forEach(([r,l,b],j)=>assert(r>=0&&r<=h&&l<=b&&(!j||r>edges[j-1][0]),id+' row '+r));
   return {i,mode,anchor:[x+ox,y+oy],roll:roll*face,scale,face,stop:stop==null?999:stop-y,box:c.box,edges};
 };
 const clear=()=>visible(0,0,0,1,1,[],null,0);
 const hole=(x1,y1,x2,y2)=>[[y1,x1,x2],[y2,x1,x2]];
 const fold=(x,y,scale,face,lines)=>visible(x,y,0,scale,face,lines,null,3);
 const a=marks.light,b=marks.red;
 switch(g){
 case 'V':case 'G':{
   // Projectile and vomit receivers are independent, actor-only renderers.
   // The N set has a shorter shake loop, and the gull reuses a landing cell.
   const n=g==='V'&&i>=16?i-16:i;
   if(n>=16){
     const r=[-24,24,64,63,65,64,62,45,52][n-16];
     return visible(a[4]-(n>=18?14:0),a[5]+(n>=18?9:13),r,.79,-1);
   }
   if(n<5)return visible(a[4]-(n>=2?15:0),a[5]+(n>=2?2:10),[-24,21,78,85,81][n],.83,-1);
   // Settle against one floor plane across all the shake and land loops.
   return visible(a[4],a[5]+(n===5?1:6),n===5?-25:n===6?-12:n>=13?[12,6,-11][n-13]:-4,.82,-1);
 }
 case 'C':{
   if(i===3)return clear(); // empty barrel is shared by both entrances
   const n=i%4,dir=i<4?1:-1;
   const rim=[111,127,89,0,108,124,89][i],cut=hole(0,0,w,rim);
   if(n===2)return fold(i===2?62:49,80,.85,dir,cut);
   // The second drawing is already head first inside the cannon.
   return visible(n? (i===1?69:44):(i===0?92:48),rim-(n?6:36),
                  (n?151:66)*dir,.67,dir,cut,rim+1);
 }
 case 'L':{
   const x=[104,77,91,104,99,97][i],y=[77,76,75,55,64,59][i];
   const cut=i===0?[[0,42,147],[78,53,149],[111,59,161],[145,89,154]]:
               [[0,a[0]-13,a[2]+12],[67,a[0]-9,a[2]+7],[b[3]+9,b[0]-6,b[2]+6]];
   return visible(x,y,[-14,-16,8,23,13,20][i],.77,-1,cut,b[3]+10);
 }
 case 'M':{
   const x=[109,149,83,83,91,87][i],y=[76,87,81,78,73,78][i];
   const cut=i===0?[[0,29,147],[62,48,167],[106,66,184],[148,85,180]]:
             i===1?[[0,110,211],[92,96,184],[121,78,206],[147,78,201],[159,89,175]]:
                  [[0,42,146],[77,55,114],[95,54,111],[b[3]+9,b[0]-5,b[2]+7]];
   return visible(x,y,[-30,25,12,11,15,14][i],.79,-1,cut,b[3]+10);
 }
 case 'J':{
   if(i>=4)return clear();
   const x=[83,91,82,112][i],y=[149,147,144,239][i];
   const cut=[[[103,45,126],[167,19,129],[244,14,129],[265,21,113]],
              [[91,46,136],[148,33,139],[208,19,119],[258,16,98]],
              [[88,36,131],[143,20,131],[238,11,105],[247,17,96]],
              [[151,22,114],[216,19,136],[285,47,157]]][i];
   return visible(x,y,[6,19,23,113][i],.71,1,cut,[267,259,249,285][i]);
 }
 case 'B':{
   const n=i%6;
   if(n===0)return clear(); // includes the pearl, never a body
   if(n===3||n===4)return fold(b[4],b[5],n===3?.8:.94,1,
                   [[b[1]-6,b[0]+6,b[2]-6],[b[5],b[0]-7,b[2]+7],[b[3]+5,b[0]-5,b[2]+6]]);
   const lines=n===1?[[91,199,302],[110,174,307],[116,89,304],[132,87,300],[155,97,289],[165,171,231]]:
            n===2?[[116,167,242],[128,104,267],[172,86,289],[198,98,288],[209,195,280]]:
                  [[80,228,297],[125,198,294],[144,105,285],[185,116,269],[193,147,242]];
   return visible(n===5?224:216,n===1?132:n===2?164:149,n===1?85:n===2?110:46,.74,1,lines,n===1?165:n===2?210:193);
 }
 case 'T':{
   // Only the skirt, legs and needle used to protrude from the teeth.
   const tooth=[124,149,143,140][i];
   return fold(b[4],tooth+14,1.05,i===1?-1:1,
               [[tooth-9,b[0]-4,b[2]+7],[b[3]+7,b[0]-19,b[2]+10],[b[3]+20,0,b[2]+16],[h,0,b[2]+22]]);
 }
 case 'H':{
   const l=[[0,0,97],[70,0,94],[112,0,91],[135,0,164],[158,0,161],[206,0,147],[h,0,169]];
   return visible(65,i?105:101,5,.82,-1,l);
 }
 case 'S':{
   const [x,y,r,cut]=[
     [315,72,10,[[0,239,410],[94,238,401],[135,246,360],[153,312,352]]],
     [304,51,-72,[[0,229,423],[82,218,428],[105,302,402],[140,330,370]]],
     [435,64,-43,[[0,365,528],[77,376,538],[145,396,531],[162,412,493]]],
     [439,59,-45,[[0,369,518],[78,396,517],[131,420,514]]],
     [434,85,7,[[0,400,489],[77,401,504],[146,409,525],[180,427,502]]],
     [438,66,27,[[0,391,512],[76,393,504],[155,406,506]]],
     [443,63,24,[[0,396,509],[86,389,516],[172,414,511]]],
     [441,65,23,[[0,391,507],[80,390,516],[173,410,510]]]
   ][i];
   return visible(x,y,r,.79,-1,cut);
 }
 case 'F':{
   if(i===3||i===4)return clear(); // the two empty shears strikes
   const [x,y,r,cut]=[
     [81,102,25,[[0,0,145],[98,0,119],[171,0,105],[h,20,89]]],
     [126,97,-23,[[0,56,185],[118,72,159],[147,68,197],[178,62,199],[h,57,105]]],
     [137,131,-53,[[68,52,105],[124,84,176],[138,98,216],[166,110,219],[212,125,226]]],
     null,null,
     [126,145,20,[[65,96,173],[140,86,158],[185,64,179],[225,66,179]]],
     [171,125,43,[[68,174,243],[141,121,236],[175,95,202],[216,108,183]]],
     [174,144,51,[[86,173,255],[142,125,250],[173,101,204],[217,110,197]]],
     [152,214,-5,[[157,123,181],[208,105,192],[277,108,201]]],
     [151,219,-6,[[171,127,166],[204,116,192],[278,109,206]]]
   ][i];
   return visible(x,y,r,.78,i<3?-1:1,cut,i>=8?Math.min(h,y+106):null);
 }
 case 'W':{
   if(i<4){
     const x=[249,286,292,312][i],y=[174,215,222,206][i];
     return visible(x,y,22,.84,-1,[[y-86,x-46,w],[y-5,x-49,w],[b[1]-4,x-73,w],[h,i===3?188:134,w]]);
   }
   if(i===4)return visible(291,181,21,.8,-1,[[91,313,w],[161,251,w],[219,215,w],[h,116,w]]);
   if(i<8)return visible(a[4]-13,a[5]+8,34,.76,1,
                [[a[1]-9,a[0]-3,w],[a[3]+6,b[0]-12,w],[b[3]+5,b[0]-10,b[2]+21],[h,b[0]-3,b[2]-5]],b[3]+10);
   const x=a[4],y=a[5],stop=i===8?205:a[3]+12;
   const cut=[[a[1]-9,x-32,i>=17?a[2]+9:x+23],[y,a[0]-11,a[2]+13],[a[3]+6,a[0]-6,a[2]+7]];
   if(i===8)cut.push([204,213,283]);
   // When fully wrapped only the face remains outside the coils.
   return visible(x-5,y+2,[99,112,157,139,125,126,127,118,107,79,67][i-8],.7,1,cut,stop);
 }
 case 'D':{
   const [x,y,r,cut]=[
     [78,75,10,[[0,0,136],[105,0,113],[149,0,121],[h,0,138]]],
     [133,77,-19,[[0,56,171],[94,58,164],[124,53,205],[171,53,220],[h,51,217]]],
     [82,174,-88,[[126,0,150],[136,0,185],[180,0,202],[186,0,w],[h,0,w]]],
     [78,223,-88,[[177,0,164],[216,0,183],[227,0,201],[234,0,w],[h,0,w]]],
     [79,222,-83,[[175,0,172],[211,0,192],[217,0,w],[h,0,w]]],
     [75,286,-108,[[196,82,146],[236,46,169],[265,0,183],[h,0,190]]],
     [76,90,-94,[[31,0,151],[62,0,190],[123,0,192],[h,0,200]]],
     [76,127,-105,[[65,0,144],[92,0,183],[h,0,195]]],
     [77,137,-105,[[66,0,134],[95,0,189],[h,0,211]]]
   ][i];
   return visible(x,y,r,.78,-1,cut,i>=5?h:null);
 }
 case 'P':{
   const [x,y,r,cut]=[
     [111,68,-18,[[0,49,w],[39,58,w],[71,87,w],[140,112,w],[174,147,w]]],
     [202,72,86,[[9,133,w],[28,106,w],[103,101,w],[h,140,w]]],
     [187,68,90,[[5,105,w],[31,81,w],[93,81,w],[128,103,w]]],
     [183,58,84,[[1,100,w],[24,79,w],[94,80,w],[117,125,w]]],
     [146,76,14,[[0,108,w],[89,112,w],[103,81,w],[h,79,w]]],
     [203,58,63,[[1,151,w],[46,97,w],[113,83,w],[157,157,w]]]
   ][i];
   return visible(x,y,r,.77,1,cut,i===5?h:null);
 }
 case 'R':{
   const x=[194,160,169,149][i],y=[140,132,141,143][i];
   return visible(x,y,62,.8,1,[[y-55,x-20,w],[y-31,x-44,w],[y-15,x-81,w],
                     [y+47,x-87,w],[h,0,x+10]]);
 }
 default:throw Error('Unknown capture '+id);
 }
}
function register(index){
 const {cells,clips}=index;
 assert.deepEqual([clips.length,Object.keys(cells).length,clips.reduce((n,c)=>n+c.frames.length,0)],[35,163,198]);
 const tracks=clips.map(c=>{
   const a=c.frames.map(k=>cells[k]),collection=a[0].collection;
   assert(a.every(t=>t.collection===collection&&t.id[0]===c.group));
   assert([0,1,2].includes(c.wrap)&&c.loop>=0&&c.loop<a.length);
   return {name:c.name,move:'Captive',stage:c.library,dagger:false,route:0,
     frames:a.map(v=>v.name),fps:c.fps,loop:c.loop,wrap:c.wrap,
     capture:{group:c.group,collection,cells:a.map(plate)}};
 });
 return tracks;
}
function write(c,{str,byte,f}){
 str(c.collection);byte(c.group.charCodeAt(0));
 for(const k of c.cells){
   byte(k.i);byte(k.mode);if(!k.mode)continue;
   [...k.anchor,k.roll,k.scale,k.face,k.stop,...k.box].forEach(f);
   byte(k.edges.length); for(const edge of k.edges)edge.forEach(f);
 }
}
module.exports={register,write,plate};
