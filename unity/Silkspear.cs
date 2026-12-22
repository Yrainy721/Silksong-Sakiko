using System;
using UnityEngine;

namespace Sakiko.Live {
    internal sealed partial class SilkArt {
        float throwTime;
        bool throwing,tracking,replaceThread;
        V tip,heel;
        readonly Shell tether=new Shell();

        // These three effects are animated by the vanilla weapon. Leave
        // alpha and all animator keys intact. If its colour was animated
        // since our previous frame, that new colour is the next baseline.
        sealed class SilkTint {
            SpriteRenderer art;
            Color original,painted;
            bool touched;
            public void Set(SpriteRenderer r){Paint(false);art=r;}
            public void Paint(bool show){
                if(!art){touched=false;return;}
                Color c=art.color;
                bool same=touched&&c.r==painted.r&&c.g==painted.g&&c.b==painted.b;
                if(same){c.r=original.r;c.g=original.g;c.b=original.b;}
                if(!show||!art.enabled||!art.gameObject.activeInHierarchy||!art.sprite||art.forceRenderingOff){
                    if(same)art.color=c;
                    touched=false;return;
                }
                original=c;c.r*=.84f;c.g*=.85f;
                art.color=c;painted=art.color;touched=true;
            }
        }
        readonly SilkTint arc=new SilkTint(),glow=new SilkTint(),burst=new SilkTint();
        void BindThread(){
            tether.art=Find<SpriteRenderer>(Needle+"thread");
            arc.Set(Find<SpriteRenderer>(Needle+"thread/zap thread"));
            glow.Set(Find<SpriteRenderer>(Needle+"glow"));
            burst.Set(Find<SpriteRenderer>(Needle+"burst"));
        }
        void TintThread(bool liveThread){
            tether.Replace(liveThread&&replaceThread&&line.HasInk);
            arc.Paint(liveThread);glow.Paint(liveThread);burst.Paint(liveThread);
        }

        float shotAge,wallAge,furthest,returnWeight,streamTime;
        bool fired,knocked,primed;
        V releaseHand,releaseDir;
        void StopSpear(){
            throwTime=furthest=returnWeight=streamTime=0;
            shotAge=wallAge=1;
            trailCount=0;haveNose=false;
            fired=knocked=primed=throwing=tracking=replaceThread=false;
        }

        // The white rapier remains the centre line. Two swept edges make a
        // sharp spearhead. All broad colour sits behind the steel, and all
        // distances are measured backwards from the actual rendered point.
        void Lance(V dir,float length,float power,float impact){
            V n=Across(dir);
            float w=unit*(1+.42f*impact-.31f*returnWeight);
            float reach=Math.Min(167*unit,length*.84f);
            for(int sign=-1;sign<=1;sign+=2){
                V side=n*sign;
                V prev=tip,basePrev=tip;
                float last=0;
                for(int j=1;j<=18;j++){
                    float t=j/18f;
                    V mid=tip-dir*(reach*t);
                    float flare=M.Smooth(t/.39f)*(1-.59f*M.Smooth((t-.37f)/.63f));
                    float wing=sign>0?1:.86f;
                    V p=mid+side*((t*(1-t)*29+11*flare)*w*wing);
                    float a=power*M.Smooth(t/.11f)*(1-M.Smooth((t-.24f)/.76f))*FaceClear(p);
                    far.Band(prev,p,mid,basePrev,Lilac,Blue,last*.73f,a*.73f,.21f);
                    far.Band(prev,p,p+side*(w*16),prev+side*(w*16),Lilac,Blue,last*.41f,a*.41f,0);
                    Strip(far,prev,p,side*(w*1.92f),side*(w*1.92f),Ice,Pearl,last,a,.59f);
                    basePrev=mid;prev=p;last=a;
                }
                V fork=tip-dir*(reach*.29f)+side*(w*10);
                V point=fork-dir*(reach*.32f)+side*(w*(sign>0?14:9));
                float opening=power*FaceClear(fork);
                far.Band(fork,point,point,fork-side*(w*4),sign>0?Gold:Pearl,Lilac,opening,.02f,.4f);
            }
            float bright=power*FaceClear(tip);
            near.Facet(tip-dir*(w*16),dir*(w*16),3.65f*w,Ice,Gold,bright*.95f);
            near.Star(tip-dir*(3*w),w*(9+7*impact),dir.Bearing,Gold,bright*.84f);
        }

