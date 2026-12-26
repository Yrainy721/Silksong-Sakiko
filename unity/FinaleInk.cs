using System;
using UnityEngine;
namespace Sakiko.Live {
    internal sealed partial class StrikeArt {
        const int carmine=0xc31942, roseFire=0xff5866;
        bool scoreDrawn,hadFull,hadReady,hadContact;
        float fullAge,readyAge,contactAge;
        V contactPoint;
        void ResetScore(){
            scoreDrawn=hadFull=hadReady=hadContact=false;
            fullAge=readyAge=contactAge=scoredAge=0;scoredKnots=0;
        }
        void Glint(V at,float span,float phase,int color,float weight){
            float front=InFront(at,at,span*.75f);
            if(front<1)trail.Star(at,span,phase,color,(1-front)*weight);
            if(front>0)sparks.Star(at,span,phase,color,front*weight);
        }
        void WindBlade(HarvestCue f,V h,V p,float dt){
            readyAge=hadReady?readyAge+dt:0;
            fullAge=hadFull?fullAge+dt:0;
            hadReady=f.available;hadFull=f.full;
            if(!f.available||f.Attack)return;
            float clock=Time.time,pulse=.5f+.5f*M.Wave(clock*1.6f);
            V d=Unit(p-h),side=Across(d);
            float ignite=1-M.Smooth((f.hasGold?f.readyTime:readyAge)/.29f);
            if(f.arc&&f.load<=0){
                ReadyEdge(f,h,p,pulse);
                return;
            }
            if(!f.fx)return;
            Glint(h+d*6,6+2*pulse+9*ignite,17,f.full?roseFire:gold,.65f);
            if(ignite>0)Glint(V.Mix(h,p,1-ignite),12,34,champagne,ignite);
            if(f.load<=0)return;
            float k=f.armored?.24f+.76f*f.wind:0;
            float snap=f.full?1-M.Smooth(fullAge/.19f):0;
            int edge=f.full?roseFire:f.armored?gold:lilac;
            float energy=f.load*(.33f+.5f*k);
            V end=V.Mix(h,p,M.Smooth(f.load));
            trail.Thread(h,end,9+7*k,f.full?carmine:iris,energy*.39f);
            Filament(h,end,2.2f,pearl,energy);
            for(int arm=0;arm<2;arm++){
                float phase=clock*1.8f+arm*.5f;
                float depth=f.full?4+snap*8:6+14*k;
                V a=h;
                for(int j=1;j<=20;j++){
                    float t=j*.05f,w=4*t*(1-t);
                    V b=V.Mix(h,end,t)+side*(M.Wave(phase+1.1f*t)*depth*w);
                    Filament(a,b,1.15f+1.2f*k,edge,energy*(.33f+.67f*w));
                    a=b;
                }
            }
            if(f.armored){
                for(int i=0;i<7;i++){
                    float t=M.Wrap(clock*(1.18f+.09f*i)+.394f*i);
                    V v=V.Ray(i*137+37,t*(20+52*k));
                    V at=V.Mix(h,p,.21f+.12f*i)+v;
                    trail.Facet(at,Unit(v)*(3+5*k),1.7f,pearl,i%2==0?edge:gold,k*4*t*(1-t));
                }
            }
            if(f.full){
                Glint(p,10+4*pulse+34*snap,d.Bearing+33,gold,.95f);
                Glint(p,8+22*snap,d.Bearing-11,roseFire,.83f);
                Filament(h,p,4+4*snap,roseFire,.62f);
            }
        }
        // Two narrow streams of motes peel back with actual world velocity.
        // No position history to bridge a turn, and no glow added at rest.
        void MovingEmbers(V h,V p,Input u,float stride){
            float speed=Math.Abs(u.vx);
            float flow=stride*M.Smooth((speed-.35f)/2.5f);
            if(flow<=.01f)return;
            float dir=u.vx>0?1:-1;
            V travel=new V(-dir,0);
            float length=(17+2.7f*Math.Min(12,speed))*maskScale;
            int edge=u.score.full?roseFire:u.score.armored?gold:lilac;
            for(int i=0;i<8;i++){
                float t=M.Wrap(Time.time*(1.8f+.085f*i)+.381966f*i);
                float weight=flow*4*t*(1-t);
                V pin=V.Mix(h,p,.28f+.09f*i);
                V drift=travel*(length*(.8f+.12f*(i%3)))+
                    new V(0,maskScale*(-7-3*(i%4)+3*M.Wave(t+.21f*i)));
                V at=pin+drift*t;
                V axis=Unit(drift)*((3+5*weight)*maskScale);
                trail.Facet(at,axis,1.12f*maskScale,champagne,edge,.78f*weight);
            }
        }
        void ScoreMask(Motion actor,Matrix4x4 matrix,V scale,V shift){
            maskHead=Project(matrix,shift,scale,actor.head);
            maskHand=Project(matrix,shift,scale,actor.wrist);
            maskHem=Project(matrix,shift,scale,actor.FreeHand);
            maskScale=M.Clamp((Project(matrix,shift,scale,actor.head+new V(0,32))-maskHead).Mag/32,.3f,2.5f);
        }
        void DrawScore(Input u,Motion actor,MeshRenderer layer,Vector3 size,float dt){
            scoreDrawn=true;
            var matrix=layer.transform.localToWorldMatrix;
            V scale=new V(-size.x*actor.TurnWidth/64,-size.y/64);
            V shift=actor.SkillOffset+new V(actor.WallShift,actor.BodyOffset+actor.Dip);
            V h=Project(matrix,shift,scale,actor.guard),p=Project(matrix,shift,scale,actor.tip);
            ScoreMask(actor,matrix,scale,shift);
            HarvestCue f=u.score;
            WindBlade(f,h,p,dt);
            if(f.resonance&&f.pickup<.18f)TakeShard(f,h,p);
            if(!f.fx)return;
            if(f.available&&f.load>0&&!f.Attack)MovingEmbers(h,p,u,actor.WalkingCharge);
            if(f.resonance)BraceLight(f,h,p);
            else if(f.guard>=0&&f.guard<.26f){
                float t=f.guard/.26f;
                for(int i=0;i<9;i++){
                    V d=V.Ray(-49+i*32,1);
                    V x=maskHead+new V(0,61)+d*(42+60*t);
                    trail.Facet(x,Across(d)*(14*(1-t)),3,pearl,gold,1-t);
                }
            }
            if(f.waiting&&f.strong&&f.release<.17f){
                float glint=1-M.Smooth((f.release-.045f)/.125f);
                Glint(h,11+13*glint,24,gold,glint);
            }
            if(!f.live){scoredKnots=0;scoredAge=0;}
            if(f.waiting&&f.Cut(u.clip))OpeningRibbon(actor,f,matrix,shift,scale,h,p);
            if(f.live&&(f.Cut(u.clip)||HarvestCue.Supports(u.clip.kind)))FinishRibbon(u,actor,matrix,shift,scale,h,p);
            else if(f.live)scoredKnots=0;
            ScoreImpact(f);
        }
        // Samples are captured in room space as the edge passes. A stopped
        // blade or a quick return to walk must not drag the spent arc with it.
        readonly V[] scoredArc=new V[51];
        int scoredKnots;
        V scoredHub;
        float scoredAge;
        const int garnet=0x770e32,ashViolet=0x9882b1,hotSteel=0xfff7ea;
        void GatherEdge(HarvestCue f,V h,V tip){
            float t=M.Sat((f.release-.137f)/.121f);
            if(t<=0||f.release>.29f)return;
            float draw=M.Smooth(t),flash=4*t*(1-t);
            V d=Unit(tip-h),n=Across(d);
            float lift=maskScale*flash;
            // The last part of the backswing goes quiet before the downbeat.
            for(int j=-1;j<=1;j+=2){
                V a=h;
                for(int i=1;i<=13;i++){
                    float k=i/13f;
                    V b=V.Mix(h,tip,k)+n*(j*lift*78*k*(1-k)*(1-draw));
                    trail.Thread(a,b,1.6f*maskScale,champagne,.66f*flash);
                    a=b;
                }
            }
            for(int i=0;i<11;i++){
                float v=M.Sat((t-(i%4)*.053f)/.8f);
                V goal=V.Mix(h,tip,.08f+.076f*i),axis=V.Ray(i*137,1);
                V at=goal+axis*((1-M.Smooth(v))*(39+9*(i%5))*maskScale);
                trail.Facet(at,axis*((3+8*flash)*maskScale),2*maskScale,pearl,roseFire,4*v*(1-v));
            }
            Filament(h,tip,3*maskScale,hotSteel,.78f*flash);
            Glint(h,(10+21*flash)*maskScale,d.Bearing+36,gold,flash);
        }
        void OpeningRibbon(Motion actor,HarvestCue f,Matrix4x4 matrix,V shift,V scale,V h,V tip){
            GatherEdge(f,h,tip);
            float end=Math.Min(f.release,.258f),start=Math.Max(0,end-.089f);
            float fade=1-M.Smooth((end-.171f)/.082f);
            if(fade<=0||end<=0)return;
            V pivot=Project(matrix,shift,scale,new V(0,15)),a=new V(),inside=new V();
            float prior=0;
            for(int i=0;i<=25;i++){
                float s=i/25f,t=M.Mix(start,end,s);
                V b=i==25?tip:Project(matrix,shift,scale,actor.LeadPoint(t,f.reach));
                float w=fade*M.Smooth(s*1.8f);
                V inner=V.Mix(b,pivot,.13f*(.4f+.6f*s));
                if(i>0){
                    trail.Band(a,b,inner,inside,champagne,iris,prior*.74f,w*.74f,.055f);
                    trail.Thread(a,b,4*maskScale,gold,.71f*w);
                    Filament(a,b,1.8f*maskScale,pearl,w);
                }
                a=b;inside=inner;prior=w;
            }
            Glint(tip,14*maskScale,(tip-h).Bearing+21,gold,fade);
        }
        void FinishRibbon(Input u,Motion actor,Matrix4x4 matrix,V shift,V scale,V h,V tip){
            HarvestCue f=u.score;
            bool cutting=f.Cut(u.clip);
            if(f.finish<scoredAge)scoredKnots=0;
            scoredAge=f.finish;
            float span=f.strong?.345f:.274f;
            if(f.finish>=span)return;
            float end=cutting?Math.Min(4.96f,actor.finalTick):(scoredKnots-1)*.1f;
            if(cutting&&scoredKnots==0)
                scoredHub=Project(matrix,shift,scale,new V(-85.76f,44.8f)+u.gear.shift);
            if(cutting){
                while(scoredKnots<=49&&scoredKnots*.1f<=end){
                    V knot=Motion.FinalEdge(u.clip,u.gear,scoredKnots*.1f,f.reach).point;
                    scoredArc[scoredKnots++]=Project(matrix,shift,scale,knot);
                }
            }
            if(scoredKnots==0||end<=0)return;
            float fade=1-M.Smooth((f.finish-.136f)/(span-.136f));
            float white=1-M.Smooth((f.finish-.103f)/.128f);
            float split=M.Smooth((f.finish-.119f)/.139f);
            float k=maskScale;
            V a=scoredArc[0],prevInner=a;
            float prior=0;
            bool partialCell=cutting&&actor.finalTick<=4.96f&&end>(scoredKnots-1)*.1f+.0001f;
            int count=scoredKnots+(partialCell?1:0);
            for(int i=1;i<count;i++){
                V b=i==scoredKnots?tip:scoredArc[i];
                float x=Math.Min(end,i*.1f);
                float phase=x/4.96f;
                float age=Math.Max(0,f.finish-x*.04f);
                float density=M.Smooth(x/.57f)*(.31f+.69f*(1-M.Smooth((age-.066f)/.187f)));
                float light=fade*density;
                V tangent=Unit(b-a);
                float ripple=.038f*M.Wave(phase*3.6f)+.026f*M.Wave(phase*7.2f);
                float width=(f.strong?.36f:.295f)+ripple;
                V inner=V.Mix(b,scoredHub,width*(.42f+.58f*M.Smooth(x/.84f)));
                V nearA=V.Mix(a,prevInner,.26f),nearB=V.Mix(b,inner,.26f);
                // A dark, broken wake behind the actor. All bright seams stay
                // on or inside the measured perimeter rather than enlarging it.
                trail.Band(a,b,inner,prevInner,carmine,garnet,.89f*prior,.89f*light,.15f);
                trail.Band(a,b,nearB,nearA,roseFire,carmine,.97f*prior,.97f*light,.68f);
                V tail=V.Mix(inner,scoredHub,.047f+.085f*split);
                V oldTail=V.Mix(prevInner,scoredHub,.047f+.085f*split);
                trail.Band(prevInner,inner,tail,oldTail,garnet,ashViolet,.51f*prior,.51f*light,.08f);
                float strength=light*(.22f+.78f*white);
                trail.Thread(a,b,k*(f.strong?10:7),roseFire,strength);
                Filament(a,b,k*(f.strong?4.3f:3.2f),hotSteel,strength);
                Filament(V.Mix(a,nearA,.34f),V.Mix(b,nearB,.34f),1.45f*k,champagne,.87f*strength);
                if(f.strong)Filament(nearA,nearB,2.35f*k,gold,.89f*light);
                // Five fine lines inside the ribbon. Break them on fixed
                // cells so hitstop never causes the fragments to sparkle at random.
                for(int j=0;j<5;j++){
                    float s=.44f+j*.087f;
                    float tear=M.Sat((age-.052f-.012f*j)/.078f);
                    if(((i*13+j*7)%23)<(int)(tear*20))continue;
                    V offset=tangent*(tear*(j-2)*2.6f*k);
                    trail.Thread(V.Mix(a,prevInner,s)+offset,V.Mix(b,inner,s)+offset,
                        .88f*k,champagne,light*(f.strong?.4f:.27f)*(1-.55f*tear));
                }
                if(i%4==1&&i<scoredKnots&&x<3.95f){
                    V dir=Unit(inner-b);
                    float pull=M.Smooth(age/.23f);
                    V where=inner+dir*(pull*(10+4*(i%7))*k)+tangent*(pull*19*k);
                    trail.Facet(where,tangent*(k*(5+i%13)) + dir*(k*(2+i%6)),
                        k*(2+i%3),i%3==0?champagne:roseFire,ashViolet,.9f*light);
                    if(i%3!=0)trail.Band(nearA,nearB,where,where,roseFire,garnet,
                        .5f*prior,.64f*light,.04f);
                }
                a=b;prevInner=inner;prior=light;
            }
            if(cutting&&actor.finalTick<4.94f){
                float shine=fade*M.Smooth(end/.51f)*(1-M.Smooth((end-3.36f)/1.5f));
                Glint(tip,k*(f.strong?35:25),(tip-h).Bearing+21,f.strong?gold:roseFire,shine);
            }
        }
        void ScoreImpact(HarvestCue f){
            float span=f.strong?.31f:.228f;
            if(f.hit>=0&&f.hit<span){
                if(!hadContact||f.hit<contactAge)contactPoint=center+f.spot;
                float t=f.hit/span,power=1-M.Smooth(t);
                float burst=1-M.Smooth(f.hit/.107f);
                float gain=(f.strong?1.16f:.86f)*maskScale;
                V slash=new V(.916f*f.facing,.401f);
                if(f.strong){
                    // Only a confirmed finisher hit can open the gold cut.
                    float cut=1-M.Smooth(f.hit/.143f);
                    V d=slash*((82+64*(1-burst))*gain);
                    trail.Facet(contactPoint,d,8*gain*cut,pearl,gold,cut);
                    Filament(contactPoint-d,contactPoint+d,3*gain,hotSteel,cut);
                    for(int j=-1;j<=1;j+=2){
                        V at=contactPoint+d*(.66f*j);
                        Glint(at,17*gain,slash.Bearing,gold,cut);
                    }
                }
                Glint(contactPoint,(21+54*burst)*gain,slash.Bearing+37,f.strong?gold:roseFire,power);
                Glint(contactPoint,(12+38*burst)*gain,slash.Bearing,pearl,burst);
                for(int i=0;i<(f.strong?18:11);i++){
                    V d=V.Ray(137.5f*i-23,1);
                    d.x*=f.facing;
                    V at=contactPoint+d*((8+(.42f+.21f*(i%4))*124*(1-(1-t)*(1-t)))*gain);
                    V axis=d*((7+5*(i%5))*power*gain);
                    int tint=f.strong&&i%3!=1?gold:roseFire;
                    float front=InFront(at-axis,at+axis,5*gain);
                    (front>.6f?sparks:trail).Facet(at,axis,3*power*gain,pearl,tint,power);
                }
            }
            contactAge=f.hit;hadContact=f.hit>=0;
        }
    }
}
