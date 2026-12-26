using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        // The hip and guard are allowed to anticipate. The point is sampled
        // separately, on the currently drawn effect or the native body cell.
        void FinalStroke(ref Style q,Input u,bool air){
            Clip c=u.clip;
            float w=edge.pressure;
            float front=23,rear=21;
            int r=c.route;
            if(c.Family==Crest.Architect&&c.DownCut){DrillStrike(ref q,u);return;}
            if(!air){
                // Long arcs are foreshortened on the floor side only. This
                // never applies to a downward attack or to the air version.
                edge.plain.y=EaseLimit(edge.plain.y,Floor-5,8);
                edge.point.y=EaseLimit(edge.point.y,Floor-5,8);
            }
            if(r==6){
                float coiled=1-w,away=c.crest==Crest.Witch?1.2f:1;
                q.shift=new V(-3-8*w,-3*coiled+2*w);
                q.left=new V(40,13+6*w);q.right=new V(43,35-5*w);
                q.lt=NearWallPitch;q.rt=FarWallPitch;
                q.lean=-6-13*w;q.skew=away*(13*w-6*coiled);
                q.grip=new V(-30,9);q.angle=166;
                q.wind=-6-15*w;q.free=-9-3*w;q.lift=5+6*coiled;
                sleevePitch=137+25*w;reachTwist=-6*w;elbowBias=-6;
                coverSteel=edge.plain.y<0;clothBeat=-.68f*w;clothLoad=.34f*coiled;
            }else if(c.Family==Crest.Architect)Bore(ref q,u,air,ref front,ref rear);
            else if(c.Family==Crest.Witch)Lash(ref q,u,air,ref front,ref rear);
            else AnchorStroke(ref q,u,air,ref front,ref rear);
            // Hold the same support under a jab, its hook and the ensuing pull.
            // The anchor, arm and cloth can still turn above the belt.
            if(c.crest==Crest.Seafarer&&(c.Hooked||c.Tension||c.Rip)&&!air){
                front=FarSole+13;rear=6.8f-NearSole;
            }
            float sample=M.Clamp(3+10*w+3*turnChest,0,39);
            float[] body=counter>.5f?data.combat:data.attack;
            q.lean=M.Clamp(q.lean+.085f*M.Clamp(Sample(body,sample,5,12),-16,16),-27,32);
            q.look=-.71f*q.lean+q.eye*9+.07f*M.Clamp(Sample(body,sample,8,12),-15,15);
            if(!air&&r!=6){
                float settle=c.Hooked||c.Tension||c.Rip?0:Ramp(u.frame/c.Count,.72f,1)*(1-w);
                q.left=new V(-M.Mix(rear,20,settle),0);
                q.right=new V(M.Mix(front,22,settle),0);
                q.lt=(r==7||r==8||r==15?16:8)*thrust;
                q.rt=-3*(1-settle);
                if(c.crest==Crest.Seafarer&&(c.Hooked||c.Tension||c.Rip)){
                    q.lt=q.rt=0;q.open=.27f;
                    q.left.y=q.right.y=-SoleInset;
                }
            }
        }
        void Bore(ref Style q,Input u,bool air,ref float front,ref float rear){
            Clip c=u.clip;
            float t=edge.tick,w=edge.pressure,phase=u.frame/c.Count;
            int r=c.route;
            bool powered=r==15,high=r==3,dash=r==7||r==15,charged=r==9;
            float side=r==2?-1:1;
            float prep=charged?Accent(t,-.5f,3.1f,5):dash?0:Accent(t,-.32f,r==1?.45f:1.15f,r==1?1.55f:2.69f);
            float brake=Ramp(phase,.47f,.88f)*(1-w);
            float drive=(powered?1.14f:1)*w;
            thrust=w;turnChest=high?.47f*w:side<0?.6f*prep:.46f*brake;
            q.shift=new V(1-6*prep+(high?3:dash?14:charged?13:9)*drive,(air?-3:3)+6*prep+(high?-8:dash?7:3)*drive);
            q.lean=4-8*prep+(high?-15:dash?21:charged?17:12)*drive-5*brake;
            q.skew=side*(11*drive-9*prep-5*brake);q.eye=high?-.92f*w:.19f*side;
            q.wind=6-7*prep+(dash?22:15)*drive-5*brake;
            q.lift=6+(high?9:5)*drive+3*brake;q.flare=7+8*drive+4*brake;q.free=-6-7*drive;
            sleevePitch=high?51-79*w:dash?32-16*w:47+16*prep-21*w+side*8*(brake-prep);
            elbowBias=high?5:side*(6-9*w);reachTwist=5-7*prep+11*drive;
            coverSteel=high||side<0||charged;front=24+(dash?24:17)*drive;rear=22+(dash?26:14)*drive;
            if(air){
                q.left=new V(-27-(dash?27:14)*drive,20+14*drive+7*prep);
                q.right=new V(14+15*drive,high?22+21*drive:30-9*drive+8*prep);
                q.lt=20+16*drive;q.rt=4-19*drive+10*prep;
                jump.twist=side*(.5f*drive-.32f*prep);
                airRelease=Ramp(phase,.67f,1)*(1-w);
            }
            clothBeat=side*(.69f*drive-.35f*prep-.23f*brake);
            clothLoad=(high?.64f:.35f)*drive+.24f*brake;
            if(c.PointCut){
                // The tool thrusts from two distinct heights. Open the elbow
                // on extension and bend it only after the point has passed.
                float spring=Accent(t,r==1?2.76f:3.76f,r==1?4.48f:5.48f,7.04f);
                sleevePitch+=side*(8*prep-6*drive)+7*spring;
                clothBeat-=.32f*spring;clothLoad+=.19f*spring;
                if(air){q.left.y+=12*drive;q.right.y-=6*drive;q.lt+=9*drive;}
            }else if(dash||charged){
                float press=powered?1.34f:1;
                q.lean+=6*press*w;q.shift.x+=4*press*w;
                q.free-=2*w;q.wind+=8*press*w;q.flare+=6*w;
                sleevePitch-=7*press*w;
                clothBeat+=.23f*press*w;clothLoad+=.33f*press*w;
            }
        }
        void Lash(ref Style q,Input u,bool air,ref float front,ref float rear){
            Clip c=u.clip;
            float t=edge.tick,w=edge.pressure,v=u.frame/c.Count;
            int r=c.route;
            bool high=r==3,revenge=r==16,dash=r==7||r==8,charge=r==9;
            float dir=r==2||r==7?-1:1;
            if(c.DownCut){
                bool recover=c.name=="DownSpike Recovery";
                float cast=recover?0:Accent(t,-.18f,1.89f,4.6f);
                float pass=recover?1-Ramp(v,0,.76f):Accent(t,1.59f,3.53f,6.87f);
                float draw=recover?0:1-Ramp(t,.1f,1.49f);
                q.shift=new V(3-5*draw+8*cast,-6+7*cast-4*pass);
                q.lean=6-9*draw+17*cast-5*pass;q.skew=-18*draw+14*pass;
                q.eye=.8f*cast+.33f*draw;q.lift=10+6*cast+5*pass;
                q.free=-7-4*cast;q.flare=10+10*pass+5*draw;q.wind=6-7*draw+15*cast;
                q.left=new V(-25-17*cast-10*draw,23+18*cast+10*pass);
                q.right=new V(14+9*pass,20+12*draw+6*cast);
                q.lt=23+16*cast;q.rt=3+13*draw-14*pass;
                sleevePitch=54+69*draw+31*cast;elbowBias=-6+11*pass;
                reachTwist=3-8*draw+14*pass;turnChest=draw*.68f;
                coverSteel=draw>.41f;clothBeat=.85f*cast-.43f*draw-.36f*pass;
                clothLoad=.61f*cast+.42f*pass;jump.twist=.68f*(pass-draw);
                airRelease=recover?Ramp(v,.18f,.94f):0;return;
            }
            // Load on the opposite hip, snap through the contact cell,
            // and let the sleeve finish a fraction after the blade.
            float sweep=M.Clamp(edge.plain.x/235,-1,1);
            float above=M.Clamp(-edge.plain.y/175,-1,1);
            float prep=charge||revenge?M.Sat(-sweep):dash?1-Ramp(t,0,1.39f):Accent(t,-.4f,2.12f,4.1f);
            float flight=charge||revenge?w:dash?Accent(t,-.15f,1.38f,3.9f):Accent(t,2.43f,4.16f,6.14f);
            float tail=charge||revenge?above:dash?Ramp(t,1.23f,2.8f):Accent(t,4.28f,5.68f,7.92f);
            thrust=M.Sat(.62f*w+.38f*flight);turnChest=M.Sat(.69f*prep+.43f*Math.Abs(tail));
            q.shift=new V(1-8*prep+(dash?14:9)*flight+3*sweep,(air?-4:4)+5*prep+(high?-9:5)*flight-5*tail);
            q.lean=3-12*prep+(high?-12:dash?18:13)*flight-6*tail+3*sweep;
            q.skew=dir*(-17*prep+9*flight+14*tail);q.eye=high?-.93f*flight:-.51f*above;
            q.free=-7-5*flight-3*Math.Abs(tail);
            q.wind=4-10*prep+(dash?24:18)*flight+4*tail;
            q.lift=6+5*flight+6*Math.Abs(tail);q.flare=10+6*prep+8*flight+7*Math.Abs(tail);
            // Crossing behind the torso is a shoulder turn, not a flipped
            // hand. The elbow remains on the same link through both sweeps.
            sleevePitch=50+79*M.Sat(-sweep)-44*above-22*M.Sat(sweep);
            if(high)sleevePitch-=31*flight;
            elbowBias=dir*(7-12*flight-5*tail);reachTwist=5+13*sweep+5*dir*tail;
            coverSteel=above>.08f||sweep<-.16f;
            front=23+(dash?25:16)*flight+7*M.Sat(tail);rear=22+15*flight+10*prep;
            if(air){
                q.left=new V(-25-15*flight-10*prep,24+11*flight+7*tail);
                q.right=new V(17+10*flight-5*prep,24+10*prep+(high?14:-7)*flight-6*tail);
                q.lt=27+12*flight-8*tail;q.rt=2-16*flight+9*prep;
                jump.twist=dir*(.7f*tail-.57f*prep+.25f*flight);
                airRelease=charge&&c.name.EndsWith("_Loop",StringComparison.Ordinal)?0:Ramp(v,.72f,1)*(1-w);
            }
            clothBeat=dir*(.82f*flight-.51f*prep-.64f*tail);
            clothLoad=.32f*prep+.5f*flight+.47f*Math.Abs(tail);
        }
        void AnchorStroke(ref Style q,Input u,bool air,ref float front,ref float rear){
            Clip c=u.clip;
            int r=c.route;
            float t=edge.tick,w=edge.pressure,v=u.frame/c.Count;
            bool high=r==3||r==20,low=r==4||r==21,dash=r==7||r==22;
            bool catchLine=c.Hooked||c.Tension,rip=c.Rip,art=r==9;
            float sign=r==2||r==18?-1:1;
            float brace=catchLine?(c.Tension?1:.28f+.72f*Ramp(v,0,.62f)):
                rip?1-Ramp(t,.33f,2.63f):0;
            float pull=rip?Accent(t,.33f,2.57f,5.5f):0;
            float coast=rip?Accent(t,2.47f,4.21f,6.8f):0;
            float gather=catchLine||rip||dash||low?0:Accent(t,-.31f,art?1.43f:1.8f,art?4:3.59f);
            float thrusting=rip?0:catchLine?(c.Tension?0:1-Ramp(v,0,.53f)):w;
            float heel=dash?thrusting:0;
            thrust=w;turnChest=M.Sat(.54f*gather+.81f*pull+.32f*coast);
            q.shift=new V(1-6*gather+9*thrusting+6*heel-5*brace-11*pull+3*coast,
                (air?-4:4)+5*gather+(high?-8:low?8:4)*thrusting+5*brace-5*pull+3*coast);
            q.lean=4-9*gather+(high?-13:low?17:12)*thrusting+9*heel-
                   (low?-6:high?13:9)*brace-(high?-11:low?11:14)*pull+5*coast;
            q.skew=sign*(-12*gather+9*thrusting+6*brace-17*pull+7*coast);
            q.eye=(high?-.96f:low?.95f:dash?.41f:.14f)*(1-.69f*coast);
            q.wind=4+15*thrusting+9*heel-4*brace-16*pull+7*coast;
            q.flare=9+8*thrusting+4*brace+11*pull+8*coast;
            q.lift=5+8*thrusting+3*brace+10*pull;q.free=-7-6*thrusting-4*brace-5*pull;
            float raised=M.Clamp(-edge.plain.y/205,-1,1),fold=M.Sat(-edge.plain.x/94);
            sleevePitch=44+11*gather-58*raised-16*M.Sat(edge.plain.x/211)+62*fold+12*pull;
            elbowBias=sign*(5-8*thrusting-11*pull);
            reachTwist=4+12*thrusting-9*gather+4*brace-13*pull;
            coverSteel=high||fold>.16f||edge.plain.y<0;
            front=24+15*thrusting+9*heel+11*brace+5*pull;
            rear=23+13*thrusting+13*heel+11*brace+15*pull;
            if(air){
                q.left=new V(-25-15*thrusting-10*heel-13*brace+6*pull,23+12*thrusting+9*brace+13*coast);
                q.right=new V(15+13*thrusting+7*brace-8*pull,23+(high?15:-7)*thrusting+17*pull+8*gather);
                if(low){q.left.x-=9;q.right.x-=6;q.left.y+=6;q.right.y+=4;}
                q.lt=22+15*thrusting+9*brace-6*pull;q.rt=4-14*thrusting-8*brace+15*pull;
                jump.twist=sign*(.46f*thrusting+.45f*brace-.87f*pull+.24f*coast);
                airRelease=rip?Ramp(v,.6f,1):art?Ramp(v,.7f,1):0;
            }
            clothBeat=sign*(.77f*thrusting-.35f*gather-.16f*brace-.92f*pull+.52f*coast);
            clothLoad=.58f*thrusting+.26f*brace+.71f*pull+.46f*coast;
            if(catchLine||rip){
                // Elbow absorbs the hook, hips stay planted. The skirt and
                // hair follow the release a little later than the wrist.
                float snap=rip?Accent(t,.22f,1.71f,3.93f):0;
                q.shift.x+=3*brace-3*snap;q.skew+=sign*(7*brace-10*snap);
                q.lean+=high?4*snap:low?-4*snap:-5*snap;
                sleevePitch+=6*brace+13*snap;
                q.lift+=4*brace+8*snap;q.flare+=6*snap+3*coast;
                clothBeat+=sign*(.16f*brace-.45f*snap+.25f*coast);
                clothLoad+=.28f*snap;
                if(air){
                    q.left.y+=11*brace-5*snap;q.right.y+=14*snap;
                    q.lt+=10*brace;q.rt-=11*snap;
                }
            }else if(c.PointCut){
                sleevePitch+=sign*(9*gather-7*w);
                if(air){q.left.y+=10*w;q.right.y-=7*w;q.rt-=12*w;}
            }else if(low||dash){
                q.lean+=(low?9:6)*w;q.lift+=8*w;q.wind+=7*w;
                if(air){q.left.y+=14*w;q.right.x+=9*w;q.rt-=13*w;}
            }
        }
    }
}
