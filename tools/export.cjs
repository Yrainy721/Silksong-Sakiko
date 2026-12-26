'use strict';
// The front and back rigs, wing panels, ribbons and glyphs share one atlas.
const {dir,build,fs,p,assert,rig,stem,hd,battle,casual,pose,json}=require('./model.cjs');
const {controller,landmarks}=require('./posture-data.cjs');
const {groups,routes:interactions}=require('./interactions.cjs');
const hash=data=>require('node:crypto').createHash('sha256').update(data).digest('hex');
for(const d of [dir,build])fs.mkdirSync(d,{recursive:true});
const slotMask=new Map([[95,94],[96,94],[97,94],[101,100],[102,100],[103,100]]);
const shapes=new Map(),order=[],bones=battle.data.bones,subnames=bones.map(b=>b.name);
assert.equal(bones.length,318);assert.equal(battle.data.slots.length,128);
const joint=n=>{let k=subnames.indexOf(n);assert(k>=0,n);return k};
function getLayer(o,poly,maxLinks=8){
 const a=o.attachment,s=o.data.index,k=poly?poly.name:a.name;
 const clip=a.type===6;assert(clip||a.type===0||a.type===2);
 const n=clip?a.worldVerticesLength/2:poly.xy.length/2;
 const bits=[],idx=clip?[]:Array.from(poly.tri),region=clip?null:poly.region;
 const cur=a.type===0?a.offset:a.vertices,df=o.deform;
 const multi=a.bones;
 let b=0,w=0;
 for(let j=0;j<n;j++){
   const inf=[];
   if(!multi){
    const xy=df.length?df:cur;
    inf.push([o.bone.data.index,1,xy[2*j],xy[2*j+1]]);
   }else{
    const count=multi[b++];
    for(let h=0;h<count;h++,w++){
     inf.push([multi[b++],cur[3*w+2],cur[3*w]+(df.length?df[2*w]:0),cur[3*w+1]+(df.length?df[2*w+1]:0)]);
    }
   }
   assert(inf.length>0&&inf.length<=maxLinks,k);
   let u=0,v=0,rawV=0;
   if(!clip){
    const l=poly.uv[j*2],t=poly.uv[j*2+1];
    u=(region.x+(region.rotate?t:l))/416;
    v=1-(region.y+(region.rotate?region.width-l:t))/416;
    rawV=t;
    assert(u>=0&&u<=1&&v>=0&&v<=1,k);
   }
   bits.push({inf,u,v,rawV});
 }
 return {s,k,n,clip,mask:slotMask.get(s)||0,bits,idx,ink:clip?[1,1,1,1]:poly.rgba};
}
function measure(layer,o,xy){
 let err=0;
 for(let i=0;i<layer.n;i++){
  let x=0,y=0;
  for(const [j,w,s,t] of layer.bits[i].inf){
   let m=o.bone.skeleton.bones[j].matrix;
   x+=w*(s*m.a+t*m.c+m.tx);y+=w*(s*m.b+t*m.d+m.ty);
  }
  err=Math.max(err,Math.hypot(x-xy[i*2],y-xy[i*2+1]));
 }
 return err;
}
const matrices=[],eyes=[];
let maxErr=0;
for(let f=0;f<=120;f++){
 const s=pose(battle,'Idle',f/30),list=rig.drawList(s);
 let i=0;const stack=[];
 for(let o of s.drawOrder){
  if(!o.attachment||!o.bone.active||o.color.a<.0001||o.attachment.type===4)continue;
  const a=o.attachment,id=o.data.index;
  if(a.type!==6&&a.type!==2&&a.type!==0)continue;
  const poly=a.type===6?null:list[i++];
  assert(!poly||poly.name===a.name);
  if(!shapes.has(id))shapes.set(id,getLayer(o,poly));
  const layer=shapes.get(id);assert.equal(layer.k,a.name);
  let xy=poly?poly.xy:[];
  if(!poly)a.computeWorldVertices(o,0,a.worldVerticesLength,xy,0,2);
  maxErr=Math.max(maxErr,measure(layer,o,xy));
  stack.push(id);
 }
 assert.equal(i,list.length);
 // The rear tress must fall behind the far sleeve and pinching fingers.
 // Use the same depth for every blink and facing to prevent one-frame pops.
 const tress=stack.indexOf(23);
 assert(tress>0&&shapes.get(23).k==='F_R_Tail'&&shapes.get(44).k==='F_R_Arm');
 stack.splice(tress,1);
 stack.splice(stack.indexOf(44),0,23);
 if(!order.some(x=>x.join()==stack.join()))order.push(stack);
 eyes.push(stack.includes(108)?1:0);
 matrices.push(s.bones.map(({matrix:m})=>[m.a,m.b,m.c,m.d,m.tx,m.ty]));
}
// One authored grasp for the lyre. Export only the two rigid surfaces,
// never the skill's weapon or its draw list. Reuse the original cuff mesh.
const gripPose=pose(battle,'Skill_3_Loop',6/30),gripList=rig.drawList(gripPose);
const gripOrder=gripPose.drawOrder.map(o=>o.data.index).filter(i=>[45,46,50,114,47].includes(i));
assert.deepEqual(gripOrder,[45,46,50,114,47]);
for(const [id,name] of [[46,'F_R_Hand'],[47,'F_R_Fins']]){
 const slot=gripPose.slots[id],part=gripList.find(x=>x.name===name);
 assert(!shapes.has(id)&&slot.attachment.name===name&&part&&slot.color.a>.99);
 const layer=getLayer(slot,part);
 assert(layer.n===4&&layer.bits.every(x=>x.inf.length===1&&x.inf[0][0]===joint('F_R_Hand')));
 maxErr=Math.max(maxErr,measure(layer,slot,part.xy));
 shapes.set(id,layer);
}
function wristSpace(id){
 const w=gripPose.findBone('F_R_Hand').matrix,m=gripPose.slots[id].bone.matrix;
 const det=w.a*w.d-w.c*w.b;
 assert(det<-.99);
 const local=(x,y)=>[(w.d*x-w.c*y)/det,(w.a*y-w.b*x)/det];
 return [...local(m.a,m.b),...local(m.c,m.d),...local(m.tx-w.tx,m.ty-w.ty)];
}
const cuffLocal=wristSpace(50),hiltLocal=wristSpace(114);
// The battle rig includes a complete spread hand for the far wrist. In
// Skill 2 the other wrist displays its alternate set. Keep the original
// right-hand joints, with their bent finger pose, for wall contact and air.
const spread=pose(battle,'Skill_2_Idle_B',.25),openSlots=[0,7,8,9,10,11];
for(const i of [1,2,3,4,5,6])spread.slots[i].setAttachment(null);
for(const i of openSlots){
 const variants=spread.data.defaultSkin.attachments[i],slot=spread.slots[i];
 slot.setAttachment(variants[Object.keys(variants)[0]]);slot.color.a=1;
}
const openList=rig.drawList(spread),handBase=spread.findBone('F_R_Hand').matrix;
const handDet=handBase.a*handBase.d-handBase.b*handBase.c;
assert(Math.abs(handDet)>.99);
for(const i of openSlots){
 const slot=spread.slots[i],draw=openList.find(q=>q.name===slot.attachment.name);
 assert(draw&&!shapes.has(i)&&draw.rgba[3]>.99);
 const layer=getLayer(slot,draw);
 // Snapshot this one finger articulation in wrist space. No per-frame
 // retargeting of the hidden skill controls or of the sword-side wrist.
 for(let j=0;j<layer.n;j++){
  const x=draw.xy[2*j]-handBase.tx,y=draw.xy[2*j+1]-handBase.ty;
  layer.bits[j].inf=[[joint('F_R_Hand'),1,(x*handBase.d-y*handBase.c)/handDet,(y*handBase.a-x*handBase.b)/handDet]];
 }
 maxErr=Math.max(maxErr,measure(layer,slot,draw.xy));
 shapes.set(i,layer);
}
// The sword-side hand has its own palm, thumb and four gloved fingers.
 // Bind these attachments to their own wrist. The normal order still uses
 // slot 68 for a gripping hand, with the alternate set drawn only in water.
 const relaxed=pose(battle,'Idle',0),gloveIds=[62,63,64,65,66,67];
 for(const i of gloveIds){
  const s=relaxed.slots[i],a=relaxed.data.defaultSkin.attachments[i];
  assert(!shapes.has(i)&&Object.keys(a).length===1);
  s.setAttachment(a[Object.keys(a)[0]]);s.color.a=1;
 }
 const gloved=rig.drawList(relaxed),baseLeft=relaxed.findBone('F_L_Hand').matrix;
 const detLeft=baseLeft.a*baseLeft.d-baseLeft.b*baseLeft.c;
 assert(Math.abs(detLeft)>.95);
 for(const i of gloveIds){
  const slot=relaxed.slots[i],d=gloved.find(q=>q.name===slot.attachment.name);
  assert(d&&d.rgba[3]>.99);
  const layer=getLayer(slot,d);
  for(let j=0;j<layer.n;j++){
   const x=d.xy[2*j]-baseLeft.tx,y=d.xy[2*j+1]-baseLeft.ty;
   layer.bits[j].inf=[[joint('F_L_Hand'),1,(x*baseLeft.d-y*baseLeft.c)/detLeft,
                                           (y*baseLeft.a-x*baseLeft.b)/detLeft]];
  }
  maxErr=Math.max(maxErr,measure(layer,slot,d.xy));shapes.set(i,layer);
 }
 // The talk mouth is an alternate attachment on the very same bone.
