using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        bool webWall;
        // The same native release cell drives both the arm and its accent.
        // skill is cleared on every pose. Nothing persists through a cancel.
        internal float ToolBeat {get{return skill.toolLive?skill.toolBeat:-1;}}
        internal bool OpenThrow {get{return skill.openThrow;}}
        internal V ThrowSocket {get{return OpenThrow?wrist+V.Ray((wrist-elbow).Bearing,11):GripCentre;}}
        internal float ToolLoad {get{return skill.toolLoad;}}
        void ToolCue(float age,float load){
            skill.toolLive=age>=0&&age<1;skill.toolBeat=age;
            skill.toolLoad=M.Sat(load);
        }
        static bool WalkingTool(Input u){
            if(u.air||u.hitPush||Math.Abs(u.vx)<.55f)return false;
            switch(u.clip.kind){
                case Act.ThrowHigh:case Act.Hurl:case Act.Rod:case Act.Brew:
                case Act.Injector:case Act.Cannon:case Act.Siphon:case Act.Line:return true;
                default:return false;
            }
        }
        void Prop(float angle,float size,float extension){
            skill.propAngle=angle;skill.propSize=M.Sat(size);skill.extension=M.Sat(extension);
        }
        void UseTool(ref Style q,Input u,bool sky,float t,float wave){
            string n=u.clip.name;
            skill.stow=true;
            switch(activity){
                case Act.Hurl:case Act.Rod:ThrowItem(ref q,u,sky,t);break;
                case Act.Brew:Drink(ref q,u,sky,t);break;
                case Act.Injector:Inject(ref q,u,sky,t);break;
                case Act.Screw:Drill(ref q,u,sky,t,wave);break;
                case Act.Flint:Spark(ref q,u,sky,t,wave);break;
                case Act.Cannon:Shoot(ref q,u,sky,t,wave);break;
                case Act.Siphon:Extract(ref q,u,sky,t,wave);break;
                case Act.Web:
                    skill.snap=true;
                    bool fire=n=="WebShot Fire";
                    float recoil=fire?1-M.Smooth(t):0;
                    ToolCue(fire?t:-1,fire?1:Lead(u));
                    if(webWall){
                        WallContact(ref q,u,0);skill.palmOpen=true;
                        Arm(ref q,146+22*(fire?1:Lead(u))-14*recoil,171+9*(fire?1:Lead(u)),170);
                        q.lean+=4*recoil;q.wind-=8*recoil;q.flare+=5*recoil;
                    }else{
                        if(!sky)Plant(ref q,10,8,5);
                        Arm(ref q,35+17*recoil,-16-6*recoil,-10);
                        q.lean=6-10*recoil;q.look=-2;q.wind+=8*recoil;q.flare+=6*recoil;q.shift.x-=3*recoil;
                        Palm(16,-12,26,-18,-27,1);
                    }
                    Prop(webWall?180:-5-6*recoil,1,fire?1:0);
                    break;
                case Act.Trap:Snare(ref q,u,sky,t,wave);break;
                case Act.Line:LineCast(ref q,u,sky,t,wave);break;
            }
        }
        void ThrowItem(ref Style q,Input u,bool sky,float t){
            string n=u.clip.name;bool rod=activity==Act.Rod,alt=n=="ToolThrowAlt Q";
            bool quick=n.EndsWith(" Q",StringComparison.Ordinal);
            float f=u.frame,at=rod?(quick?1.36f:3.2f):(quick?3.4f:2.72f);
            float age=f-at;
            float draw=Pulse((f+.12f)/(at+.22f));
            float follow=1-M.Smooth((age-.67f)/Math.Max(.65f,u.clip.Count-at-.67f));
            float send=M.Smooth((age+.66f)/1.14f)*follow;
            float snap=M.Smooth((age+.32f)/.68f)*follow;
            float load=quick?.57f:1,lag=Pulse((age+.18f)/Math.Max(1,u.clip.Count-at+.18f));
            ToolCue(age/Math.Max(1,Math.Min(3.5f,u.clip.Count-at)),draw*load);
            skill.openThrow=!alt&&age>=(rod?.50f:0)&&age<2.20f;
            skill.snap=true;
            if(!sky)Plant(ref q,6*load,5*load,2*draw+3*send);
            else{
                q.left.x-=10*send;q.right.y+=8*draw+4*send;
                q.lt+=10*send;q.rt-=6*draw;
            }
            q.lean=(-8*draw+13*send)*load;q.look=-.54f*q.lean-2*draw;
            q.shift.x=(-3*draw+4*send)*load;q.skew=(-11*draw+15*send)*load;
            q.wind+=load*(6*send+10*lag);q.lift+=5*lag;q.flare+=load*(4*draw+10*lag);
            if(alt){
                // Alternate throw comes off the bare hand.
                Arm(ref q,111+12*send,101+8*send,11);
                Palm(22+8*send,-18-6*draw,23+26*snap,-34+12*send,-40+37*snap,Math.Max(follow,draw));
            }else{
                Arm(ref q,100+23*draw*load-78*send,74-107*draw*load-83*snap,12);
                q.free=-7*draw-9*send;
            }
            if(rod)Prop(-63*draw-5,1-M.Smooth((age+.08f)/.58f),0);
        }
        void Drink(ref Style q,Input u,bool sky,float t){
            float lift=M.Smooth(t/.34f)*(1-M.Smooth((t-.67f)/.33f)),sip=Pulse((t-.23f)/.56f);
            ToolCue((t-.31f)/.52f,lift);
            Arm(ref q,113-41*lift,106-170*lift,14);
            q.wind-=3*sip;q.shift.x-=2*lift;
            q.lean=-4*lift-5*sip;q.look=-11*sip;q.shut=sip;q.skew=4*lift;
            q.lift+=4*sip;q.flare+=6*sip;
            if(!sky)Plant(ref q,6*lift,4*lift,3*lift);
            Prop(-51-18*lift+33*sip,M.Smooth(t*8)*(1-M.Smooth((t-.84f)/.16f)),sip);
        }
        void Inject(ref Style q,Input u,bool sky,float t){
            string n=u.clip.name;bool hit=n.EndsWith(" Hit",StringComparison.Ordinal),end=n.EndsWith(" End",StringComparison.Ordinal);
            float ready=hit?1:end?1-M.Smooth(t):M.Smooth(1.6f*t);
            float press=hit?M.Smooth(t*3):end?ready:0;
            float push=hit?Pulse(t):0;
            ToolCue(hit?t:-1,ready);
            skill.snap=hit;skill.poison=n.StartsWith("Poison",StringComparison.Ordinal);
            if(!sky)Plant(ref q,5*ready,4*ready,4*press+2*push);
            q.lean=-4*ready+9*press+3*push;q.look=7*ready-3*press;q.shut=.85f*push;
            q.skew=-5*ready+9*press;q.flare+=5*push;q.lift+=4*push;q.wind-=4*push;
            Arm(ref q,115-29*ready+7*push,112-138*ready-13*press,10);
            Palm(22,-15,18,-10-5*press,116,ready);
            Prop(166-21*press,ready,press);
        }
        void Drill(ref Style q,Input u,bool sky,float t,float wave){
            bool loop=u.clip.name=="Screw Attack Loop",stop=u.clip.name=="Screw Attack End";
            float force=loop?1:stop?1-M.Smooth(t):M.Smooth(t);
            // Rotate the dress around its vertical axis, keeping the point
            // below the body instead of turning the rapier end over end.
            float turn=loop?wave:0;
            skill.stow=false;skill.snap=true;
            ToolCue(loop?Cycle(u):-1,force);
            TurnWidth=1-.16f*Math.Abs(turn);
            q.lean=10*force;q.look=15*force;q.skew=18*turn;q.lift+=23*force;
            q.flare+=19*force;q.wind=9*turn;q.free=-12*force;
            Arm(ref q,114-34*force+5*turn,102-5*force,21+68*force+2*turn);
            if(sky){q.left=new V(-27,25+9*force+4*turn);q.right=new V(26,24+9*force-4*turn);}
            else Plant(ref q,17*force,13*force,10*force);
        }
        void Spark(ref Style q,Input u,bool sky,float t,float wave){
            bool strike=u.clip.name.EndsWith("Pt2",StringComparison.Ordinal);
            float load=strike?1-M.Smooth((t-.42f)/.58f):Lead(u),cut=strike?Pulse(t):0;
            ToolCue(strike?t:-1,load);
            skill.stow=false;skill.snap=strike;
            if(!sky)Plant(ref q,12*load+16*cut,8*load+14*cut,6*load+10*cut);
            q.lean=-7*load+19*cut;q.look=4*load-9*cut;q.skew=12*cut-10*load;
            float wake=strike?Pulse((t-.13f)/.87f):0;
            q.wind+=13*wake;q.lift+=7*cut;q.flare+=11*wake;
            // Keep the same closed grip as the idle inspection through ignition.
            Carry(ref q,0,0,0);
            StudyGrip(ref q,load,load,load);
            q.armTop-=26*cut;q.armLow-=18*cut;q.angle+=12*cut;
            q.free=-5*load-6*cut;
            // The bare hand starts below the white blade. Brush up through
            // the edge, then relax before gathering the hem again.
            float brush=strike?M.Smooth(t/.43f):0;
            float open=strike?1-M.Smooth((t-.54f)/.42f):load;
            Palm(17+5*brush,2-9*brush,
                 32+6*brush+4*cut,15-30*brush,30-69*brush,open);
        }
        void Shoot(ref Style q,Input u,bool sky,float t,float wave){
            string n=u.clip.name;
            bool shot=n.Contains("Shoot"),turn=n.Contains("Turn"),land=n.EndsWith("Land",StringComparison.Ordinal);
            // A quick charge uses the same socket and release as the long one.
            float aim=shot||turn||land?1:M.Smooth(t*1.52f);
            float recoil=shot?1-M.Smooth(t/.54f):0;
            float settle=shot?Pulse((t-.30f)/.70f):0;
            float trail=shot?Pulse((t-.05f)/.94f):0;
            float pivot=turn?Pulse(t):0,brace=land?Pulse(t):0;
            ToolCue(shot?t:-1,aim*(1-pivot));
            skill.snap=turn||shot;TurnWidth=1-.17f*pivot;
            if(!sky)Plant(ref q,10*aim,8*aim,4*aim+3*trail+6*brace);
            else{q.left.x-=10*aim;q.left.y+=5*trail;q.right.y+=7*recoil;q.rt+=7*recoil;}
            q.lean=6*aim-10*recoil+2*settle-4*pivot;q.look=-q.lean*.64f-2*aim;
            q.shift.x=2*aim-2*recoil+settle;q.skew=6*aim-9*recoil-10*pivot;
            q.wind+=3*aim+13*trail;q.lift+=6*trail;q.flare+=4*aim+8*trail+5*brace;
            q.shift.y+=(sky?6:1)*aim;
            Arm(ref q,111-37*aim+12*recoil+12*pivot-2*settle,106-56*aim-6*recoil+2*settle,8);
            // Fire one-handed. Keep the other fingers pinched to the hem.
            q.free=-7*aim-6*trail;
            Prop(28*(1-aim)-16*pivot+settle,shot||turn||land?1:M.Smooth(t*4),recoil);
        }
        internal float CannonPitch(float reach,float scale,float displayOffset){
            // Pivot is one unit above the grip. Pivot the entire gun, including the flash.
            V axis=new V(reach,1)*scale;
            float gap=(VisualInput.cannonHeight??30.848f)-displayOffset-GripCentre.y;
            float pitch=(float)Math.Asin(M.Clamp(gap/axis.Mag,-.5f,.5f))*M.Deg-axis.Bearing;
            return M.Turn(PropAngle,pitch,M.Smooth((ToolLoad-.4f)/.6f));
        }
        void Extract(ref Style q,Input u,bool sky,float t,float wave){
            string n=u.clip.name;bool stab=n=="Extractor Stab",drain=n=="Extractor Extracting";
            bool cancel=n.Contains("Cancel"),end=n=="Extractor Finish",antic=n=="Extractor StabAntic";
            float charge=cancel||end?1-M.Smooth(t):n.Contains("Charged")||stab||drain||antic?1:Lead(u);
            float drive=stab?M.Smooth((t+.06f)*3.6f):drain?1:end?charge:0;
            ToolCue(stab?t:drain?Cycle(u):-1,charge);
            float draw=drain?wave:0;
            skill.snap=stab||antic;
            if(!sky)Plant(ref q,10*charge+8*drive,9*charge+7*drive,7*charge+3*drive);
            q.lean=3*charge+12*drive+1.3f*draw;q.look=-.6f*q.lean;
            q.skew=13*drive-6*charge;q.shift.x=-3*charge+8*drive-2*draw;
            q.wind+=7*drive+4*draw;q.flare+=5*charge+2*draw;q.lift+=5*drive;
            Arm(ref q,114-35*charge-62*drive,108-124*charge+13*drive+4*draw,13);
            Palm(18,-13,28+9*drive,-24+5*drive,-15,charge);
            Prop(26-34*charge+8*drive,Math.Min(1,charge*2),drive);
        }
        void Snare(ref Style q,Input u,bool sky,float t,float wave){
            string n=u.clip.name;bool drop=n=="Snare Set Fall",land=n=="Snare Set Land",end=n=="Snare Set End";
            float reach=land?M.Smooth(t*1.65f):end?1-M.Smooth(t):0;
            float gather=drop||land?1:end?1-M.Smooth(t):M.Smooth(t);
            ToolCue(land?(t-.38f)/.62f:end?.72f+.27f*t:-1,gather);
            if(!sky)Plant(ref q,9*gather,9*gather,7*gather+21*reach);
            else{q.left.y+=11*gather;q.right.y+=7*gather;}
            q.lean=7*gather+14*reach;q.look=10*gather;q.bend=.80f*reach;
            q.lift+=drop?12:4*reach;q.skew=6*reach;q.flare+=7*gather+4*reach;q.wind+=5*reach;
            Arm(ref q,116-58*gather+6*reach,107-70*gather+29*reach,21);
            Palm(20,-14,33,2,25,gather);
            Prop(5,gather*(1-M.Smooth((reach-.72f)/.28f))*(end?0:1),reach);
        }
        void LineCast(ref Style q,Input u,bool sky,float t,float wave){
            string n=u.clip.name;
            bool charge=n.Contains("Charge"),pull=n.Contains("Tension")||n.Contains("Reel")||n.Contains("Attack");
            bool finish=n.Contains("Cancel")||n.Contains("Catch"),longLine=n.Contains("Long");
            bool cast=n=="Linecaster Throw",yank=n=="Linecaster Yank",nibble=n.Contains("Nibble");
            float ready=finish?1-M.Smooth(t):charge&&!n.Contains("Charged")?Lead(u):1;
            float lift=charge?ready:cast?1-M.Smooth(u.frame/3.4f):0;
            float release=cast?Pulse((u.frame-1)/5):0;
            float tug=pull?.73f+.26f*wave:yank?Pulse(t):nibble?.21f+.15f*wave:0;
            float tension=Math.Max(tug,release);
            ToolCue(cast?(u.frame-2.8f)/5.8f:yank||n.Contains("Attack")?t:nibble?Cycle(u):-1,tension);
            skill.snap=cast||yank;
            if(!sky)Plant(ref q,9*ready+5*tug,7*ready+5*release,4*ready+4*tension);
            q.lean=3*ready-8*lift+12*release-12*tug;q.look=-.5f*q.lean+4*ready;
            q.skew=8*release-10*lift-8*tug;q.wind+=10*tension;q.flare+=7*tension;q.lift+=5*tug;q.shift.x+=3*release-3*tug;
            Arm(ref q,114-56*ready-29*release+13*tug,109-128*ready-32*lift+13*release-16*tug,15);
            Palm(19,-12,30+8*release,-18-7*tug,-19,ready);
            Prop(29-45*ready-53*lift+22*release-28*tug,Math.Min(1,ready*2),longLine?1:tension);
        }
    }
}