        // An expanding pressure front stays at the launch location for a
        // few frames. The slant makes the ejection legible in either facing.
        void FireBeat(){
            if(!fired||shotAge>=.147f)return;
            float t=shotAge/.147f,open=1-(1-t)*(1-t);
            float w=unit,alpha=1-M.Smooth(t);
            V dir=releaseDir,up=Across(dir),p=releaseHand+dir*((21+31*open)*w);
            for(int sign=-1;sign<=1;sign+=2){
                V side=up*sign;
                V a=p;
                float last=.89f;
                for(int i=1;i<=12;i++){
                    float s=i/12f;
                    V b=p+side*(s*w*(14+45*open))-dir*(s*s*w*(17+28*open));
                    float light=(1-s*s)*FaceClear(b);
                    line.Band(a,b,b-dir*(21*w),a-dir*(21*w),Lilac,Blue,last*alpha*.73f,light*alpha*.73f,0);
                    Strip(line,a,b,dir*(2.65f*w),dir*(2.65f*w),Ice,Pearl,last*alpha,light*alpha,.67f);
                    a=b;last=light;
                }
                for(int i=0;i<4;i++){
                    float q=M.Wrap(.73f*i+.32f*sign);
                    V d=Axis(dir*(i==1?-.7f:.62f+q)+side*(.41f+q*.78f));
                    V b=p+d*((11+open*(41+34*q))*w);
                    line.Facet(b,d*((18+q*10)*w),2.48f*w,i==0?Gold:Ice,Lilac,alpha*FaceClear(b));
                }
            }
            sparks.Star(p,(18+14*(1-open))*w,dir.Bearing,Gold,alpha*FaceClear(p));
        }

