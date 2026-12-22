using System;
namespace Sakiko.Live {
    internal sealed partial class Motion {
        // A pitch is a bounded pose about the player's origin, never an
        // accumulated spin. Attack coordinates stay in the game's plane.
        float pitch,heading,lagAngle;
        Spring clothHeading;
        bool Pitched {get{return pitch!=0||spin!=0;}}
        V Unpitch(V p){return pitch==0?p:Mat.Rotate(new V(),-pitch).XY(p);}
        void DirectDive(ref Style q,Input u,float dt,bool init){
            bool prep=WindDive(u.clip);
            bool hunter=u.clip.crest==Crest.Hunter;
            bool reaper=u.clip.crest==Crest.Reaper;
            float target;
            float t=u.clip.curve==null?u.frame:edge.tick;
            if(hunter){
                // Local forward is +x, screen-down is +y. The neutral line
                // from heels to crown points up, 90 degrees before forward.
                // Capture only the committed dive, never an upward bounce.
                bool entering=!started||u.clip!=before.clip;
                float vx=u.vx*u.face;
                bool travelling=!prep&&vx>.4f&&u.vy< -1.5f&&!u.downKick;
                float axis=travelling?M.Clamp(new V(vx,-u.vy).Bearing,18,78):52;
                if(entering||init)heading=axis;
                else if(travelling)heading=M.Mix(heading,axis,M.Response(dt,30));
                float load=prep?Ramp(u.frame/u.clip.Count,0,1):1;
                // Cells 2 and 3 repeat. Neither the trunk nor the legs pump
                // a second time when the animation wraps back to cell 2.
                float extend=prep?0:Ramp(t,0,1.12f);
                float narrow=prep?.25f*load:.25f+.75f*extend;
                target=prep?79*load:M.Mix(79,90+heading,extend);
                q.shift=new V(2-2*narrow,-3+3*narrow);
                q.lean=5*(1-narrow);q.look=-M.Mix(4,32,narrow)*load;
                q.skew=6*(1-narrow);q.eye=.84f;
                q.left=V.Mix(new V(-24,23),new V(-9,1),narrow);
                q.right=V.Mix(new V(16,36),new V(9,7),narrow);
                q.lt=21-15*narrow;q.rt=-9+12*narrow;
                q.open=.9f*narrow;
                q.free=-6-3*load;q.lift=10-7*narrow;
                q.wind=12-9*narrow;q.flare=16-9*narrow;
                jump.twist=.43f*(1-narrow);
                clothBeat=-.99f*load*(1-.88f*extend);
                clothLoad=.72f*load*(1-.67f*extend);
                if(prep){
                    q.angle=21+39*load-target;q.grip=V.Ray(q.angle,31);
                    q.carry=0;
                    if(jump.active)AirBlend(ref q,ref jump.pose,1-load);
                }
            }else{
                bool old=reaper&&u.clip.name=="DownSpike Old";
                float side=u.clip.route==5?-1:1;
                float dip=prep?Ramp(u.frame/u.clip.Count,0,1):1;
                float contact=old?1:prep?0:Ramp(t,reaper?.40f:.22f,reaper?1.94f:1.74f);
                float exit=prep||old?0:Ramp(t,reaper?2.46f:3.18f,reaper?5.9f:5.67f);
                float sweep=contact*(1-exit);
                float spring=prep||old?0:Accent(t,reaper?2.16f:3.18f,reaper?3.48f:4.16f,reaper?6.4f:6.05f);
                float catchup=prep||old?0:Ramp(t,reaper?4.66f:4.02f,u.clip.Count-.22f);
                // Wanderer holds 60 degrees over 1.44 cells (58 ms at 25 Hz).
                // Reaper keeps its wider 70-degree cut. Count lean once.
                float coil=(reaper?9:4)*dip*(1-contact);
                float lean=(reaper?11:7)*sweep;
                target=(reaper?70:60)*sweep-lean+coil;
                q.shift=new V(2+3*side*(1-contact),-4+5*sweep-5*spring);
                q.lean=lean-3*spring;q.look=-.63f*lean+3*contact-5*spring;
                q.eye=.51f+.63f*sweep;
                q.skew=side*((reaper?16:13)*(1-contact)-(reaper?15:11)*spring);
                q.free=-7-3*sweep;q.open=0;
                // Keep both boots on the trailing side of the point.
                // Alternate knees for successive Wanderer down cuts.
                q.left=new V(-27-(reaper?13:8)*sweep,17+(reaper?21:14-9*side)*sweep+8*spring);
                q.right=new V(16-10*sweep,20+(reaper?12:14+9*side)*sweep+8*spring);
                q.lt=21+19*sweep;q.rt=-6-12*sweep;
                q.wind=7+12*spring-6*sweep;q.lift=6+9*sweep;
                q.flare=9+(reaper?15:10)*sweep+9*spring;
                jump.twist=side*(.44f*dip-.56f*contact-.61f*spring)*(1-catchup);
                clothBeat=side*((reaper?-1.18f:-.81f)*sweep+.91f*spring);
                clothLoad=(reaper?1.21f:.86f)*sweep+.31f*spring;
                if(!prep&&jump.active)AirBlend(ref q,ref jump.pose,catchup);
            }
            if(init||!hunter)pitch=target;
            else pitch=M.Mix(pitch,target,M.Response(dt,prep?66:93));
        }
        // Transform the target, not the controller, into the tilted rig.
        // Skin once, then rotate both guard and tip back about the same pivot.
        void DiveArm(Input u,bool init,float dt,float la,float lb){
            bool table=u.clip.curve!=null;
            V off=new V(WallShift,0);
            V aim=Unpitch((table?edge.plain:u.clip.Target(u.frame,new Reach()))-off);
            actualGoal=Unpitch((table?edge.point:u.clip.Target(u.frame,u.gear))-off);
            bool dart=u.clip.crest==Crest.Hunter;
            bool drill=u.clip.Family==Crest.Architect&&u.clip.DownCut;
            V line=aim-shoulder;
            float close=1-M.Smooth((line.Mag-87)/87);
            // Keep the basket outside the shoulder line, clear of the horns.
            float top=line.Bearing+(dart?-42:drill?-39+13*close:9+17*close);
            if(!init)top=M.Turn(upperBend,top,M.Response(dt,110));
            upperBend=top;upperSpan=la*(1-.12f*close);
            elbow=shoulder+V.Ray(upperBend,upperSpan);
            foreBend=(aim-elbow).Bearing+(dart?-14:drill?-10:3*close);
            lowerSpan=M.Clamp((aim-elbow).Mag-36,.48f*lb,lb);
            wrist=elbow+V.Ray(foreBend,lowerSpan);
            blade=(actualGoal-wrist).Bearing;
            lengthMemory=(actualGoal-wrist).Mag;
            cutAge=0;
        }
    }
}