const speech=pose(battle,'Idle',0),mouth=speech.slots[120];
mouth.setAttachment(speech.data.defaultSkin.attachments[120].F_Mouth_O);
mouth.color.a=1;
const lip=rig.drawList(speech).find(o=>o.name==='F_Mouth_O');
assert(lip&&!shapes.has(120)&&mouth.bone===speech.slots[110].bone);
shapes.set(120,getLayer(mouth,lip));
maxErr=Math.max(maxErr,measure(shapes.get(120),mouth,lip.xy));
assert.equal(gripPose.slots[114].bone.data.name,'C_Weapon_B');
assert.deepEqual(gripPose.slots[50].deform,pose(battle,'Idle',0).slots[50].deform);
assert(shapes.get(50).bits.every(x=>x.inf.length===1&&x.inf[0][0]===joint('F_R_Hand_Deco')));
assert(maxErr<1e-3,'binding error: '+maxErr);assert.equal(order.length,2);
assert(!Array.from(shapes.values()).some(x=>x.k.startsWith('C_Weapon')&&x.k!=='C_Weapon_A'));
assert.equal(shapes.get(116).k,'C_Weapon_A');
assert.equal(bones[joint('C_Weapon_A')].parent.name,'F_L_Hand');
assert.equal(shapes.get(68).k,'F_L_Hand');
const sword=shapes.get(116);
assert(sword.bits.every(x=>x.inf.length===1&&x.inf[0][0]===joint('C_Weapon_A')));
function locate(x,y){
 const cell=pose(battle,'Idle',0),poly=rig.drawList(cell).find(v=>v.name==='C_Weapon_A');
 for(let j=0;j<sword.idx.length;j+=3){
  const ids=sword.idx.slice(j,j+3),[a,b,c]=ids.map(i=>i*2),m=poly.uv;
  let bx=m[b]-m[a],by=m[b+1]-m[a+1],cx=m[c]-m[a],cy=m[c+1]-m[a+1],den=bx*cy-by*cx;
  if(Math.abs(den)<1e-6)continue;
  const q=((x-m[a])*cy-(y-m[a+1])*cx)/den,h=((y-m[a+1])*bx-(x-m[a])*by)/den,w=[1-q-h,q,h];
  if(Math.min(...w)<-0.00001)continue;
  const xy=[2,3].map(k=>ids.reduce((sum,i,q)=>sum+w[q]*sword.bits[i].inf[0][k],0));
  return {ids,w,xy};
 }
 throw Error('missing sword UV');
}
const tip=locate(20.5,147.5),baseEdge=locate(20.5,55.2);
for(let pt of sword.bits)pt.edge=Math.max(0,(pt.rawV-55.2)/(147.5-55.2));
assert(sword.bits.filter(v=>v.rawV<=54).every(b=>b.edge===0));
const multi=Array.from(shapes.values()).flatMap(l=>l.bits);
const maxWeights=Math.max(...multi.map(x=>x.inf.length));
// Move is two steps repeated twice. Use one complete gait, sampled at its source rate.
const stride=[];
for(let f=0;f<=50;f++){
 const s=pose(casual,'Move',f/30);
 let waist=s.findBone('F_Waist').matrix;
 let ar=[waist.ty];
 for(const side of ['L','R']){
  const [leg,calf,shoe]=['Leg','Calf','Shoe'].map(n=>s.findBone('F_'+side+'_'+n).matrix);
  ar.push(shoe.tx-leg.tx,shoe.ty-leg.ty,Math.atan2(shoe.b,shoe.a)*180/Math.PI,calf.tx-leg.tx);
 }
 stride.push([...ar,...landmarks(s)]);
}
const controls=[controller('F_Head_LR_A',500),controller('F_Chest3',150)];
// Transfer only contact landmarks from the base character. Its skeleton,
// accessory order and texture layout differ from the playable battle rig.
// Keep one ten-second cycle, including the motion of each hanging shoe.
assert(Math.abs(casual.data.findAnimation('Sit').duration-10)<.02);
const seat=Array.from({length:301},(_,i)=>{
 const s=pose(casual,'Sit',i/30),parts=rig.drawList(s);
 const m=n=>s.findBone('F_'+n).matrix,w=m('Waist');
 const at=n=>[(m(n).tx-w.tx)*.512,(m(n).ty-w.ty)*.512];
 const heading=(x,y)=>Math.atan2(y,x)*180/Math.PI;
 const pitch=n=>heading(m(n).a,m(n).b);
 const row=[];
 for(const side of ['L','R']){
  const v=parts.find(o=>o.name==='F_'+side+'_Shoes').xy;
  row.push(...at(side+'_Leg'),...at(side+'_Calf'),...at(side+'_Shoe'),heading(v[6]-v[0],v[7]-v[1]));
 }
 for(const side of ['L','R'])row.push(...at(side+'_Forearm'),...at(side+'_Hand'));
 row.push(pitch('Head'),pitch('Chest'),...at('L_Arm'));
 assert(row.length===26&&row.every(Number.isFinite));
 return row;
});
for(let j=0;j<26;j++){
 assert(Math.abs(seat[300][j]-seat[0][j])<.2,'non-periodic seat channel '+j);
 seat[300][j]=seat[0][j];
}
// Enforce a periodic seam despite the sub-pixel difference between the two cycles.
for(let j=9;j<17;j++){
 assert(Math.abs(stride[0][j]-stride[50][j])<.1);
 stride[50][j]=stride[0][j];
}
// Source attack weights for the torso, free hand and counter-rotation of the head.
// Timings are remapped by the game clip, never used to trigger an attack.
const impulses=['Attack','Combat'].map(name=>{
 const bind=['F_Waist','F_Chest','F_Head','F_R_Hand'];
 const ref=pose(battle,'Idle',0);
 return Array.from({length:40},(_,j)=>{
  let s=pose(battle,name,j/30);
  return bind.flatMap(n=>{
   const a=s.findBone(n).matrix,b=ref.findBone(n).matrix,delta=Math.atan2(a.b*b.a-a.a*b.b,a.a*b.a+a.b*b.b);
   return [a.tx-b.tx,a.ty-b.ty,delta*180/Math.PI];
  });
 });
});

