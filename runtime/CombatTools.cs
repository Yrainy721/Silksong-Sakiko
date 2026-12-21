using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        bool webWall;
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
                    float recoil=fire?Pulse(.12f+.88f*t):0;
                    if(webWall){
                        WallContact(ref q,u,0);skill.palmOpen=true;
                        Arm(ref q,146+27*Lead(u),171+10*Lead(u),170);
                        q.lean+=6*recoil;q.wind-=6*recoil;
                    }else{
                        if(!sky)Plant(ref q,10,8,5);
                        Arm(ref q,35+17*recoil,-16-6*recoil,-10);
                        q.lean=7-11*recoil;q.look=-2;q.wind+=7*recoil;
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
            float windup=Pulse((f+.24f)/(at+.63f));
            float send=M.Smooth((f-at+.48f)/1.03f)*(1-M.Smooth((f-at-1.28f)/(u.clip.Count-at-1.28f)));
            skill.snap=true;
            if(!sky)Plant(ref q,9*windup+13*send,11*send,4*windup+6*send);
            else{q.left.x-=13*send;q.right.y+=12*windup;q.lt+=11*send;}
            q.lean=-9*windup+16*send;q.look=-.52f*q.lean-3*windup;
            q.shift.x=-4*windup+5*send;q.skew=-13*windup+17*send;
            q.wind+=9*send;q.flare+=6*windup+8*send;
            if(alt){
                Arm(ref q,115+23*send,108+22*send,11);
                Palm(18,-22-9*windup,12+33*send,-43+19*send,-47+36*send,Math.Max(send,windup));
            }else{
                Arm(ref q,110+25*windup-104*send,99-167*windup-111*send,12);
                Palm(19-16*send,-19,34-39*send,-33+39*send,-17+99*send,Math.Max(send,windup));
            }
            if(rod)Prop(-77*windup-4,1-M.Smooth((f-at+.08f)/.58f),0);
        }
        void Drink(ref Style q,Input u,bool sky,float t){
            float lift=M.Smooth(t/.34f)*(1-M.Smooth((t-.67f)/.33f)),sip=Pulse((t-.23f)/.56f);
            Arm(ref q,113-41*lift,106-170*lift,14);
            q.lean=-4*lift-5*sip;q.look=-11*sip;q.shut=sip;q.skew=4*lift;
            q.lift+=4*sip;q.flare+=6*sip;
            if(!sky)Plant(ref q,6*lift,4*lift,3*lift);
            Prop(-51-18*lift+33*sip,M.Smooth(t*8)*(1-M.Smooth((t-.84f)/.16f)),sip);
        }
        void Inject(ref Style q,Input u,bool sky,float t){
            string n=u.clip.name;bool hit=n.EndsWith(" Hit",StringComparison.Ordinal),end=n.EndsWith(" End",StringComparison.Ordinal);
            float ready=hit?1:end?1-M.Smooth(t):M.Smooth(1.6f*t);
            float press=hit?M.Smooth(t*3):end?ready:0;
            skill.snap=hit;skill.poison=n.StartsWith("Poison",StringComparison.Ordinal);
            if(!sky)Plant(ref q,9*ready,6*ready,8*press);
            q.lean=-7*ready+16*press;q.look=8*ready-3*press;q.shut=.85f*press;
            q.skew=-7*ready+12*press;q.flare+=8*press;q.lift+=5*press;
            Arm(ref q,115-29*ready+11*press,112-138*ready-22*press,10);
            Palm(22,-18,16,-12-9*press,130,ready);
            Prop(166-21*press,ready,press);
        }
        void Drill(ref Style q,Input u,bool sky,float t,float wave){
            bool loop=u.clip.name=="Screw Attack Loop",stop=u.clip.name=="Screw Attack End";
            float force=loop?1:stop?1-M.Smooth(t):M.Smooth(t);
            // Rotate the dress around its vertical axis, keeping the point
            // below the body instead of turning the rapier end over end.
            float turn=loop?wave:0;
            skill.stow=false;skill.snap=true;
            TurnWidth=1-.16f*Math.Abs(turn);
            q.lean=7*force;q.look=14*force;q.skew=24*turn;q.lift+=21*force;
            q.flare+=15*force;q.wind=8*turn;q.free=-14*force;
            Arm(ref q,114-34*force+5*turn,102-5*force,21+68*force+2*turn);
            if(sky){q.left=new V(-27,25+9*force+4*turn);q.right=new V(26,24+9*force-4*turn);}
            else Plant(ref q,17*force,13*force,10*force);
        }
        void Spark(ref Style q,Input u,bool sky,float t,float wave){
            bool strike=u.clip.name.EndsWith("Pt2",StringComparison.Ordinal);
            float load=strike?1-M.Smooth(t*3):Lead(u),cut=strike?Pulse(.07f+t*.93f):0;
            skill.stow=false;skill.snap=strike;
            if(!sky)Plant(ref q,12*load+16*cut,8*load+14*cut,6*load+10*cut);
            q.lean=-7*load+19*cut;q.look=4*load-9*cut;q.skew=12*cut-10*load;
            q.wind+=12*cut;q.lift+=8*cut;q.flare+=9*cut;
            Arm(ref q,114-66*load-94*cut,110-138*load-84*cut,18-62*load-8*cut);
            Palm(19,-12,22+13*load,-25+26*cut,-15+68*cut+3*wave,Math.Max(load,cut));
        }
        void Shoot(ref Style q,Input u,bool sky,float t,float wave){
            string n=u.clip.name;
            bool shot=n.Contains("Shoot"),turn=n.Contains("Turn"),land=n.EndsWith("Land",StringComparison.Ordinal);
            float aim=shot||turn||land?1:M.Smooth(t*1.4f);
            float recoil=shot?1-M.Smooth(u.frame)+.38f*Pulse(Cycle(u)):0;
            float pivot=turn?Pulse(t):0;
            skill.snap=turn||shot;TurnWidth=1-.19f*pivot;
            if(!sky)Plant(ref q,14*aim,10*aim,5*aim+4*recoil+(land?8*Pulse(t):0));
            else{q.left.x-=11*aim;q.right.y+=9*recoil;}
            q.lean=8*aim-13*recoil-5*pivot;q.look=-q.lean*.44f-2*aim;
            q.shift.x=3*aim-6*recoil;q.skew=7*aim-10*recoil-13*pivot;
            q.wind+=8*recoil;q.flare+=6*aim+5*recoil;
            Arm(ref q,115-72*aim+22*recoil+17*pivot,112-139*aim-8*recoil,8);
            Palm(21,-12,39-6*recoil-8*pivot,-14-4*recoil,-18,aim);
            Prop(28*(1-aim)-6*recoil-21*pivot,shot||turn||land?1:M.Smooth(t*4),recoil);
        }
        void Extract(ref Style q,Input u,bool sky,float t,float wave){
            string n=u.clip.name;bool stab=n=="Extractor Stab",drain=n=="Extractor Extracting";
            bool cancel=n.Contains("Cancel"),end=n=="Extractor Finish",antic=n=="Extractor StabAntic";
            float charge=cancel||end?1-M.Smooth(t):n.Contains("Charged")||stab||drain||antic?1:Lead(u);
            float drive=stab?M.Smooth((t+.06f)*4)*(1-M.Smooth((t-.62f)/.38f)):drain?1:end?charge:0;
            float draw=drain?wave:0;
            skill.snap=stab||antic;
            if(!sky)Plant(ref q,10*charge+8*drive,9*charge+7*drive,7*charge+3*drive);
            q.lean=4*charge+15*drive+2*draw;q.look=-.6f*q.lean;
            q.skew=13*drive-6*charge;q.shift.x=-3*charge+8*drive-2*draw;
            q.wind+=10*drive;q.flare+=6*charge+3*draw;
            Arm(ref q,114-35*charge-62*drive,108-124*charge+13*drive+4*draw,13);
            Palm(18,-13,28+9*drive,-24+5*drive,-15,charge);
            Prop(26-34*charge+8*drive,Math.Min(1,charge*2),drive);
        }
        void Snare(ref Style q,Input u,bool sky,float t,float wave){
            string n=u.clip.name;bool drop=n=="Snare Set Fall",land=n=="Snare Set Land",end=n=="Snare Set End";
            float reach=land?Lead(u):end?1-M.Smooth(t):0;
            float gather=drop||land?1:end?1-M.Smooth(t):M.Smooth(t);
            if(!sky)Plant(ref q,12*gather,12*gather,8*gather+24*reach);
            else{q.left.y+=11*gather;q.right.y+=7*gather;}
            q.lean=9*gather+16*reach;q.look=11*gather;q.bend=.86f*reach;
            q.lift+=drop?12:0;q.skew=6*reach;q.flare+=7*gather;
            Arm(ref q,118-53*gather-4*reach,107-65*gather+17*reach+wave*3,21);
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
            skill.snap=cast||yank;
            if(!sky)Plant(ref q,9*ready+5*tug,7*ready+5*release,4*ready+4*tension);
            q.lean=3*ready-9*lift+13*release-15*tug;q.look=-.5f*q.lean+4*ready;
            q.skew=8*release-10*lift-8*tug;q.wind+=8*tension;q.flare+=6*tension;
            Arm(ref q,114-56*ready-29*release+13*tug,109-128*ready-32*lift+13*release-16*tug,15);
            Palm(19,-12,30+8*release,-18-7*tug,-19,ready);
            Prop(29-45*ready-53*lift+22*release-28*tug,Math.Min(1,ready*2),longLine?1:tension);
        }
    }
}
