using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        // This secondary rig reads the solved shoulders, but never feeds an
        // angle, a timer or a displacement back into the actor's pose.
        public struct WingRig {
            public V root,bow;
            public float open,stroke,elbow,tip,train,bank,clock,facing,pressure;
            public bool jump,column;
            public float tuck;
            // Work on a local copy for each wing. Positive X is the
            // character's forward side after the game's facing transform.
            public WingRig ForSide(int side){
                WingRig w=this;
                float fold=tuck*side;
                if(fold>0){
                    w.open*=1-.51f*fold;
                    w.stroke+=5*fold;w.elbow+=8*fold;
                    w.tip+=10*fold;w.train+=7*fold;
                }
                return w;
            }
        }
        public WingRig wings;
        // Apply only to the displayed copy. Fly and the glide join always
        // read the original beat, so a ring never restarts the wing clock.
        public WingRig DisplayWings {get{
            WingRig w=wings;
            if(current.ring<=0||w.open<=0||w.column)return w;
            float close=current.coil,fan=current.fan,turn=current.twirl*current.ring;
            // Fold the wing nearest the emerging teeth. Transfer the
            // crease as the wrist passes across. The other side opens.
            w.tuck=current.ringSide*current.ring;
            w.open=M.Sat(w.open*(1-.20f*close)+.15f*fan);
            w.bank=M.Clamp(w.bank+.57f*turn,-1.06f,1.06f);
            w.stroke-=6*close+9*fan;
            w.elbow-=4*close+7*fan+3*turn;
            w.tip+=4*close-7*fan-4*turn;
            w.train+=7*close-7*turn;
            return w;
        }}
        Swing wingElbow,wingTip,wingTrain,wingBank;
        readonly int bowRoot;
        float flutterAge,joinSpan,joinStroke,jumpFrom,windAge;
        bool joining;
        static bool RidingWind(Input u){
            // inUpdraft also holds during an ordinary jump, fall and look.
            // The umbrella controller owns these six actual lift clips.
            switch(u.clip.name){
                case "Updraft Antic":
                case "Updraft Antic DJ":
                case "Updraft Rise":
                case "Updraft Rise Turn":
                case "Updraft Shoot":
                case "Updraft End":return true;
                default:return false;
            }
        }
        void WindPose(ref Style q,Input u,float vertical,float vx){
            bool turn=u.clip.name=="Updraft Rise Turn";
            float load=M.Sat(u.vy/20),steer=M.Clamp(vx/12,-1,1);
            float bank=turn?Pulse((u.frame+.15f)/2.4f):0;
            float fan=WindEntrance(u);
            float breath=M.Wave(clock*.75f);
            // Supported by the air column. Keep the legs below the waist,
            // the face lifted into the wind and the rapier safely trailing.
            q.glide=fan;q.bank=bank;
            q.lean=M.Mix(q.lean,-6-4*load+4*steer-4*bank,fan);
            q.look=M.Mix(q.look,-9+1.7f*breath,fan);
            q.eye=M.Mix(q.eye,-.46f,fan);
            q.wind=M.Mix(q.wind,6+9*Math.Abs(steer)+3*breath,fan);
            q.skew=M.Mix(q.skew,3*steer+6*bank,fan);
            q.lift=M.Mix(q.lift,13+6*load+2.4f*breath,fan);
            q.flare=M.Mix(q.flare,17+3*load+2.6f*breath,fan);
            q.free=-21*fan;
            q.left=V.Mix(q.left,new V(-18-7*steer,14+6*bank+2*breath),fan);
            q.right=V.Mix(q.right,new V(11-5*steer,6-1.5f*breath),fan);
            q.lt=M.Mix(q.lt,31+4*bank,fan);q.rt=M.Mix(q.rt,20+2*breath,fan);
            q.carry=1;
            q.armTop=M.Mix(117,151-7*bank,fan);
            q.armLow=M.Mix(114,147+5*steer,fan);
            q.angle=M.Mix(18+2*vertical,149+4*steer+2*breath,fan);
        }
        float WindEntrance(Input u){
            if(!WindAntic(u))return 1;
            return Math.Max(wings.open,.38f+.62f*M.Smooth((u.frame+.38f)/u.clip.Count));
        }
        static bool WindAntic(Input u){
            return u.clip.name=="Updraft Antic"||u.clip.name=="Updraft Antic DJ";
        }
        void WindWings(Input u,float dt,bool init,bool reversed){
            float was=wings.open;
            bool enter=init||!wings.column;
            bool reset=enter&&was<.08f;
            if(enter){joinStroke=wings.stroke;wings.clock=windAge=0;}
            else{wings.clock=(wings.clock+dt)%8;windAge=Math.Min(1,windAge+dt);}
            joining=false;wings.jump=false;wings.column=true;
            float time=wings.clock,travel=M.Clamp(u.vx*u.face/13,-1,1);
            float bank=.3f*travel+.54f*current.bank;
            float force=M.Sat(Math.Abs(airY)/22);
            float spread=WindAntic(u)?WindEntrance(u):.81f+.19f*M.Smooth(windAge/.085f);
            wings.open=Math.Max(Math.Min(was,1),spread);
            float flex=-9.1f-4.5f*force+1.8f*M.Wave(time*.875f)+.6f*M.Wave(time*1.5f);
            wings.stroke=M.Mix(joinStroke,flex,M.Smooth((windAge+.02f)/.105f));
            if(reversed&&!reset)wingBank.Reflect(0,1.1f);
            wings.bank=wingBank.Follow(bank,5.1f,.77f,dt,reset);
            wings.elbow=wingElbow.Follow(1.12f*wings.stroke+edgeRipple,5.8f,.7f,dt,reset);
            wings.tip=wingTip.Follow(wings.elbow*1.19f+2.5f*M.Wave(time*1.5f-.21f),4.7f,.68f,dt,reset);
            wings.train=wingTrain.Follow(wings.elbow*.71f+1.8f*edgeRipple,4.4f,.71f,dt,reset);
            AnchorWings(u,.7f+.3f*force);
        }
        void Fly(Input u,float dt,bool init,bool reversed){
            if(RidingWind(u)){WindWings(u,dt,init,reversed);return;}
            bool column=wings.column;
            wings.column=false;
            // Updraft Antic DJ is a two-cell wind cue. Only the real second
            // jump, never an effect renderer or a basic jump, starts a beat.
            bool jump=u.clip.kind==Act.Double&&u.clip.name=="Double Jump";
            bool tail=!init&&wings.jump&&u.clip.kind==Act.Air&&wings.clock<.47f;
            if(jump||tail){
                JumpWings(u,dt,init,reversed,tail);
                return;
            }
            if(u.clip.kind!=Act.Glide){
                wings=new WingRig();joining=false;return;
            }
            bool fresh=init||column||before.clip.kind!=Act.Glide;
            string clip=u.clip.name;
            bool pre=clip=="Umbrella Inflate Antic",raise=clip=="Umbrella Inflate";
            bool close=clip=="Umbrella Deflate";
            if(fresh){
                joining=!init&&(wings.jump||column)&&wings.open>.08f&&!close;
                joinSpan=wings.open;joinStroke=wings.stroke;
                wings.jump=false;
                wings.clock=0;
                // An already floating character must not replay the launch.
                flutterAge=pre?0:raise?u.frame/u.clip.fps:1;
            }else{
                wings.clock=(wings.clock+dt)%8f;
                if(pre)flutterAge=0;
                else if(raise&&before.clip.name!=clip)flutterAge=u.frame/u.clip.fps;
                else flutterAge=Math.Min(1,flutterAge+dt);
            }
            float f=u.frame;
            wings.open=pre?.21f*M.Smooth((f+.28f)/1.95f):
                raise?.21f+.79f*M.Smooth((f+.36f)/2.52f):
                close?1-M.Smooth((f+.12f)/1.77f):1;
            // One lift and one downstroke. At cruise the spars flex a few
            // degrees under load. They do not beat with the float clip loop.
            float launch=-12*Pulse(flutterAge/.148f)+9.5f*Pulse((flutterAge-.12f)/.16f);
            float travel=M.Clamp(u.vx*u.face/14,-1,1);
            float pressure=M.Sat(-airY/14);
            float time=wings.clock;
            float flex=1.25f*M.Wave(.75f*time)+.53f*M.Wave(1.375f*time+.21f);
            float roll=.35f*travel+.70f*current.bank+.20f*bankDrift;
            wings.stroke=launch+flex-1.9f*pressure;
            if(joining){
                // Carry the same opening through both inflate clips. Retain
                // joint inertia but suppress the normal second launch.
                float t=M.Smooth(time/.15f);
                if(!close)wings.open=M.Mix(joinSpan,1,t);
                wings.stroke=M.Mix(joinStroke,flex-1.9f*pressure,t);
                if(close||(!pre&&!raise&&time>=.28f))joining=false;
            }
            bool reset=fresh&&!joining;
            if(reversed&&!reset)wingBank.Reflect(0,1.1f);
            wings.bank=wingBank.Follow(roll,4.6f,.74f,dt,reset);
            wings.elbow=wingElbow.Follow(wings.stroke*1.16f+.95f*edgeRipple,5.8f,.74f,dt,reset);
            wings.tip=wingTip.Follow(1.21f*wings.elbow+2.4f*M.Wave(1.5f*time-.23f),4.25f,.63f,dt,reset);
            wings.train=wingTrain.Follow(.72f*wings.elbow+2.3f*edgeRipple,3.65f,.71f,dt,reset);
            AnchorWings(u,pressure);
        }
        void JumpWings(Input u,float dt,bool init,bool reversed,bool tail){
            bool starting=!tail&&(init||!wings.jump||before.clip!=u.clip||u.frame+.2f<before.frame);
            if(starting)jumpFrom=init?0:wings.open;
            bool reset=starting&&jumpFrom<.08f;
            if(reversed&&!reset)wingBank.Reflect(0,1.1f);
            float t=tail?wings.clock+dt:u.frame/u.clip.fps;
            joining=false;
            wings.clock=t;wings.jump=true;
            float open=M.Smooth((t+.013f)/.102f),fold=M.Smooth((t-.244f)/.218f);
            // Upper arms spread on the knee tuck, then the wing sweeps down
            // as the legs extend. The distal plates follow a fraction later.
            float lift=Pulse((t+.007f)/.155f),thrust=Pulse((t-.119f)/.167f);
            float steer=M.Clamp(u.vx*u.face/14,-1,1);
            wings.open=M.Mix(jumpFrom,.98f,open)*(1-fold);
            wings.stroke=-17.5f*lift+16*thrust-4*Pulse((t-.26f)/.18f);
            wings.bank=wingBank.Follow(.25f*steer+.19f*current.twirl,5.7f,.79f,dt,reset);
            wings.elbow=wingElbow.Follow(1.14f*wings.stroke,8.9f,.78f,dt,reset);
            wings.tip=wingTip.Follow(.86f*wings.elbow+.31f*wings.stroke,7.8f,.73f,dt,reset);
            wings.train=wingTrain.Follow(.78f*wings.elbow-3*current.twirl,5.3f,.77f,dt,reset);
            AnchorWings(u,.22f*lift+.88f*thrust);
        }
        void AnchorWings(Input u,float pressure){
            wings.facing=u.face<0?-1:1;
            wings.pressure=pressure;
            V shoulders=V.Mix(pose[upper].Pos,pose[other].Pos,.42f)+new V(-2,3);
            wings.bow=pose[bowRoot].Pos;
            wings.root=V.Mix(shoulders,wings.bow,.23f);
        }
    }
}
