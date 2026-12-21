'use strict';
// Hand-authored icon cells. No game sprites or HUD texture sheets are copied.
const {canvas}=require('./model.cjs');
const {Path2D,createCanvas}=canvas;
function keyboard(){
 const sheet=createCanvas(1024,1024),g=sheet.getContext('2d');
 g.lineJoin='round';g.lineCap='round';
 const ink='#171425',ice='#eff7ff',gold='#efcb85',silk='#bbd7fa';
 function slot(i,fn){g.save();g.translate((i%8)*128,Math.floor(i/8)*128);fn();g.restore()}
 function draw(d,paint,outline,width=2.25){
   const path=new Path2D(d);
   if(paint){g.fillStyle=paint;g.fill(path,'evenodd')}
   if(outline){g.lineWidth=width;g.strokeStyle=outline;g.stroke(path)}
 }
 function both(fn){for(const dir of [-1,1]){g.save();g.translate(64,0);g.scale(dir,1);g.translate(-64,0);fn(dir);g.restore()}}
 function oval(x,y,w,h,c){g.fillStyle=c;g.beginPath();g.ellipse(x,y,w,h,0,0,2*Math.PI);g.fill()}
 function star(x,y,w,h,c){g.save();g.translate(x,y);g.scale(w,h);draw('M0 -1Q.12 -.1 1 0Q.12 .1 0 1Q-.12 .1 -1 0Q-.12 -.1 0 -1Z',c);g.restore()}
 function ramp(y1,y2,...colors){let v=g.createLinearGradient(0,y1,0,y2);colors.forEach((c,i)=>v.addColorStop(i/(colors.length-1),c));return v}
 function head(kind,pose){
   let dim=pose===3||pose===5;
   const [hair,base,end,trim,eye,shade]=dim?
     ['#626686','#373951','#29283e','#77748c','#7b8196','#242236']:[
     ['#e9f5ff','#abbdec','#8981b3','#f9d28b','#ffd676','#935229'],
     ['#f2ffff','#77e4ff','#3972c1','#b0fffa','#abffff','#2066ad'],
     ['#fff4cc','#ffd059','#bb653a','#fff4b1','#ffcc36','#95432c'],
     ['#bbfff8','#63bddb','#405598','#f8e095','#7befff','#3746ab']
   ][kind];
   // The tips of the horns and the two long locks remain legible at 42 px.
   const key=dim?'#1b182a':'#18162a',rim=dim?'#65617c':kind===0?'#dad9ff':hair;
   if(pose===6){g.translate(4.48,4.48);g.scale(.93,.93)}
   const hairPaint=ramp(30,116,hair,base,end);
   both(()=>{
     draw('M52 47Q25 37 20 74C18 91 9 87 14 102L10 107Q19 119 32 108Q30 115 24 117Q40 125 52 108L60 65Z',hairPaint,key,3.3);
     draw('M18 102Q24 108 32 91Q27 109 18 102',dim?base:hair);
     draw('M24 67L10 71L14 85L24 82L22 96L33 84L31 66Z',key,key,2.6);
     draw('M11 71L20 73L17 80',dim?base:'#434265');
   });
   draw('M64 27C4 25 9 94 39 111Q64 125 89 111C119 94 124 25 64 27Z',ramp(59,116,dim?'#38354e':'#eac3b8',dim?'#302e44':'#fff1d9',dim?'#272539':'#ffeedc'),key,3.5);
   both(()=>{
     // Curled, ridged ram horns dip away from the forehead and turn back up.
     draw('M53 37C44 6 27 2 17 9Q4 16 10 35C14 48 6 47 5 40C-1 52 17 61 22 47C26 35 16 28 22 24Q28 18 35 47Z',key,rim,4.7);
     draw('M53 37C44 6 27 2 17 9Q4 16 10 35C14 48 6 47 5 40C-1 52 17 61 22 47C26 35 16 28 22 24Q28 18 35 47Z',ramp(5,53,dim?'#39364d':'#665878','#29253e','#151625'),key,3.1);
     draw('M48 25Q39 26 33 38M40 15Q32 17 29 26M28 7Q21 12 22 22M12 15Q19 16 20 24M9 30Q16 33 21 29M12 39L21 38',null,key,2.5);
     draw('M16 12Q25 3 39 16L27 12L23 17Z',dim?base:'#a193ac');
     draw('M4 40Q7 47 14 45L14 53Q4 53 4 40Z',trim,key,1.8);
   });
   // Pointed fringe and the dark central ribbon are taken from the stage rig.
   draw('M64 26C34 24 16 46 21 74L29 91L32 65L49 50L46 66L58 61L61 67L85 66L82 54L99 70L100 86Q114 72 105 52Q96 27 64 26Z',hairPaint,key,2.9);
   both(()=>{
     draw('M43 34Q22 48 21 79Q19 108 36 112Q27 106 33 83Q36 60 48 46',hairPaint,key,2.6);
     draw('M35 48L32 60L36 63L40 54L40 48Z',trim,key,1.9);
     oval(32,64,2.2,2.7,dim?base:ice);
     draw('M28 67Q23 83 29 97Q26 83 31 70Z',dim?base:hair);
     draw('M35 70Q42 68 51 70',null,dim?base:'#98635d',1.9);
     if(!dim)oval(39,95,6,2.9,'#f9aea26b');
     if(pose===2||pose===4||dim){
       draw('M34 82Q45 91 56 85Q44 96 34 82Z',key,key,2.2);
       if(dim)draw('M37 88L41 91',null,trim,1.6);
     }else{
       g.save();if(pose===1){g.translate(0,48);g.scale(1,.46)}
       oval(46.5,84,10.5,11,'#fffdfa');
       oval(47.2,84,8.7,11,ramp(75,94,'#423342',shade,eye));
       oval(47,82,3.25,6.3,'#47303c');
       oval(47.6,91,5.3,2.9,eye);oval(43.7,79,3.2,3.2,'white');oval(51,87,1.35,1.35,ice);
       draw('M34 77L31 72Q35 75 39 74Q47 72 57 75L58 78Q44 76 38 80L36 87L33 82Z',key,key,1.4);
       draw('M39 93Q47 98 54 92',null,'#765444',1.45);
       g.restore();
     }
   });
   draw('M55 26Q62 35 61 50L70 60L75 38L68 26Q63 24 55 26Z',dim?'#252438':'#55506c',key,1.6);
   draw('M64 42Q56 34 53 46Q53 52 57 52Q54 43 60 46L61 57L65 63L69 56L69 46Q75 43 72 52Q77 51 76 44Q74 35 64 42Z',trim,key,2.1);
   draw('M59 102Q64 104 69 102',null,dim?'#9489ae':'#764e4b',1.95);
   if(!dim){oval(48,39,2.5,4,'#ffffffc0');oval(84,39,2,3.6,'#ffffffb0')}
   if(pose===5||pose===7){
     for(const [x,y,a] of [[16,95,1],[108,70,.7],[92,108,.9],[29,26,.58]]){
       star(x,y,8*a,14*a,pose===5?'#adb4e9':trim);star(x,y,4*a,7*a,ice)
     }
   }
 }
 for(let i=0;i<32;i++)slot(i,()=>head(i>>3,i%8));
 // Each played key follows exactly one native silk chunk.
 for(let index=32;index<48;index++)slot(index,()=>{
   let step=(index-32)%8,black=index<40,lit=step===4,draining=step>5;
   let glow=lit?'#fff5c4':ice,edge=lit?'#a1edff':'#9daddb';
   if(lit){g.shadowColor='#8fddff';g.shadowBlur=9}
   let top=[81,51,27,11,7,14,40,79][step];
   draw('M9 '+top+'H119V108Q119 121 104 121H24Q9 121 9 108Z',ramp(top,122,lit?'#b3e3ff':silk,glow,edge),ink,4);
   g.shadowBlur=0;
   if(black&&top<66)draw('M70 '+top+'H118V62L111 67H70Z',ramp(top,67,'#28283c','#1c2033','#524e73'),ink,2);
   draw('M18 '+(top+3)+'V110Q18 114 28 114H103',null,glow,4);
   if(lit||draining)draw('M12 107H116',null,lit?gold:ice,7);
 });
 slot(48,()=>{
   draw('M3 29H125V99H3Z',ramp(31,99,'#34335a','#151427','#272b49'),ink,4);
   draw('M3 32H125M3 96H125',null,'#b18b61',3);
   draw('M3 39H125M3 90H125',null,'#62648d',2);
 });
 slot(49,()=>{
   draw('M52 4L74 14L65 24L85 48L111 64L85 80L65 104L74 114L52 124L35 106Q53 66 35 22Z',ramp(4,124,'#8b86ad','#292841','#6e6d94'),ink,6);
   draw('M54 10L46 25Q61 64 46 103L54 117M64 30L91 64L64 98',null,gold,5);
   draw('M72 40L88 64L72 88L55 64Z',silk,ink,4);draw('M72 53L78 64L72 75L66 64Z',ice);
 });
 slot(50,()=>{
   both(()=>draw('M64 4L26 19Q50 64 26 109L64 124',null,ink,12));
   both(()=>draw('M64 4L26 19Q50 64 26 109L64 124',null,gold,5));
   draw('M64 6V122',null,'#a07856',4);
 });
 return sheet;
}
module.exports={keyboard};
