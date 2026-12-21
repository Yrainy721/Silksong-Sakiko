using System;

namespace Sakiko.Live {
    // Coordinates point right and down. A running cut is driven by the
    // Wanderer Nml/Alt trigger (cell 2), not by the bounce callback. That
    // trigger enters Wanderer Attack Start, which sends StartSlash. The
    // player runs at 18 Hz and DashStabEffect advances independently at 25.
    internal struct DirectedCut {
        readonly Clip clip;
        readonly float time;
        internal readonly float reach,follow,returning;
        public DirectedCut(Clip c,float frame){
            clip=c;
            bool up=c.route==3;
            time=up?frame:(frame-2)*(25f/c.fps);
            // Three lit cells. Never pull the blade off the stripe while
            // the last cell is still visible, even on a slow or held slash.
            returning=M.Smooth((time-3)/(up?1.91f:1.15f));
            follow=(up?M.Smooth((time-.04f)/2.12f):M.Smooth((time-1.04f)/1.94f))*(1-returning);
            reach=up?1-M.Smooth(time/2.17f):M.Smooth((time+.72f)/1.72f)*(1-M.Smooth((time-1.22f)/1.54f));
        }
        static V Hermite(V a,V b,V first,V last,float u){
            u=M.Sat(u);
            return V.Mix(a,b,u*u*(3-2*u))+(first*(1-u)-last*u)*(u*(1-u));
        }
        public V Aim(Reach gear){
            Mark[] k=clip.keys;
            V a=k[0].Aim(gear),b=k[1].Aim(gear),c=k[2].Aim(gear);
            V d=k[3].Aim(gear),e=k[4].goal;
            if(clip.route==3){
                // The third sprite is a nearly vertical line, not a cut
                // behind the torso. Its tip stays on the top of the line.
                V slope=new V(-12,(c.y-a.y)*.5f);
                if(time<1)return Hermite(a,b,b-a,slope,time);
                if(time<2)return Hermite(b,c,slope,new V(-8,14),time-1);
                V tail=c+new V(-4,11);
                if(time<3)return Hermite(c,tail,new V(-8,14),new V(),time-2);
                // No flash remains. Recover over the shoulder, with the
                // hilt leading into the neutral fencing pose.
                V tangent=new V(121,16);
                if(time<3.94f)return Hermite(tail,d,new V(),tangent,(time-3)/.94f);
                return Hermite(d,e,tangent*1.03f,new V(),(time-3.94f)/.98f);
            }
            // Each running take has a separate reflected, rotated trail.
            // Load high/low, trace its spark, round the outside edge and
            // cut in toward the trailing lip. Match tangents at the joins.
            bool down=clip.route==7;
            float sign=down?1:-1;
            if(time<0){
                float t=M.Smooth((time+2.78f)/2.78f);
                V lift=V.Mix(new V(126,16),a,t);
                lift.x-=31*4*t*(1-t);
                return lift;
            }
            V drift=(c-a)*.52f,across=new V(0,sign*52);
            if(time<.70f)return Hermite(a,b,new V(),drift,time/.70f);
            if(time<1)return Hermite(b,c,drift*(.30f/.70f),across*.30f,(time-.70f)/.30f);
            // The faint last sprite is wide. Its extreme Y is not a
            // forward thrust target. Keep the blade on the curved lip.
            V rim=V.Mix(c,d,.269f);
            rim.y+=sign*18;
            V sweep=new V((d.x-c.x)*.65f,sign*25);
            if(time<2)return Hermite(c,rim,across,sweep,time-1);
            if(time<3)return Hermite(rim,d,sweep,new V(),time-2);
            V settle=V.Mix(d,e,returning);
            settle.x-=39*returning*(1-returning);
            settle.y+=sign*38*returning*(1-returning);
            return settle;
        }
    }

    internal sealed partial class Motion {
        DirectedCut directed;
        void DirectedArm(Input u,float la,float lb){
            bool high=u.clip.route==3,low=u.clip.route==7;
            float hit=directed.reach,sweep=directed.follow,rest=directed.returning;
            V plain=directed.Aim(new Reach());
            // Open with the elbow, then fold the projected forearm. A
            // longer weapon changes the tip but never the grip or sleeve.
            if(high){
                upperBend=M.Mix(40+102*sweep,43,rest);
                upperSpan=la*(1+.09f*hit);
            }else{
                // Lead with the elbow instead of jabbing from the shoulder.
                upperBend=M.Mix(low?12:67,low?27:19,hit)+(low?94:48)*sweep;
                upperBend=M.Mix(upperBend,low?43:36,rest);
                upperSpan=la*(1-.23f*sweep);
            }
            elbow=shoulder+V.Ray(upperBend,upperSpan);
            V line=plain-elbow;
            float bias=high?7+12*hit-9*sweep:low?5-10*sweep:-6+12*sweep;
            foreBend=line.Bearing+bias*M.Smooth((line.Mag-39)/63);
            lowerSpan=M.Clamp(line.Mag-42,lb*.53f,lb);
            wrist=elbow+V.Ray(foreBend,lowerSpan);
            actualGoal=directed.Aim(u.gear);
            blade=(plain-wrist).Bearing;
            lengthMemory=(plain-wrist).Mag;cutAge=0;
        }
    }
}
