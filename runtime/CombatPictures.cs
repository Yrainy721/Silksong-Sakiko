using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        // Character cells on independent Unity renderers. A colour-only event
        // or an empty cel is not a pose and cannot start an attack.
        void CrossCut(ref Style q,Input u){
            float exit=M.Sat(u.frame);
            skill.stow=false;skill.snap=true;
            // Both passes use a forward grip. The emitter itself supplies
            // the crossing angle, facing, translation and hit pause.
            q.carry=0;q.angle=-5+14*exit;q.grip=new V(39-7*exit,-3+10*exit);
            q.lean=38-15*exit;q.look=-20+9*exit;q.skew=14-24*exit;
            q.eye=-.83f;q.wind=32-9*exit;q.flare=14+4*exit;q.lift=10-4*exit;
            q.left=new V(-49+17*exit,25+6*exit);q.right=new V(9+9*exit,34-15*exit);
            q.lt=35-14*exit;q.rt=6+18*exit;
            Palm(8,-6,-9+9*exit,4+13*exit,130-31*exit,1);
        }
        // Tangent of a suspended body. Bend the knees in opposite phases
        // while the contact point stays registered to the native head.
        void Suspended(ref Style q,float angle,float hit,float cycle,float slack){
            float w=M.Wave(cycle),trail=M.Wave(cycle-.17f);
            skill.snap=true;skill.roll=angle+1.2f*w;
            q.lean=10+9*hit-5*slack+1.3f*w;q.look=8-12*hit+5*slack;
            q.shut=.64f+.36f*Math.Max(hit,slack);q.eye=-.6f;
            q.skew=-5+9*hit+2*trail;
            q.wind=9+15*hit+3*trail;q.lift=6+8*hit-9*slack+3*w;
            q.flare=6+10*hit+3*trail;
            q.left=new V(-25+7*slack-12*hit,13+15*hit+4*w);
            q.right=new V(13+7*hit,22+9*hit-4*w-8*slack);
            q.lt=30+6*hit-4*w;q.rt=11+4*trail;
            Arm(ref q,127-23*slack+11*hit,81-38*hit+5*w,12);
            Palm(20,-11-9*hit,27-12*hit,5-33*hit+4*trail,38-67*hit,1);
        }
        void LensGrip(ref Style q,Input u){
            int i=(int)u.frame;
            if(u.clip.name=="BA_hornet_dummy_"){
                float hit=i==0?1:i==1?.55f:0;
                float swing=i<2?0:(i-2)/3f;
                Suspended(ref q,-24+7*hit,hit,swing,.30f);
                q.shut=.34f+.61f*hit;q.look=-11+13*hit;
                Arm(ref q,112+19*hit,82-40*hit,14);
                Palm(19,-19,28,-31-9*hit,-34,1);
            }else if(u.clip.name=="lense_death_"){
                Suspended(ref q,68,.34f+.19f*M.Cos(i/4f),i/4f,.44f);
                q.shut=1;
            }else{
                float hit=1-.32f*i;
                Suspended(ref q,69+4*i,hit,i/3f,.66f);
                q.shut=1;q.lift+=6*hit;
            }
        }
        void SilkGrip(ref Style q,Input u){
            float phase=u.frame/4;
            Suspended(ref q,57,.38f+.15f*M.Cos(phase),phase,.32f);
            q.shut=.73f+.23f*M.Cos(phase);
            Arm(ref q,133+4*M.Wave(phase),52,12);
            Palm(18,-17,11,-29+2*M.Wave(phase),-53,1);
        }
        void Crystallize(ref Style q,Input u){
            bool bare=u.clip.name=="Hornet_Cloakless_Frost_Death";
            float i=u.frame,lockAt=bare?3:4;
            float stiff=M.Smooth(i/lockAt),shiver=M.Wave((i-lockAt)/(bare?3:6));
            if(i<lockAt||i>=10)shiver=0;
            float recoil=1-stiff;
            skill.snap=true;skill.roll=-23+10*recoil+.55f*shiver;
            q.lean=-13*recoil+7*stiff;q.look=-10*recoil+14*stiff;
            q.shut=1;q.wind=-12*recoil+2*stiff;q.lift=7*recoil;
            q.skew=-6*recoil+.7f*shiver;q.flare=8*recoil;
            q.left=new V(-21+9*stiff,18-10*stiff);q.right=new V(16-5*stiff,13-5*stiff);
            q.lt=21-11*stiff;q.rt=13-6*stiff;
            Arm(ref q,124-43*stiff,58-92*stiff+shiver,0);
            Palm(18,-12,14-10*stiff,-18-4*stiff,-52,1);
        }
        void FinalStrike(ref Style q,Input u){
            bool heart=activity==Act.HeartBreak,cursed=u.clip.name=="cursed_death";
            int i=(int)u.frame,loop=heart?3:cursed?4:5;
            float phase=Math.Max(0,i-loop)/4f;
            // The impact, fold and suspended loop are keyed by the displayed
            // picture, so an abbreviated memory cut can skip the first hit.
            float k=M.Smooth((i-loop+2)*.5f);
            float hit=i>=loop?.24f:i==loop-1?1:.58f;
            float angle=heart?-66:M.Mix(-26,61,k);
            Suspended(ref q,angle,hit,phase,i>=loop?.88f:.13f);
            q.shut=1;
            if(cursed){
                q.skew+=5*M.Wave(phase);q.wind+=7;q.flare+=7;
                Palm(20,-14,15,-29,-64,1);
            }
            if(heart){
                q.lean-=8;q.lift+=7;
                Arm(ref q,148,124,13);
            }
        }
    }
}
