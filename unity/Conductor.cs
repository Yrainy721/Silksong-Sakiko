using System;

namespace Sakiko.Live {
    internal sealed partial class OvertureArts {
        // The baton is a pair of projected wrists. The score hangs from the
        // last wind-up pose, then stays at the cast site as Sakiko moves on.
        struct Cue {
            internal V at,grip,open,root;
            internal float k,side,seed,t,age;
            internal bool zap;
            internal V Offset(float x,float y){return new V(x*side*k,y*k);}
            internal V Point(float x,float y){return at+Offset(x,y);}
        }
        const float Decay=.46f;
        readonly Cue[] beats=new Cue[2];
        Cue cue;
        int beatCount,castIndex;
        bool prepared;
        void ResetConductor(){
            prepared=false;beatCount=0;
        }
        void PrepareCue(Input u,bool quick){
            float frame=M.Sat(u.frame/u.clip.Count);
            // The repeat has only two cells. Start with the keys raised.
            float t=M.Sat((quick?.59f+.41f*frame:frame)/.82f);
            if(!prepared||lastBomb!=u.clip.name||t<cue.t-.1f){
                // One stable layout per cast, including a quick repeat.
                castIndex=(castIndex+1)%8191;
                cue=new Cue{side=u.face<0?-1:1,k=unit,zap=chargedCast,seed=M.Wrap(castIndex*.381966f)};
                prepared=false;
            }
            // Settle relative to the hero, without following the last tremor
            // of her wrist. The five strings still end on the live joints.
            if(!prepared||cue.t<1){
                cue.at=V.Mix(hand,palm,.5f);
                cue.at.x=M.Mix(cue.at.x,center.x,.36f);
            }else cue.at+=center-cue.root;
            cue.root=center;cue.grip=hand;cue.open=palm;cue.t=t;
            prepared=true;
            V mid=V.Mix(hand,palm,.5f);
            float space=M.Smooth(((palm-hand).Mag/unit-17)/10);
            float glow=space*M.Smooth((t-.18f)/.42f);
            if(bodyPresent&&glow>.01f&&(mid-face).Mag>34*unit){
                edge.Facet(mid,new V(0,6*unit),4*unit,Ice,Lilac,.8f*glow);
                edge.Star(mid,unit*(4+3*t),26+33*t,Warm,glow);
            }
            Conduct(cue,false);
        }
        void DropKeys(){
            // These two tails can overlap on rapid chained casts.
            if(beatCount==beats.Length){beats[0]=beats[1];beatCount=1;}
            cue.t=1;cue.age=0;
            beats[beatCount++]=cue;
        }
        void PlayBeats(float dt){
            int keep=0;
            for(int i=0;i<beatCount;i++){
                Cue c=beats[i];
                if(c.age>=Decay)continue;
                Conduct(c,true);
                c.age+=dt;
                beats[keep++]=c;
            }
            beatCount=keep;
        }
        // Test the whole primitive, not just its midpoint. Only highlights
        // clear of the eyes and both hands may enter the close pass.
        float FrontWeight(V a,V b,float padding){
            if(!bodyPresent)return 1;
            float eyes=Distance(face,a,b)-padding;
            float fingers=Math.Min(Distance(hand,a,b),Distance(palm,a,b))-padding;
            return M.Smooth((eyes/unit-42)/18)*M.Smooth((fingers/unit-12)/11);
        }
        void Conduct(Cue c,bool down){
            if(!down&&c.t<.002f)return;
            if(c.age<.235f)for(int i=0;i<5;i++)StringLine(c,i,down);
            if(c.age<.31f)Piano(c,down);
            FloatGlass(c,down);
            if(down&&c.age<.155f)Accent(c);
        }
        static V WirePoint(V finger,V delta,V normal,float s,float bend,float buzz){
            return finger+delta*s+normal*((4*s*(1-s))*bend+buzz*M.Wave(s*1.5f));
        }
        void StringLine(Cue c,int i,bool down){
            bool right=i>=3;
            V finger=(i==0||i==2||i==4)?c.grip:c.open;
            // Unequal heights and an oblique pull avoid a symmetrical fan.
            float x=i==0?-292:i==1?-149:i==2?-238:i==3?109:284;
            float y=i==0?-214:i==1?-333:i==2?-315:i==3?-291:-249;
            V delta=c.Point(x,y)-finger;
            V normal=Across(Axis(delta))*c.k;
            float seed=M.Wrap(c.seed+i*.618034f);
            float wind=M.Smooth((c.t-i*.046f)/.62f);
            float force=M.Smooth((c.t-.26f)/.72f);
            float a=(.64f+.29f*force)*M.Smooth(wind*3.7f);
            float bow=(1-force)*(right?1:-1)*(21+19*seed);
            float buzz=3.7f*(1-force)*M.Wave(c.t*3.6f+seed);
            int metal=c.zap||i==1?Warm:Ice;
            if(!down){
                WireSpan(finger,delta,normal,0,.08f+.92f*wind,bow,buzz,a,c.k,metal,i==0||i==4);
                float p=M.Sat((c.t-.07f-i*.052f)/.62f);
                V at=WirePoint(finger,delta,normal,.83f-.805f*p,bow,buzz);
                V dir=Axis(delta)*c.k;
                float power=a*M.Wave(p*.5f);
                glass.Facet(at,dir*(12+15*p),3.1f*c.k,Ice,Gold,power);
                glass.Star(at,c.k*(6+7*p),dir.Bearing,Gold,power);
                return;
            }
            // Break each wire in two. The free ends curl in opposite
            // directions, leaving a growing empty gap, not a fading line.
            float time=M.Sat(c.age/.235f),recoil=1-(1-time)*(1-time);
            float cut=.19f+.23f*seed;
            float bend=(right?-1:1)*(i%2==0?1:-1)*c.k;
            V end=WirePoint(finger,delta,normal,cut,0,0);
            float low=M.Sat(time*2.2f);
            float opacity=1-M.Smooth(time);
            if(low<1){
                V pulled=(end-finger)*(1-low);
                pulled.x+=bend*22*M.Wave(.5f*low);
                WireSpan(finger,pulled,normal,0,1,9*M.Wave(low),0,1-low,c.k,Ice,false);
            }
            V snap=end+delta*(recoil*(1-cut))+new V(bend*56*M.Wave(recoil*.5f),0);
            WireSpan(snap,finger+delta-snap,normal,0,1,(right?1:-1)*24*M.Wave(recoil*.5f),
                     4*M.Wave(time*2),opacity,c.k,metal,false);
            float bright=M.Sat(1-time*1.8f);
            glass.Star(snap,c.k*(6+13*bright),delta.Bearing,Gold,bright);
            glass.Facet(snap,Axis(delta)*(c.k*32*bright),3*c.k,Ice,Gold,bright);
        }
        void WireSpan(V origin,V delta,V normal,float start,float end,float bend,float buzz,
                      float power,float k,int metal,bool near){
            if(power<.012f||delta.Mag<k*2)return;
            const int steps=14;
            V a=WirePoint(origin,delta,normal,start,bend,buzz);
            float al=power;
            for(int i=1;i<=steps;i++){
                float t=i/(float)steps;
                V b=WirePoint(origin,delta,normal,M.Mix(start,end,t),bend,buzz);
                float next=power*(1-M.Smooth((t-.6f)/.4f));
                V w=Across(Axis(b-a))*k;
                Strip(glass,a,b,w*2.8f,w*2.8f,Wine,Glass,al*.43f,next*.43f,.51f);
                Strip(glass,a,b,w*.92f,w*.92f,metal,Lilac,al,next,.81f);
                if(near){
                    float f=FrontWeight(a,b,k)*.76f;
                    Strip(edge,a,b,w*.74f,w*.74f,metal,Gold,al*f,next*f,.82f);
                }
                a=b;al=next;
            }
        }
        void Accent(Cue c){
            float t=c.age/.155f,flash=1-M.Smooth(t);
            float run=1-(1-t)*(1-t);
            V focus=V.Mix(c.grip,c.open,.5f)+c.Offset(0,4+8*run);
            V x=c.Offset(1,-.064f),y=c.Offset(.064f,1);
            // High-contrast transverse cut. The wash and centre are always
            // behind her. A thin broken edge clears the hands on both sides.
            for(int sign=-1;sign<=1;sign+=2){
                float len=sign<0?167+88*run:216+103*run;
                V end=focus+x*(len*sign);
                V spread=y*(5+19*flash);
                glass.Band(focus,end,end,focus-spread,Ice,Blue,.78f*flash,0,.02f);
                glass.Band(focus,end,end,focus+spread*.76f,Warm,Glass,.85f*flash,0,.04f);
                Strip(glass,focus,end,y*(5*flash),y*.24f,Ice,Gold,flash,0,.9f);
                V prev=focus;
                for(int j=1;j<=10;j++){
                    float t0=(j-1)*.1f,t1=j*.1f;
                    V next=V.Mix(focus,end,t1);
                    float a=flash*FrontWeight(prev,next,3*c.k);
                    Strip(edge,prev,next,y*1.75f,y*1.75f,Ice,Warm,(1-t0)*a,(1-t1)*a,.75f);
                    prev=next;
                }
            }
            glass.Facet(focus,y*(36*flash),6*c.k,Ice,Gold,flash);
        }
    }
}
