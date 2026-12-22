using System;

namespace Sakiko.Live {
    internal sealed partial class SilkArt {
        // Sample the actual tip sweep in room space. The player can turn
        // and the projectile can be caught without dragging the old light.
        struct LightCut {
            public V start,end,side;
            public float age,duration,power,spread;
        }
        readonly LightCut[] wake=new LightCut[18];
        int trailCount;
        bool haveNose;
        float betweenSamples;
        V lastNose;
        void AgeWake(float dt){
            for(int i=0;i<trailCount;i++)wake[i].age+=dt;
            if(haveNose)betweenSamples+=dt;
        }
        void SampleNose(V dir,float opacity){
            V from=lastNose;
            if(!haveNose){lastNose=tip;betweenSamples=0;haveNose=true;return;}
            V delta=tip-from;
            float length=delta.Mag;
            if(length<2.6f*unit)return;
            lastNose=tip;
            float period=betweenSamples;betweenSamples=0;
            float along=dir.x*delta.x+dir.y*delta.y;
            // Reject teleports, the reversing thunk cel and purely lateral
            // sprite offsets. The return travels on its own silver thread.
            if(length>405*unit||along<length*.68f||returnWeight>.26f)return;
            if(trailCount==wake.Length){
                Array.Copy(wake,1,wake,0,wake.Length-1);trailCount--;
            }
            wake[trailCount++]=new LightCut{
                start=from,end=tip,side=Across(Axis(delta)),duration=period,
                power=opacity*(1-returnWeight),spread=unit*(1+.42f*(1-M.Smooth(shotAge/.16f)))
            };
        }
        void SpearWake(){
            // The trail peels into two tapered slipstreams and loses its
            // white core very quickly. The soft tail lasts under 0.1 s.
            const float life=.089f;
            int keep=0;
            for(int i=0;i<trailCount;i++){
                LightCut c=wake[i];
                if(c.age>=life)continue;
                float t=c.age/life,tail=M.Sat((c.age+c.duration)/life);
                float left=(1-M.Smooth(tail))*c.power*FaceClear(c.start);
                float right=(1-M.Smooth(t))*c.power*FaceClear(c.end);
                V a=c.start,b=c.end;
                V side=c.side*c.spread;
                V low=side*(1+tail*13),high=side*(1+t*13);
                // Submit oldest to newest. Both edges use the same age at
                // their joint, including when the game is paused.
                Strip(far,a,b,low*1.7f,high*1.7f,Lilac,Blue,left*.4f,right*.4f,.48f);
                Strip(far,a,b,side*2.35f,side*2.35f,Ice,Lilac,left*.86f*(1-tail),right*.86f*(1-t),.74f);
                Strip(far,a+low,b+high,side*1.36f,side*1.36f,Pearl,Lilac,left*.71f,right*.71f,.32f);
                Strip(far,a-low,b-high,side*1.08f,side*1.08f,Gold,Pearl,left*.52f,right*.52f,.48f);
                wake[keep++]=c;
            }
            trailCount=keep;
        }
        void CatchSilk(Motion actor,float t){
            // Two returning filaments converge at the real grip. This is
            // deliberately cooler and smaller than an enemy hit.
            V knot=Project(actor.GripCentre);
            float pull=M.Smooth(t/.69f);
            float light=(1-M.Smooth((t-.53f)/.47f))*FaceClear(knot);
            V dir=Axis(Project(actor.tip)-knot),side=Across(dir);
            float span=Math.Min(106*unit,(Project(actor.tip)-knot).Mag*.84f);
            for(int i=-1;i<=1;i+=2){
                V prev=knot;
                float last=0;
                for(int j=1;j<=14;j++){
                    float r=j/14f;
                    float curl=M.Wave(r*.5f)*unit*(12+8*r)*(1-pull)*i;
                    V p=knot+dir*(span*r*(1-pull))+side*curl;
                    float a=light*M.Smooth((1-r)/.56f)*FaceClear(p);
                    Strip(far,prev,p,side*(1.32f*unit),side*(1.32f*unit),Ice,Lilac,last,a,.67f);
                    prev=p;last=a;
                }
            }
            float glint=light*M.Smooth((t-.21f)/.35f);
            near.Star(knot,10.5f*unit,dir.Bearing+18,Pearl,glint);
            near.Facet(knot,dir*(16*unit),1.56f*unit,Ice,Lilac,glint*.81f);
        }
    }
}
