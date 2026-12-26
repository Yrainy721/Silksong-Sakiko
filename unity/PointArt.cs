using System;
using UnityEngine;

namespace Sakiko.Live {
    internal sealed partial class StrikeArt {
        const int tide=0x5396db, foam=0x85f7eb, bronze=0xc48349, alloy=0xffdf9e;
        bool PointArt {get{return set==Crest.Architect||set==Crest.Seafarer;}}
        float rotorPhase;
        void ClearPointArt(){
            rotorPhase=0;anchor=null;lastCatch=null;catchAge=1;cordLife=0;latched=false;
        }
        void PointCuts(PlayMakerFSM attacks,Input u,Motion actor,MeshRenderer layer,Vector3 size,
                       Color32 tint,Texture2D page,int main,float dt){
            Clip c=u.clip;
            bool sea=set==Crest.Seafarer;
            bool swing=c.kind==Act.Attack&&c.Family==set&&c.curve!=null&&
                       c.name!="DownSpike Recovery"&&!actor.Stowed&&u.circlet<=0;
            bool priming=!sea&&c.Family==set&&c.name=="Dash Attack Charge"&&!actor.Stowed;
            bool drill=swing&&!sea&&c.DownCut;
            if(sea){
                catchAge+=dt;
                if(catchAge>.20f)lastCatch=null;
                if(!swing&&c.name!="Hook Cancel"){cordLife=0;latched=false;anchor=null;}
            }
            for(int i=0;i<washes.Count;i++)washes[i].Apply(true);
            if(!swing&&!priming&&hitCount==0&&runCount==0&&!latched&&cordLife<=0){
                lastStroke=null;
                if(spellDrawn){trail.Hide();sparks.Hide();spellDrawn=false;}
                return;
            }
            var matrix=layer.transform.localToWorldMatrix;
            V scale=new V(-size.x*actor.TurnWidth/64,-size.y/64);
            V shift=actor.SkillOffset+new V(actor.WallShift,actor.BodyOffset+actor.Dip);
            V h=Project(matrix,shift,scale,actor.guard),p=Project(matrix,shift,scale,actor.tip);
            maskHead=Project(matrix,shift,scale,actor.head);
            maskHand=Project(matrix,shift,scale,actor.wrist);
            maskHem=Project(matrix,shift,scale,actor.FreeHand);
            maskScale=M.Clamp((Project(matrix,shift,scale,actor.head+new V(0,32))-maskHead).Mag/32,.3f,2.5f);
            trail.Begin(layer,tint);sparks.Begin(layer,tint);
            if(swing){
                float t=u.gear.timed?u.gear.time:c.curve.BodyTime(c,u.frame);
                float power=M.Smooth((actor.EdgeWeight-.11f)/.80f);
                if(c.PointCut||c.route==3&&!c.Hooked){
                    float reveal=sea?3:c.route==1?1:2;
                    power*=M.Smooth((t-reveal+.39f)/.53f);
                }
                if(c.Rip)power*=1-M.Smooth((t-1.41f)/1.84f);
                if(c.Hooked||c.Tension||drill){
                    runCount=0;lastStroke=null;
                }else{
                    // Preserve the actual curvature between two rendered samples.
                    float gap=t-sampleTick;
                    int n=1;
                    if(lastStroke==c&&u.face*face>0&&u.frame>=lastFrame&&dt>0&&dt<.08f&&
                       gap>.26f&&gap<3.6f&&(c.PointCut||c.route==3||c.route==9||c.Rip))
                        n=Math.Min(12,(int)Math.Ceiling(gap/.21f));
                    if(n>1){
                        Reach g=u.gear;g.timed=true;g.time=sampleTick;
                        V a=c.curve.Sample(c,0,g).point;
                        g.time=t;V b=c.curve.Sample(c,0,g).point;
                        for(int i=1;i<n;i++){
                            float k=i/(float)n;
                            g.time=M.Mix(sampleTick,t,k);
                            V bend=c.curve.Sample(c,0,g).point-V.Mix(a,b,k);
                            V offset=Room(matrix.MultiplyVector(new Vector3(bend.x*scale.x,bend.y*scale.y,0)));
                            Stroke(u,V.Mix(sampleGuard,h,k),V.Mix(sampleTip,p,k)+offset,M.Mix(pointPower,power,k),dt/n);
                        }
                    }
                    Stroke(u,h,p,power,dt/n);
                    sampleTick=t;sampleGuard=h;sampleTip=p;pointPower=power;
                }
                if((p-h).Mag>30&&power>.015f){
                    if(sea){
                        if(!c.Hooked&&!c.Tension)Wake(h,p,t,power,c.Rip);
                    }else if(drill){
                        rotorPhase=M.Wrap(rotorPhase+dt*(c.route==14?6.8f:4.8f));
                        Drill(h,p,power,c.route==14);
                    }else Dial(h,p,t,power,c.route==15||c.route==9);
                }
            }else{
                lastStroke=null;
                if(c.kind==Act.Attack||c.kind==Act.Guard||c.kind==Act.Stagger||u.circlet>0)runCount=0;
                AgeTrail(dt);
                if(priming){
                    rotorPhase=M.Wrap(rotorPhase+dt*2.7f);
                    Collar(p,Unit(p-h),18-11*rotorPhase,.68f*(1-rotorPhase));
                }
            }
            if(runCount>1)DrawTrail();
            if(sea)Strings(attacks,c,h,p,dt,swing);
            DrawHits(dt);spellDrawn=trail.HasInk||sparks.HasInk;
            trail.End(layer,page,main);sparks.End(layer,page,main);
        }
        float pointPower;
        void PointSeam(Edge a,Edge b){
            bool sea=set==Crest.Seafarer;
            int rim=sea?foam:alloy;
            Seam(a,b,0,1,rim,sea?tide:bronze,.58f,.04f);
            Seam(a,b,0,.17f,pearl,rim,.97f,.71f);
            if(sea){
                float s=.63f+.13f*M.Wave(a.distance/86),t=.63f+.13f*M.Wave(b.distance/86);
                trail.Thread(a.At(s),b.At(t),1.34f,foam,.69f*a.alpha);
            }else Glaze(a,b,.53f,.13f,65,.89f);
        }
        // Thin foreground accents retreat behind the head and both hands.
        void Filament(V a,V b,float width,int color,float alpha){
            float front=InFront(a,b,width);
            if(front<1)trail.Thread(a,b,width,color,(1-front)*alpha);
            if(front>0)sparks.Thread(a,b,width,color,front*alpha);
        }
        void Dial(V h,V p,float t,float power,bool charged){
            V d=Unit(p-h),side=Across(d);
            float length=Math.Min((p-h).Mag*.83f,charged?159:112);
            float spread=charged?18:11;
            for(int sign=-1;sign<=1;sign+=2){
                V a=p-d*length+side*(spread*sign),b=p-d*9;
                trail.Band(a,b,p,a-side*(sign*3),alloy,bronze,.06f,power,.39f);
                Filament(a,b,1.26f,sign>0?pearl:alloy,power*.83f);
                if(sign<0)continue;
                for(int i=1;i<=9;i++){
                    float k=i*.095f;
                    V tick=V.Mix(b,a,k);
                    float alpha=power*M.Smooth((t*2.7f+1-i*.52f))*(1-.53f*k);
                    Filament(tick,tick+side*(i%3==0?8:3.6f),i%3==0?1.55f:1,alloy,alpha);
                }
            }
            trail.Facet(p-d*11,d*11,3.2f,pearl,gold,power);
            if(charged)Collar(p-d*(14+length*M.Sat(t/6)),d,7+15*power,power);
        }
        void Collar(V at,V d,float radius,float alpha){
            V side=Across(d),a=at+side*radius;
            for(int i=1;i<=24;i++){
                V unit=V.Ray(i*15,1);
                V b=at+side*(radius*unit.x)+d*(radius*.28f*unit.y);
                if(i%6!=0)Filament(a,b,1.65f,i%6==1?pearl:gold,alpha);
                a=b;
            }
        }
        void Drill(V h,V p,float power,bool charged){
            V d=Unit(p-h),s=Across(d);
            float length=Math.Min((p-h).Mag*.83f,175);
            for(int strand=0;strand<2;strand++){
                V a=p;
                for(int i=1;i<=38;i++){
                    float k=i/38f,angle=rotorPhase+strand*.5f+k*1.82f;
                    float width=(charged?27:19)*k;
                    V b=p-d*(k*length)+s*(width*M.Wave(angle));
                    float fade=power*(1-.63f*k);
                    trail.Thread(a,b,5.6f,bronze,.39f*fade);
                    if(M.Wave(angle+.25f)>0)Filament(a,b,2.45f,strand==0?pearl:gold,fade);
                    else trail.Thread(a,b,1.54f,alloy,.56f*fade);
                    a=b;
                }
            }
            if(charged)Collar(p-d*(length*.75f),d,22,power*.75f);
            trail.Facet(p-d*13,d*13,4,pearl,alloy,power);
        }
        void Wake(V h,V p,float t,float power,bool rip){
            V axis=Unit(h-p),side=Across(axis);
            float length=Math.Min((h-p).Mag*.86f,rip?126:94);
            for(int i=-1;i<=1;i+=2){
                V a=p;
                for(int j=1;j<=12;j++){
                    float k=j/12f;
                    float wave=M.Wave(k*.84f-t*.061f+i*.19f);
                    V b=p+axis*(length*k)+side*(i*k*(14+wave*6));
                    float alpha=power*(1-k*.85f);
                    trail.Band(a,b,b+side*(i*4),a+side*(i*4),foam,tide,.55f*alpha,.48f*alpha,.07f);
                    Filament(a,b,1.47f,i<0?pearl:foam,alpha);
                    if(j==7||j==10)trail.Facet(b+side*(i*(8+wave*4)),axis*(j==7?4:2.6f),1.75f,ice,foam,alpha);
                    a=b;
                }
            }
        }
        void PointHit(Burst b,float t,float away,float alpha,float flash){
            bool sea=set==Crest.Seafarer;
            int rim=sea?foam:alloy;
            V centerHit=b.origin;
            V axis=b.direction.Mag>.5f?b.direction:new V(1,0);
            float size=(b.charged?1.36f:1)*(.58f+.42f*flash);
            float front=InFront(centerHit,centerHit,13);
            StrikeInk ink=front>.5f?sparks:trail;
            ink.Facet(centerHit,axis*(21*size),3.5f*size,pearl,rim,alpha);
            ink.Facet(centerHit,Across(axis)*(14*size),2.5f,pearl,rim,flash);
            for(int i=0;i<(b.charged?9:6);i++){
                float z=M.Wrap(i*.618034f+b.route*.213f);
                V d=V.Ray(axis.Bearing+(z-.5f)*(sea?291:218),1);
                V at=centerHit+d*((7+away*(20+29*M.Wrap(3*z)))*size)+new V(0,15*t*t);
                float fade=alpha*InFront(at,at,6);
                sparks.Facet(at,d*((sea?4:8)*(1-t*.51f)),sea?2.34f:1.42f,pearl,rim,fade);
                if(!sea)trail.Thread(at-d*(14*alpha),at,1.6f,bronze,alpha*.83f);
            }
        }
    }
}
