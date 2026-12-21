using System;
namespace Sakiko.Live {
    internal sealed partial class Motion {
        public CaptureCell Captured {get{return skill.captive;}}
        void CapturedPose(ref Style q,Input u,float wave){
            int f=Math.Min(u.clip.Count-1,(int)u.frame);
            CaptureCell c=skill.captive=u.clip.captures[f];
            skill.snap=skill.stow=true;
            if(c.mode==0)return;
            float phase=Cycle(u);
            float pull=M.Wave(phase*2),kick=M.Wave(phase*2+.23f);
            skill.roll=c.roll;
            if(c.Goo){
                bool grounded=u.clip.name.Contains("Land")||u.clip.name.Contains("Shake");
                bool shake=u.clip.name.Contains("Shake"),ball=c.Balled;
                float jerk=shake?1-M.Smooth(u.frame/3f):0;
                float push=shake?jerk*M.Wave(u.frame*.44f):0;
                float land=grounded&&!shake?1-M.Smooth(u.frame/2.8f):0;
                if(grounded){
                    AtKnee(ref q,.78f+.17f*land+.04f*wave,14+12*land,2);
                    q.lean+=6*push;q.look+=9*push+5*land;
                    q.skew=-8*push;q.flare+=4*jerk;
                    q.wind=10*push+2*wave;q.shut=.37f+.53f*land+.49f*jerk;
                    Arm(ref q,86-22*push,25-36*jerk+12*wave,14);
                    Palm(19,-8-5*push,30-7*jerk,-26+4*wave,-39+24*push,1);
                }else{
                    float hit=1-M.Smooth(u.frame/2);
                    q.lean=ball?23+4*wave:9-15*hit;q.look=ball?-6:10*hit;
                    q.left=new V(-18+9*pull,ball?34:24+9*kick);
                    q.right=new V(17-5*pull,ball?39:23-8*kick);
                    q.lt=25+9*wave;q.rt=12-7*wave;
                    q.wind=11+4*wave;q.lift=9-3*pull;q.flare=9;
                    q.shut=.64f+.32f*hit;q.skew=6*kick;
                    Arm(ref q,ball?62:112-19*kick,ball?24:45+18*pull,15);
                    Palm(19,-10,ball?10:36,-15-10*kick,ball?123:-21,1);
                }
                return;
            }
            // Chest and head follow the held point. The free hand pushes
            // against the restraint while the trailing foot lags the other.
            float strain=.52f+.48f*pull;
            q.shut=.39f+.36f*strain;q.lean=8+5*pull;q.look=-6+4*wave;
            q.left=new V(-21+5*wave,24+7*kick);q.right=new V(15-7*wave,12-7*kick);
            q.lt=24+9*wave;q.rt=12-6*wave;q.wind=5+3*kick;
            q.skew=4*wave;q.flare=8+4*strain;q.lift=5;
            Arm(ref q,93-28*strain,39-44*strain,12);
            Palm(19,-14,32,-25-9*strain,-31,1);
            switch(c.group){
                case 'H':
                    q.lean=-5;q.look=-15;q.shut=.1f;q.lift=11;
                    Arm(ref q,-111+5*wave,-71,12);
                    Palm(18,-25,12,-49,-94,1);break;
                case 'C':
                    q.left=new V(-11,12);q.right=new V(9,18);q.flare=2;
                    q.lean=18;q.look=-9;q.shut=1;q.lift=16;
                    Arm(ref q,84,63,16);Palm(18,-5,13,9,76,1);break;
                case 'S':
                    float shake=u.clip.name.Contains("Shake")?1:M.Smooth((u.frame-1)/3);
                    q.shut=.6f+.4f*shake;q.look=10+8*wave*shake;
                    q.left.y=10+11*pull*shake;q.right.y=7-8*pull*shake;
                    q.wind=8+13*pull*shake;q.lift+=12*shake;
                    Arm(ref q,108+23*kick,103+20*pull,12);
                    Palm(15,-9,13+8*wave,13,88,1);break;
                case 'J':
                    q.left=new V(-8,32);q.right=new V(12,28);q.lean=14;
                    q.look=-3;q.shut=c.id==3?1:.15f;q.skew=2*wave;
                    Arm(ref q,59,-38+9*wave,10);
                    Palm(20,-13,30,-30+2*kick,-40,1);break;
                case 'W':case 'L':case 'M':case 'B':
                    q.look=-10+4*pull;q.lean=-6+7*wave;q.shut=.55f+.45f*strain;
                    Arm(ref q,134+8*wave,-96+13*pull,10);
                    Palm(22,-13,41,-28-8*strain,-27,1);break;
                case 'F':
                    q.lean=13+10*strain;q.shut=.75f+.25f*strain;
                    q.lift=11;q.flare=13;break;
                case 'R':case 'D':case 'P':
                    q.look=7+6*pull;q.wind=14+3*wave;
                    q.left.y+=8;q.shut=.57f+.4f*strain;
                    if(u.clip.name.Contains("Land")){q.shut=1;q.lean=19;}
                    break;
            }
        }
    }
}
