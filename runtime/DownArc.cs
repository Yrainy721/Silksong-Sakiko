using System;
namespace Sakiko.Live {
    // Wanderer only. Keep the point on the visible crescent, then shorten
    // the return after the light has gone out. All times are FX cells.
    internal static class DownArc {
        static readonly float[] stops={1,1.57f,2.32f,2.94f,3.58f,5.28f,6.78f};
        static float Slope(float a,float b){
            return a*b<=0?0:2*a*b/(a+b);
        }
        static V Tangent(V a,V b,V c,float before,float after){
            V l=(b-a)*(1/before),r=(c-b)*(1/after);
            return new V(Slope(l.x,r.x),Slope(l.y,r.y));
        }
        internal static V Point(Clip c,float frame,Reach gear){
            Mark[] k=c.keys;
            if(frame<1){
                // Start with the wrist low on the blank cell. The reverse
                // cut passes below the waist on the way to the far side.
                V low=new V(119,49),high=k[0].Aim(gear);
                if(c.route==4)return V.Mix(low,high,M.Smooth(frame));
                V fold=new V(-8,69);
                float t=M.Sat(frame),s=1-t;
                return low*(s*s)+fold*(2*s*t)+high*(t*t);
            }
            if(frame>=stops[6])return k[6].goal;
            int i=0;
            while(i<5&&frame>stops[i+1])i++;
            // Do not pull the blade back into the skirt in the last
            // illuminated cell. Both tangents at the far tip are zero.
            if(i==4&&frame<4)return k[4].Aim(gear);
            float start=i==4?4:stops[i],span=stops[i+1]-start;
            V from=k[i].Aim(gear),to=k[i+1].Aim(gear);
            V a=i==0||i==4?new V():Tangent(k[i-1].Aim(gear),from,to,
                start-(i==5?4:stops[i-1]),span);
            V b=i==3||i==5?new V():Tangent(from,to,k[i+2].Aim(gear),
                span,stops[i+2]-stops[i+1]);
            float x=M.Sat((frame-start)/span),y=1-x;
            return V.Mix(from,to,M.Smooth(x))+(a*y-b*x)*(span*x*y);
        }
    }
}
