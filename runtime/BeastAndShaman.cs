using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        // Only body and elbow cues use these accents. The tip itself is
        // solved against the contact polygon at the original effect time.
        float airRelease,clothBeat,clothLoad;
        void Flourish(ref Style q,Input u,bool air){
            Clip c=u.clip;
            float f=edge.tick,weight=edge.pressure;
            bool mage=c.crest==Crest.Shaman;
            float front=23,rear=22;
            airRelease=0;
            if(IsRend(c)){Rend(ref q,u,air);return;}
            if(PounceCut(c)){PounceStrike(ref q,u,air);return;}
            if(c.MoonCut){MoonStrike(ref q,u,air);return;}
            if(c.route==6){
                float pull=Accent(f,-.2f,.93f,2.53f);
                float drive=Accent(f,.8f,2.32f,mage?4.84f:4.12f);
                q.shift=new V(-3-(mage?5:10)*drive,-3*pull+3*drive);
                q.lean=-5-(mage?10:17)*drive;q.skew=-9*pull+12*drive;
                q.left=new V(40,13+5*drive);q.right=new V(43,34-4*drive);
                q.lt=NearWallPitch;q.rt=FarWallPitch;
                q.angle=165;q.grip=new V(-30,11);
                q.wind=-6-14*drive;q.lift=4+6*pull;q.free=-11;q.eye=.25f*drive;
                sleevePitch=142+23*pull+13*drive;elbowBias=-5;reachTwist=-4*drive;
                coverSteel=edge.plain.y<0;
                clothBeat=-.59f*drive;clothLoad=.28f*pull;
            }else if(mage)Conduct(ref q,u,air,ref front,ref rear);
            else Rake(ref q,u,air,ref front,ref rear);
            // The model's original shoulder and chin accents are additive.
            // The feet stop spreading before the wrist settles.
            float sample=M.Clamp(3+9*weight+4*turnChest,0,39);
            float[] body=counter>.5f?data.combat:data.attack;
            q.lean=M.Clamp(q.lean+.09f*M.Clamp(Sample(body,sample,5,12),-16,16),-28,32);
            q.look=(c.route==3?-.58f:-.76f)*q.lean+q.eye*9+.095f*M.Clamp(Sample(body,sample,8,12),-15,15);
            if(!air&&c.route!=6&&!c.DownCut){
                float restore=Ramp(u.frame/c.Count,.71f,1);
                q.left=new V(-M.Mix(rear,20,restore),0);
                q.right=new V(M.Mix(front,22,restore),0);
                q.lt=(c.route==7?17:mage?6:11)*thrust;
                q.rt=-3*(1-restore);
            }
        }
        void Rake(ref Style q,Input u,bool air,ref float front,ref float rear){
            Clip c=u.clip;
            float t=edge.tick,reach=edge.pressure;
            float fury=c.crest==Crest.Rage||u.equipped==Crest.Rage?1:0;
            float force=1+.22f*fury;
            float gather,cast,trail,side;
            if(c.route==1||c.route==2){
                bool second=c.route==2;
                side=second?-1:1;
                gather=Accent(t,-.53f,.67f,2.21f);
                cast=Accent(t,.54f,2.16f,4.04f);
                trail=Accent(t,1.8f,3.23f,5.32f);
                airRelease=Ramp(t,3.18f,5.61f);
                q.shift.x=1-4*gather+force*(10*cast+4*trail);
                q.shift.y+=(air?-4:4)*gather+7*cast+4*trail+2*fury;
                q.lean=7-8*gather+force*(15*cast+7*trail)+2*fury;
                q.skew=side*(-15*gather+15*cast+7*trail);
                q.eye=-.43f*gather+.46f*trail;
                turnChest=second?.68f*gather+.28f*trail:.72f*cast;
                sleevePitch=(second?46:42)-36*gather-23*cast+30*trail;
                elbowBias=side*(4*cast-6*gather);reachTwist=4-6*gather+11*cast;
                coverSteel=gather>.28f;
                front=28+force*(13*cast+7*trail);rear=27+10*cast+5*gather;
                if(air){
                    q.left=new V(-28-19*cast-7*fury*cast+5*gather,24+13*gather+(second?4:14)*cast+4*trail);
                    q.right=new V(12+12*cast+5*trail-5*gather,19+15*gather+(second?15:4)*cast-7*trail);
                    q.lt=18+19*cast+7*trail;q.rt=-13*gather+(second?-9:6)*cast+15*trail;
                }
            }else if(c.route==3){
                side=-1;
                gather=Accent(t,-.16f,1.77f,3.58f);
                cast=Accent(t,1.75f,3.62f,5.48f);
                trail=Accent(t,3.28f,4.73f,6.34f);
                airRelease=Ramp(t,4.06f,6.52f);
                q.shift=new V(-6*gather+4*trail,(air?-4:6)+7*gather-9*cast);
                q.lean=6+11*gather-19*cast+6*trail;q.skew=17*gather-19*cast;
                q.eye=-.53f*gather-1.24f*cast-.41f*trail;q.angle=-62;
                turnChest=gather;coverSteel=true;
                // Continuous pitch through the rear quadrant. Do not let
                // the projected wrist choose the other side of the elbow.
                float wrap=Ramp(t,.49f,1.98f)*(1-Ramp(t,2.34f,4.08f));
                sleevePitch=43+106*wrap-81*cast-16*trail;
                elbowBias=-4*gather+6*trail;reachTwist=5-11*gather+7*trail;
                front=26+12*gather+4*cast;rear=25+8*cast;
                if(air){
                    q.left=new V(-24-16*cast-6*trail,23+15*gather+4*cast);
                    q.right=new V(17-8*cast+5*trail,18+24*cast+7*trail);
                    q.lt=22+18*cast;q.rt=8-22*cast;
                }
            }else{
                // Preserve momentum between contacts instead of standing
                // upright each time the charged arc crosses the guard.
                bool moving=c.name=="NeedleArt Dash";
                float a=moving?1:3,b=moving?4:6;
                float first=Accent(t,a-1.5f,a,a+1.64f);
                float next=Accent(t,b-1.62f,b,b+1.44f);
                float last=moving?Accent(t,4.88f,6,7.45f):0;
                side=1-2*next;
                gather=(1-Ramp(t,.35f,a))+.61f*Accent(t,a+.3f,b-1.26f,b);
                cast=M.Sat(first+next+last);
                trail=Ramp(t,a-.63f,a+.38f)*(1-Ramp(t,6.1f,c.Count));
                airRelease=Ramp(t,6.34f,c.Count-.1f);
                q.shift=new V((moving?5:0)+11*cast-4*gather+3*trail,
                              (air?-5:4)+5*gather+6*cast+3*trail);
                q.lean=5+(moving?8:0)+11*cast-7*gather+5*trail;
                q.skew=15*(first-next+last)-8*gather;
                q.eye=-.38f*gather+.34f*cast;turnChest=.78f*next;
                counter=next;coverSteel=true;
                sleevePitch=39-35*gather-23*cast+9*trail;
                elbowBias=-5*side;reachTwist=6+8*cast-5*gather;
                front=29+10*cast+8*trail;rear=27+9*cast+5*trail;
                if(air){
                    q.left=new V(-30-14*cast-8*trail,26+8*gather+9*next);
                    q.right=new V(13+12*cast,18+12*gather+15*first+9*last);
                    q.lt=22+14*cast;q.rt=-15*gather+8*next;
                }
            }
            thrust=M.Sat(.62f*reach+.38f*cast);
            q.wind=7+force*(19*cast+7*trail)-6*gather;
            q.lift=3+7*cast+7*trail+4*gather;
            q.flare=7+6*gather+force*(10*cast+6*trail);
            q.free=-8-6*cast-6*gather-3*trail;
            jump.twist=side*(.77f*cast-.50f*gather-.26f*trail);
            clothBeat=force*side*(.93f*cast-.52f*gather-.32f*trail);
            clothLoad=force*(.41f*cast+.38f*trail);
        }
        void Conduct(ref Style q,Input u,bool air,ref float front,ref float rear){
            Clip c=u.clip;
            float t=edge.tick,ready,beat,ripple;
            float s=1;
            if(c.route==3){
                s=-1;
                ready=Accent(t,-.33f,1.25f,3.04f);
                beat=Accent(t,1.25f,3.15f,5.07f);
                ripple=Accent(t,3.17f,4.9f,8.67f);
                airRelease=Ramp(t,4.76f,9.32f);
                q.shift=new V(4*ready-4*beat-3*ripple,(air?-4:3)+3*ready-6*beat);
                q.lean=4+5*ready-14*beat-7*ripple;
                q.skew=8*ready-12*beat+4*ripple;
                q.eye=-1.08f*beat-.82f*ripple;q.angle=-52;
                sleevePitch=51-34*ready-85*beat-63*ripple;
                elbowBias=-7*ready+6*ripple;reachTwist=2+4*ready-3*ripple;
                coverSteel=true;
                front=24+5*ready;rear=23+7*beat;
                if(air){
                    q.left=new V(-23-10*beat,19+9*ready-8*beat);
                    q.right=new V(16-6*beat,22+12*beat+7*ripple);
                    q.lt=33+8*beat;q.rt=5-15*beat;
                }
            }else if(c.route==4){
                // A down cast can bounce before the third 40 Hz cell.
                // Move the arm and weight through the near arc together.
                ready=Accent(t,-.73f,.20f,1.82f);
                beat=Accent(t,.18f,1.88f,4.35f);
                ripple=Accent(t,1.83f,3.72f,9.23f);
                airRelease=Ramp(t,4.21f,11.04f);
                q.shift=new V(3*ready+6*beat,-7*ready+7*beat-5*ripple);
                q.lean=3-7*ready+19*beat+5*ripple;q.skew=13*ready-13*beat;
                q.eye=.43f*ready+1.34f*beat+.63f*ripple;q.angle=64;
                sleevePitch=42-21*ready+36*beat+23*ripple;
                elbowBias=4*ready-3*beat;reachTwist=4+6*ready+3*beat;
                coverSteel=false;
                q.left=new V(-22-22*beat-12*ripple,21+18*beat+7*ripple);
                q.right=new V(13+8*ready,18+18*ready-10*beat+11*ripple);
                q.lt=19+16*beat;q.rt=-15*ready+14*beat;
            }else{
                bool charge=c.route==9;
                float peak=charge?4.12f:3.29f;
                ready=Accent(t,charge?.11f:-1.46f,charge?2.43f:.34f,peak);
                beat=Accent(t,charge?2.56f:1.01f,peak,charge?6.27f:5.19f);
                ripple=Accent(t,peak,charge?5.34f:4.75f,charge?9.14f:7.8f);
                airRelease=Ramp(t,peak+.6f,c.Count*(charge?.78f:1.4f));
                q.shift=new V((charge?-6*ready:7)+10*beat,(air?-4:3)-4*ready+5*beat);
                q.lean=(charge?3-11*ready:12)+11*beat-2*ripple;
                q.skew=-15*ready+17*beat+4*ripple;q.eye=-.54f*ready+.31f*ripple;
                sleevePitch=36-53*ready-28*beat+18*ripple;
                reachTwist=4-5*ready+10*beat;elbowBias=4*ready-4*beat;
                coverSteel=charge||ready>.14f;
                front=27+12*beat;rear=26+12*beat+6*ready;
                if(air){
                    q.left=new V(-28-16*beat-6*ripple,16+14*beat+8*ready);
                    q.right=new V(11+13*beat,24+13*ready-9*beat+3*ripple);
                    q.lt=26+9*beat;q.rt=-13*ready+9*beat;
                }
            }
            turnChest=.49f*(s>0?ready:beat);
            thrust=.63f*edge.pressure+.37f*beat;
            q.wind=(c.route==7?13:4)+11*beat-5*ready+6*ripple;
            q.lift=3+6*beat+8*ripple;q.flare=7+4*ready+7*beat+6*ripple;
            q.free=-8-4*ready-5*ripple;
            jump.twist=s*(.53f*beat-.29f*ready-.31f*ripple);
            clothBeat=s*(.56f*beat-.24f*ready-.33f*ripple);
            clothLoad=.22f*ready+.32f*beat+.39f*ripple;
        }
    }
}
