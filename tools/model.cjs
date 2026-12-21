'use strict';
const fs=require('node:fs'),p=require('node:path'),assert=require('node:assert/strict');
const spine=require('@pixi-spine/runtime-3.8'),lib=require('@pixi-spine/base'),canvas=require('@napi-rs/canvas');
const rig=require('./rig.cjs'),root=p.resolve(__dirname,'..'),assets=p.join(root,'assets');
const stem='char_4182_oblvns_avemujica_1',front=p.join(assets,'front');
const hd=p.join(front,'x4',stem+'.png');
const dir=p.join(root,'work'),build=p.join(root,'build','BepInEx','plugins','SakikoMotion');
const json=key=>JSON.parse(fs.readFileSync(p.join(root,'data',key+'.json'),'utf8'));
function load(path,name){
 const read=ext=>fs.readFileSync(p.join(path,name+'.'+ext));
 const atlas=rig.parseAtlas(read('atlas').toString('utf8').replaceAll('#','_'));
 const data=new spine.SkeletonBinary(new spine.AtlasAttachmentLoader(atlas)).readSkeletonData(new Uint8Array(read('skel')));
 assert.equal(data.version,'3.8.99');
 return {data,atlas,file:p.join(path,name+'.png')};
}
const battle=load(front,stem),casual=load(p.join(assets,'base'),'build_char_4182_oblvns_avemujica#1');
function pose(r,name,t,adjust){
 const s=new spine.Skeleton(r.data),a=r.data.findAnimation(name);
 a.apply(s,-1,Math.fround(t),false,[],1,lib.MixBlend.setup,lib.MixDirection.mixIn);
 if(adjust)adjust(s);
 s.updateWorldTransform();return s;
}
function rearModel(){return load(p.join(root,'assets','rear'),stem);}
module.exports={root,dir,build,fs,p,assert,rig,canvas,stem,hd,battle,casual,pose,json,rearModel};
