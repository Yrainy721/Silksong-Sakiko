using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sakiko.Live {
    internal sealed partial class StrikeArt {
        // The five short cast glows and the charged weapons use Unity sprites
        // instead of tk2d. Tint only our bound renderer, preserving native
        // fades and any new RGB set by the animator or another mod.
        sealed class LightWash {
            internal SpriteRenderer view;
            internal Color tint;
            Color saved,paint;
            bool painted;
            internal void Apply(bool enabled){
                if(!view){painted=false;return;}
                if(!enabled&&!painted)return;
                bool visible=enabled&&view.enabled&&!view.forceRenderingOff&&
                             view.gameObject.activeInHierarchy&&view.sprite;
                if(!visible&&!painted)return;
                Color c=view.color;
                bool same=painted&&paint.r==c.r&&paint.g==c.g&&paint.b==c.b;
                if(same){c.r=saved.r;c.g=saved.g;c.b=saved.b;}
                if(!visible){
                    if(same)view.color=c;
                    painted=false;return;
                }
                if(same&&paint.a==c.a)return;
                saved=c;view.color=c*tint;paint=view.color;painted=true;
            }
        }
        readonly List<LightWash> washes=new List<LightWash>(6);
        V maskHead,maskHand,maskHem;
        float maskScale;
        bool spellDrawn;
        float sampleTick;
        V sampleGuard,sampleTip;
        Reach sampleGear;
        SpriteRenderer Wash(GameObject go,float r,float g,float b){
            var renderer=go?go.GetComponent<SpriteRenderer>():null;
            if(renderer)washes.Add(new LightWash{view=renderer,tint=new Color(r,g,b,1)});
            return renderer;
        }
        GameObject Part(string id){
            var child=root.transform.Find(id);
            return child?child.gameObject:null;
        }
        void BindSpellBlades(HeroController.ConfigGroup group){
            if(set==Crest.Shaman){
                AddMoon(group.NormalSlashObject,1);AddMoon(group.AlternateSlashObject,2);
                AddMoon(group.UpSlashObject,3);AddMoon(group.DownSlashObject,4);
                AddMoon(group.WallSlashObject,6);AddMoon(Part("DashSlash"),7);
                largeMoon=Wash(group.ChargeSlash,.78f,.91f,1);
                if(largeMoon)largeClock=largeMoon.GetComponent<Animator>();
                Wash(Part("Shaman_blade_cast_effect Slash"),.83f,.92f,1);
                Wash(Part("Shaman_blade_cast_effect DownSlash"),.83f,.92f,1);
                Wash(Part("Shaman_blade_cast_effect UpSlash"),.83f,.92f,1);
                Wash(Part("Shaman_blade_cast_effect WallSlash"),.83f,.92f,1);
                Wash(Part("Shaman_blade_cast_effect DashSlash"),.83f,.92f,1);
            }else{
                // Register each child before its parent. A sprint consists
                // of two independent cuts, not a line joining both tips.
                Watch("Dash Stab Parent/Dash Stab 1",7,false);
                Watch("Dash Stab Parent/Dash Stab 2",8,false);
                Watch("DownSlash New",13,false);Watch("RevengeSlash",16,false);
                Watch("Followup Slash",13,false);
                Wash(group.ChargeSlash,1,.68f,.81f);
                Wash(Part("Followup Slash/witch_down_slash_follow_up/whip_blade"),1,.62f,.77f);
            }
            Watch(group.NormalSlashObject,1,false);Watch(group.AlternateSlashObject,2,false);
            Watch(group.UpSlashObject,3,false);Watch(group.AltUpSlashObject,3,false);
            Watch(group.DownSlashObject,4,false);Watch(group.AltDownSlashObject,5,false);
            Watch(group.WallSlashObject,6,false);Watch(group.DashStab,7,false);
            Watch(group.DashStabAlt,8,false);Watch(group.ChargeSlash,9,false);
        }
        void ClearSpellMarks(){
            for(int i=0;i<washes.Count;i++)washes[i].Apply(false);
            echoCount=0;spellDrawn=false;
        }
        void UnbindSpellBlades(){
            ClearSpellMarks();washes.Clear();discs.Clear();largeMoon=null;largeClock=null;
        }
        // Protect the entire segment, not just its ends. Important for a
        // fast upstroke which can span the face in a single display frame.
        static float DistFrom(V p,V a,V ab,float square){
            V d=p-a;
            return (d-ab*M.Sat((d.x*ab.x+d.y*ab.y)/square)).Mag;
        }
        float InFront(V a,V b,float radius){
            V step=b-a;
            float sq=Math.Max(.01f,step.x*step.x+step.y*step.y);
            float d=DistFrom(maskHead,a,step,sq)-54*maskScale;
            d=Math.Min(d,DistFrom(maskHand,a,step,sq)-14*maskScale);
            d=Math.Min(d,DistFrom(maskHem,a,step,sq)-13*maskScale);
            return M.Smooth((d-radius)/(15*maskScale));
        }
        static float EdgeLight(Clip c,float t,float k){
            int r=c.route;
            if(c.MoonCut)return M.Smooth((t-1.77f)/.28f)*(1-M.Smooth((t-4.70f)/.43f));
            if(c.BriarCut)return M.Smooth((t-2.85f)/.28f)*(1-M.Smooth((t-5.32f)/.36f));
            if(c.crest==Crest.Shaman){
                if(r==4)return 1-M.Smooth((t-2.37f)/.7f);
                if(r==9)return k*M.Smooth((t-2.15f)/1.4f)*(1-M.Smooth((t-4.6f)/1.3f));
                float end=r==3?4.55f:r==7?4.85f:3.54f;
                return M.Smooth((t-.98f)/.97f)*(1-M.Smooth((t-end+.63f)/.82f));
            }
            if(r==7||r==8)return (.45f+.55f*k)*(1-M.Smooth((t-(r==7?2.27f:2.83f))/.95f));
            if(r==13||r==4)return k*(1-M.Smooth((t-2.8f)/1.21f));
            if(r==9||r==16)return k;
            return k*M.Smooth((t-2.28f)/.92f)*(1-M.Smooth((t-5.12f)/.84f));
        }
        // A single display interval can contain the entire turn at the nose
        // of a lash. Subdivide on the actual curve clock. Anchor both ends
        // to the displayed tip so running and camera motion do not add a
        // second translation. Never predict a frame past a cancel or a hit.
        static V PairTip(Clip clip,float t,Reach gear,bool air){
            var edge=new Sakiko.Live.Stroke{tick=t};
            if(clip.BriarCut)BriarArc.Guide(clip,gear,ref edge);
            else MoonArc.Guide(clip,gear,ref edge,air);
            return edge.point;
        }
        void PairTrail(Input u,Matrix4x4 matrix,V scale,V guard,V tip,float t,float power,float dt){
            Clip c=u.clip;
            float gap=t-sampleTick;
            int n=1;
            if(lastStroke==c&&face*u.face>0&&u.frame>=lastFrame&&dt>0&&dt<.082f&&
               gap>.15f&&gap<3.6f&&t>=(c.MoonCut?1.77f:2.85f)&&sampleTick<(c.MoonCut?5.13f:5.68f))
                n=Math.Min(18,(int)Math.Ceiling(gap/(c.BriarCut?.115f:.17f)));
            if(n>1){
                V begin=PairTip(c,sampleTick,sampleGear,u.air),end=PairTip(c,t,u.gear,u.air);
                for(int i=1;i<n;i++){
                    float f=(float)i/n,at=M.Mix(sampleTick,t,f);
                    Reach g=new Reach{axes=V.Mix(sampleGear.axes,u.gear.axes,f),shift=V.Mix(sampleGear.shift,u.gear.shift,f)};
                    V bend=PairTip(c,at,g,u.air)-V.Mix(begin,end,f);
                    V offset=Room(matrix.MultiplyVector(new Vector3(bend.x*scale.x,bend.y*scale.y,0)));
                    Stroke(u,V.Mix(sampleGuard,guard,f),V.Mix(sampleTip,tip,f)+offset,EdgeLight(c,at,1),dt/n);
                }
            }
            Stroke(u,guard,tip,power,dt/n);
            sampleTick=t;sampleGuard=guard;sampleTip=tip;sampleGear=u.gear;
        }
        void SpellCuts(Input u,Motion actor,MeshRenderer layer,Vector3 size,Color32 tint,
                       Texture2D page,int main,float dt){
            for(int i=0;i<washes.Count;i++)washes[i].Apply(true);
            Clip c=u.clip;
            bool swing=c.kind==Act.Attack&&c.curve!=null&&c.Family==set&&c.route>0&&
                       c.name!="DownSpike Recovery"&&c.name!="Downspike Recovery"&&
                       !actor.Stowed&&u.circlet<=0;
            bool live=set==Crest.Shaman&&MoonVisible();
            if(!swing&&!live&&runCount==0&&hitCount==0&&echoCount==0){
                lastStroke=null;
                if(spellDrawn){trail.Hide();sparks.Hide();spellDrawn=false;}
                return;
            }
            V scale=new V(-size.x*actor.TurnWidth/64,-size.y/64);
            V shift=actor.SkillOffset+new V(actor.WallShift,actor.BodyOffset+actor.Dip);
            Matrix4x4 matrix=layer.transform.localToWorldMatrix;
            maskHead=Project(matrix,shift,scale,actor.head);
            maskHand=Project(matrix,shift,scale,actor.wrist);
            maskHem=Project(matrix,shift,scale,actor.FreeHand);
            maskScale=M.Clamp((Project(matrix,shift,scale,actor.head+new V(0,32))-maskHead).Mag/32,.3f,2.5f);
            trail.Begin(layer,tint);sparks.Begin(layer,tint);
            if(live)DrawMoons();
            if(swing&&c!=lastStroke&&set==Crest.Witch&&c.route==8&&path==7)RememberDash();
            AgeEchoes(dt);
            if(swing){
                V h=Project(matrix,shift,scale,actor.guard),p=Project(matrix,shift,scale,actor.tip);
                float tick=u.gear.timed?u.gear.time:c.curve.BodyTime(c,u.frame);
                float power=EdgeLight(c,tick,actor.EdgeWeight);
                if(c.SpellPair)PairTrail(u,matrix,scale,h,p,tick,power,dt);
                else Stroke(u,h,p,power,dt);
                if(power>.04f)EdgeGlint(h,p,power);
            }else{
                lastStroke=null;
                AgeTrail(dt);
                if(c.kind==Act.Attack||c.kind==Act.Guard||c.kind==Act.Stagger||u.circlet>0)runCount=0;
            }
            if(runCount>1)SpellTrail(run,runCount,life,path);
            DrawHits(dt);
            spellDrawn=trail.HasInk||sparks.HasInk;
            trail.End(layer,page,main);sparks.End(layer,page,main);
        }
    }
}
