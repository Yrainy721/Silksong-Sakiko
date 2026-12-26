using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        void Flourish(ref Style q,Input u,bool sky,float t,float wave){
            string n=u.clip.name;
            bool reverse=n.Contains("Back"),collapse=n.Contains("Collapse"),rings=n=="Taunt Rings";
            if(reverse){
                bool finish=n=="Taunt Back End",look=n=="Taunt Back Up";
                float face=look?1:finish?1-Lead(u):Lead(u);
                float pivot=Pulse(face);
                depthTurn=pivot*(finish?-1:1);depthStep=Cycle(u);depthWalk=0;
                doorLag.Follow(depthTurn,4,Math.Min(.09f,u.dt),!started);
                BackVisible=face>=.5f;TurnWidth=1-.23f*pivot;
                skill.stow=true;
                q.lean=4*pivot;q.look=look?-12:0;q.skew=12*depthTurn;
                q.flare+=8*pivot;q.wind+=7*depthTurn;
                q.left.y=6*pivot;q.left.x-=4*pivot;q.right.x+=5*pivot;
                Arm(ref q,115-32*pivot,103-68*pivot,12);
                return;
            }
            if(collapse){
                bool strike=n=="Taunt CollapseHit";
                float fall=n=="Taunt Collapse1"?Lead(u):1;
                float jerk=strike?Pulse(.14f+.86f*t):0;
                skill.stow=true;skill.snap=strike;
                if(!sky)Plant(ref q,15*fall,9*fall,28*fall+4*jerk);
                q.bend=.73f*fall;q.lean=19*fall-12*jerk;q.look=12*fall-7*jerk;
                q.shut=fall;q.wind=7*jerk;q.flare=6*fall+4*jerk;q.skew=3*wave;
                Arm(ref q,104-31*fall,91-60*fall-23*jerk,15);
                Palm(19,-8,35,4,37,fall);
                return;
            }
            bool end=n=="Taunt End to Idle",wait=n=="Taunt Idle",bow=n=="Dress Flourish";
            // The long salute holds a small guard at the chest. The ring
            // variant lifts the bare hand towards the active sound wave.
            float gather=wait?1:end?1-Lead(u):bow?Pulse(t):M.Smooth(t/.39f);
            float accent=wait||end?0:Pulse((t-.27f)/.59f);
            float flare=bow?gather:accent;
            if(!sky)Plant(ref q,6*gather,8*gather,3*flare);
            q.lean=(bow?15:-4)*gather-4*accent;q.look=bow?6*flare:-3*gather;
            q.skew=7*gather+12*flare;q.flare+=13*flare;q.wind+=7*flare;q.lift+=5*accent;
            q.shut=bow?gather:.49f*accent;q.eye=-.6f*gather;
            if(bow){skill.stow=true;Arm(ref q,115+19*gather,114+28*gather,18);}
            else{
                // Raise from the elbow, keeping the hand clear of the chin.
                // Never use the relaxed skirt-side glove on the lifted sword.
                q.raisedGrip=gather;
                Arm(ref q,118-51*gather-7*accent,116-135*gather-10*accent,23-72*gather-10*accent);
            }
            if(rings)Palm(22,-23,37,-32-11*accent,-25-19*accent,gather);
            else q.free=-9*flare+1.6f*wave;
        }
        void Weakened(ref Style q,Input u,bool sky,float t,float wave){
            string n=u.clip.name;
            bool escape=n=="Grab Escape",slap=n=="Idle Slap",attack=n=="Weak TryAttack",jump=n=="Weak TryJumpAntic";
            bool walk=n=="Weak Walk"||n=="Weak Walk Faster"||n=="Run To Walk Weak"||n=="Idle To Run Weak";
            bool recover=n.Contains("To Idle")||n=="Weakened Stun End";
            float bow=recover?1-Lead(u):1;
            float strain=escape?Pulse(t):attack?Pulse(u.frame/3):slap?Pulse((t-.22f)/.47f):jump?M.Smooth(t):0;
            float limp=walk?(n=="Weak Walk Faster"?1.28f:1)*wave:0;
            if(slap)bow=0;
            skill.stow=!attack;skill.snap=escape||slap;
            if(!sky){
                q.left=new V(NearSole-5*bow+11*limp,Math.Max(0,limp)*5);
                q.right=new V(FarSole+5*bow-11*limp,Math.Max(0,-limp)*6);
                q.shift.y=10*bow+3*Math.Abs(limp)+(jump?11:4)*strain;
            }
            q.lean=14*bow+4*limp+(escape?-18:9)*strain;q.look=9*bow-3*limp-6*strain;
            if(n=="Weak Idle Look Up")q.look-=20*Lead(u);
            q.skew=-6*bow+10*strain;q.shut=.52f*bow+.37f*strain+.12f*M.Cos(clock);
            q.flare+=4*strain;q.free=-6*bow;q.wind+=6*strain+2*limp;
            Arm(ref q,118-21*bow-59*strain,117-30*bow-85*strain,22-21*strain);
            if(escape||slap)Palm(20,-21,34,-35-9*strain,-34,strain);
        }
        void Overload(ref Style q,Input u,bool sky,float wave){
            bool overload=u.clip.name=="Blue Health Over Burst";
            // Both events reuse death drawings but the player is alive.
            // The short repeating cells are a sustained recoil, not a fade.
            float f=u.frame,open=Lead(u),tense=1-open;
            float beat=overload?M.Wave(f/3)*tense:0;
            skill.stow=true;
            q.lean=13*tense-9*open+3*beat;q.look=7*tense-10*open;
            q.shut=.84f*tense;q.skew=6*beat+2*wave;q.shift.x=1.7f*beat;
            if(!sky)Plant(ref q,10,9,11*tense+3*open);
            else{q.left.y+=10*tense;q.right.y+=13*tense;}
            q.lift+=9*open+4*beat;q.wind+=6*open;q.flare+=11*open+4*beat+2*wave;
            Arm(ref q,77+54*open,13+127*open+4*beat,12);
            Palm(18,-20,15+25*open,-31+9*open+4*beat,-29+33*open,1);
        }
        void HeartGrab(ref Style q,Input u,float t,float wave){
            string n=u.clip.name;
            bool dash=n=="Dash",reach=n=="Heart Grab"||n=="Attach",tug=n=="Yank",pull=n=="Pull";
            float load=Lead(u),grip=dash?1:reach?load:tug?1-.64f*load:pull?.32f:0;
            float effort=pull?.78f+.14f*wave:tug?load:0;
            float land=n=="Land"?1-.25f*load:n=="End"?.75f*(1-M.Smooth(t)):0;
            skill.stow=true;skill.snap=dash||tug||land>0;
            q.lean=20*grip-18*effort+21*land;q.look=-.48f*q.lean+12*land;
            q.skew=14*grip-13*effort;q.wind=17*grip+6*effort;
            q.shut=land*.78f;q.flare+=7*effort+10*land;q.lift+=9*grip-4*land;
            if(grounded){Plant(ref q,23*land,16*land,28*land);q.bend=.75f*land;}
            else{q.left=new V(-40,24+13*effort);q.right=new V(14-23*grip,19+16*effort);}
            Arm(ref q,113-106*grip-27*effort-57*land,105-116*grip-98*effort-54*land,10);
            Palm(20,-16,39-19*effort,-25+28*land,-21+67*land,Math.Max(grip+effort,land));
        }
        void Challenge(ref Style q,Input u,float t,float wave){
            string n=u.clip.name;
            bool talk=n.Contains("Talk"),turn=n.StartsWith("Turn",StringComparison.Ordinal);
            bool finish=n.Contains("ToIdle")||n=="Thwip To Idle";
            bool speech=talk&&!n.Contains("Idle")&&!n.EndsWith("End",StringComparison.Ordinal);
            float holdPose=finish?1-Lead(u):n=="Challenge Talk End"?1-M.Smooth(t):Lead(u);
            float pivot=turn?Pulse(Lead(u)):0;
            float kneel=n=="Kneel To Challenge Idle"?1-Lead(u):0;
            float strength=n.Contains("Strong")?holdPose:0;
            if(speech)Mouth=holdPose*(.22f+.72f*Pulse(Cycle(u)*2%1));
            TurnWidth=1-.2f*pivot;
            Plant(ref q,8*holdPose+8*strength,8*holdPose,20*kneel+4*strength);
            q.shift.x=2*holdPose;q.lean=9*strength+16*kneel+3*pivot;
            q.look=-5*holdPose+1.7f*wave;q.skew=11*pivot-6*strength;
            q.flare=6*pivot+3*holdPose;q.wind=6*strength;q.free=-5*strength;
            q.raisedGrip=strength;
            Arm(ref q,118-41*holdPose-24*strength,116-112*holdPose+16*strength,21-37*holdPose+6*strength);
            if(talk)Palm(19,-12,32,-23-4*wave,-21+6*wave,holdPose);
        }
    }
}
