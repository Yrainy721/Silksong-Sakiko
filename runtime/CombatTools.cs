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
                case Act.Web:return u.clip.name!="WebShot Antic W";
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
                    float recoil=fire?1-M.Smooth(t/.76f):0;
                    float settle=fire?Pulse((t-.23f)/.77f):0;
                    ToolCue(fire?t:-1,fire?1:Lead(u));
                    if(webWall){
                        WallContact(ref q,u,0);skill.palmOpen=true;
                        Arm(ref q,146+22*(fire?1:Lead(u))-14*recoil,171+9*(fire?1:Lead(u)),170);
                        q.lean+=4*recoil;q.wind-=8*recoil;q.flare+=5*recoil;
                    }else{
                        if(!sky)Plant(ref q,10,8,5);
                        Arm(ref q,33+20*recoil-4*settle,-14-7*recoil+4*settle,-10);
                        q.lean=6-10*recoil;q.look=-2;q.wind+=8*recoil;q.flare+=6*recoil;q.shift.x-=3*recoil;
                        q.free=-7-4*settle;q.wind+=5*settle;q.lift+=3*settle;
                    }
                    Prop(webWall?180:-5-6*recoil,1,fire?1:0);
                    break;
                case Act.Trap:Snare(ref q,u,sky,t,wave);break;
                case Act.Line:LineCast(ref q,u,sky,t,wave);break;
            }
        }
        // Release cells are measured on the native body, never on a wall clock.
        // The shoulder leads the elbow. The open glove and the ink coincide
        // with the last part of the extension, before the wrist falls away.
        void ThrowItem(ref Style q,Input u,bool sky,float t){
            string n=u.clip.name;
            bool rod=activity==Act.Rod,alt=n=="ToolThrowAlt Q",quick=n.EndsWith(" Q",StringComparison.Ordinal);
            float at=rod?(quick?1.36f:3.2f):(quick?3.4f:2.72f);
            float age=u.frame-at,post=u.clip.Count-at;
            float load=quick?.53f:rod?.84f:1;
            float draw=Pulse((u.frame+.06f)/(at+.09f));
            // Keep the wrist cocked as the upper arm leaves the wind-up.
            // Reusing the body pulse here used to reverse the elbow mid-cast.
            float cock=M.Smooth((u.frame+.08f)/(at*(quick?.62f:.58f)));
            float lead=Math.Min(quick?1.72f:1.48f,at*.86f);
            float hinge=M.Smooth((age+lead)/(lead+(quick?-.06f:.13f)));
            float snap=M.Smooth((age+(quick?1.02f:.85f))/(quick?1.11f:.99f));
            float sweep=M.Smooth((age+.12f)/(quick?1.82f:1.54f));
            float rest=M.Smooth((age-(quick?.86f:.56f))/(post-(quick?.86f:.56f)));
            float follow=1-rest,drive=hinge*follow;
            float lag=Pulse((age+.12f)/(post+.12f));
            float whip=Pulse((age+.20f)/(quick?2.14f:1.78f));
            ToolCue(age/(quick?2.55f:2.12f),draw*load);
            skill.openThrow=!alt&&age>=(rod?.32f:0)&&age<(quick?2.52f:1.96f);
            skill.snap=true;
            if(!sky){
                float brace=(.48f*draw+.87f*drive)*load;
                Plant(ref q,8*brace,6*brace,load*(3*draw+4*drive+lag));
            }else{
                q.left.x-=10*drive;q.right.y+=9*draw+5*drive;
                q.lt+=8*drive;q.rt-=5*draw;q.bank+=3*lag;
            }
            q.lean=load*(-8.5f*draw+14*drive+3*lag);
            q.look=-.60f*q.lean-2*draw+(rod?-3:0)*drive;
            q.shift.x=load*(-3*draw+5*drive);
            q.skew=load*(-11*draw+13*drive+4*lag);
            q.wind+=load*(-4*draw+9*drive+9*lag);q.lift+=load*(3*whip+5*lag);
            q.flare+=load*(4*draw+12*lag);
            if(alt){
                // The native alternate throw uses the bare, far-side hand.
                Arm(ref q,112+11*drive,105+7*drive,14);
                Palm(22+10*drive,-16-6*draw,27+23*drive,-30+13*sweep,-34+39*snap,
                     M.Smooth((u.frame+.16f)/1.62f)*follow);
            }else{
                float top=M.Mix(111+21*draw*load,quick?32:20,hinge)+11*sweep;
                float low=M.Mix(103-(quick?96:123)*cock,rod?-12:-6,snap)+19*sweep;
                // A quick flick never folds the lower arm through the sleeve.
                low=Math.Max(top-121,low);
                Arm(ref q,M.Mix(top,112,rest),M.Mix(low,106,rest),14);
                q.free=-5*draw-8*drive;
            }
            if(rod)Prop(-53*draw-6,1-M.Smooth((age+.06f)/.38f),0);
        }
        void Drink(ref Style q,Input u,bool sky,float t){
            float lift=M.Smooth((t+.02f)/.33f)*(1-M.Smooth((t-.67f)/.33f));
            float sip=Pulse((t-.24f)/.50f),breath=Pulse((t-.52f)/.45f);
            ToolCue((t-.33f)/.42f,lift);
            Arm(ref q,113-42*lift+2*breath,106-167*lift-3*sip,14);
            q.wind-=3*sip;q.shift.x-=2*lift;
            q.lean=-4*lift-5*sip+2*breath;q.look=-11*sip+3*breath;q.shut=sip;q.skew=4*lift;
            q.lift+=3*sip;q.flare+=4*breath;q.free=-4*lift;
            if(!sky)Plant(ref q,5*lift,3*lift,2*lift+2*breath);
            Prop(-51-18*lift+33*sip,M.Smooth(t*8)*(1-M.Smooth((t-.84f)/.16f)),sip);
        }
        void Inject(ref Style q,Input u,bool sky,float t){
            string n=u.clip.name;bool hit=n.EndsWith(" Hit",StringComparison.Ordinal),end=n.EndsWith(" End",StringComparison.Ordinal);
            float ready=hit?1:end?1-M.Smooth(t):M.Smooth(t/.78f);
            // Align the barrel before contact, take pressure only after it seats.
            // The plunger stays empty during withdrawal. The far hand holds lace.
            float seat=hit?M.Smooth((t+.03f)/.29f)*(1-M.Smooth((t-.69f)/.31f)):0;
            float press=hit?M.Smooth((t-.17f)/.44f):end?1:0;
            float push=hit?Pulse((t-.13f)/.83f):0;
            ToolCue(hit?(t-.18f)/.82f:-1,ready);
            skill.snap=hit||end;skill.poison=n.StartsWith("Poison",StringComparison.Ordinal);
            if(!sky)Plant(ref q,5*ready,4*ready,2*ready+3*push);
            else{q.left.x-=5*ready;q.right.y+=6*push;}
            q.lean=-2*ready+6*seat;q.look=9*ready-3*seat;q.shut=.85f*push;
            q.skew=-4*ready+6*seat;q.free=-6*ready;
            q.flare+=4*push;q.lift+=3*push;q.wind-=3*push;
            Arm(ref q,113-46*ready+13*seat,106-125*ready-6*seat,13);
            Prop(142+28*ready,ready,press);
        }
        void Drill(ref Style q,Input u,bool sky,float t,float wave){
            bool loop=u.clip.name=="Screw Attack Loop",stop=u.clip.name=="Screw Attack End";
            float force=loop?1:stop?1-M.Smooth(t):M.Smooth(t/.93f);
            float coil=loop?wave:0,thrust=loop?1:stop?force:M.Smooth((t-.23f)/.77f);
            float pulse=loop?M.Wave(Cycle(u)*2):0;
            float windup=!loop&&!stop?Pulse(t):0,land=stop?Pulse(t):0;
            skill.stow=false;skill.snap=true;
            ToolCue(loop?Cycle(u):-1,force);
            // A small torsion around a stable point. Keep the weapon vertical
            // and the head readable; only the fabric and ribbons orbit the axis.
            TurnWidth=1-.115f*Math.Abs(coil);
            q.lean=6*force+14*thrust-5*windup+3*land;
            q.look=6*force+5*thrust-1.3f*coil;q.skew=12*coil-9*windup;
            q.shift.x=4*thrust;q.shift.y+=3*thrust-3*windup+1.2f*pulse;
            q.lift+=13*force+11*thrust-3*coil;q.flare+=13*force+8*thrust+3*pulse;
            q.wind+=5*thrust+7*coil;q.free=-13*force;
            Arm(ref q,113-36*force+3*coil,106-10*force-2*coil,19+71*force+.95f*coil);
            if(sky){
                q.left=new V(-22-9*force,24+17*force+4*coil);
                q.right=new V(22+4*force,24+7*force-4*coil);q.lt+=12*force;q.rt-=6*force;
            }else Plant(ref q,15*force,12*force,9*force+6*land);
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
            float drive=stab?M.Smooth(t/.245f):drain?1:end?1-M.Smooth(t/.69f):0;
            float brace=antic?M.Smooth(t):stab?1-M.Smooth(t/.19f):0;
            float knock=stab?Pulse((t-.20f)/.33f):0;
            float draw=drain?wave:0,settle=end?Pulse(t):0;
            ToolCue(stab?(t-.18f)/.67f:drain?Cycle(u):-1,charge);
            skill.snap=stab||antic||end;
            if(!sky)Plant(ref q,9*charge+7*drive,8*charge+7*drive,5*charge+4*drive+2*knock);
            else{q.left.x-=8*charge;q.right.y+=5*charge+3*drive;q.lt+=9*drive;}
            q.lean=3*charge+12*drive-4*brace-3*knock-3*settle+.79f*draw;q.look=-.63f*q.lean;
            q.skew=13*drive-6*charge-4*brace;q.shift.x=-3*charge+8*drive-2*brace-knock-.8f*draw;
            q.wind+=6*drive-4*brace+5*knock-4*settle;q.flare+=5*charge+4*knock+1.6f*draw;q.lift+=5*drive;
            Arm(ref q,113-35*charge-61*drive+9*brace+5*knock,107-122*charge+12*drive+2*draw-3*knock,13);
            q.free=-6*charge-7*drive;
            Prop(26-34*charge+8*drive-4*brace,Math.Min(1,charge*2),drive);
        }
        // Land may loop from cell 2 until the native trap finishes. Never lift
        // the tool back off the floor or re-fire the latch on those repeats.
        bool trapSeated;
        void Snare(ref Style q,Input u,bool sky,float t,float wave){
            string n=u.clip.name;
            bool drop=n=="Snare Set Fall",land=n=="Snare Set Land",end=n=="Snare Set End";
            if(!land||!started||before.clip!=u.clip)trapSeated=false;
            else if(u.frame+.01f<before.frame)trapSeated=true;
            float f=u.frame;
            float reach=land?M.Smooth((f+.10f)/1.91f):end?1-M.Smooth(t):0;
            float gather=drop||land?1:end?1-M.Smooth((t-.22f)/.78f):M.Smooth(t);
            float lockIn=land?M.Smooth((f-1.83f)/.75f):end?1:0;
            float lift=land?M.Smooth((f-2.68f)/2.27f):end?1:0;
            if(trapSeated)reach=lockIn=lift=1;
            float down=reach*(1-.17f*lift);
            ToolCue(land&&!trapSeated?(f-1.82f)/2.86f:-1,gather);
            skill.snap=land||end;
            if(!sky){
                Plant(ref q,10*gather+9*reach,8*gather+6*reach,10*gather+32*down);
                q.shift.x=2*gather+4*down;
                q.lt+=13*down;q.rt-=5*down;
            }else{
                q.left.y+=15*gather;q.right.y+=8*gather;q.lt+=10*gather;
            }
            q.lean=10*gather+26*down;q.look=7*gather-13*down;q.bend=.96f*down;
            q.lift+=drop?12:4*reach;q.skew=5*down;q.flare+=6*gather+6*down;
            q.wind+=-5*down+4*lift*gather;q.free=-8*gather-12*down;
            Arm(ref q,114-57*gather+12*reach+7*lift*gather,106-64*gather+36*reach-21*lift*gather,21);
            Prop(9*(1-reach),end?0:gather*(1-lockIn),reach);
        }
        void LineCast(ref Style q,Input u,bool sky,float t,float wave){
            string n=u.clip.name;
            bool charge=n.Contains("Charge"),pull=n.Contains("Tension")||n.Contains("Reel")||n.Contains("Attack");
            bool finish=n.Contains("Cancel")||n.Contains("Catch"),longLine=n.Contains("Long");
            bool cast=n=="Linecaster Throw",yank=n=="Linecaster Yank",nibble=n.Contains("Nibble");
            float ready=finish?1-M.Smooth(t):charge&&!n.Contains("Charged")?Lead(u):1;
            float lift=charge?ready:cast?1-M.Smooth(u.frame/3.4f):0;
            float release=cast?M.Smooth((u.frame-.74f)/2.28f)*(1-M.Smooth((u.frame-3.14f)/3.65f)):0;
            float tug=pull?.71f+.17f*wave:yank?M.Smooth(t/.25f)*(1-M.Smooth((t-.39f)/.61f)):nibble?.21f+.12f*wave:0;
            float tension=Math.Max(tug,release);
            ToolCue(cast?(u.frame-2.8f)/5.8f:yank||n.Contains("Attack")?t:nibble?Cycle(u):-1,tension);
            skill.snap=cast||yank;
            if(!sky)Plant(ref q,9*ready+5*tug,7*ready+5*release,4*ready+4*tension);
            q.lean=3*ready-8*lift+12*release-12*tug;q.look=-.5f*q.lean+4*ready;
            q.skew=8*release-10*lift-8*tug;q.wind+=10*tension;q.flare+=7*tension;q.lift+=5*tug;q.shift.x+=3*release-3*tug;
            Arm(ref q,114-56*ready-29*release+13*tug,109-128*ready-32*lift+13*release-16*tug,15);
            q.free=-5*ready-6*tension;
            if(sky){q.right.y+=6*ready;q.left.x-=8*release;q.rt+=8*tension;}
            Prop(29-45*ready-53*lift+22*release-28*tug,Math.Min(1,ready*2),longLine?1:tension);
        }
    }
}
