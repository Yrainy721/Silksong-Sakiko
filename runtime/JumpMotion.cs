using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        // Use actual vertical travel throughout a jump. A change of sprite,
        // a facing flip or a slash is not a second takeoff. This pose is also
        // sampled underneath an attack, so it is ready when the wrist returns.
        struct JumpArc {
            public Crest crest;
            public bool free,cut,link,second,bounce,dash,active;
            public float rise,top,fall,speed,launch,turn,twist;
            public Style pose;
        }
        JumpArc jump;
        float flightAge,reverseAge,airHip;
        void ReadJump(Input u,bool leap,bool rebound,float dt,bool init,bool turn){
            bool flying=jump.active;
            jump=new JumpArc();
            Clip c=u.clip;Act a=c.kind;
            jump.crest=c.Feral&&u.equipped==Crest.Rage?Crest.Rage:c.crest!=Crest.None?c.Family:u.equipped;
            if(!leap||jump.crest==Crest.None||c.cloakless||c.stage!=null||RidingWind(u)||u.circlet>0)return;
            jump.free=(a==Act.Air&&(c.name=="Airborne"||c.name=="Fall"||c.name=="Hop"))||a==Act.Turn;
            jump.cut=a==Act.Attack&&c.route!=6;
            jump.second=a==Act.Double&&c.name=="Double Jump";
            jump.dash=a==Act.AirDash&&FlightDash(c.name);
            jump.link=(a==Act.LungePrep||a==Act.Recovery&&
                (c.Extended||c.name=="Wanderer DashRecoil"||c.name=="Downspike Recovery"||c.name=="Dash Attack Recover"));
            jump.bounce=rebound;
            jump.active=jump.free||jump.cut||jump.second||jump.dash||jump.link||jump.bounce||
                ((c.NewStyle||c.Expansion)&&(a==Act.Bind||a==Act.Charge));
            if(!jump.active)return;
            if(init||!flying){
                flightAge=!init&&u.vy>1&&!before.air?0:1;
                reverseAge=1;
            }else{
                flightAge=Math.Min(1,flightAge+dt);
                reverseAge=turn?0:Math.Min(1,reverseAge+dt);
            }
            // Smooth on both sides of the apex. Give the feet a little
            // advance notice of descent without testing for a zero crossing.
            float vertical=M.Mix(airY,M.Clamp(u.vy,-26,26),.36f);
            jump.rise=M.Smooth((vertical-.45f)/15.6f);
            jump.fall=M.Smooth((-vertical-.55f)/15.2f);
            jump.top=1-jump.rise-jump.fall;
            jump.launch=jump.rise*(1-Ramp(flightAge,.016f,.124f));
            jump.turn=Pulse(reverseAge/.127f);
            jump.speed=M.Smooth(Math.Abs(u.vx)/15);
            jump.pose=FreeJump(jump);
        }
        static Style FreeJump(JumpArc a){
            float up=a.rise,fall=a.fall,top=a.top,push=a.launch,turn=a.turn,speed=a.speed;
            float spread=a.crest==Crest.Hunter?1:a.crest==Crest.Reaper?.64f:.28f;
            float drift=top+.58f*speed;
            Style q=new Style();
            // Lead with the forward knee, let the trailing toe lengthen
            // below it, then reach down with the front foot on descent.
            q.left=new V(-23-11*speed-8*drift-4*spread+8*turn,
                          12+12*top+21*fall+6*speed+4*turn);
            q.right=new V(14+9*top+5*speed+4*spread-6*up-5*turn,
                           5+32*up+19*top+4*push+6*turn);
            q.lt=27+10*speed+8*fall+5*up;
            q.rt=12-27*up-14*top-6*push+4*fall;
            q.shift=new V(1.8f*speed-2.6f*up+2*fall-2*turn,-3-3*up+3*fall+3*push);
            q.lean=4+9*speed-12*up+6*fall+6*push-8*turn;
            q.look=-.72f*q.lean-6*up+4.4f*fall-1.4f*top;
            q.skew=10*up-7*fall-4*top+8*turn;
            q.eye=-.65f*up+.62f*fall;
            q.wind=5+15*speed+4*up-6*turn;
            q.flare=7+6*top+9*fall+3*drift;
            q.lift=3-7*up+7*fall+2*top;
            q.free=-9-6*up-8*top-5*turn;
            // The hand stays in front. Ease through horizontal, then let
            // the point dip as the lead boot reaches for the floor.
            q.carry=1;
            q.angle=14*up+24*fall-3*top+8*push-3*speed+3*turn;
            q.armTop=112+8*up+4*fall-14*top-6*speed+5*turn;
            q.armLow=96+11*up+16*fall-26*top-7*speed+7*turn;
            q.grip=new V(16+10*top+4*speed,24-11*top+3*fall);
            StyleInJump(ref q,a);
            return q;
        }
        // Overlay only the body. The hand solver continues using the
        // original clip time and projected point, including on a cancel.
        static void AirBlend(ref Style q,ref Style target,float k){
            k=M.Sat(k);
            q.left=V.Mix(q.left,target.left,k);q.right=V.Mix(q.right,target.right,k);
            q.lt=M.Mix(q.lt,target.lt,k);q.rt=M.Mix(q.rt,target.rt,k);
            q.shift=V.Mix(q.shift,target.shift,k);q.lean=M.Mix(q.lean,target.lean,k);
            q.look=M.Mix(q.look,target.look,k);q.eye=M.Mix(q.eye,target.eye,k);
            q.skew=M.Mix(q.skew,target.skew,k);q.free=M.Mix(q.free,target.free,k);
            q.lift=M.Mix(q.lift,target.lift,k);q.wind=M.Mix(q.wind,target.wind,k);
            q.flare=M.Mix(q.flare,target.flare,k);
        }
        void ShapeJump(ref Style q,Input u){
            if(!jump.active)return;
            if(jump.free){
                q=jump.pose;
                jump.twist=.38f*jump.rise-.30f*jump.fall+.22f*jump.turn;
            }else if(jump.cut){
                AirFencing(ref q,u);
            }else if(jump.link){
                if(u.clip.InWheel||PounceLead(u.clip))return;
                // Follow the native anticipation and recovery. A quick
                // follow-up is free to cut this transfer short.
                bool prep=u.clip.kind==Act.LungePrep;
                float phase=Ramp(u.frame/u.clip.Count,0,1);
                float mix=prep?.62f*(1-phase):.10f+.78f*phase;
                if((u.clip.NewStyle||u.clip.Expansion)&&u.clip.name=="Dash Attack Leap")mix=.14f*(1-phase);
                if(u.clip.Expansion&&u.clip.name=="Hook Cancel")mix=.04f+.87f*phase;
                AirBlend(ref q,ref jump.pose,mix);
                if(!prep){
                    q.angle=M.Turn(q.angle,jump.pose.angle,phase);
                    q.grip=V.Mix(q.grip,jump.pose.grip,phase);
                    q.armTop=jump.pose.armTop;q.armLow=jump.pose.armLow;
                    q.carry=M.Mix(q.carry,1,M.Smooth((phase-.3f)/.7f));
                }
            }else if(jump.second||jump.bounce){
                // Preserve the beat of the wings and the direction of the
                // rebound. Come out into the same live jump as a normal lift.
                float seconds=u.frame/u.clip.fps;
                float blend=jump.second?Ramp(seconds,.23f,.43f):Ramp(seconds,.145f,.345f);
                if(jump.second)jump.twist=.76f*q.twirl;
                else jump.twist=-.52f*diveSide*Pulse(seconds/.285f);
                AirBlend(ref q,ref jump.pose,blend);
                q.angle=M.Turn(q.angle,jump.pose.angle,blend);
                q.armTop=M.Mix(q.armTop,jump.pose.armTop,blend);
                q.armLow=M.Mix(q.armLow,jump.pose.armLow,blend);
            }else if(jump.dash){
                // Hold the same stride across Sprint Air -> Sprint Air Loop.
                // Only the standalone, finite dashes release a little early.
                bool single=u.clip.name=="Air Dash"||u.clip.name=="Sprint Air Short";
                float end=single?Ramp(u.frame/u.clip.Count,.48f,1):0;
                q.right.y+=8*jump.rise+4*jump.top;
                q.left.y+=3*jump.fall;q.lt+=6*jump.fall;
                jump.twist=.52f-.47f*end;
                AirBlend(ref q,ref jump.pose,.32f*end);
                q.angle=M.Turn(q.angle,jump.pose.angle,.42f*end);
            }
        }
    }
}
