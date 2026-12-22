using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        // Keep the jump phase alive beneath a crest-specific action. The
        // weapon has its own contact clock; this layer never steers the tip.
        static void StyleInJump(ref Style q,JumpArc a){
            if(a.crest==Crest.Architect){
                q.shift.x+=2*a.speed;q.lean+=4*a.speed+3*a.fall;q.look-=3*a.speed;
                q.left.x-=6*a.fall+3*a.speed;q.left.y+=6*a.rise+4*a.top;
                q.right.y+=6*a.top-3*a.fall;q.lt+=8*a.fall;q.rt-=8*a.speed;
                q.angle-=5*a.rise+9*a.speed;q.armLow-=6*a.speed;
                q.wind+=3*a.speed;q.lift+=3*a.fall;q.free-=2*a.top;
            }else if(a.crest==Crest.Witch){
                q.lean-=3*a.rise+2*a.top;q.look+=3*a.rise;
                q.left.x-=6*a.top;q.left.y+=7*a.fall;q.right.y+=9*a.rise+5*a.top;
                q.lt+=7*a.top;q.rt-=7*a.rise;q.skew+=7*a.rise-6*a.fall;
                q.angle-=10*a.rise+4*a.top;q.armTop-=7*a.rise;q.armLow-=6*a.top;
                q.wind*=.9f;q.flare+=6*a.top+3*a.fall;q.lift+=4*a.top;
            }else if(a.crest==Crest.Seafarer){
                q.shift.x+=2*a.rise-2*a.fall;q.lean+=5*a.rise-4*a.fall;q.look-=3*a.rise;
                q.left.x-=9*a.speed+4*a.rise;q.left.y+=5*a.top+4*a.fall;
                q.right.x+=6*a.speed;q.right.y+=9*a.rise-4*a.fall;
                q.rt-=10*a.rise;q.lt+=6*a.fall;q.skew+=5*a.turn-4*a.top;
                q.angle-=9*a.rise+5*a.speed;q.armLow-=6*a.speed;q.flare+=4*a.top;
            }else if(a.crest==Crest.Shaman){
                // Point the toes and open the trailing knee a little later.
                q.lean-=3.8f+2.8f*a.speed;q.look+=2.7f;
                q.left.x+=5+3*a.top;q.left.y-=4*a.rise+3*a.top;
                q.right.x-=3.2f*a.top;q.right.y+=4*a.top+2*a.rise;
                q.lt+=6+5*a.top;q.rt+=8*a.top+5*a.fall;
                q.angle-=9*a.top+6*a.fall;q.armTop-=6*a.top;q.armLow-=9*a.top;
                q.wind*=.79f;q.lift+=2*a.top;q.flare+=3.4f*a.top+2.5f*a.fall;
                q.skew+=4*a.rise-3*a.fall;q.free-=2*a.top;
            }else if(a.crest==Crest.Beast||a.crest==Crest.Rage){
                float k=a.crest==Crest.Rage?1.22f:1;
                q.lean+=k*(6.4f+3*a.speed+2*a.fall);q.look-=5.3f*k;
                q.shift.x+=2.1f*k;q.left.x-=k*(6*a.speed+3*a.fall);
                q.left.y+=k*(4+5*a.top);q.right.y+=k*(6*a.top+3*a.rise);
                q.lt+=5*a.speed;q.rt-=5*a.top;
                q.angle-=k*(6+6*a.rise+5*a.speed);
                q.armTop-=7*k;q.armLow-=8*k;q.free-=2*k;
                q.wind+=k*(4+3*a.speed);q.flare+=4*a.top;q.skew-=5*k*a.top;
            }
        }
        void StyleInFlight(ref Style q,Input u){
            bool mage=u.clip.crest==Crest.Shaman;
            float w=1-airRelease;
            // The rear toe hangs on ascent. On the way down it folds as the
            // front boot opens. A low strike lengthens on its own timeline.
            q.left.y+=w*(5*jump.fall-4*jump.rise+2*jump.top);
            q.right.y+=w*(6*jump.rise-4*jump.fall+2*jump.turn);
            q.left.x+=w*(4*jump.turn-3*jump.speed);
            q.right.x-=w*4*jump.turn;
            q.lt+=w*(4*jump.fall+3*jump.top);
            q.rt+=w*(5*jump.fall-5*jump.rise);
            q.shift.y+=w*(-3*jump.rise+2*jump.fall);
            q.look+=w*(-2*jump.rise+2.6f*jump.fall);
            q.flare+=w*(4*jump.top+2*jump.fall);
            q.free-=w*2.4f*jump.top;
            jump.twist=M.Mix(.38f*jump.rise-.30f*jump.fall,jump.twist,w);
            AirBlend(ref q,ref jump.pose,(mage?.14f:.07f)*w+.94f*airRelease);
        }
        void NewLink(ref Style q,Input u,bool air){
            Clip c=u.clip;string n=c.name;
            if(c.kind==Act.Bind)return;
            float t=u.frame/c.Count,f=M.Smooth(t);
            if(n=="Downspike Recovery"){
                // Leave FollowDown's inherited contact angle intact. The
                // Shaman disc has already departed by the recovery clip.
                float free=1-f;
                q.wind+=3*free;q.lift+=4*free;q.flare+=5*free;
                q.lean-=4*free;q.look+=2*free;
                clothLoad=.44f*free;
                return;
            }
            q.carry=0;q.open=0;
            if(c.InWheel){WheelLink(ref q,u);return;}
            if(PounceLead(c)){PouncePrepare(ref q,u,air);return;}
            if(n=="Dash Attack Antic"||n=="Dash Attack Leap"){
                bool launch=n=="Dash Attack Leap";
                float ready=launch?1:Ramp(t,-.25f,1);
                float spring=launch?Pulse(.07f+.93f*t):0;
                q.shift=new V(1+4*ready+5*spring,(air?-2:3)+6*ready-12*spring);
                q.lean=6+(8*ready+3*spring);q.skew=-13*ready+3*spring;
                q.eye=-.32f*ready;q.wind=10+12*ready+4*spring;
                q.free=-7-8*ready;q.lift=5+3*spring;q.flare=7+9*ready;
                q.grip=new V(21+4*ready,19-22*ready-4*spring);
                q.angle=12-36*ready-4*spring;
                if(air){
                    q.left=new V(-34-13*spring,16+11*spring);q.lt=25+10*spring;
                    q.right=new V(16+5*spring,24+13*spring+6*ready);q.rt=-12*ready;
                    jump.twist=-.51f*ready;
                }else{
                    q.left=new V(-29-13*ready,0);q.right=new V(22+10*ready,0);q.lt=13*ready;
                }
                clothBeat=-.37f*ready;clothLoad=.24f*spring;
            }else if(n=="Taunt"){
                // A brief challenge with the white blade across her body.
                float offer=Ramp(t,.03f,.33f)*(1-Ramp(t,.68f,1));
                float flick=Accent(t,.27f,.48f,.71f);
                q.shift=new V(-3*offer,4*offer);q.lean=3-9*offer;
                q.eye=-.44f*offer;q.skew=-14*offer+11*flick;
                q.grip=new V(17+10*offer,23-30*offer);q.angle=20-48*offer+26*flick;
                q.wind=4+7*flick;q.flare=5+8*flick;q.free=-5-7*offer;
                if(!air){q.left=new V(-22-6*offer,0);q.right=new V(22+9*offer,0);}
                clothBeat=.46f*flick;
            }else{
                // Rage Idle holds from key 1. Its 4-cell loop closes in
                // both displacement and velocity, even across a short hold.
                float exit=n=="Rage Idle End"?f:0;
                float pulse=.5f-.5f*M.Cos(Math.Max(0,u.frame-1)/4);
                float drive=(1-exit)*(.77f+.23f*pulse);
                q.shift=new V(4*drive,9*drive);q.lean=4+12*drive;
                q.skew=11*drive;q.eye=-.43f*drive;
                q.grip=new V(21+6*drive,22-15*drive);q.angle=20-29*drive;
                q.wind=5+7*drive;q.lift=2+3*pulse;q.flare=4+8*drive;
                q.free=-6-7*drive;
                if(!air){q.left=new V(-21-12*drive,0);q.right=new V(21+13*drive,0);}
            }
            q.look=-.73f*q.lean+q.eye*8;
        }
        struct AirHold {
            public bool valid;
            public float top,fore,release,lean,twist;
        }
        AirHold lastHold;
        void Channel(ref Style q,Input u,bool air,bool init,bool swap){
            string n=u.clip.name;
            bool witch=u.clip.crest==Crest.Witch,sea=u.clip.crest==Crest.Seafarer;
            bool mage=u.clip.crest==Crest.Shaman||witch;
            bool landed=mage&&n=="BindCharge Ground Land";
            bool burst=n.IndexOf("Burst",StringComparison.Ordinal)>=0;
            bool end=n=="BindCharge End";
            if(swap){
                // Capture the solved gesture once, including a release that
                // lands between two drawings. A repeated hold cannot reland.
                lastHold=new AirHold();
                if(landed&&!init&&before.clip.crest==Crest.Shaman&&before.clip.name=="BindCharge Air"){
                    lastHold=new AirHold{valid=true,top=current.armTop,fore=current.armLow,
                        release=current.unwind,lean=current.lean,twist=current.skew};
                }
            }
            float frame=u.frame,t=frame/u.clip.Count;
            int loop=u.clip.repeat;
            float cycle=burst||end?0:Math.Max(0,frame-loop)/Math.Max(1,u.clip.Count-loop);
            float pulse=M.Wave(cycle),swell=.5f-.5f*M.Cos(cycle);
            float draw=burst||end||landed?1:Ramp(frame,-.35f,.95f*loop);
            float strike=burst?Pulse(.12f+.88f*t):end?.28f*(1-M.Smooth(t)):0;
            float release=burst?Ramp(t,-.06f,.71f):end?1:0;
            float catchStep=landed?Accent(frame,0,1.08f,3):0;
            float focus=draw*(1-release);
            q.gather=1;q.unwind=M.Sat(.72f*(1-draw)+release+(mage?.08f:.04f)*swell);
            q.carry=1;q.armTop=101-(mage?17:11)*focus-24*release+3*pulse;
            q.armLow=47-(mage?81:68)*focus-31*release+(mage?6:3)*pulse;
            q.grip=new V(15,13);
            q.lean=(mage?4:14)*focus+(mage?1.2f:2.3f)*swell-(mage?8:16)*strike+6*catchStep;
            q.skew=(mage?-5:9)*focus+4*pulse+(mage?6:-13)*strike;
            q.shift=new V((mage?-1:3)*focus+2*strike,
                (air?-3:mage?5:11)*focus-6*strike+9*catchStep+1.7f*swell);
            q.shut=(mage?1:.8f)*focus;q.eye=.48f*focus-.39f*release;
            q.wind=4*pulse+(mage?3:11)*strike+6*catchStep;
            q.lift=4*draw+4*swell+(mage?8:13)*strike-6*catchStep;
            q.flare=5+4*draw+3*swell+(mage?10:15)*strike;q.free=-6;
            if(landed&&lastHold.valid){
                float settle=Ramp(frame,0,3);
                q.armTop=M.Turn(lastHold.top,q.armTop,settle);
                q.armLow=M.Turn(lastHold.fore,q.armLow,settle);
                q.unwind=M.Mix(lastHold.release,q.unwind,settle);
                q.lean=M.Mix(lastHold.lean,q.lean,settle)+3*catchStep;
                q.skew=M.Mix(lastHold.twist,q.skew,settle);
            }
            if(witch){
                // One intake into the real four-cell hold, including the
                // quick and long versions. Do not retrigger it at the loop.
                float intake=Pulse(draw);
                q.armTop-=7*intake;q.armLow-=9*intake;
                q.lean+=6*intake;q.skew-=9*focus;q.shift.x-=3*focus;
                q.wind-=5*intake;q.flare+=4*focus;q.lift+=4*swell;
            }else if(sea){
                float arc=n.Contains("Twirl")?Pulse(draw):0;
                q.armTop-=14*arc;q.armLow-=23*arc;
                q.lean-=7*focus+6*arc;q.skew-=13*arc;q.shift.x+=3*arc;
                q.wind+=7*arc;q.flare+=7*arc;q.lift+=6*arc;
            }
            q.angle=q.armLow-4;q.look=5*focus-.56f*q.lean-5*strike;
            if(air){
                q.left=new V(-22-11*strike-6*jump.speed,(mage?15:26)+8*draw+6*jump.fall);
                q.right=new V(13+9*strike,(mage?26:20)+8*draw-7*strike+5*jump.rise);
                q.lt=33+6*draw;q.rt=(mage?14:-6)+6*strike;
                jump.twist=.28f*pulse-.49f*strike;
                if(jump.active)AirBlend(ref q,ref jump.pose,.21f+.27f*(1-draw));
            }else{
                q.left=new V(NearSole-(mage?4:13)*focus-9*strike,0);
                q.right=new V(FarSole+(mage?4:12)*focus+11*strike,0);
                q.open=1-.75f*focus;
            }
            clothBeat=(mage?.28f:.52f)*pulse+(mage?-.51f:.88f)*strike;
            clothLoad=(mage?.42f:.21f)*draw+.29f*swell+.55f*strike-.35f*catchStep;
        }
    }
}
