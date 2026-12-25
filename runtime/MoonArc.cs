using System;

namespace Sakiko.Live {
    // One casting curve in the unflipped local plane of the Shaman light.
    // The shoulder, timing and cloth are still sampled from the original
    // track. Only the blade guide and the light share this projection.
    internal static class MoonArc {
        internal static bool Sweep(int route){
            return route==1||route==2||route==3||route==4||route==6;
        }
        internal static V Lip(float s,float flight){
            // The far horn erodes first. The belly broadens as the disc
            // leaves the hand. Keep the bright seam inside the native light.
            float u=1-s;
            V a=new V(-89+42*flight,-95+12*flight);
            V b=new V(26+22*flight,-105-7*flight);
            V c=new V(162+14*flight,-11+18*flight);
            V d=new V(77-27*flight,86+8*flight);
            return a*(u*u*u)+b*(3*u*u*s)+c*(3*u*s*s)+d*(s*s*s);
        }
        internal static float Erosion(int route,float tick){
            return M.Smooth((tick-(route==4?.44f:2.82f))/(route==4?2.57f:2.64f));
        }
        // Time in the light's own cells. Normals and the wall cut have
        // two dark cells. DownSlash is already live at cell zero and can
        // rebound at three. UpSlash crosses the top from front to back.
        internal static float Phase(int route,float t){
            // The two ordinary slashes light at cell 2. Both travel from
            // the root to the outer horn. Slash's negative local Y scale
            // already reverses its cut, so never reverse time a second time.
            if(route==1||route==2)return M.Smooth((t-1.81f)/3.15f);
            if(route==4)return .21f+.79f*M.Smooth((t+.13f)/2.91f);
            if(route==3)return 1-.84f*M.Smooth((t-1.20f)/3.31f);
            return .034f+.966f*M.Smooth((t-.89f)/2.63f);
        }
        static V Orient(int route,V p){
            if(route==3)return new V(p.y,-p.x);
            if(route==4)return new V(.5f*p.x-.8660254f*p.y,.8660254f*p.x+.5f*p.y);
            return p;
        }
        static V Place(Clip c,V p,V axes){
            float k=c.route==4?1.2f:1;
            V q=new V(p.x*c.scale.x*(1+axes.x),p.y*c.scale.y*(1+axes.y))*k;
            return Orient(c.route,q)-c.position*64;
        }
        static V ClearFloor(V p,int route){
            if(route!=4&&route!=6&&p.y>81)p.y=81+8*M.Sat((p.y-81)/14);
            return p;
        }
        static V Bend(V a,V b,V c,V d,float t){
            float u=1-t;
            return a*(u*u*u)+b*(3*u*u*t)+c*(3*u*t*t)+d*(t*t*t);
        }
        static V CastPoint(Clip c,V rim,float t,bool air){
            bool high=c.route==2;
            V carry=new V(89,69);
            // Enter along the upper or lower side of the guard, never
            // through the wrist. The first visible cell is at the root.
            if(t<1.81f){
                float pull=M.Smooth(t/1.81f);
                rim=high?Bend(carry,new V(46,86),new V(-34,93),rim,pull):
                         Bend(carry,new V(182,-90),new V(8,-144),rim,pull);
            }else if(t>4.96f){
                // Leave on a single curve. Blending back to the old reach
                // table here produced a second, backwards overhead snap.
                float fold=M.Smooth((t-4.96f)/4.13f);
                rim=high?Bend(rim,new V(50,-123),new V(159,-9),carry,fold):
                         Bend(rim,new V(44,87),new V(61,77),carry,fold);
            }
            return air?rim:ClearFloor(rim,c.route);
        }
        static void Cast(Clip c,Reach gear,ref Stroke edge,bool air){
            float t=edge.tick;
            // Re-time only the source arm and sleeve on the casting plane.
            // Keep the original clock for the swing, transitions and light.
            float tail=Math.Max(0,t-3);
            Reach timing=new Reach();
            timing.Stamp(.59f*t+(4.1f/49f)*tail*tail);
            Stroke pose=c.curve.Sample(c,0,timing);
            edge.sourceFrame=pose.sourceFrame;edge.arm=pose.arm;edge.advance=pose.advance;
            edge.pressure=(.22f*M.Smooth(t/1.81f)+.78f*M.Smooth((t-1.81f)/1.95f))*
                          (1-M.Smooth((t-3.76f)/2.78f));
            V p=Lip(Phase(c.route,t),Erosion(c.route,Math.Min(4.96f,t)));
            // Keep the projected launch point separate from the IK guide.
            // A long needle or moving wave can extend the steel, not the arm.
            edge.plain=CastPoint(c,Place(c,p,new V()),t,air);
            V live=Place(c,p,gear.axes);
            V shift=gear.shift;
            // Budget total forward reach. The far horn curls back toward
            // the caster, leaving more room for travel than at the belly.
            float room=222-Math.Max(0,live.x);
            float extra=shift.x-room;
            if(extra>0)shift.x=room+38*extra/(38+extra);
            edge.point=CastPoint(c,live+shift,t,air);
        }
        internal static void Guide(Clip c,Reach gear,ref Stroke edge,bool air){
            int r=c.route;
            if(!Sweep(r))return;
            if(r==1||r==2){Cast(c,gear,ref edge,air);return;}
            float t=edge.tick;
            // Drive the glove and casting shoulder with the early down cut,
            // even though the original reach table peaks after the bounce.
            if(r==4)edge.pressure=(.25f+.75f*M.Smooth((t+.08f)/1.69f))*
                                 (1-M.Smooth((t-1.88f)/3.94f));
            float enter=r==4?1:M.Smooth(t/(r==3?1.15f:1.07f));
            float leave=r==3?M.Smooth((t-4.48f)/2.79f):
                        r==4?M.Smooth((t-5.38f)/4.42f):
                        M.Smooth((t-3.36f)/2.17f);
            float w=enter*(1-leave);
            if(w<=0)return;
            V p=Lip(Phase(r,t),Erosion(r,t));
            V plain=Place(c,p,new V());
            V point=Place(c,p,gear.axes)+gear.shift;
            if(r==4&&t>2.78f){
                // The old contact peak at 4.33 would thrust a second time
                // after the crescent had gone. Unfold from the lower horn
                // straight into the low carry if the attack missed.
                float draw=M.Smooth((t-2.78f)/6.22f);
                V low=new V(92,105);
                plain=V.Mix(plain,low,draw);
                point=V.Mix(point,low,draw);
            }
            if(r==3&&t>3.25f){
                // Keep the trailing horn above the wrist in projection.
                float lift=M.Smooth((t-3.25f)/1.17f);
                plain.y=M.Mix(plain.y,Math.Min(-32,plain.y),lift);
                point.y=M.Mix(point.y,Math.Min(-32,point.y),lift);
            }
            if(r==3&&t>4.48f){
                // Recover over the far shoulder in depth. A chord straight
                // through the elbow would turn the hilt over in one frame.
                float pull=M.Smooth((t-4.48f)/1.79f);
                V back=new V(-40,-112);
                plain=V.Mix(plain,back,pull);point=V.Mix(point,back,pull);
            }
            edge.plain=V.Mix(edge.plain,ClearFloor(plain,r),w);
            edge.point=V.Mix(edge.point,ClearFloor(point,r),w);
        }
        // Only accept the near, outward part of travel while releasing.
        // Dynamic reach and direction come from the live transform. Never
        // chase a projectile or transfer player displacement to the wrist.
        internal static V LaunchShift(int route,float tick,V delta){
            if(!Sweep(route))return new V();
            if(route==1||route==2){
                // Follow the moving emitter through the near part of the
                // cast. Roll off smoothly at reach, then release the offset
                // along the recovery curve instead of dropping it mid-cut.
                if(!(delta.Mag<600)||tick<=1.04f||tick>=7.12f)return new V();
                float gain=M.Smooth((tick-1.04f)/.93f)*(1-M.Smooth((tick-4.64f)/2.48f));
                return new V(Math.Max(-18,delta.x),M.Clamp(delta.y,-30,30))*gain;
            }
            float start=route==4?0:2;
            float time=tick-start;
            if(time<0||time>2.1f)return new V();
            V axis=route==3?new V(0,-1):route==4?new V(.3236f,.9462f):
                   route==6?new V(-1,0):new V(1,0);
            float along=delta.x*axis.x+delta.y*axis.y;
            if(along<=0||delta.Mag>380)return new V();
            float follow=M.Smooth((time+.42f)/.7f)*(1-M.Smooth((time-.53f)/1.57f));
            float limit=route==4?35:46;
            return axis*(Math.Min(along,limit)*follow);
        }
    }
}
