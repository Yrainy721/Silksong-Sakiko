using System;
using System.IO;

namespace Sakiko.Live {
    // Values 2..5 already belong to the bare, tools, heart and scene banks.
    internal enum Crest : byte { None, Wanderer=1, Hunter=6, Reaper=7, Beast=8, Shaman=9, Rage=10,
        Architect=11, Witch=12, Seafarer=13, PoweredDash=14, OldDrill=15, OldLash=16 }

    internal struct Stroke {
        public float tick,pressure;
        public V plain,point;
        // Optional projected pose from the supplied Attack / Combat track.
        public float sourceFrame,advance;
        public V arm;
    }
    // The guide is sampled in cells of the visible light, independently of
    // the number of player sprites. A repeated body cell can still carry an
    // entire arc. Only evaluate the two endpoints and their neighbours.
    internal sealed class CrestCurve {
        public readonly string effect,glow;
        public readonly float rate,start;
        public readonly int lit;
        public readonly V needle,parts;
        readonly float[] tick;
        readonly Mark[] knots;
        readonly float[] arm;
        // Only the samples changed between the three basic attack versions.
        internal CrestCurve(CrestCurve source,float[] v){
            effect=source.effect;glow=source.glow;rate=source.rate;start=source.start;
            lit=source.lit;needle=source.needle;parts=source.parts;
            int n=v.Length/8;
            M.Check(n>=2&&n*8==v.Length,"comparison curve");
            tick=new float[n];knots=new Mark[n];
            for(int i=0;i<n;i++){
                int k=8*i;
                tick[i]=v[k];
                knots[i]=new Mark{goal=new V(v[k+1],v[k+2]),amount=v[k+3],
                    dx=new V(v[k+4],v[k+5]),dy=new V(v[k+6],v[k+7])};
            }
        }
        public CrestCurve(BinaryReader r,bool moon){
            effect=M.Text(r);glow=effect+"_Glow";rate=r.ReadSingle();start=r.ReadSingle();lit=r.ReadByte();
            needle=V.Read(r);parts=V.Read(r);
            int n=r.ReadByte();
            M.Check(n>=2&&n<64&&rate>0&&rate<120&&start>=0&&
                    ((lit==0)==(effect.Length==0)),"stroke clock");
            tick=new float[n];knots=new Mark[n];
            for(int i=0;i<n;i++){
                tick[i]=r.ReadSingle();
                knots[i]=new Mark{goal=V.Read(r),amount=r.ReadSingle(),dx=V.Read(r),dy=V.Read(r)};
                M.Check((i==0||tick[i]>tick[i-1])&&knots[i].amount>=0&&knots[i].amount<=1,"stroke knot");
            }
            if(moon){
                arm=M.Array(r,n*4);
                for(int i=0;i<n;i++){
                    int k=i*4;
                    M.Check(arm[k]>=0&&arm[k]<=39&&Math.Abs(arm[k+1])<=180&&
                        Math.Abs(arm[k+2])<=180&&Math.Abs(arm[k+3])<=32,"crescent arm");
                }
            }
        }
        // Shape-preserving slopes for unequal intervals. Stop at a change
        // in direction instead of overshooting the measured reach.
        static float Slope(float a,float b,float h,float k){
            if(a*b<=0)return 0;
            return (3*(h+k)*a*b)/((h+2*k)*b+(2*h+k)*a);
        }
        static V Velocity(V p,V a,V b,float h,float k){
            V l=(a-p)*(1/h),r=(b-a)*(1/k);
            return new V(Slope(l.x,r.x,h,k),Slope(l.y,r.y,h,k));
        }
        V Interpolate(int i,float t,Reach g){
            int j=i+1;
            V a=knots[i].Aim(g),b=knots[j].Aim(g);
            float h=tick[j]-tick[i],u=1-t;
            V from=i==0?new V():Velocity(knots[i-1].Aim(g),a,b,tick[i]-tick[i-1],h);
            V to=j+1==tick.Length?new V():Velocity(a,b,knots[j+1].Aim(g),h,tick[j+1]-tick[j]);
            return V.Mix(a,b,t*t*(3-2*t))+(from*u-to*t)*(h*t*u);
        }
        public float BodyTime(Clip c,float frame){return (frame-start)*rate/c.fps;}
        public Stroke Sample(Clip c,float frame,Reach g){
            float at=g.timed?g.time:BodyTime(c,frame);
            int i=0;
            while(i+2<tick.Length&&at>tick[i+1])i++;
            float t=M.Sat((at-tick[i])/(tick[i+1]-tick[i]));
            Stroke s=new Stroke{tick=at,pressure=M.Mix(knots[i].amount,knots[i+1].amount,M.Smooth(t))};
            if(arm!=null){
                // Use the very same cell and interval as the tip, including
                // repeated sprite frames, changes of speed and hit stops.
                int k=i*4;
                s.sourceFrame=M.Mix(arm[k],arm[k+4],t);
                s.arm=new V(M.Turn(arm[k+1],arm[k+5],t),M.Turn(arm[k+2],arm[k+6],t));
                s.advance=M.Mix(arm[k+3],arm[k+7],t);
            }
            s.plain=Interpolate(i,t,new Reach());
            s.point=g.axes.x==0&&g.axes.y==0&&g.shift.x==0&&g.shift.y==0?s.plain:Interpolate(i,t,g);
            return s;
        }
    }
}
