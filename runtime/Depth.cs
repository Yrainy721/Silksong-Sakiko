using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        void DeepFight(ref Style q,Input u,float wave){
            string n=u.clip.name;
            if(n=="Hornet Catch"){ThreadGrip(ref q,u);return;}
            if(n=="Hornet Entry Fall"){
                // The four-frame cocoon fall loops until the room takes control.
                skill.snap=true;q.lean=-6+3*wave;q.look=12;q.shut=.75f;
                q.lift=21;q.wind=4*wave;q.flare=18;
                q.left=new V(-17,14+4*wave);q.right=new V(15,22-3*wave);
                Arm(ref q,122+4*wave,139,12);
                Palm(21,-21,39,-33+4*wave,-18,1);
                return;
            }
            CarryLace(ref q,u,wave);
        }
        // The loop starts at 15, after the three held contact cells.
        // Torso, eyes and the lifting hands have separate paths. The shoulder
        // stays on the same side through the glance and through a cancelled jump.
        void CarryLace(ref Style q,Input u,float wave){
            string n=u.clip.name;
            bool scoop=n=="Hornet Lift Lace",back=n=="Hornet Look Back",forward=n=="Hornet Look Return";
            bool charge=n=="Hornet Superjump Charge",cancel=n=="Hornet Superjump Cancel";
            bool toss=n=="Hornet Superjump Throw",jump=n=="Hornet Superjump";
            float f=u.frame;
            float touch=scoop?M.Smooth(f/5.9f):1;
            float rise=scoop?M.Smooth((f-9.4f)/5.6f):1;
            float dip=touch*(1-rise),take=scoop?M.Smooth((f-6)/3):1;
            float load=charge?M.Smooth((f+.8f)/3.7f):cancel?.67f*(1-M.Smooth((f+.2f)/2)):0;
            float release=toss?1-M.Smooth(f/3.5f):0;
            float crouch=toss?1-release:jump?1-M.Smooth((f-1.4f)/1.6f):0;
            float flight=jump?1-crouch:0;
            float breathe=wave*(scoop?rise:1);
            skill.snap=true;
            float bend=dip+.83f*load+.91f*crouch;
            Plant(ref q,5*touch+10*bend,4*touch+7*bend,4*rise+43*bend+1.2f*breathe);
            skill.offset=new V(-15*touch+6*load+5*release+4*flight,22*flight);
            q.lean=5*rise+34*dip+22*load-12*release+26*crouch-11*flight;
            q.look=4*dip-7*rise-15*release-9*flight+.9f*breathe;
            q.skew=-9*dip-6*load+9*release+1.3f*breathe;
            q.wind=5*touch+6*dip+11*load+16*release+3*breathe;
            q.lift=3*dip+7*release-15*flight;q.flare=8*bend+11*release+5*flight;
            float turn=back?M.Smooth(f/2):forward?1-M.Smooth(f/2):0;
            if(turn>0){
                HeadTurn=turn;q.look+=14*turn;q.glance=-turn;
                q.wind+=4*Pulse(turn);
            }
            q.shut=.57f*dip+.31f*load;q.eye=-.55f*load;
            if(jump){
                q.left=V.Mix(q.left,new V(-16,10+2*wave),flight);
                q.right=V.Mix(q.right,new V(11,14-2*wave),flight);
                q.lt=34*flight;q.rt=19*flight;
            }
            float above=M.Mix(116,59,touch)+13*rise-27*load-132*release-20*crouch-32*flight;
            float below=M.Mix(109,38,touch)-15*take-19*rise+21*load-94*release-3*crouch-23*flight;
            Arm(ref q,above,below,0);
            Palm(21+5*load,-9+17*dip-16*release,34+4*dip,7+17*dip-18*load-42*release-23*flight,
                11-34*load-62*release,touch);
        }
        void Finale(ref Style q,Input u,float t,float wave){
            // The character in this library is offset from a boss pivot.
            // The foreground actor, hit effects and music keep their own layers.
            string n=u.clip.name;
            bool music=n.Contains("Needolin"),land=n.Contains("Land");
            if(music){
                float startle=n.Contains("Startle")?Lead(u):0;
                StandingMelody(ref q,u);
                q.song=1;q.gesture=wave*(1-startle);q.tone=.35f-startle;
                q.shut=.92f*(1-startle);q.look-=13*startle;q.lean-=8*startle;
                PlayLyre(ref q);skill.offset=new V(116,20-Floor);return;
            }
            if(land){
                float weight=n.Contains("Clean")?1-Lead(u):0;
                AtKnee(ref q,.9f*weight,26,-8);
                q.wind=14*weight+3*wave;q.lift=6*weight;
                skill.offset=new V(118+61*weight,32+145*weight-Floor);
                Palm(19,-9,28,9,32,weight);return;
            }
            float flinch=n=="Death Hornet"?1-M.Smooth(u.frame/2):0;
            skill.offset=new V(24+44*flinch,-278+80*flinch);
            skill.roll=-21-17*flinch+3*wave;q.shut=1;
            q.lean=10+5*wave;q.look=9+4*wave;q.skew=5*wave;
            q.lift=-11;q.wind=12;q.flare=7+2*wave;
            Arm(ref q,126+5*wave,99,12);
            Palm(17,-9,26,4,55,1);
        }
        void ThreadGrip(ref Style q,Input u){
            bool free=u.clip.width>0;
            float recoil=free?0:1-Lead(u),pull=free?.82f:1-recoil;
            float beat=free?M.Wave(u.frame/6):M.Wave(Cycle(u));
            q.shut=.72f*pull+.2f*beat;q.lean=-14*recoil+12*pull;
            q.look=-9*recoil+8*pull;q.wind=-13*recoil+4*beat;
            q.lift=6+7*recoil;q.flare=13+3*beat;
            q.left=new V(-28+8*beat,14+17*pull);q.right=new V(17,23+6*beat);
            q.lt=28;q.rt=9;skill.roll=-21-38*pull+3*beat;
            Arm(ref q,122,54-41*pull,18);
            Palm(18,-14,9+8*recoil,-25+2*beat,-39,1);
        }
        // Values are registrations in the supplied project's character plane.
        // Index by the actual displayed sprite: the long cut repeats and skips
        // cells, while the short entry starts directly on the descent.
        static readonly int[] diveX={-8,-26,-38,-39,-29,-25,-19,-6,4,7,6,11,11,11,11,8,5,1,3,2,3,1,2,0,2,9,-1,-3,-1,-3,-1,0,1,0,-3,-1,0,0,3,0,2,2};
        static readonly int[] diveY={24,37,49,49,11,3,5,-2,-7,-8,-16,-22,-22,-23,-24,-14,-1,19,17,20,17,21,24,21,11,-1,0,6,3,7,5,5,5,5,10,6,5,3,20,25,26,26};
        void DeepDive(ref Style q,Input u){
            bool kick=u.clip.name=="hornet_last_dive_kick";
            int i=Math.Min(u.clip.Count-1,(int)u.frame)+(kick?38:0);
            float entry=kick?0:1-M.Smooth((i-3)/5f);
            float dive=kick?1:M.Smooth((i-13)/4f)*(1-M.Smooth((i-22)/4f));
            float kickBack=kick?Pulse((u.frame+.35f)/4):0;
            float floatBack=kick?0:M.Smooth((i-23)/5f);
            float sway=M.Wave(clock*.75f);
            skill.offset=new V(diveX[i],diveY[i]);
            skill.snap=true;
            skill.roll=-66*entry+175*dive+8*kickBack-5*floatBack;
            q.shut=.88f*entry+.75f*dive;q.lean=9*entry+7*dive-5*floatBack;
            q.look=4*entry-13*dive+9*floatBack;
            q.wind=5*sway+13*entry;q.lift=14*floatBack-10*dive;
            q.flare=13*entry+5*dive+17*floatBack;
            q.skew=6*entry+9*kickBack+3*sway;
            q.left=new V(-20-8*kickBack,18-11*dive+10*kickBack+5*sway);
            q.right=new V(12+8*kickBack,21-11*dive+5*sway);
            q.lt=29+8*kickBack;q.rt=17+8*dive;
            Arm(ref q,119-64*dive+11*floatBack,84-144*dive+26*floatBack,18);
            Palm(18,-11-20*dive,29,-7-46*dive,-4-58*dive,1);
        }
    }
}