const actionNames=['Rest','Walk','Run','Sprint','Turn','Brake','Dash','Air','AirDash','Double','Land','Hard','Wall','WallJump','WallRun','Crouch','Glide','Grapple','Stagger','Guard','Bind','Toss','LungePrep','Recovery','Charge','Attack','Skid','Bounce','Roll','Lift','Cast','Seat','Music','LineEnd'];
const skills=require('./skills.cjs');
const sceneMap=require('./scenes.cjs');
actionNames.push(...Object.keys(groups),'Water','Collapse','Revive',...skills.states,...sceneMap.states);
// The pooled bodies switch to the hero's current animation library. Several
// cloakless cells share a name with a different full-costume sequence.
const endClips=new Set(['Death','Death Final','Spike Death Antic','Spike Death','Acid Death',
                        'Wound','Wound Zap','Wound Double Strike']);
const riseClips=new Set(['Hazard Respawn','Wake Up Ground','GetUpToIdle']);
// Only the player's body belongs to this rig. The game owns ripples, the
// separate double jump effect, and all physics and travel events.
const swimming=new Map([
  ['Surface In',[7,15,2,0]],['Surface InToIdle',[3,12,2,0]],
  ['Surface Idle',[10,12,0,0]],['Surface IdleToSwim',[14,12,1,3]],
  ['Surface TurnToSwim',[12,12,1,2]],['Swim Dash',[7,12,1,3]],
  ['Swim Dash Turn',[6,12,1,2]],['Swim Dash Bonk',[1,12,2,0]],
  ['Surface Current In Tumble',[7,18,2,0]],['Surface Current In Tumble Loop',[7,18,1,2]],
  ['Surface Current In Recover',[8,15,2,0]],['Surface Roar Lock',[5,12,1,1]],
  ['Spa Surface In',[8,15,2,0]],['Spa Surface InToIdle',[3,12,2,0]],
  ['Spa Surface Idle',[10,12,0,0]],['Spa Surface IdleToSwim',[13,12,1,3]],
  ['Spa Surface TurnToSwim',[12,12,1,2]]
]);
assert.equal(interactions.size,38);
// Needolin Thread is an independent silk effect, never a player pose.
const melody=/^(?:Needolin (?:Start(?:Cancelable)?|Play(?: (?:High|Low)(?: Transition)?)?|End|Turn|Prompted (?:Idle|Start|Play Start|Play End)|Deep End)|Fast Travel (?:Call|Fail)|Beastling Call Fail(?: Windy)?)$/;
const cast=/^(?:Harpoon (?:Antic|Throw|Dash|Catch(?: Back)?)|NeedleThrow (?:Antic[AG]|Throwing|Catch))$/;
// HarpoonDashEnd requests "Silk Charge End" independently of the catch FSM.
// Flash, thread and dash burst are child effects, never the parrying body.
const deflect=/^Parry (?:Stance(?: Ground)?|Recover(?: Ground)?|Clash|Dash|Recovery Skid|Ready)$/;
const onBench=/^(?:Sit(?: Impact| Lean| Idle| Look Left(?: Idle)?| Fall Asleep| Map (?:Open|Close)| Craft|Look [1-4])?|Sitting Asleep|Wake To Sit|Wake|Respawn Wake|Map Update|Get Off|Charge Up Bench|NeedolinSit (?:Start|Play|Turn|End))$/;
function classify(n){
 if(sceneMap.routes.has(n))return sceneMap.routes.get(n);
 if(skills.routes.has(n))return skills.routes.get(n);
 if(endClips.has(n))return 'Collapse';
 if(riseClips.has(n))return 'Revive';
 if(swimming.has(n))return 'Water';
 if(interactions.has(n))return interactions.get(n);
 if(n==='Silk Charge End')return 'LineEnd';
 if(deflect.test(n))return 'Guard';
 if(cast.test(n))return 'Cast';
 if(onBench.test(n))return 'Seat';
 if(melody.test(n))return 'Music';
 if(/^(?:Idle To Run|Run$|Run Q$|Land To Run|Mantle Land To Run|Slash To Run|Slash Land Run|Sprint To Run|Sprint Skid To Run|Dash To Run)/.test(n))return 'Run';
 if(/^(?:Walk$|Walk Q$|Run To Walk|Land To Walk|Weak Walk$)/.test(n))return 'Walk';
 if(/^(?:Sprint$|Sprint Lv|Sprintmaster Low|Land to Sprint|Sprintmaster Start|Sprintmaster LandToStart)/.test(n))return 'Sprint';
 if(/^(?:Turn|Sprint Turn)/.test(n))return 'Turn';
 if(/^(?:Run To Idle|Walk To Idle|Dash To Idle|Sprintmaster ToIdle|Skid End|Slide .*End)/.test(n))return 'Brake';
 if(/^(?:Air Dash|Sprint Air|Shuttlecock|Super Jump Throw)/.test(n))return 'AirDash';
 if(/^(?:Dash Attack Antic)/.test(n))return 'LungePrep';
 if(/^(?:Dash Attack Recover|Downspike Recovery|Wanderer DashRecoil|Slash Land$|Hurt To Idle)/.test(n))return 'Recovery';
 if(/^(?:Dash$|Dash Down$)/.test(n))return 'Dash';
 if(/^(?:Dash Down Land|Land|Hop Land|Mantle Land|Slash Land|Needle Land|Dash Down End)/.test(n))return 'Land';
 if(/^(?:Super Hard Land|HardLand|Bonked Land)/.test(n))return 'Hard';
 if(/^(?:Double Jump|Updraft Antic DJ)/.test(n))return 'Double';
 if(/^(?:Sprint Backflip|Walljump Somersault)/.test(n))return 'Roll';
 if(/^(?:Walljump|Mantle Cancel|Wall Scramble End)/.test(n))return 'WallJump';
 if(/^(?:Wallrun|Wall Scramble|Scuttle Climb)/.test(n))return 'WallRun';
 if(/^(?:Wall Slide|Wall Cling|Mantle Cling)/.test(n))return 'Wall';
 if(/^(?:Airborne|Fall|Needle Fall|Hop|Scuttle Fall|Scuttle Jump|Mantle Vault|Super Jump Fall|Weak Fall)/.test(n))return 'Air';
 if(n==='Idle Updraft'||n==='Updraft Idle')return 'Rest';
 if(/^(?:Super Jump|Updraft)/.test(n))return 'Lift';
 if(n==='Recoil Twirl'||/^(?:DownSpikeBounce|Pod Bounce)/.test(n))return 'Bounce';
 if(/^(?:Umbrella)/.test(n))return 'Glide';
 if(/^(?:Harpoon)/.test(n))return 'Grapple';
 if(/^(?:Stun|Roar|Weakened Stun|Bonked|Sprint Recoil|Sprint Bonk|Recoil|Idle Hurt|Hurt Look)/.test(n))return 'Stagger';
 if(/^(?:Bind|Reserve Bind)/.test(n))return 'Bind';
 if(/^ToolThrow/.test(n))return 'Toss';
 if(/^(?:Charge Up|Silk Charge)/.test(n))return 'Charge';
 if(/^(?:Slide|Scuttle)/.test(n))return 'Skid';
 if(/^(?:LookDown)/.test(n))return 'Crouch';
 return 'Rest';
}
const meta=json('clips'),common=new Set(meta.common);
const extra=/^(?:Recoil(?: Twirl)?|Roar Lock|Roar To LookUp|Stun|Weakened Stun|Idle Hurt(?: Windy)?|Hurt To Idle|Needle Fall|Needle Land|Downspike Recovery(?: Land)?|DownSpikeBounce [12]|Hurt Look (?:Up|Down)(?: Windy)?(?: End)?|Slash Land(?: Run(?: Alt)?)?|Slash To Run|Dash Attack Antic(?: Long| Short)?|Dash Attack Recover|Charge Up(?: Burst)?|Silk Charge|Parry (?!Clash Effect).+|NeedleThrow .+|ToolThrow(?:Alt)? [QM]|Bind(?:Charge|Burst|Cancel) (?:Air|Ground|Twirl Air|Twirl Ground|GrabNeedle)|Bind (?:Flash|Silk|Silk Loop|Silk Quick)|Reserve Bind(?:Charge|Burst) (?:Air|Ground))$/;
const captures=require('./captures.cjs');
const {pins,entry,lace}=json('pictures');
const pictureClips=sceneMap.markers(pins,entry,lace);
const {aim,hits,ranges}=json('wanderer');
const directedCuts=require('./wanderer-cuts.cjs').pair(ranges);
const routes=['','NormalSlashObject','AlternateSlashObject','UpSlashObject','DownSlashObject','AltDownSlashObject','WallSlashObject','DashStab','DashStabAlt','ChargeSlash','RecoilStab'];
const words=[];
for(const c of meta.clips){
 const dagger=c.library==='Hornet CrestWeapon Dagger Anim',name=c.name;
 const cloakless=c.library==='Hornet Cloakless Anim';
 const tool=c.library==='Tools Anim';
 const heart=c.library==='Hornet Heart Grab Anim';
 const stage=sceneMap.families.get(c.library);
 const technique=heart||tool||cloakless||stage||(c.library==='Knight'&&(skills.routes.has(name)||sceneMap.routes.has(name)));
 const last=(c.library==='Knight'||cloakless)&&(endClips.has(name)||riseClips.has(name));
 // The throw trail, flash and projectile are independent effect tracks.
 if(!dagger&&/^(?:NeedleThrow |Harpoon )/.test(name)&&!cast.test(name))continue;
 if(!dagger&&name.startsWith('Parry ')&&!deflect.test(name))continue;
 if(!last&&!technique&&!dagger&&(c.library!=='Knight'||(!common.has(name)&&!extra.test(name)&&!onBench.test(name)&&!melody.test(name)&&!interactions.has(name)&&!swimming.has(name)&&name!=='Silk Charge End')))continue;
 if(c.library==='Knight'&&(name==='Wake'||name==='Respawn Wake'))assert(/^hornet_sit_wake/i.test(c.frames[0].sprite));
 const hit=dagger?hits.find(h=>h[1]===name):null;
 const route=hit?hit[2]:0,frames=c.frames.map(f=>f.sprite);
 const move=hit?'Attack':heart?'Heart':tool?skills.toolKind(name):
     cloakless?sceneMap.bareKind(name,classify):stage||classify(name);
 const item={name,move,dagger,route,frames,fps:c.fps,loop:c.loop,wrap:c.wrap};
 if(tool)item.tool=true;
 if(heart)item.heart=true;
 if(stage)item.stage=c.library;
 if(cloakless)item.cloakless=true;
 if(skills.states.includes(move)||sceneMap.states.includes(move)){
   assert(!route&&!dagger&&([0,1,2].includes(c.wrap)||(c.wrap===6&&frames.length===1)),name);
   assert(c.wrap===2||(Number.isInteger(c.loop)&&c.loop>=0&&c.loop<frames.length),name);
 }
 if(last){
   assert(!dagger&&route===0&&c.totalFrames===frames.length);
 }
 if(move==='Water'){
   assert(!dagger&&!route);
   assert.deepEqual([frames.length,c.fps,c.wrap,c.loop],swimming.get(name),name);
   // Per-cell vertical extents in the 64px character plane. The spa's
   // cropped bottom is a waterline, never a full-body foot target.
   item.depth=c.frames.map(frame=>{
     const [low,high]=frame.water;
     assert(Number.isFinite(low)&&Number.isFinite(high)&&high>low);
     return [-high,-low];
   });
 }
 assert(frames.every(x=>x&&x.length<180)&&frames.length>0&&frames.length<120,name);
 if(hit){
   assert.equal(c.frames.length,hit[3]);
   const a=ranges[routes[route]];
   item.profile={scale:a.scale,pos:a.pos,long:!!a.long};
   item.keys=frames.map((f,i)=>{
    if([1,2,3,4,5,7,8].includes(route)){
      assert.equal(name,({1:'SlashAlt',2:'Slash',3:'UpSlash',4:'DownSlashAlt',5:'DownSlash',7:'Wanderer Dash Attack',8:'Wanderer Dash Attack Alt'})[route]);
      assert.equal(directedCuts[name].length,frames.length);
      return directedCuts[name][i];
    }
    const v=aim.find(k=>k.body===name&&k.i===i);
    assert(v&&v.goal&&v.axis&&v.axis.length===4,name);
    // Zero-weight ends in the old bank are Lappland-exclusive guards.
    // Replace them here instead of moving the other character's wrist.
    // Only inactive cells are authored here. Recover to a close guard so
    // that another attack can extend from it without a second wind-up.
    const goals={'Wall Slash':[-124,56],
     'Wanderer RecoilStab':[131,46],
     'Slash_Charged':i===0?[139,-37]:[137,21],'Copy of Slash_Charged':[137,21]};
    const g=v.weight>0?v.goal:(goals[name]||v.goal);
    return [...g,v.weight,...v.axis];
   });
 }
 words.push(item);
}
assert.equal(words.filter(t=>t.dagger).length,14);
const rebounds=words.filter(t=>t.name==='Recoil Twirl');
assert.equal(rebounds.length,2);
assert(rebounds.every(t=>t.move==='Bounce')&&rebounds.some(t=>t.cloakless));
for(const name of ['Walljump Somersault','Sprint Backflip'])
 assert(words.some(t=>t.name===name&&t.move==='Roll'),name);
