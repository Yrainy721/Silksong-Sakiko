using System;

namespace Sakiko.Live {
    internal sealed partial class SilkArt {
        float stormTime,stormSize,shockAge,underLight;
        bool casting,litStorm,repeatPending,wasPrep;
        int beatIndex;
        float stormDrive;
        V stormCenter;
        void StopStorm(){
            casting=litStorm=repeatPending=wasPrep=false;
            stormTime=stormSize=underLight=stormDrive=0;shockAge=1;beatIndex=0;
            haveRoses=false;petalPull=petalThrow=petalPhase=0;
        }
        static float Tail(float age,float span){
            return M.Smooth(age/.027f)*(1-M.Smooth(age/span));
        }

        // Each gust has a different lifetime, depth, pitch and sweep.
        // Coordinates on a gust run from the torn tail to the cutting tip.
        // No stroke closes on itself, even during a repeat cast.
        struct Gust {
            internal float period,offset,axis,span,tilt,weight;
            internal Gust(float seconds,float start,float direction,float sweep,float incline,float strength){
                period=seconds;offset=start;axis=direction;span=sweep;tilt=incline;weight=strength;
            }
        }
        static readonly Gust[] gusts={
            new Gust(.406f,.27f,-18,.52f,.37f,1.12f),
            new Gust(.259f,.81f, 66,.31f,.71f,.68f),
            new Gust(.347f,.54f,-53,.46f,.51f,1.04f),
            new Gust(.211f,.12f, 28,-.36f,.88f,.58f),
            new Gust(.382f,.96f, 79,.55f,.29f,.89f),
            new Gust(.291f,.46f,-82,-.38f,.64f,.73f),
            new Gust(.325f,.66f, 14,.39f,.93f,.82f)
        };
        const int CutSteps=32;
        struct Fiber {
            public V p,n;
            public float depth,light,weight,split,score;
            public static Fiber Seam(Fiber a,Fiber b){
                float t=a.depth/(a.depth-b.depth);
                return new Fiber{p=V.Mix(a.p,b.p,t),n=Axis(V.Mix(a.n,b.n,t)),
                    light=M.Mix(a.light,b.light,t),weight=M.Mix(a.weight,b.weight,t),
                    split=M.Mix(a.split,b.split,t),score=M.Mix(a.score,b.score,t)};
            }
        }
        readonly Fiber[] silkPath=new Fiber[CutSteps+1];

        void PaintFiber(Fiber a,Fiber b,bool front,int edge,float w){
            StrikeInk ink=front?near:far;
            float l=a.light,r=b.light;
            if(front){
                l*=StormClear(a.p);r*=StormClear(b.p);
            }else {l*=.85f;r*=.85f;}
            if(Math.Max(l,r)<.008f)return;
            V an=a.n*(a.weight*w),bn=b.n*(b.weight*w);
            // Pale leading edge, slivers of gold and a much deeper lavender
            // cut trailing into space. Leave a clear slit before the fine echo.
            ink.Band(a.p,b.p,b.p-bn*4.3f,a.p-an*4.3f,0x777bc3,0x231f4b,l*.62f,r*.62f,0);
            ink.Band(a.p,b.p,b.p+bn*1.8f,a.p+an*1.8f,Lilac,Blue,l*.35f,r*.35f,0);
            ink.Band(a.p+an*.38f,b.p+bn*.38f,b.p-bn*.65f,a.p-an*.65f,edge,Ice,l,r,.93f);
            V qa=a.p-an*a.split,qb=b.p-bn*b.split;
            Strip(ink,qa,qb,an*.14f,bn*.14f,Pearl,Lilac,l*.69f,r*.69f,.56f);
            if(a.score>0||b.score>0){
                for(int j=0;j<5;j++){
                    float space=w*(13.5f+2.56f*j);
                    Strip(ink,a.p-a.n*space,b.p-b.n*space,a.n*(.42f*w),b.n*(.42f*w),
                          Gold,Pearl,a.score*l,b.score*r,.73f);
                }
            }
        }
        void Engrave(int i,int row,float w){
            Fiber f=silkPath[i];
            StrikeInk pen=f.depth>0?near:far;
            V p=f.p-f.n*(w*(13.5f+row*2.56f)),s=Across(f.n)*w;
            float a=f.light*f.score*2.1f*StormClear(p);
            V stem=f.n*w;
            pen.Facet(p,s*2.14f-stem*.64f,1.67f*w,Gold,Pearl,a);
            V start=p+s*1.68f-stem*.61f,end=start-stem*6.1f;
            pen.Thread(start,end,.9f*w,Gold,a);
            pen.Thread(end,end+s*2.45f+stem*1.84f,.81f*w,Gold,a*.77f);
        }

