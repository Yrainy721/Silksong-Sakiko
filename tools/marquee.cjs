'use strict';
// Vector master in title-local pixels. This is only the transparent mark.
// The live actor and the game's background are composed separately.
const {canvas,dir,p,fs,assert}=require('./model.cjs');
const {Path2D,GlobalFonts,createCanvas}=canvas;
const glyphs={
 S:[142,'M130 1V76H127C121 37 104 9 76 9C57 9 44 22 44 39C44 59 59 68 94 92C127 114 139 132 139 159C139 198 111 222 74 222C48 222 33 210 24 210Q15 210 10 222H7V139H10C17 185 40 211 69 211C89 211 104 199 104 180C104 160 90 148 57 126C22 103 9 83 9 58C9 22 36 -2 71 -2C94 -2 109 10 117 10Q124 10 127 1Z'],
 A:[150,'M-2 220V217Q11 212 18 187L72 0Q73 -5 77 -5Q80 -5 82 1L132 186C137 206 141 214 151 217V220H73V217C89 213 92 209 87 190L78 157H40L32 189Q26 213 48 217V220ZM43 145H75L60 83Z'],
 K:[160,'M0 0H80V3Q60 5 60 27V112L113 29Q125 6 101 3V0H157V3Q140 7 124 33L89 87L142 196Q151 214 163 217V220H82V217C96 215 99 209 91 191L61 125L60 129V195Q60 214 78 217V220H0V217Q19 214 19 192V27Q19 6 0 3Z'],
 I:[82,'M0 0H82V3Q61 6 61 26V194Q61 214 82 217V220H0V217Q21 214 21 194V26Q21 5 0 3Z'],
 O:[173,'M86 -3C139 -3 169 46 169 111C169 174 137 223 86 223C35 223 4 175 4 111C4 46 34 -3 86 -3ZM86 7C61 7 52 43 52 111C52 180 62 213 86 213C110 213 121 181 121 111C121 43 112 7 86 7Z']
};
function drawMark(){
 const sheet=createCanvas(2176,1088),g=sheet.getContext('2d');
 g.scale(2,2);g.translate(544,448);
 function fill(d,c){g.fillStyle=c;g.fill(new Path2D(d),'evenodd')}
 function stroke(d,c,w=1){g.strokeStyle=c;g.lineWidth=w;g.stroke(new Path2D(d))}
 function both(work){for(const side of [-1,1]){g.save();g.scale(side,1);work();g.restore()}}
 function star(x,y,w,h,c){g.save();g.translate(x,y);g.scale(w,h);fill('M0 -1Q.10 -.08 1 0Q.10 .08 0 1Q-.1 .08 -1 0Q-.1 -.08 0 -1Z',c);g.restore()}
 const pearl='#f4f6ff',gold='#e5c28c',light='#fff0cc',lilac='#bec9f6';
 const opal=(y,h)=>{let t=g.createLinearGradient(0,y,0,y+h);for(let [k,c] of [[0,'#ecedff'],[.19,'#ffffff'],[.61,'#f6f7ff'],[.93,'#d0d6f4'],[1,'#f2ecff']])t.addColorStop(k,c);return t};
 const widths=[173,175,178,103,178,193];let x=-500;
 for(let i=0;i<6;i++){
   const [w,d]=glyphs['SAKIKO'[i]],h=[237,204,206,206,206,233][i];
   g.save();g.translate(x,-h);g.scale((widths[i]-(i===5?5:11))/w,h/220);
   fill(d,opal(0,220));stroke(d,'#fff6db',.65);g.restore();x+=widths[i];
 }
 assert(GlobalFonts.registerFromPath('C:/Windows/Fonts/timesbd.ttf','SakiRoman'),'Times New Roman');
 g.save();g.font='100px SakiRoman';g.textBaseline='alphabetic';
 const label='SILKSONG',gap=11,advance=Array.from(label,c=>g.measureText(c).width+gap);
 const width=advance.reduce((a,b)=>a+b)-gap;
 g.translate(-172,-232);g.scale(344/width,.95);g.fillStyle=opal(-66,67);x=0;
 for(let i=0;i<label.length;i++){g.fillText(label[i],x,0);x+=advance[i]}
 g.restore();
 // A pair of curling horns around the little brow jewel. Long, tapering
 // stems and a second lower ligature echo the curves of the sword guard.
 g.save();g.translate(0,-349);g.scale(.928,1);
 both(()=>{
   fill('M7 6C15 -2 21 -39 41 -43C59 -47 74 -24 66 -7C61 5 48 5 45 -3C42 -10 50 -15 54 -10C51 -9 51 -5 55 -5C64 -8 60 -30 47 -29C34 -28 34 5 8 15Z',pearl);
   stroke('M10 17Q28 13 37 -10T56 -20',gold,1.55);
   fill('M26 26C69 26 98 -58 146 -32C158 -25 158 -12 150 -7C136 2 127 -13 136 -18C135 -13 142 -11 144 -17C148 -29 123 -33 106 -18C87 -2 107 6 126 3C171 -4 206 -35 264 -26C292 -21 312 -22 325 -34C315 -7 288 -9 265 -14C236 -19 213 -14 204 -8C222 -13 249 -6 253 9C256 21 244 26 237 21C230 17 233 7 239 9C237 13 243 15 244 11C246 2 223 -5 204 0C172 8 178 26 164 32C168 18 146 10 133 11C110 14 93 9 90 0Q67 26 26 26Z',pearl);
   fill('M259 -7Q275 -4 295 -1C312 1 317 14 306 22C311 9 294 8 285 6Q260 2 250 -8Z',pearl);
   fill('M283 14C299 15 300 28 290 33Q291 27 278 24C264 21 263 12 261 4Z',lilac);
   stroke('M54 27C99 21 92 -8 142 5C182 15 208 -26 259 -20C292 -15 322 -3 338 -20',gold,1.7);
   stroke('M65 -9Q83 -23 88 -42Q67 -30 72 -21',gold,1.4);
   star(342,-20,6,13,light);star(183,18,3.7,7.6,gold);
   stroke('M196 66Q235 53 272 59',gold,1.4);
   star(191,67,4,8,light);
 });
 // The gold clef is also the three-pronged hair ornament.
 fill('M0 -83Q3 -54 13 -48Q7 -40 0 -28Q-7 -40 -13 -48Q-3 -54 0 -83Z',gold);
 star(0,-49,5,13,pearl);
 fill('M0 -26C5 -36 20 -27 18 -17C17 -8 11 -5 8 -4L10 -12C13 -20 6 -23 4 -17L6 -6L0 24L-6 -6L-4 -17C-6 -23 -13 -20 -10 -12L-8 -4C-11 -5 -17 -8 -18 -17C-20 -27 -5 -36 0 -26Z',light);
 both(()=>{stroke('M0 42C8 28 8 24 28 17',gold,1.9)});
 star(0,32,5,9,light);g.restore();
 g.save();g.translate(0,37);
 both(()=>{
    fill('M8 36C23 16 18 -13 45 -19C64 -22 71 1 58 5C48 8 45 -3 51 -6Q51 -1 56 -3C60 -12 42 -15 38 0C33 20 20 33 8 36Z',pearl);
    fill('M40 13Q62 16 69 1C78 -15 97 -15 101 -4C93 -6 85 -4 84 3C105 -12 145 25 193 9C215 2 245 -20 264 -17Q245 -14 238 -2C254 -11 275 -7 295 -22C276 5 243 20 210 19Q213 26 226 24C191 44 113 5 87 13Q108 15 111 30C114 42 101 50 96 40C94 36 95 34 98 33C100 38 105 36 104 32Q96 20 79 24C58 27 47 23 40 13Z',opal(-22,67));
    stroke('M39 25C79 47 88 -11 159 7S261 20 306 -17',gold,1.7);
    star(315,-22,5.5,12,gold);star(62,36,3,8,lilac);
 });
 fill('M0 -27L12 0L0 38L-12 0ZM0 -13L-5 0L0 22L5 0Z',gold);
 star(0,40,6,12,light);g.restore();
 return sheet;
}
module.exports={drawMark};