for(const [name,loop] of [['Fast Travel Leap',5],['Hop To Somersault',5],['Somersault Pin Drop',3]])
 assert(words.some(t=>t.name===name&&t.move==='Launch'&&t.loop===loop),name);
assert.equal(words.filter(t=>t.route).length,11);
assert.equal(words.filter(t=>t.move==='Cast').length,9);
assert.equal(words.filter(t=>t.move==='Guard').length,8);
assert.equal(words.filter(t=>t.move==='LineEnd'&&t.frames.length===7).length,1);
assert(!words.some(t=>/^Parry .*?(Effect|Flash|Thread|Burst)/.test(t.name)));
assert.equal(words.filter(t=>!t.cloakless&&t.move==='Seat').length,25);
assert.equal(words.filter(t=>!t.stage&&t.move==='Music').length,18);
assert(!words.some(t=>t.name==='Needolin Thread'));
assert(!words.some(t=>/^(?:Sit Craft Silk|Charge Up Bench Silk|Harpoon Thread|NeedleThrow Thread|Double Jump Effect)/.test(t.name)));
for(const n of common)assert(words.some(x=>!x.dagger&&x.name===n));
for(const [name,kind] of interactions){
 const row=words.filter(o=>!o.dagger&&!o.stage&&!o.cloakless&&o.name===name);
 assert(row.length===1&&row[0].move===kind&&row[0].route===0,name);
}
const wet=words.filter(w=>w.move==='Water');
assert.deepEqual(new Set(wet.map(w=>w.name)),new Set(swimming.keys()));
assert.equal(wet.length,17);
assert.equal(wet.reduce((n,w)=>n+w.frames.length,0),133);
assert(!words.some(w=>w.name==='Double Jump Wings 2'));
const endings=words.filter(w=>w.move==='Collapse'||w.move==='Revive');
assert.equal(endings.length,19);
assert.equal(endings.filter(w=>w.cloakless).length,8);
assert.deepEqual(new Set(endings.filter(w=>!w.cloakless).map(w=>w.name)),new Set([...endClips,...riseClips]));
assert.equal(endings.reduce((n,w)=>n+w.frames.length,0),190);
const main=words.filter(w=>!w.dagger&&!w.cloakless&&!w.tool&&!w.heart&&!w.stage);
words.push(...captures.register(require('./capture-index.json')));
const secondary=words.filter(w=>w.stage);
for(const [name,kind] of sceneMap.routes)assert.equal(main.find(c=>c.name===name)?.move,kind,name);
for(const w of words.filter(w=>w.cloakless)){
 const shared=main.find(v=>v.name===w.name);
 if(shared)assert.equal(w.move,shared.move,w.name);
}
words.push(...pictureClips);
for(const kind of sceneMap.states)assert(words.some(w=>w.move===kind),kind);
for(const [name,kind] of skills.routes)assert.equal(main.find(c=>c.name===name)?.move,kind,name);
for(const k of skills.states)assert(words.some(w=>w.move===k),k);
const tools=words.filter(w=>w.tool),bare=words.filter(w=>w.cloakless);
const hearts=words.filter(w=>w.heart);
assert.deepEqual([main.length,bare.length,tools.length,hearts.length,secondary.length,words.length],[461,169,62,7,127,869]);
assert.equal(tools.reduce((n,c)=>n+c.frames.length,0),313);
assert.equal(new Set(words.map(w=>[w.stage||(w.heart?'heart':w.tool?'tool':w.cloakless?'bare':w.dagger?'dagger':'main'),w.name].join('/'))).size,words.length);
assert(!words.some(o=>o.name==='Quick Craft Silk'||!actionNames.includes(o.move)));
const crestStrokes=require('./crest-strokes.cjs');
const profiles=json('crests');
const ids={Hunter:6,Reaper:7,Beast:8,Shaman:9,Rage:10,
 Architect:11,Witch:12,Seafarer:13,PoweredDash:14,OldDrill:15,OldLash:16};
