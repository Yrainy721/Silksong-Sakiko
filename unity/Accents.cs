using System;
using UnityEngine;

namespace Sakiko.Live {
    // The same red ramp runs from the white blade to its wake and contact.
    internal static class BeastInk {
        internal const int garnet=0x810d23,blood=0xba1028,scarlet=0xe52532,ember=0xff5742;
    }

    // Draw in the solved character plane. Nothing outlives a cancelled action.
    // All details use the existing atlas and the actor's original vertex tint.
    internal sealed partial class Stage {
        const int pearl=0xeef7ff, iris=0xada6ed, frost=0xaccfff, gilt=0xffdc99;
        void Wash(Color32 tint,float strength){
            baseColor=tint;baseColor.a=(byte)(tint.a*M.Sat(strength));
        }
        void Glint(V p,float r,int rgb){
            Jewel(rgb,p.x,p.y,.22f*r,r);
            Jewel(rgb,p.x,p.y,.78f*r,.19f*r);
        }
        void Chip(V p,float angle,float len,int field,int bevel){
            V axis=V.Ray(angle,len),normal=new V(-axis.y,axis.x);
            V a=p-axis,b=p+normal*.36f,c=p+axis*.89f,d=p-normal*.2f+axis*.24f;
            Quad(field,a,b,c,d);
            Quad(bevel,a,b,c,p+normal*.11f);
        }
        void Scatter(Motion.WingRig w,Color32 tint){
            // A quick upstroke sheds foils at the edge. Independent of the
            // spar angles afterwards, so the flecks don't retract on folding.
            item=new Mat{a=1,d=1};
            for(int side=-1;side<=1;side+=2){
                for(int i=0;i<8;i++){
                    float seed=M.Wrap(i*.381966f+.13f*side);
                    float t=(w.clock-.044f-.086f*seed)/(.284f+.048f*seed);
                    if(t<=0||t>=1)continue;
                    float lift=M.Wave(.5f*t);
                    float reach=47+57*seed+(1-(1-t)*(1-t))*(38+6*i);
                    V pt=w.root+new V(side*(reach+5*M.Wave(seed+t)),10-48*M.Cos(.39f*i+.03f*side)
                        +92*t*t-(16+24*seed)*lift);
                    float strength=M.Smooth(t*6)*M.Smooth((1-t)*2.9f);
                    Wash(tint,.93f*strength);
                    if(i%3==1)Glint(pt,2.6f+3.1f*lift,i==1?gilt:frost);
                    else Chip(pt,side*(36+240*t+23*i),3.6f+4.8f*seed, i%2==0?0x34315c:0x5d5795, i%2==0?iris:frost);
                }
            }
        }
        void Score(V root,float time,bool fromBack,Color32 tint){
            float power=M.Smooth(time*5)*M.Smooth((1-time)*4.6f);
            if(power<=.01f)return;
            for(int line=0;line<5;line++){
                float rad=87+line*3.35f;
                V previous=new V();
                for(int j=0;j<=13;j++){
                    float q=j/13f;
                    float a=.24f+.80f*time-.27f*q;
                    V point=root+new V((fromBack?1:-1)*rad*M.Cos(a),.42f*rad*M.Wave(a)-9*q);
                    if(j>0){
                        Wash(tint,(.4f-.34f*q)*power);
                        Strip(line==2?gilt:frost,.85f,previous.x,previous.y,point.x,point.y);
                    }
                    previous=point;
                }
            }
        }
        void Resonance(Motion m,Color32 tint){
            Input u=m.VisualInput;
            item=new Mat{a=1,d=1};
            if(u.circlet>0&&m.RingWeight>.005f)Score(m.wings.root,u.circlet,u.ringFromBack,tint);
            if(u.clip.kind!=Act.Bind||u.clip.name.StartsWith("BindCancel",StringComparison.Ordinal))return;
            for(int i=0;i<3;i++){
                float t=M.Wrap(m.clock*1.25f+.347f*i);
                Wash(tint,.76f*M.Wave(.5f*t));
                float x=(i==1?-1:1)*(48+8*i+5*M.Wave(t+i*.16f)),y=59-133*t;
                Jewel(gilt,x,y,3.5f,2.45f);
                Strip(gilt,1.3f,x+2,y,x+3.7f,y-11);
                Strip(gilt,1.65f,x+3.7f,y-11,x+7,y-7.6f);
            }
        }
        void Downbeat(Motion m,Color32 tint){
            float t=m.NoteProgress;
            float glow=M.Smooth(t*8)*M.Smooth((1-t)*1.8f);
            V origin=m.NoteOrigin;
            float s=sx<0?-1:1;
            float x=origin.x+5+10*t+2*M.Wave(.5f*t),y=origin.y-2-23*t;
            int shade=m.LastBeat?gilt:frost;
            // A quaver and a quarter note, printed upright on both facings.
            Wash(tint,.51f*glow);
            Jewel(shade,x,y,3.55f,2.4f);
            Strip(shade,1.34f,x+s*2.5f,y,x+s*3.5f,y-11.7f);
            if(!m.LastBeat)Strip(shade,1.65f,x+s*3.5f,y-11.7f,x+s*7.1f,y-8.1f);
            float spark=M.Smooth((.38f-t)/.34f);
            if(spark>0){
                Wash(tint,.6f*spark);
                Glint(origin,4.8f*spark,pearl);
            }
        }
        void Accents(Motion m,Color32 tint){
            Input u=m.VisualInput;
            int route=u.clip.route;
            bool clash=u.clip.name=="Parry Clash";
            float t=M.Sat(u.frame/u.clip.Count);
            item=new Mat{a=1,d=1};
            if(m.NoteProgress>0){Downbeat(m,tint);return;}
            if(m.Shine>.001f){
                V point=V.Mix(m.guard,m.tip,m.ShinePosition);
                V span=(m.tip-m.guard)*.12f;
                Wash(tint,.72f*m.Shine);
                Strip(m.GoldReflection?gilt:frost,2,point.x-span.x,point.y-span.y,point.x+span.x,point.y+span.y);
                Glint(point,6.7f*m.Shine,m.GoldReflection?gilt:pearl);
                return;
            }
            if(m.BladeGleam>0){
                Wash(tint,.64f*m.BladeGleam);
                Glint(V.Mix(m.guard,m.tip,.83f),5.8f*m.BladeGleam,pearl);
                return;
            }
            V p=m.guard;
            if(clash){
                float v=M.Sat(u.frame/u.clip.fps/.16f);
                Wash(tint,.95f*(1-v*v));
                for(int j=0;j<6;j++){
                    V e=V.Ray(60*j+18*v,1),s=new V(-e.y,e.x);
                    V near=p+e*(8+14*v),far=p+e*(18+23*v),c=V.Mix(near,far,.39f);
                    Quad(gilt,near,c+s*2.35f,far,c-s*2.35f);
                    Glint(far,2.3f+1.8f*(j%2),pearl);
                }
                Glint(p,14-9*v,gilt);
            }else if(u.clip.wheel!=null){
                // No strobing across three-cell grind cycles. Let only
                // the moving tip catch a small, continuous reflection.
                Wash(tint,.46f);
                Glint(V.Mix(p,m.tip,.91f),3.6f,pearl);
            }else if(route!=0){
                bool strong=route==9;
                bool thrust=route==3||u.clip.DownCut||route==17;
                float q=M.Sat((t+.055f)/.94f);
                if(q>=1)return;
                V e=m.tip-p;
                V side=new V(-e.y,e.x)*(1/Math.Max(1,e.Mag));
                float fade=M.Smooth(q*4)*M.Smooth((1-q)*3);
                if(u.clip.Extended)fade*=M.Sat(m.EdgeWeight*1.3f);
                Wash(tint,.86f*fade);
                bool beast=u.clip.Feral,hunter=u.clip.crest==Crest.Hunter,reaper=u.clip.crest==Crest.Reaper;
                bool gilded=beast||hunter||reaper||u.clip.dagger;
                V shine=V.Mix(p,m.tip,.71f+q*.28f);
                if(gilded){
                    // Draw on the same side of the face as the actual steel.
                    // Only a short section of the blade takes the reflection.
                    V axis=e*(1/Math.Max(1,e.Mag));
                    float span=u.clip.dagger?11:beast?19:hunter?13:16;
                    V start=shine-axis*span;
                    V end=V.Mix(shine,m.tip,.52f);
                    float band=u.clip.dagger?1.35f:beast?2.6f:hunter?1.65f:2.1f;
                    int bevel=beast?(u.equipped==Crest.Rage||u.clip.crest==Crest.Rage?
                        BeastInk.scarlet:BeastInk.blood):gilt;
                    Quad(bevel,start,shine+side*band,end,shine-side*(band*.72f));
                    Quad(pearl,V.Mix(start,shine,.12f),shine+side*(band*.41f),end,shine-side*(band*.22f));
                }
                Glint(shine,strong?8:5,pearl);
                if(thrust||strong){
                    for(int j=0;j<(strong?7:3);j++){
                        float z=M.Wrap(.39f*j+.27f);
                        V at=p+e*(.57f+.33f*z)+side*((j%2==0?1:-1)*(4+q*(7+z*21)));
                        int chip=strong?gilt:!gilded?iris:j==1?gilt:hunter?frost:0xe5dcff;
                        if(beast&&j%3==0)chip=BeastInk.scarlet;
                        Chip(at,e.Bearing+20*(z-.5f),2.6f+3*fade,chip,pearl);
                    }
                }
            }else if(m.Charging){
                V edge=m.tip-p;
                V n=new V(-edge.y,edge.x)*(1/Math.Max(1,edge.Mag));
                for(int j=0;j<5;j++){
                    float v=M.Wrap(m.clock*1.75f+.2f*j);
                    V point=p+edge*(.09f+.86f*v)+n*((j%2==0?1:-1)*(1-v)*13);
                    Wash(tint,.88f*M.Wave(.5f*v));Glint(point,2.4f+3*v,gilt);
                }
            }
        }
    }
}