        void GustCut(int index,V focus,float radius,float alpha,float w,float release,bool zap){
            Gust g=gusts[index];
            float tick=stormTime/g.period+g.offset,age=M.Wrap(tick);
            float turn=tick-age;
            float seed=M.Wrap(turn*.381966f+index*.217f);
            // A fresh entry angle is chosen only when both ends are faded.
            // This keeps high refresh rates smooth, with no frame noise.
            // Separate the cutting pair from the wake. Let the accent
            // travel to a different plane instead of flashing all seven.
            float beat=.5f+.5f*M.Cos(stormTime*2.5f-index*.37f);
            float lead=(index==0||index==2)?.88f+.22f*beat:.53f+.41f*beat;
            float gain=alpha*lead*M.Smooth(age/.13f)*M.Smooth((1-age)/.29f);
            if(gain<.012f)return;
            float cut=M.Smooth(age),snap=1-(1-age)*(1-age);
            float bearing=g.axis+turn*47+36*cut+13*M.Wave(seed);
            V x=V.Ray(bearing,1),y=Across(x);
            float advance=seed+g.span*(1.07f*snap+.35f*age);
            float extent=g.span*(.65f+.51f*cut);
            float slant=g.tilt+.055f*M.Wave(age+seed);
            float power=g.weight*(.8f+.31f*snap);
            float sign=g.span<0?-1:1;
            bool score=index==0&&radius>105*unit&&release<.2f&&age>.14f&&age<.79f;
            for(int j=0;j<=CutSteps;j++){
                float t=j/(float)CutSteps,tail=1-t;
                float u=advance-extent*tail;
                float c=M.Cos(u),s=M.Wave(u);
                float whip=M.Wave(t*.78f+seed),fold=M.Wave(t*1.26f+age*.41f+index*.23f);
                // Narrow at the eye of the storm, thrown outward as the
                // edge straightens. Stagger two broad outer cuts with a
                // tumbling inner lash and break the symmetry on both axes.
                float inner=index==3||index==5?.31f:index==6?.75f:.50f;
                float r=M.Mix(inner,.98f,M.Smooth(.79f*t+.26f*snap))+.086f*whip*tail;
                float dx=c*r+tail*.12f*fold;
                float dy=s*r*slant+.14f*tail*whip+.044f*fold;
                V d=x*dx+y*dy;
                float length=d.Mag;
                if(length>1)d=d*(1/length);
                float taper=M.Smooth(t/.55f)*M.Smooth(tail/.16f);
                float breakUp=release<=0?1:M.Smooth((.69f+.46f*M.Wave(t*3.6f+seed)-release)*3);
                silkPath[j]=new Fiber{
                    p=focus+d*radius,depth=(s+.21f*fold+.12f*whip)*(index%3==1?-1:1),
                    weight=(.24f+(2.1f+2.5f*t)*taper)*power,
                    light=gain*M.Smooth(t/.38f)*M.Smooth(tail/.043f)*breakUp,
                    split=3.75f+.93f*whip+.41f*fold,
                    score=score?.155f*M.Smooth((t-.22f)/.17f)*M.Smooth((.76f-t)/.14f)*
                        M.Smooth((age-.14f)/.12f)*M.Smooth((.79f-age)/.18f):0
                };
            }
            int edge=zap&&index%2==0?0xffedc6:index==4?0xfff3dc:Ice;
            for(int j=0;j<=CutSteps;j++){
                V tangent=silkPath[Math.Min(j+1,CutSteps)].p-silkPath[Math.Max(j-1,0)].p;
                silkPath[j].n=Across(Axis(tangent))*(-sign);
                if(j==0)continue;
                Fiber a=silkPath[j-1],b=silkPath[j];
                if((a.depth>0)==(b.depth>0))PaintFiber(a,b,b.depth>0,edge,w);
                else{
                    Fiber seam=Fiber.Seam(a,b);
                    PaintFiber(a,seam,a.depth>0,edge,w);PaintFiber(seam,b,b.depth>0,edge,w);
                }
            }
            if(score){Engrave(14,3,w);Engrave(18,1,w);}
            Fiber end=silkPath[CutSteps-2];
            V dir=Axis(silkPath[CutSteps-1].p-end.p);
            float spark=end.light*StormClear(end.p);
            StrikeInk pass=end.depth>0?near:far;
            pass.Facet(end.p,dir*(w*10*power),w*2.78f,Ice,Gold,spark*.83f);
            if(index==0||index==2||index==6){
                pass.Star(end.p,9*w,dir.Bearing,Gold,spark*.69f);
            }
        }