assert(profiles.every(w=>ids[w.crest]&&actionNames.includes(w.move)));
words.push(...profiles);
assert.equal(words.length,1023);
assert.equal(new Set(profiles.map(w=>w.crest+'/'+w.name)).size,profiles.length);
async function save(){
const rear=require('./rear.cjs').createBack(getLayer,measure);
const guardCels=require('./guard-cels.cjs').prepare(shapes,words,tip.xy,baseEdge.xy);
const png=require('./nocturne.cjs').atlas(fs.readFileSync(hd),await rear.sheet(),guardCels);assert.equal(png.readUInt32BE(16),1664);assert.equal(png.readUInt32BE(20),2048);fs.writeFileSync(p.join(dir,'stage-atlas.png'),png);
const buf=Buffer.alloc(8*1024*1024);let at=0;
const byte=x=>{assert(Number.isInteger(x)&&x>=0&&x<256);buf.writeUInt8(x,at++)};
const int=x=>{buf.writeUInt32LE(x,at);at+=4};
const u=x=>{buf.writeUInt16LE(x,at);at+=2};
const f=x=>{assert(Number.isFinite(x));buf.writeFloatLE(x,at);at+=4};
const raw=b=>{b.copy(buf,at);at+=b.length};
const str=x=>{const b=Buffer.from(x,'utf8');u(b.length);raw(b)};
raw(Buffer.from('SAKI0240'));u(bones.length);u(shapes.size);u(words.length);u(matrices.length);u(stride.length);
for(const b of bones){str(b.name);u(b.parent?b.parent.index:65535)}
function writeLayer(layer){
 byte(layer.s);str(layer.k);byte(layer.clip?1:0);byte(layer.mask);u(layer.n);u(layer.idx.length);
 layer.ink.forEach(f);
 layer.idx.forEach(u);
 for(const v of layer.bits){
  f(v.u);f(v.v);f(v.edge||0);byte(v.inf.length);
  for(const [i,w,x,y] of v.inf){u(i);f(w);f(x);f(y)}
 }
}
for(const layer of shapes.values())writeLayer(layer);
for(const o of order){byte(o.length);o.forEach(byte)}
cuffLocal.forEach(f);hiltLocal.forEach(f);
tip.ids.forEach(u);tip.w.forEach(f);tip.xy.forEach(f);baseEdge.xy.forEach(f);
for(let i=0;i<matrices.length;i++){byte(eyes[i]);matrices[i].forEach(m=>m.forEach(f))}
stride.forEach(r=>r.forEach(f));impulses.forEach(q=>q.forEach(r=>r.forEach(f)));
u(seat.length);u(seat[0].length);seat.forEach(r=>r.forEach(f));
for(const rows of controls){
 u(rows.length);for(const [i,g,normal] of rows){u(i);f(g);f(normal)}
}
for(const w of words){
 str(w.name);byte(w.crest?ids[w.crest]:w.stage?5:w.heart?4:w.tool?3:w.cloakless?2:+w.dagger);byte(actionNames.indexOf(w.move));byte(w.route);
 if(w.stage){
   str(w.stage);
   if(w.rect){u(w.rect[0]);u(w.rect[1]);}
 }
 byte(w.frames.length);f(w.fps);w.frames.forEach(str);
 if(w.pins){
   assert.equal(w.pins.length,w.frames.length);
   for(const pin of w.pins)for(const value of pin)u(value);
 }
 if(skills.states.includes(w.move)||sceneMap.states.includes(w.move)||w.crest&&w.move==='Bind')byte(w.wrap===2||w.wrap===6?255:w.loop);
 if(w.capture)captures.write(w.capture,{str,byte,f});
 if(w.move==='Water'){
  byte(w.wrap===2?255:w.loop);w.depth.forEach(pair=>pair.forEach(f));
 }
 if(w.route){
  w.profile.scale.forEach(f);w.profile.pos.forEach(f);byte(+w.profile.long);
   if(w.wheel){w.wheel.arc.forEach(f);w.wheel.poly.forEach(row=>row.forEach(f));}
   else if(w.curve)crestStrokes.write(w.curve,{str,byte,f});
   else w.keys.forEach(r=>r.forEach(f));
 }
}
guardCels.write({byte,f,str});
rear.write({u,str,byte,f,writeLayer});
const icons=require('./keyboard.cjs').keyboard().toBuffer('image/png');
const title=require('./marquee.cjs').drawMark().toBuffer('image/png');
for(const [name,art] of [['keyboard',icons],['marquee',title]]){
 assert(art.length>4096&&art.length<2000000);
 int(art.length);raw(art);
 fs.writeFileSync(p.join(dir,name+'.png'),art);
}
int(png.length);raw(png);raw(Buffer.from('DONE'));assert(at<=buf.length);
const out=buf.subarray(0,at);fs.writeFileSync(p.join(build,'Sakiko.skr'),out);
const manifest={version:'2.10.4',architect:profiles.filter(o=>['Architect','PoweredDash','OldDrill'].includes(o.crest)).length,witch:profiles.filter(o=>['Witch','OldLash'].includes(o.crest)).length,seafarer:profiles.filter(o=>o.crest==='Seafarer').length,beast:profiles.filter(o=>o.crest==='Beast').length,rage:profiles.filter(o=>o.crest==='Rage').length,shaman:profiles.filter(o=>o.crest==='Shaman').length,hunter:profiles.filter(o=>o.crest==='Hunter').length,reaper:profiles.filter(o=>o.crest==='Reaper').length,visuals:{hud:hash(icons),title:hash(title)},guardCels:guardCels.info,game:meta.gameVersion,stem,dimensions:[1664,2048],atlas:hash(png),joints:bones.length,groups:shapes.size,back:rear.info,interactions:interactions.size,water:swimming.size,endings:endings.length,cloakless:bare.length,tools:tools.length,hearts:hearts.length,skills:skills.routes.size,scenes:secondary.length,pictures:pictureClips.length,vertices:multi.length,maxWeights,over4:multi.filter(x=>x.inf.length>4).length,maxErr,bytes:out.length,sha256:hash(out),motionCount:words.length,dagger:words.filter(x=>x.dagger).length,tip,baseEdge,grip:{cuffLocal,hiltLocal},words};
fs.writeFileSync(p.join(dir,'motion.json'),JSON.stringify(manifest,null,2));
console.log(JSON.stringify({...manifest,words:undefined,tip:tip.xy,baseEdge:baseEdge.xy}));
}
save().catch(e=>{console.error(e);process.exitCode=1});
