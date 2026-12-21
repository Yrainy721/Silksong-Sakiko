using System;
namespace Sakiko.Live {
    internal sealed partial class Motion {
        void BreakFree(ref Style q,Input u,float t,float wave){
            string n=u.clip.name;
            bool fall=n=="Caged Fall",shake=n=="Caged Shake";
            float sway=shake?wave:.2f*wave;
            float side=n=="Caged Lean R"?M.Smooth(t):n=="Caged Lean L"?-M.Smooth(t):0;
            float drop=fall?Lead(u):0;
            q.lean=10+9*sway+11*side-12*drop;q.look=-4-7*side-4*sway;
            q.skew=7*sway+6*side;q.shift=new V(4*side,5+4*drop);
            q.shut=.78f*drop;q.wind=6*sway-3*side;q.flare=4+7*drop;
            q.lift=12*drop;q.left=new V(-14,25+7*drop);q.right=new V(14,23+5*drop);
            q.lt=25;q.rt=7;
            Arm(ref q,86+7*sway,1-38*side+25*drop,12);
            Palm(19,-12,17,-24+2*sway,-34,1);
            skill.roll=61*drop;
        }
        void BareStrike(ref Style q,Input u,bool sky,float t){
            // Temporary cloakless moves have their own timings. Do not
            // ask for a Wanderer strike object or change the equipped crest.
            string n=u.clip.name;
            bool up=n=="UpSlash",alt=n=="SlashAlt",wall=n=="Wall Slash",dash=n=="Dash Attack";
            bool down=n=="DownSpike",prep=n=="DownSpike Antic";
            float cut=dash||down?1:prep?Lead(u):M.Smooth((t+.06f)/.34f)*(1-M.Smooth((t-.6f)/.4f));
            float angle=up?-91+39*(1-cut):alt?23-51*t:dash?-2:down?61:prep?27:-31+55*t;
            skill.stow=false;skill.snap=true;
            if(wall){
                WallContact(ref q,u,0);
                Arm(ref q,138+20*cut,132+42*cut,123+56*cut);
                q.wind-=9*cut;q.skew-=13*cut;return;
            }
            if(!sky)Plant(ref q,16*cut,14*cut,7*cut);
            else{q.left.x-=10*cut;q.right.y+=6*cut;q.lt+=16*cut;}
            q.lean+=(up?-10:dash?23:14)*cut;
            q.look+=(up?-12:down?13:-6)*cut;
            q.skew+=(alt?-14:14)*cut;q.wind+=11*cut;q.flare+=9*cut;
            q.free=-15*cut;
            Arm(ref q,M.Mix(116,angle+21,cut),M.Mix(111,angle+3,cut),M.Mix(18,angle,cut));
        }
        void ClaimCrest(ref Style q,Input u,float t,float wave){
            string n=u.clip.name;
            bool antic=n=="Stab Antic",thrust=n=="Stab",land=n=="Stab Land";
            bool hop=n=="Leap Up",back=n=="Crest Return LeapDown";
            bool leave=n=="Crest Return End"||n=="Thwip To Idle";
            float pull=antic?Lead(u):n=="Crest Return LeapAntic"?M.Smooth(t):0;
            float fall=thrust?1:land?1-Lead(u):0;
            float low=land?.88f-.16f*Lead(u):n=="Crest Return Land"?.71f*(1-M.Smooth(t)):0;
            float grace=leave?1-M.Smooth(t):n=="Crest Return Idle"?1:0;
            skill.stow=grace>.18f||n=="Crest Return LeapAntic";skill.snap=thrust||land;
            if(!grounded){
                q.lean=(back?9:-6)+23*fall;
                q.left=new V(-23,21+10*fall+6*wave);q.right=new V(19,16+15*fall);
                q.lt=21+14*fall;q.rt=9*fall;
            }else{
                AtKnee(ref q,low,25,-4);
                q.shift.y+=13*pull+1.8f*wave*grace;q.lean+=14*pull-5*grace;
            }
            q.look+=(hop?-14:0)+10*fall-6*grace;q.shut=.78f*grace;
            q.skew=6*pull+11*fall;q.wind+=8*fall+4*wave;
            q.lift+=18*fall-(hop?9:0);q.flare+=11*fall+7*grace;
            float k=land?1:fall;
            Arm(ref q,114-38*k-39*pull-31*grace,108-19*k-115*pull-129*grace,18+68*k-46*pull);
            Palm(22,-17,20+19*k,-22+29*k,-43+82*k,Math.Max(grace,k));
        }
        void LastParry(ref Style q,Input u,float t){
            string n=u.clip.name;
            float air=grounded?0:1;
            float drive=n=="DC Hornet Dash"?1:0;
            float crouch=n=="DC Hornet End"?1-M.Smooth(t):n=="DC Hornet Land"?.82f:n=="DC Hornet Prepare"?1:0;
            skill.stow=false;skill.snap=true;
            if(grounded)AtKnee(ref q,crouch,23,-7);
            q.lean+=23*drive-16*air;q.look+=7*air-12*drive;
            q.shift.x+=6*drive;q.skew=14*drive-7*air;
            q.lift+=11*air;q.wind+=17*drive-11*air;q.flare+=8*(drive+air);
            Arm(ref q,98-89*drive-16*crouch,57-58*drive-44*crouch,13-14*drive-37*crouch);
        }
        void Snagged(ref Style q,Input u,float t,float wave){
            string n=u.clip.name,lib=u.clip.stage;
            bool web=lib=="Hornet Strung Up Anim",bound=lib=="Hornet Tied Up Anim";
            bool jaws=lib=="Mite Trap Anim",coral=lib=="Coral Tendril Anim";
            bool cut=n=="Web Cut"||n=="Web Cut Antic",shake=n.Contains("Struggle")||n=="Wiggle";
            float power=cut?n=="Web Cut"?1-M.Smooth(t):M.Smooth(t):0;
            float rest=n.Contains("Sleep")?1:n.Contains("Wake")?1-M.Smooth(t):0;
            float turn=n.StartsWith("Turn",StringComparison.Ordinal)?Pulse(t):0;
            float pull=n=="Hornet Grab"||n=="Snap Hero"?Lead(u):0;
            float writhe=shake||jaws?wave:.18f*wave;
            skill.stow=!cut;skill.snap=cut||jaws;
            q.lean=(web||bound?6:-7)+10*rest+9*writhe+12*power;
            q.look=-7+16*rest-5*writhe-4*pull;q.shut=Math.Max(rest,jaws?.78f:.41f*pull);
            q.skew=9*writhe+10*power;q.wind=7*writhe+12*power;
            q.shift=new V(3*writhe,3*wave);q.lift=7*pull+4*writhe;q.flare=5+7*power+7*pull;
            q.left=new V(-19-8*writhe,10+15*pull+7*writhe);q.right=new V(15,14+14*pull-7*writhe);
            q.lt=26;q.rt=11;TurnWidth=1-.18f*turn;
            if(cut){
                Arm(ref q,84-64*power,16-18*power,-21+29*power);
                Palm(17,-11,32,4,28,.85f);return;
            }
            if(bound||web){
                Arm(ref q,bound?118:147,bound?23:139,13);
                Palm(16,-8,bound?8:22,bound?-8:5,51,bound?.88f:.55f);
                if(n.Contains("Left"))BackGlance(ref q,.57f,1);
            }else{
                Arm(ref q,113+27*pull+13*writhe,73+51*pull-18*writhe,12);
                Palm(20,-21,31,-36+11*writhe,-54,1);
                skill.roll=(coral?32:jaws?-21:-38)*pull+8*writhe;
            }
        }
        void GuardEscape(ref Style q,Input u,float t){
            bool fling=u.clip.name=="Hornet Fling",hit=u.clip.name=="Hornet Attack";
            float cut=hit?Pulse((t-.11f)/.56f):0;
            float recoil=fling?1-M.Smooth(t):hit?M.Smooth((t-.65f)/.35f):0;
            skill.stow=!hit;skill.snap=hit;
            q.lean=12+14*cut-19*recoil;q.look=-9*cut+7*recoil;
            q.lift=10*recoil;q.wind=12+13*cut;q.flare=9+9*recoil;
            q.left.x-=17*cut;q.right.y+=15*recoil;
            skill.roll=-58*recoil;
            Arm(ref q,112-93*cut,109-116*cut,17-20*cut);
        }
    }
}
