using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        public bool Stitching {get{return skill.sewing;}}
        public float NeedlePull {get{return skill.pull;}}

        // A renderer can skip a drawing, repeat it, or be re-entered at any
        // point. Use its actual source number, never a second playback clock.
        void Remember(ref Style q,Input u){
            var k=u.clip.registered[Math.Min((int)u.frame,u.clip.Count-1)].memory;
            int i=k.number;
            var name=u.clip.name;
            skill.snap=true;
            float breath=M.Wave(clock*.75f);
            switch(activity){
                case Act.RedFall:
                    float wind=M.Wave(i*.2f),lag=M.Cos(i*.2f);
                    skill.roll=188+3*wind;
                    q.lean=-6+2*lag;q.look=6-2*wind;q.shut=1;
                    q.wind=5+3*lag;q.lift=-12+2*wind;q.flare=6+2*lag;
                    q.left=new V(-19-3*wind,11+3*lag);q.lt=16+3*wind;
                    q.right=new V(13+4*wind,23-3*lag);q.rt=9-4*lag;
                    Arm(ref q,114+5*lag,120+5*wind,15);
                    Palm(20,-7,27+3*lag,11+2*wind,65+6*wind,1);
                    break;
                case Act.BeastMemory:
                    if(name=="Hornet_red_memory_beast_watch"){
                        float gaze=M.Smooth(i/5f);
                        Plant(ref q,6,4,9-9*gaze);
                        q.lean=13-17*gaze;q.look=8-23*gaze+.8f*breath;
                        q.skew=-4+7*gaze;q.eye=.5f-.98f*gaze;
                        q.wind=3+2*breath;q.lift=Pulse(gaze)*4;
                        Arm(ref q,96+12*gaze,47+51*gaze,14);
                        Palm(20,-5,27-5*gaze,4-14*gaze,34-39*gaze,1);
                    }else ReturnFromMemory(ref q,i,false,breath);
                    break;
                case Act.Palace:
                    float rise=M.Smooth((i-8)*.2f);
                    float glance=M.Smooth((i-10)*.2f),turn=Pulse(glance);
                    AtKnee(ref q,1-rise,14+1.5f*breath,6+breath);
                    TurnWidth=1-.16f*turn;
                    q.lean+=6*Pulse(rise)-3*glance;q.look-=8*rise+3*turn;
                    q.skew+=7*turn;q.shut=.7f*(1-rise);
                    q.wind+=5*turn;q.lift=7*Pulse(rise);q.flare+=4*turn;
                    Arm(ref q,86+25*rise,42+59*rise-14*turn,11);
                    Palm(20,-4,26-2*rise,8-4*rise,59,1);
                    break;
                case Act.Roots:
                    float bloom=M.Smooth(i/5f),unfold=Pulse(bloom);
                    float sway=i<5?0:M.Wave((i-5)*.2f);
                    Plant(ref q,3*bloom,3*bloom,3*unfold);
                    q.lean=-3+9*unfold;q.look=-8-8*bloom+5*unfold+sway;
                    q.shut=unfold;q.skew=-5*bloom;
                    q.wind=3+9*unfold+2*sway;q.lift=13*unfold+2*sway;
                    q.flare=10*bloom+4*unfold+sway;q.eye=-.5f*bloom;
                    Arm(ref q,111+24*bloom,101+21*bloom+4*sway,11);
                    Palm(20+6*bloom,-4-7*bloom,24+18*bloom,4-22*bloom+2*sway,59-81*bloom,1);
                    break;
                case Act.Sewing:
                    if(name=="weaver_hornet_sew_ending")ReturnFromMemory(ref q,i,true,breath);
                    else Sew(ref q,u,i,name=="weaver_hornet_sew");
                    break;
                case Act.Hive:
                    if(name=="death_cutscene_hornet"){
                        float drop=i==0?0:i==1?.62f:1;
                        q.lean=6+19*drop;q.look=-4+8*drop;q.shut=.65f+.3f*drop;
                        q.wind=13-4*drop;q.lift=10+6*drop;q.flare=10;
                        q.left=new V(-31,28+8*drop);q.right=new V(17,18+10*drop);
                        Arm(ref q,124-49*drop,112-53*drop,11);
                        Palm(23,-5,31,3+6*drop,51,1);
                    }else{
                        float land=1-M.Smooth(i*.5f),push=M.Smooth((i-10)/3f);
                        float strain=Pulse(push);
                        AtKnee(ref q,(.81f+.19f*land)*(1-push),16+19*land+2*breath,5+5*land);
                        q.lean-=10*strain;q.look-=8*push+5*strain;
                        q.shut=.7f*(1-push)+.3f*land;q.wind+=9*land+8*strain;
                        q.flare+=5*land+7*strain;q.lift=9*land+5*strain;
                        q.shift.x-=11*strain;
                        Arm(ref q,86+20*push,31+30*land+68*push-18*strain,10);
                        Palm(19,-4,18+10*land+8*push,-10+24*land+17*push,16+42*land+40*push,1);
                    }
                    break;
                case Act.Ritual:HeartRitual(ref q,k,name=="Hornet_Ritual_end",breath);break;
            }
        }
        void Sew(ref Style q,Input u,int i,bool stitching){
            Resting(ref q,u,1,0);
            float phase=i/6f;
            // Raise the glove on the return stroke. The other hand steadies
            // the fabric as the short strand goes from slack to taut.
            float pull=stitching?.5f-.5f*M.Cos(phase):0;
            float dip=stitching?M.Wave(phase):0;
            skill.sewing=true;skill.pull=pull;
            q.lean=9-5*pull+1.3f*dip;q.look=10-4*pull+.9f*M.Wave(clock*.5f);
            q.eye=.88f;q.wind=2+2*pull;q.shut=.18f+.14f*dip;
            Arm(ref q,64+35*pull,25-51*pull+11*dip,9);
            Palm(19,-5,24+2*pull,-1+2*dip,9-8*pull,1);
        }
        void ReturnFromMemory(ref Style q,int i,bool woven,float breath){
            // Both memories scale out of the vignette, hold a pose, then
            // resume on different beats. Keep the long held drawing alive.
            float grow=M.Smooth(i/(woven?3f:4f));
            float stand=M.Smooth((i-(woven?6f:5f))/3f),lift=Pulse(stand);
            float low=(woven?.83f: .48f)*(1-stand);
            AtKnee(ref q,low,16+breath,5+breath);
            if(woven)q.seat=1-grow;
            q.lean+=8*lift-6*stand;q.look-=9*stand+2*lift;
            q.shut=(1-grow)+.28f*(1-stand);q.wind+=4+9*lift+breath;
            q.lift=7*lift+6*(1-grow);q.flare+=7*lift+2*breath;
            q.shift.x-=9*lift;q.skew+=6*lift;
            Arm(ref q,80+27*stand,30+72*stand-11*lift,11);
            Palm(20,-6,23+5*lift,3-9*lift,34+25*stand,1);
            if(!woven&&i==8){
                skill.roll=-20;q.left=new V(-28,22);q.right=new V(12,11);
                q.wind=13;q.lift=11;q.flare=12;
            }
        }
        static readonly float[] ritualRise={0,1,9,24,43,59,72,87};
        static readonly float[] ritualReturn={90,88,84,74,36,18,9,3,1,0};
        void HeartRitual(ref Style q,MemoryCell k,bool release,float breath){
            int i=k.number;
            float arc=release?ritualReturn[i]:i<ritualRise.Length?ritualRise[i]:90;
            float tense=release?0:i==19||i==20||i>=24?1:i==21?.72f:i==22?.27f:0;
            float suspended=arc/90f;
            float drift=breath*suspended;
            // Haze repeats the same pose under another exposure. A second
            // independent roll here would produce a jump at every pulse.
            skill.roll=arc-11*tense+drift*(1+2*tense);
            q.lean=3+3*suspended-11*tense;q.look=5-9*suspended+8*tense+drift;
            q.shut=.72f+.28f*suspended;q.eye=.15f;
            q.wind=6*suspended+3*drift;q.flare=6*suspended+4*tense;
            q.lift=4*suspended+3*drift;q.skew=3*tense;
            q.left=new V(NearSole-6*suspended,10*suspended+12*tense+drift);
            q.right=new V(FarSole+3*suspended,4*suspended+7*tense-drift);
            q.lt=9*suspended+6*tense;q.rt=7*suspended;
            Arm(ref q,109-26*suspended+14*tense,102-55*suspended-58*tense+3*drift,12);
            Palm(19,-6,24+5*suspended-12*tense,5-6*suspended-16*tense+drift,51-63*tense,1);
        }
    }
}
