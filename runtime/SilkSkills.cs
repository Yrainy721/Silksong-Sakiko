using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        // Rebuilt from the current body cell, including on an interrupted cast.
        // Nothing here owns a timer for damage, hit stop or resource usage.
        struct SkillPose {
            public bool stow,palmOpen,snap,toolLive,openThrow;
            public V elbow,palm,offset;
            public float release,angle,roll,hang,propAngle,propSize,extension;
            public float brace,contact,restHeight,dice,foldPalms;
            public bool poison,sewing;
            public CaptureCell captive;
            public float pull,rimSlope,toolBeat,toolLoad;
        }
        SkillPose skill;
        bool rushReturn;
        bool Special { get{return activity>=Act.SilkRush;} }
        bool ScenePose { get{return activity>=Act.Listen;} }
        public V SkillOffset {get{return skill.offset;}}
        public V GripCentre {get{return (data.layers[68].xy[0]+data.layers[68].xy[2])*.5f;}}
        public bool HasTool {get{return skill.stow&&skill.propSize>.02f;}}
        public Act ToolType {get{return activity;}}
        public float PropAngle {get{return skill.propAngle;}}
        public float PropSize {get{return skill.propSize;}}
        public float Extension {get{return skill.extension;}}
        public bool Venom {get{return skill.poison;}}
        bool SkillAir(Input u){
            string n=u.clip.name;
            if(ScenePose)return SceneAir(u);
            switch(u.clip.kind){
                case Act.Storm:case Act.Hang:case Act.Launch:return true;
                case Act.Ascent:return n=="Super Jump Loop"||n=="Super Jump Fall"||
                    n=="Super Jump Loop Cancel"||n.Contains("Hit Roof")||u.air;
                case Act.Evade:return n=="Scuttle Fall"||n=="Scuttle Jump"||n=="Scuttle Vault"||
                    n=="Shuttlecock"||OnWall(u.clip)||u.air;
                case Act.Struggle:return n=="Weak Fall"||u.air;
                case Act.Heart:return n!="Land"&&n!="End";
                case Act.Screw:return n!="Screw Attack End"||u.air;
                case Act.Trap:return n=="Snare Set Fall"||n=="Snare Set Air Start";
            }
            return n.Contains(" Air")||OnWall(u.clip)||(u.air&&!n.EndsWith(" Land",StringComparison.Ordinal));
        }
        // LoopSection plays its entrance only once. Keep the end sample
        // coincident with the first loop sample even on a one-cell hold.
        static float Cycle(Input u){
            int start=u.clip.repeat;
            if(start==255)return M.Sat(u.frame/u.clip.Count);
            return M.Sat((u.frame-start)/(u.clip.Count-start));
        }
        static float Lead(Input u){
            int lead=u.clip.repeat;
            if(lead==0)return 1;
            return M.Smooth((u.frame+.15f)/(lead==255?u.clip.Count:lead));
        }
        static void Arm(ref Style q,float upper,float lower,float blade){
            q.carry=1;q.armTop=upper;q.armLow=lower;q.angle=blade;
        }
        void Palm(float ex,float ey,float hx,float hy,float angle,float amount){
            skill.elbow=new V(ex,ey);skill.palm=new V(hx,hy);
            skill.release=M.Sat(amount);skill.angle=angle;
            skill.palmOpen=skill.release>.27f;
        }
        static void Plant(ref Style q,float rear,float fore,float crouch){
            q.left=new V(NearSole-rear,0);q.right=new V(FarSole+fore,0);
            q.shift.y=crouch;q.open=M.Sat(1-(rear+fore)*.024f);
        }
        void Perform(ref Style q,Input u,bool sky){
            if(sky)Arm(ref q,113,108,16);else Poise(ref q);
            float t=M.Sat(u.frame/u.clip.Count),wave=M.Wave(Cycle(u));
            q.eye=.75f;
            switch(activity){
                case Act.SilkRush:SilkThrust(ref q,u,sky,t);break;
                case Act.Storm:ThreadStorm(ref q,u,t);break;
                case Act.SilkBurst:StarBurst(ref q,u,sky,t,wave);break;
                case Act.Volley:NeedleFan(ref q,u,sky,t);break;
                case Act.Salute:Flourish(ref q,u,sky,t,wave);break;
                case Act.CounterLesson:LearnCounter(ref q,u,sky,t,wave);break;
                case Act.Ascent:HighLeap(ref q,u,sky,t,wave);break;
                case Act.Hang:HangFromRing(ref q,u,t,wave);break;
                case Act.Evade:Evade(ref q,u,sky,t,wave);break;
                case Act.Struggle:Weakened(ref q,u,sky,t,wave);break;
                case Act.Rally:Challenge(ref q,u,t,wave);break;
                case Act.Launch:Boarding(ref q,u,wave);break;
                case Act.Overload:Overload(ref q,u,sky,wave);break;
                case Act.Heart:HeartGrab(ref q,u,t,wave);break;
                default:
                    if(ScenePose)PlayScene(ref q,u,sky,t,wave);
                    else UseTool(ref q,u,sky,t,wave);
                    break;
            }
        }
        void SilkThrust(ref Style q,Input u,bool sky,float t){
            string n=u.clip.name;
            bool windup=n.Contains("Antic"),zap=n.EndsWith(" Zap",StringComparison.Ordinal),brake=n.Contains("Recover");
            float draw=windup?M.Smooth(t*1.55f):0;
            float drive=windup?0:brake?1-.75f*M.Smooth(t):1;
            float hit=windup||brake?0:Pulse(.13f+.87f*t);
            float arc=zap?1:0;
            // The first active cell already travels. Keep the point on
            // the forward axis and allow the skirt to trail the torso.
            skill.snap=!windup||t>.70f;
            Plant(ref q,8*draw+19*drive,5*draw+14*drive,5*draw+6*drive);
            q.shift.x=-5*draw+8*drive;
            q.lean=3-13*draw+26*drive+4*hit;q.look=-.65f*q.lean-2;
            q.skew=-12*draw+14*drive;q.wind+=26*drive+6*draw;
            q.lift+=5*drive+6*hit;q.flare+=12*drive+3*arc;
            if(windup)Arm(ref q,104+8*draw,75-72*draw,-7-13*draw-5*arc*draw);
            else Arm(ref q,82-76*drive,54-57*drive,11-13*drive-2*arc*hit);
            // Keep the grip attached to the hem for both normal and Zap.
            q.free=-3*draw+4*drive;
        }
        float stormOpening;
        internal bool FoldedHands {get{return Binding||activity==Act.Storm||
            activity==Act.SilkBurst&&skill.foldPalms>.01f;}}
        // All three gestures use the same sleeve angles and the same
        // closed glove. The body and skill timing remain clip-specific.
        void RuneHands(ref Style q,float gather,float bloom,float tremor){
            float cover=M.Smooth((gather-.20f)/.69f);
            skill.foldPalms=cover;
            float upper=102-22*gather+34*bloom;
            float lower=65-98*gather+97*bloom+4*tremor;
            if(activity==Act.Bind){
                // Retain the crest's own release and cancellation arcs.
                q.armTop=M.Turn(q.armTop,upper,cover);
                q.armLow=M.Turn(q.armLow,lower,cover);
                q.angle=M.Turn(q.angle,14,cover);
                return;
            }
            Arm(ref q,upper,lower,14);
            Palm(20+10*cover,-10-12*bloom,12+30*bloom+11*cover,
                 -21-4*tremor-9*bloom+cover,-47+43*bloom-89*cover,Math.Max(gather,bloom));
            if(activity==Act.Storm)skill.palmOpen=false;
        }
        // Only the first wind-up uses the closed Rune grip. Recasts draw
        // the open wrists partway in, without swapping hand meshes mid-loop.
        internal bool StormHands {get{return activity==Act.Storm&&skill.palmOpen;}}
        internal V StormGrip {get{return StormHands?wrist+V.Ray((wrist-pose[fore].Pos).Bearing,7):GripCentre;}}
        bool stormRenewal;
        void ThreadStorm(ref Style q,Input u,float t){
            string n=u.clip.name;
            bool repeat=n=="AirSphere RepeatAntic",end=n=="AirSphere End",active=n=="AirSphere Attack";
            if(!active||!started||before.clip!=u.clip){
                stormOpening=0;
                stormRenewal=active&&started&&before.clip.name=="AirSphere RepeatAntic";
            }
            // Advance once through the release even when the native sphere
            // ping-pongs through its first cell. Cloth trails the shoulders.
            if(active)stormOpening=Math.Max(stormOpening,M.Sat((u.frame+.08f)/Math.Max(1.6f,u.clip.fps*.125f)));
            float rise=M.Smooth(stormOpening*1.47f);
            float punch=active?Pulse(stormOpening)*(stormRenewal?.72f:1):0;
            float wake=active?Pulse((stormOpening-.28f)/.72f)*(stormRenewal?.78f:1):0;
            float loop=M.Sat((u.frame-1)/15);
            float rhythm=active?M.Wave(loop)*rise:0;
            float sweep=active?(.5f-.5f*M.Cos(loop))*rise:0;
            float fold=active?(1-rise)*(stormRenewal?.45f:1):end?0:M.Smooth(t)*(repeat?.45f:1);
            float settle=end?M.Smooth(t):0;
            float spread=active?M.Mix(stormRenewal?.51f:0,1,rise):repeat?1-.49f*M.Smooth(t):end?1-settle:0;
            skill.stow=true;skill.snap=active&&stormOpening<1;
            q.lean=15*fold-9*spread-6*punch+3*rhythm;
            q.look=6*fold-8*spread-5*punch;q.shut=M.Smooth((fold-.48f)/.38f);
            q.shift=new V(2*rhythm,-3-5*spread+4*fold-2*punch);
            q.skew=9*rhythm-8*fold;
            q.left=new V(-27-12*spread,25+15*fold+8*sweep);
            q.right=new V(22+7*spread,22+14*fold+15*spread-8*sweep);
            q.lt=25+18*fold+6*spread;q.rt=6+11*spread;
            q.wind=6-6*rhythm+14*wake;
            q.lift=9+10*spread+13*wake;q.flare=9+15*spread+19*wake-5*fold;
            if(!active&&!repeat&&!end){
                RuneHands(ref q,M.Smooth(t*2.65f),0,0);
                return;
            }
            // +Y is down. Let the elbow trail the shoulder by a few degrees
            // and keep a small soft bend, including on a repeat wind-up.
            float reach=end?1:spread;
            float upper=M.Mix(80,105+2*rhythm,reach)+2*punch;
            float lower=M.Mix(-33,94+2*rhythm,M.Smooth(reach*1.10f))+3*punch;
            Arm(ref q,M.Mix(upper,107,settle),M.Mix(lower,91,settle),14);
            V joint=new V(27+5*spread,-13+9*spread+2*rhythm);
            V palm=joint+V.Ray(52-27*spread-5*rhythm,17.6f);
            Palm(joint.x,joint.y,palm.x,palm.y,24,1-settle);
            skill.foldPalms=active&&!stormRenewal?1-M.Smooth(rise/.53f):0;
            skill.palmOpen=repeat||end&&settle<.87f||active&&(stormRenewal||rise>.46f);
        }
        void StarBurst(ref Style q,Input u,bool sky,float t,float wave){
            string n=u.clip.name;
            bool holdLoop=n=="Silk Bomb Loop",release=n=="Silk Bomb Recover",quick=n=="Silk Bomb Antic Q";
            float gather=holdLoop?1:release?0:quick?.55f+.45f*M.Smooth(t):M.Smooth(t*2.65f);
            float tremor=holdLoop?wave:release?0:M.Wave(t*(quick?1:4))*gather;
            float bloom=release?1-.32f*M.Smooth(t):quick?.55f*(1-M.Smooth(t)):0;
            skill.stow=true;skill.snap=quick||release;
            if(!sky)Plant(ref q,10*gather+14*bloom,8*gather+12*bloom,15*gather-2*bloom);
            else{q.left.y+=14*gather;q.right.y+=12*gather;q.left.x-=13*bloom;q.right.x+=9*bloom;}
            q.lean=16*gather-14*bloom;q.look=5*gather-7*bloom;
            q.shift.x=3*gather-5*bloom;q.shut=.73f*gather;
            q.skew=5*tremor;q.wind+=8*bloom+2*tremor;q.lift+=17*bloom;q.flare+=17*bloom+2*tremor;
            RuneHands(ref q,gather,bloom,tremor);
        }
        void NeedleFan(ref Style q,Input u,bool sky,float t){
            float f=u.frame,draw=Pulse(f/4.6f),send=M.Smooth((f-2.9f)/1.2f)*(1-M.Smooth((f-6)/3));
            skill.snap=f>2.8f&&f<5.5f;skill.stow=true;
            Plant(ref q,7*draw+9*send,9*send,4*draw+4*send);
            q.lean=-9*draw+15*send;q.look=-q.lean*.55f-3;
            q.shift.x=-3*draw+6*send;q.skew=-10*draw+12*send;
            Arm(ref q,105-34*draw-101*send,87-137*draw-99*send,10);
            Palm(20,-16,34-11*send,-32+30*send,-32+89*send,Pulse(t));
            q.flare+=8*send;q.wind+=10*send;q.lift+=4*send;
        }
        void LearnCounter(ref Style q,Input u,bool sky,float t,float wave){
            string n=u.clip.name;
            bool enter=n=="Get Parry Prepare",end=n=="Get Parry End";
            float guard=enter?Lead(u):0,drive=enter?0:end?1-M.Smooth(t):1;
            float force=enter||end?0:1-M.Smooth(u.frame/4);
            skill.snap=!enter;
            if(!sky)Plant(ref q,8*guard+24*drive,13*guard+15*drive,8*guard+10*drive);
            q.lean=2*guard+19*drive+6*force;q.look=-.6f*q.lean;q.wind+=20*drive;
            q.shift.x=7*drive;q.free=-14*drive;q.flare+=9*drive;q.lift+=5*force;
            Arm(ref q,113-48*guard-95*drive,105-124*guard-102*drive,19-58*guard-19*drive+2*wave);
        }
    }
}