        void StormSpray(V focus,float radius,float alpha,float beat,float release,float w){
            // Accelerate out on the opening hit and each real extension.
            // At the end let the fragments shear off along the cut.
            if(beat<=0&&release<=0)return;
            float tail=release>0?M.Wave(.5f*release):beat;
            for(int i=0;i<11;i++){
                float f=M.Wrap(i*.618034f);
                float bearing=i*137.508f+stormTime*(release>0?108:42)+21*f;
                V axis=V.Ray(bearing,1),side=Across(axis);
                float distance=release>0?.62f+.28f*f+.12f*release:.95f-(.54f+.13f*f)*beat;
                V at=focus+axis*(radius*distance);
                V dir=Axis(axis*(release>0?.33f:1)+side*(.36f+f));
                StrikeInk ink=i%3==1?near:far;
                float light=alpha*tail*StormClear(at);
                float span=(5+14*f)*w*(release>0?.72f:1.33f);
                bool gilded=release<=0&&i%3!=1;
                ink.Facet(at,dir*span,(gilded?2.2f+f:1.5f+f)*w,Ice,gilded?0xffb849:i%4==0?Gold:Lilac,light);
                if(i%3==0)ink.Star(at,6*w,bearing,Gold,light*.79f);
            }
        }
        bool DrawStorm(Motion actor,Input u,float dt){
            string name=u.clip.name;
            bool prep=name=="AirSphere Antic",end=name=="AirSphere End",repeat=name=="AirSphere RepeatAntic";
            float t=M.Sat(u.frame/u.clip.Count);
            if(!casting||prep&&!wasPrep){StopStorm();casting=true;drifting=false;}
            wasPrep=prep;
            float normal=plain.Visible,zap=charged.Visible;
            bool active=bubble&&bubble.gameObject.activeInHierarchy;
            bool shell=normal>0||zap>0;
            float radius=0,alpha=0,release=0;
            V focus=center;
            if(active&&shell){
                var tr=bubble.transform;var sc=tr.lossyScale;
                var offset=bubble.offset;
                focus=Room(tr.TransformPoint(new UnityEngine.Vector3(offset.x,offset.y,0)));
                radius=64*bubble.radius*Math.Max(Math.Abs(sc.x),Math.Abs(sc.y));
                if(radius>10*unit&&radius<960){
                    stormSize=radius;stormCenter=focus;
                    alpha=Math.Max(normal,zap);
                }else radius=0;
            }
            bool real=radius>0;
            if(repeat)repeatPending=true;
            if(real&&!prep&&!repeat&&!end&&(!litStorm||repeatPending)){
                if(litStorm)beatIndex++;
                repeatPending=false;litStorm=true;shockAge=0;
            }else shockAge+=dt;
            // Continue through a blank native animation cell. Delay a
            // pending repeat impulse until its live sphere is back.
            float beat=end||repeat?0:1-M.Smooth(shockAge/.175f);
            float fold=repeat?M.Smooth(t):0;
            stormDrive=M.Mix(stormDrive,beat*.57f-fold*.43f,M.Response(dt,38));
            stormTime+=dt*(1+stormDrive);
            if(prep||repeat){
                GatherSilk(actor,t,repeat);
                if(prep){
                    underLight=.44f;
                    SwirlRoses(V.Mix(Project(actor.StormGrip),Project(actor.FreeHand),.5f),146*unit,unit,.91f,M.Smooth(t),0,dt,true);
                    return real;
                }
            }
            if(end&&stormSize>0){
                release=M.Smooth(t);
                if(!active||!bubble.enabled)release=.18f+.82f*release;
                if(!real){focus=stormCenter;radius=stormSize;alpha=.76f;}
            }
            if(end)ReleaseRoses();
            FallRoses(dt);
            if(radius<=0||alpha<.012f){
                if(repeat&&stormSize>0)SwirlRoses(center,stormSize,unit,.81f,fold,0,dt,false);
                return false;
            }
            float w=unit*M.Clamp(radius/(187*unit),.50f,1.20f);
            underLight=(.46f+.12f*beat-.17f*fold)*(1-release);
            float light=alpha*(1-release)*(.97f+.26f*beat-.42f*fold);
            float size=radius*(1-.18f*release-.24f*fold);
            for(int i=0;i<gusts.Length;i++)GustCut(i,focus,size,light,w,release,zap>normal);
            if(!end)SwirlRoses(focus,radius,w,alpha,fold,beat,dt,false);
            if(beat>0&&real)BreakOut(focus,radius,alpha,w,zap>normal,u.face);
            StormSpray(focus,radius,alpha,beat,release,w);
            return real;
        }
    }
}