        // Cut exactly where each strand passes from one side of the
        // blade plane to the other. Narrow the helix on the return.
        void Coil(float phase,float power,float radius,int which){
            V v=tip-heel,side=Across(Axis(v));
            const int cells=12;
            const float turns=1.32f;
            float offset=M.Wrap(phase+which*.5f);
            int first=(int)Math.Floor(offset*2);
            for(int half=first;half<(offset+turns)*2;half++){
                float a=M.Sat((half*.5f-offset)/turns),b=M.Sat(((half+1)*.5f-offset)/turns);
                if(b-a<.0001f)continue;
                bool forward=(half&1)==0;
                StrikeInk pass=forward?near:far;
                V prev=new V(),prevSide=new V();
                float last=0;
                for(int j=0;j<=cells;j++){
                    float t=M.Mix(a,b,(float)j/cells),wrap=offset+t*turns;
                    float pinch=M.Smooth(t/.22f)*M.Smooth((1-t)/.34f);
                    float depth=Math.Abs(M.Wave(wrap));
                    V p=heel+v*(.18f+.816f*t)+side*(radius*pinch*M.Cos(wrap));
                    float alpha=power*pinch*(.69f+.31f*depth)*FaceClear(p)*(forward?1:.81f);
                    V width=side*((.91f+1.44f*depth)*unit*(which==0?1:.73f));
                    if(j!=0){
                        Strip(pass,prev,p,prevSide*3.7f,width*3.7f,Lilac,Blue,last*.32f,alpha*.32f,.09f);
                        Strip(pass,prev,p,prevSide,width,which==0?Ice:0xffedc2,
                              which==0?Lilac:Gold,last,alpha,.83f);
                    }
                    last=alpha;prev=p;prevSide=width;
                }
            }
        }
        // A taut white thread connects the actual palm and pommel. The
        // two broken slipstreams peel off while accelerating, then gather
        // into the same thread. No free-floating duplicate of the needle.
        bool Taut(float power){
            V v=heel-hand,forward=Axis(v),side=Across(forward);
            float length=v.Mag;
            if(length<9*unit||length>2000||V.Cross(side,Axis(tip-heel))>.12f)return false;
            float tension=M.Smooth(length/(136*unit));
            float pulse=M.Wrap(throwTime*2.44f);
            V prev=hand;
            float last=0;
            for(int i=1;i<=36;i++){
                float t=i/36f;
                float bend=(1-tension)*5.5f+1.8f;
                V p=hand+v*t+side*(unit*bend*M.Wave(.5f*t)*M.Wave(t-throwTime*3.1f));
                float wave=M.Mix(Tail(M.Wrap(pulse-t),.36f),Tail(M.Wrap(pulse+t),.36f),returnWeight);
                float alpha=(.71f+.29f*wave)*power*FaceClear(p)*M.Smooth(t*length/(10*unit));
                Strip(line,prev,p,side*(5*unit),side*(5*unit),Lilac,Blue,last*.32f,alpha*.32f,.15f);
                Strip(line,prev,p,side*(1.32f*unit),side*(1.32f*unit),Ice,Lilac,last,alpha,.84f);
                prev=p;last=alpha;
            }
            if(tension>.12f){
                for(int k=0;k<2;k++){
                    float sign=k==0?-1:1;
                    prev=hand;last=0;
                    for(int j=1;j<=31;j++){
                        float t=j/31f,skew=M.Wave(t*.64f+throwTime*1.34f+.13f*k);
                        float curl=(6+13*skew)*M.Wave(t*.5f)*tension;
                        V p=hand+v*t+side*(curl*sign*unit*(1-.82f*returnWeight));
                        float a=M.Smooth(t/.4f)*M.Smooth((1-t)/.25f)*power*.61f*FaceClear(p);
                        Strip(line,prev,p,side*(1.14f*unit),side*(1.14f*unit),Pearl,Lilac,last,a,.63f);
                        last=a;prev=p;
                    }
                }
                for(int i=0;i<5;i++){
                    float seed=M.Wrap(i*.618f+.22f);
                    float pos=M.Wrap(streamTime*(1.47f+seed)+seed);
                    V at=hand+v*pos+side*(unit*(i%2==0?1:-1)*(6+seed*22));
                    float a=power*tension*M.Wave(pos*.5f)*FaceClear(at);
                    V blade=forward*(unit*(12+seed*23)*(1-2*returnWeight));
                    line.Facet(at,blade,1.82f*unit,i==1?Gold:Ice,Lilac,.76f*a);
                }
            }
            return line.HasInk;
        }
        void ChargeTip(Motion actor,Input u,bool catching){
            V a=Project(actor.guard),b=Project(actor.tip),d=b-a;
            if(d.Mag<16*unit)return;
            float t=M.Sat(u.frame/u.clip.Count);
            float head=catching?1-M.Smooth(t):M.Smooth((t+.035f)/.87f);
            float power=catching?.88f*(1-M.Smooth(t)):M.Smooth(t/.25f);
            V side=Across(Axis(d))*unit;
            V previous=a;
            float prior=0;
            for(int j=1;j<=18;j++){
                float r=head*j/18f;
                V at=a+d*r;
                float light=power*FaceClear(at)*M.Smooth(r/.1f)*(.49f+.61f*M.Smooth(1-(head-r)/.36f));
                Strip(far,previous,at,side*10,side*10,Lilac,Blue,prior*.39f,light*.39f,.22f);
                Strip(near,previous,at,side*1.76f,side*1.76f,Ice,Pearl,prior,light,.75f);
                prior=light;previous=at;
            }
            if(!catching){
                for(int i=0;i<5;i++){
                    V ray=V.Ray(i*137+23*t,unit);
                    float q=M.Sat(t*1.46f-.107f*i);
                    V at=a+ray*(5+38*(1-q));
                    far.Facet(at,ray*7.5f,1.7f*unit,i==1?Gold:Pearl,Lilac,
                              FaceClear(at)*.86f*M.Wave(q*.5f));
                }
            }
            near.Star(previous,unit*(5+11*head),d.Bearing,Gold,prior*.96f);
        }
        void DrawSpear(Motion actor,Flight flight,bool outNow,Input u,float dt){
            replaceThread=false;
            bool antic=u.clip.name.StartsWith("NeedleThrow Antic",StringComparison.Ordinal);
            if(!throwing||antic&&fired&&!outNow){StopSpear();throwing=true;}
            if(antic)primed=true;
            throwTime+=dt;shotAge+=dt;wallAge+=dt;
            bool catching=u.clip.name=="NeedleThrow Catch";
            // Key the release to the first actual throw cell, not the
            // existence of a visible outbound sprite. At a wall the very
            // first readable cell can already be the thunk.
            bool release=u.clip.name=="NeedleThrow Throwing"&&primed;
            if(release&&!fired){
                releaseHand=Project(actor.GripCentre);
                releaseDir=Axis(Project(new V(64,0))-Project(new V(0,0)));
                fired=true;shotAge=0;
            }
            if(outNow){
                var plane=flight.Layer.transform;
                Vector2 p=flight.Tip,h=flight.Tail;
                tip=Room(plane.TransformPoint(new Vector3(p.x/64,p.y/64,0)));
                heel=Room(plane.TransformPoint(new Vector3(h.x/64,h.y/64,0)));
                float length=(tip-heel).Mag;
                tracking=length>20*unit&&length<650*unit;
                if(!tracking)return;
                V dir=Axis(tip-heel);
                if(!fired){
                    fired=true;releaseHand=Project(actor.GripCentre);releaseDir=dir;
                    // Entering via F8 halfway through a cast should not
                    // invent a second launch at a distant blade.
                    if(!catching&&!flight.IsThunk&&(primed||(heel-hand).Mag<201*unit))shotAge=0;
                }
                if(shotAge==0&&!flight.IsThunk)releaseDir=dir;
                if(flight.IsThunk&&!knocked){knocked=true;wallAge=0;}
                float distance=(tip-hand).Mag;
                furthest=Math.Max(furthest,distance);
                if(catching||furthest-distance>26*unit)
                    returnWeight=M.Mix(returnWeight,1,M.Response(dt,31));
                streamTime+=dt*(1-2*returnWeight);
                float flash=1-M.Smooth(shotAge/.121f);
                float fade=flight.Opacity*(flight.IsThunk?.77f:1)*(1-.24f*returnWeight);
                if(!flight.IsThunk&&!catching)SampleNose(dir,fade);
                else haveNose=false;
                float amplitude=M.Clamp(length*.113f,13*unit,28*unit)*(flight.IsThunk?.61f:1);
                amplitude*=1-.52f*returnWeight;
                Lance(dir,length,fade,flash);
                float phase=-shotAge*2.04f;
                Coil(phase,fade,amplitude,0);Coil(phase,fade,amplitude,1);
                if(flight.IsThunk&&wallAge<.10f){
                    float q=wallAge/.10f;
                    for(int i=-1;i<=1;i+=2){
                        V ray=Axis(Across(dir)*i-dir*.42f);
                        near.Facet(tip+ray*((7+19*q)*unit),ray*(10*unit),2*unit,Ice,Lilac,
                                   fade*FaceClear(tip)*(1-q));
                    }
                }
                float thread=tether.Visible;
                if(thread>0)replaceThread=Taut(fade*thread);
                return;
            }
            tracking=haveNose=false;
            if(actor.Stowed||(!catching&&!antic))return;
            ChargeTip(actor,u,catching);
            if(catching&&fired)CatchSilk(actor,M.Sat(u.frame/u.clip.Count));
        }
    }
}
