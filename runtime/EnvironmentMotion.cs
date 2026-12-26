using System;
namespace Sakiko.Live {
    internal struct AmbientCue {
        internal float flow {get;set;}
        internal bool rain {get;set;}
        internal bool windy {get;set;}
        internal bool column {get;set;}
        internal bool immersed {get;set;}
        internal bool edge {get;set;}
    }
    internal sealed partial class Motion {
        struct WeatherState {
            internal Swing strand,tip,panel,scallop,lace,wetHair,wetSkirt;
            internal float phase,damp,waterTime,enable,fallDist,fallSpeed,landAge,landStrength;
            internal bool dropping;
        }
        struct Drift {
            internal float hair,curl,rim,lace,dampHair,dampSkirt,hairLift,skirtLift,edgeLift;
        }
        WeatherState airState;
        Drift drift;

        // Integrate the downward leg only. The same fall may pass through
        // several native sprites. A double jump or a glide unloads it.
        void ReadLanding(Input u,float dt,bool ordinary){
            bool falling=ordinary&&!grounded&&activity==Act.Air&&!RidingWind(u)&&u.vy<-.4f;
            if(falling){
                if(!airState.dropping)airState.fallDist=airState.fallSpeed=0;
                airState.fallDist+=Math.Min(38,-u.vy)*dt;
                airState.fallSpeed=Math.Max(airState.fallSpeed,-u.vy);
                airState.landStrength=0;
            }else if(airState.dropping&&ordinary&&grounded){
                airState.landAge=0;
                airState.landStrength=M.Smooth((airState.fallDist-1.8f)/4.2f)*
                    M.Smooth((airState.fallSpeed-10)/13);
            }else{
                airState.landAge+=dt;
                if(!ordinary||!grounded||airState.landAge>.49f)airState.landStrength=0;
            }
            airState.dropping=falling;
        }

        void EnvironmentMotion(Input u,float dt,bool init){
            drift=new Drift();
            if(!u.attention.live){airState=new WeatherState();return;}
            bool reset=init||!before.attention.live||before.attention.room!=u.attention.room;
            if(reset)airState=new WeatherState();
            AmbientCue w=u.ambient;
            bool wet=activity==Act.Water||w.immersed;
            bool seated=activity==Act.Seat&&u.clip.name=="Sit Idle"&&!Recital;
            bool ordinary=Moving(activity)||activity==Act.Air||activity==Act.Double||
                activity==Act.Land||activity==Act.Hard||activity==Act.Turn||activity==Act.Brake||
                activity==Act.Glide||activity==Act.Rest||activity==Act.Crouch||activity==Act.WallJump;
            // None of the following offsets enter weapon/charge poses or
            // change the base springs feeding a subsequent attack.
            bool free=(ordinary||seated)&&!attacking&&!Charging&&!u.score.Attack&&
                u.score.load<=0&&hold<=0&&cutExit==0&&current.ring<.01f&&u.circlet<=0;
            ReadLanding(u,dt,free&&ordinary&&!wet);
            if(wet)airState.waterTime=1;
            else airState.waterTime=Math.Max(0,airState.waterTime-dt/3.65f);
            float rain=w.rain?.58f:0;
            float soak=Math.Max(rain,M.Smooth(airState.waterTime));
            airState.damp=M.Mix(airState.damp,soak,M.Response(dt,soak>airState.damp?2.8f:1.55f));
            float weight=airState.damp;
            float hairWet=airState.wetHair.Follow(weight*.83f,2.3f,.89f,dt,reset);
            float dressWet=airState.wetSkirt.Follow(weight,3.1f,.86f,dt,reset);
            airState.phase=(airState.phase+dt)%20;
            float t=airState.phase;
            float gust=.86f+.12f*M.Wave(t*.65f)+.07f*M.Wave(t*1.45f+.23f);
            // Keep the wind response in world coordinates until projection.
            // A turn cannot reverse the force or deliver another impulse.
            float x=-w.flow*gust;
            float root=airState.strand.Follow(x,4.8f-.8f*hairWet,.77f,dt,reset);
            float ends=airState.tip.Follow(.79f*root+.21f*x,3.1f-.52f*hairWet,.72f,dt,reset);
            float panel=airState.panel.Follow(x,5.3f-.7f*dressWet,.83f,dt,reset);
            float edge=airState.scallop.Follow(panel,3.95f-.67f*dressWet,.73f,dt,reset);
            float lace=airState.lace.Follow(edge,3.15f,.78f,dt,reset);
            if(!free||wet){
                airState.enable=0;return;
            }
            airState.enable=M.Mix(airState.enable,1,M.Response(dt,13));
            float strength=airState.enable*(seated?.49f:1);
            float wind=Math.Max(Math.Abs(ends),w.windy?.45f:0);
            float lift=w.column&&!grounded?(RidingWind(u)?1:.26f):0;
            float flutter=wind+.77f*lift;
            float h=strength*(1-.3f*hairWet),d=strength*(1-.4f*dressWet);
            drift.dampHair=hairWet*strength;drift.dampSkirt=dressWet*strength;
            drift.hair=h*(u.face*(3.1f*root+9.3f*ends)+flutter*2.4f*M.Wave(1.55f*t-.16f));
            drift.curl=h*(u.face*(4.4f*root+2.6f*ends)+flutter*1.7f*M.Wave(1.55f*t+.08f));
            drift.rim=d*(u.face*(2.1f*panel+4.7f*edge)+flutter*1.6f*M.Wave(1.55f*t-.07f));
            drift.lace=d*(5.9f*lace*u.face+flutter*1.9f*M.Wave(1.55f*t-.29f)-1.8f*lift);
            // A single staggered settle: outer lace, then hair. No bounce
            // on tiny ledges, and no vertical adjustment to the waist or boots.
            float k=airState.landStrength,a=airState.landAge;
            float settle=k*(Envelope(a,.01f,.112f,.128f,.27f)-.21f*Envelope(a,.22f,.311f,.33f,.48f));
            float fold=k*(Envelope(a,0,.078f,.094f,.223f)-.18f*Envelope(a,.19f,.267f,.29f,.40f));
            drift.hairLift=h*(lift*3.4f+1.15f*wind)-4.25f*settle-2.8f*drift.dampHair;
            drift.skirtLift=d*(2.6f*lift+.76f*wind)-2.6f*fold-1.58f*drift.dampSkirt;
            drift.edgeLift=d*(1.78f*lift+.42f*wind)-1.85f*fold-1.16f*drift.dampSkirt;
            drift.lace+=2.35f*settle+1.55f*drift.dampSkirt;
        }
    }
}
