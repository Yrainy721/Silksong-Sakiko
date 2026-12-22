using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        float wheelBias,wheelStart;
        void WheelPhase(Input u,bool init,bool swap){
            Clip c=u.clip;
            if(swap){
                bool fromWheel=!init&&before.clip.InWheel;
                wheelStart=fromWheel?M.Delta(0,spin):0;
                // Preserve the incoming direction through a scrape or
                // bounce. Ease out the seam in native time, including pauses.
                wheelBias=fromWheel&&c.wheel!=null?
                    M.Clamp(M.Delta(c.wheel.Degrees(0),wheelStart),-91,91):0;
            }else if(u.frame+.1f<before.frame)wheelBias=0;
            if(c.wheel!=null){
                float degrees=c.wheel.Degrees(u.frame)+wheelBias*(1-Ramp(u.frame,0,1.85f));
                spin=M.Delta(0,degrees);
            }else if(c.name=="SpinBall Bounce"){
                // A single held drawing. Do not feed it another revolution.
                spin=wheelStart;
            }else if(c.name=="SpinBall Antic"){
                spin=-14*Pulse(u.frame/c.Count);
            }else spin=wheelStart*(1-Ramp(u.frame,0,c.Count));
        }
        void WheelPose(ref Style q,Input u){
            Clip c=u.clip;
            bool grind=c.name.StartsWith("SpinBall Grind",StringComparison.Ordinal);
            bool rebound=c.name.StartsWith("SpinBall Rebound",StringComparison.Ordinal);
            bool dash=c.name=="Dash SpinBall";
            float fury=c.route==12?1:0;
            float t=u.frame/c.Count;
            float release=grind?0:Ramp(t,rebound?.46f:.78f,1);
            float close=1-release;
            float compress=grind?1:rebound?1-Ramp(t,0,.55f):.46f;
            // Centre the tucked body around the player's local origin. Never
            // include the sword, hair tips or extended lace in the pivot.
            q.carry=q.open=0;
            q.shift=new V(-4-2*compress,9+4*compress-7*release);
            q.lean=12+6*compress-9*release;
            q.look=-4+4*compress;q.eye=.4f*close;
            q.skew=8*close;q.free=-14-4*compress;
            q.left=new V(-21-5*fury-8*release,31+5*compress-7*release);
            q.right=new V(21+3*fury-6*release,32+7*compress-8*release);
            q.lt=34+7*close;q.rt=-17+6*release;
            q.grip=new V(31,8);q.angle=-10+8*release;
            q.flare=16+6*fury+5*compress;q.wind=4+7*close+(dash?7:0);
            q.lift=5+4*compress+5*release;
            thrust=.68f+.24f*fury;turnChest=.21f;counter=0;
            lastPath=c.route;coverSteel=false;reachTwist=5;
            edge=new Stroke{tick=u.frame,pressure=.87f+.13f*fury};
            jump.twist=.31f*close;
            clothBeat=-.58f*close;clothLoad=.65f+.23f*fury;
            if(rebound||dash)AirBlend(ref q,ref jump.pose,.49f*release);
        }
        void WheelArm(Input u,bool init,float dt,float la,float lb){
            // Keep a positive grip in the unrolled plane. Rotate the entire
            // chain together; aim only the end of the steel at the perimeter.
            float top=32+8*(1-thrust),fore=-9-3*thrust;
            if(!init){
                float amount=M.Response(dt,109);
                top=M.Turn(upperBend,top,amount);
                fore=M.Turn(foreBend,fore,amount);
            }
            upperBend=top;foreBend=fore;
            upperSpan=la;lowerSpan=lb;
            elbow=shoulder+V.Ray(top,la);wrist=elbow+V.Ray(fore,lb);
            blade=fore+3;
            Mat roll=Mat.Rotate(new V(),spin);
            V goal=u.clip.wheel.Rim(roll.XY(wrist),spin+blade,u.gear);
            actualGoal=Mat.Rotate(new V(),-spin).XY(goal);
            lengthMemory=(actualGoal-wrist).Mag;
            cutAge=0;
        }
        void WheelLink(ref Style q,Input u){
            string n=u.clip.name;
            bool ready=n=="SpinBall Antic",holdFrame=n=="SpinBall Bounce";
            float t=u.frame/u.clip.Count;
            float tuck=ready?Ramp(t,-.2f,1):holdFrame?1:1-Ramp(t,.08f,.91f);
            q.shift=new V(-5*tuck,-2+13*tuck);
            q.lean=4+13*tuck;q.look=-3+3*tuck;q.eye=.4f*tuck;
            q.skew=9*tuck;q.free=-9-8*tuck;
            q.grip=new V(26+5*tuck,14-8*tuck);
            q.angle=17-26*tuck;
            q.wind=6+7*tuck;q.flare=9+12*tuck;q.lift=6+4*tuck;
            q.left=new V(-22-8*(1-tuck),21+16*tuck);
            q.right=new V(16+6*tuck,17+21*tuck);q.lt=28+11*tuck;q.rt=4-20*tuck;
            jump.twist=.37f*tuck;clothLoad=.56f*tuck;
            if(jump.active){
                AirBlend(ref q,ref jump.pose,1-tuck);
                q.angle=M.Turn(jump.pose.angle,q.angle,tuck);
                q.grip=V.Mix(jump.pose.grip,q.grip,tuck);
                q.armTop=jump.pose.armTop;q.armLow=jump.pose.armLow;
                q.carry=1-tuck;
            }
        }
    }
}
