using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        // A second set of body accents riding on the existing light clocks.
        // No new clock for the sword or hand. X faces the attack and positive
        // leg Y is lift off the floor. Keep each boot on its own hip.
        void AirFencing(ref Style q,Input u){
            Clip c=u.clip;
            if(PounceCut(c)||c.Family==Crest.Architect&&c.DownCut)return;
            if(c.NewStyle||c.Expansion){
                if(c.wheel==null)StyleInFlight(ref q,u);
                return;
            }
            float t=c.curve==null?u.frame:edge.tick;
            float release=0;
            switch(c.route){
                case 1:case 2:release=AirPair(ref q,c,t);break;
                case 3:case 17:release=AirHigh(ref q,c,t);break;
                case 4:case 5:case 13:release=AirLow(ref q,c,t);break;
                case 7:case 8:release=AirDrive(ref q,c);break;
                case 9:case 10:release=AirCharge(ref q,c,u.frame,t);break;
                default:return;
            }
            // Retain a little vertical travel even on contact. Restore
            // the moving silhouette while the light dies, not a tick later.
            q.shift.x=M.Clamp(q.shift.x,-12,15);
            q.shift.y=M.Clamp(q.shift.y-2.4f*jump.rise+1.6f*jump.fall,-13,11);
            q.lean=M.Clamp(q.lean,-32,34);
            q.skew=M.Clamp(q.skew,-26,26);
            q.look=-.72f*q.lean+9.8f*q.eye-2.5f*jump.rise+2*jump.fall;
            q.free=M.Clamp(q.free-5-3*jump.top,-26,-9);
            q.flare=M.Clamp(q.flare+2*jump.top,5,31);
            jump.twist*=1-release;
            AirBlend(ref q,ref jump.pose,.08f+.83f*release);
        }

        float AirPair(ref Style q,Clip c,float t){
            bool alt=c.route==2;
            float side=alt?-1:1;
            float drive,travel,release,amplitude;
            if(c.crest==Crest.Reaper){
                // The two dark cells draw the legs in. Unfold on the
                // brighter, broader part of the scythe arc and trail it.
                float load=Accent(t,-.3f,1.63f,3.47f);
                drive=Accent(t,1.32f,3.87f,6.54f);
                travel=Ramp(t,1.70f,4.75f);
                release=Ramp(t,5.08f,8.24f);
                amplitude=1;
                q.lean+=side*(7*drive-5*load);
                q.shift.y=-5-5*load+10*drive;
                q.skew+=side*(7*travel-5*load);
                q.flare+=6*load+7*travel;
                q.lift+=6*travel;
                q.wind+=7*drive-9*load;
            }else if(c.crest==Crest.Hunter){
                // Long line through the front toe. The rear leg folds
                // until the point has crossed the visible crescent.
                drive=1-Ramp(t,.29f,2.02f);
                travel=Ramp(t,.37f,2.38f);
                release=Ramp(t,2.66f,4.92f);
                amplitude=.87f;
                q.lean+=6*drive-5*travel;
                q.shift.y=1-6*travel+2*drive;
                q.skew+=side*(5*drive-6*travel);
                q.wind+=6*drive-4*travel;
                q.flare+=3+4*travel;q.lift+=3*travel;
            }else{
                // The short Wanderer strokes reverse a beat sooner.
                // The paired clock includes the variable final cell.
                drive=beatPair.drive;
                travel=beatPair.returning>0?1:beatPair.turn;
                release=beatPair.returning;
                amplitude=.72f;
                q.lean+=side*(4*drive-6*travel);
                q.shift.y=-3+5*drive-3*travel;
                q.skew+=side*(4*drive-5*travel);
                q.wind+=4*drive-5*travel;q.flare+=4*travel;
            }
            float twist=side*(1-2*travel);
            float kick=Pulse(travel);
            jump.twist=-amplitude*twist;
            // Transfer the tuck to the other knee as the point crosses.
            // The next cut inherits this exit without a symmetric split.
            float stretch=amplitude*(10+7*jump.speed+6*kick);
            q.left=new V(-29-stretch-8*twist,
                24+8*twist+7*jump.fall+3*kick);
            q.right=new V(19+6*jump.speed+6*amplitude+8*twist,
                24-13*twist+5*jump.rise-5*jump.fall);
            q.lt=28+11*twist+8*jump.speed;q.rt=-4+14*twist-7*kick;
            q.eye+=side*(.32f*travel-.14f*drive);
            return release;
        }

        float AirHigh(ref Style q,Clip c,float t){
            float lift,tail,release;
            bool back=c.crest==Crest.Reaper&&c.route==3;
            if(c.crest==Crest.Wanderer){
                lift=directed.reach;tail=directed.follow;release=directed.returning;
            }else if(c.route==17){
                lift=Accent(t,.51f,3.53f,5.76f);tail=Ramp(t,2.24f,4.17f);
                release=Ramp(t,4.15f,6);
            }else if(back){
                lift=Accent(t,.94f,4.44f,6.71f);tail=Ramp(t,3.38f,5.42f);
                release=Ramp(t,5.36f,7.94f);
            }else{
                lift=Accent(t,-.23f,1.98f,3.97f);tail=Ramp(t,1.84f,3.69f);
                release=Ramp(t,3.75f,6.63f);
            }
            float sweep=back?-1:1;
            jump.twist=sweep*(.76f*lift-.59f*tail);
            q.lean-=6*lift-4*tail;q.skew+=sweep*(8*lift-6*tail);
            q.shift.y=3-12*lift+2*tail;
            q.left=new V(-24-8*jump.speed-10*tail,20-13*lift+8*tail);
            q.right=new V(19-8*lift+6*tail,20+21*lift+5*jump.rise);
            q.lt=28+13*lift;q.rt=5-23*lift+8*tail;
            q.eye-=.33f*lift;q.flare+=8*lift+3*tail;
            q.wind+=sweep*(5*lift-9*tail);q.lift+=8*tail-3*lift;
            return release;
        }

        float AirLow(ref Style q,Clip c,float t){
            if(c.crest==Crest.Hunter||c.name=="DownSpike Old"){
                // A held diagonal cannot pump the knee each time cells
                // two and three loop. All weights settle before the repeat.
                float drop=Ramp(t,-.22f,1.54f);
                q.lean+=5*drop;q.shift.y-=2;q.skew-=7*drop;
                q.left=new V(-41-13*drop,29+13*drop);
                q.right=new V(12-6*drop,18+7*drop);
                q.lt=33+12*drop;q.rt=5+10*drop;
                q.wind+=5*drop;q.lift+=5*drop;
                jump.twist=.69f*drop;
                return 0;
            }
            bool broad=c.crest==Crest.Reaper;
            float end=c.route==13?4:broad?3:3.42f;
            float press=Accent(t,.27f,1.94f,end+.28f);
            float across=Ramp(t,.32f,end);
            float side=c.route==5?-1:1;
            jump.twist=side*(1-2*across)*(broad?.96f:.72f);
            q.lean+=7*press;q.shift.y-=3*press;q.skew+=7*jump.twist;
            q.left=new V(-29-24*press-10*across,22+18*press+8*across);
            q.right=new V(14-10*press+6*across,24+11*(1-across)-5*press);
            q.lt=26+16*press+5*across;q.rt=2+12*press-9*jump.twist;
            q.flare+=4*press;q.wind+=7*press;q.lift+=5*across;
            return Ramp(t,end+.06f,broad?end+2.86f:6.63f);
        }

        float AirDrive(ref Style q,Clip c){
            float reach,tail,release;
            if(c.crest==Crest.Wanderer){
                reach=directed.reach;tail=directed.follow;release=directed.returning;
            }else{
                reach=edge.pressure;tail=1-reach;
                release=.39f*tail;
            }
            float side=c.route==8?-1:1;
            jump.twist=side*(.7f*reach-.47f*tail);
            q.lean+=4*reach;q.shift.y=-3+5*reach;
            q.left=new V(-36-21*reach,28+9*reach+4*jump.fall);
            q.right=new V(18+7*reach,15+14*jump.rise+8*tail);
            q.lt=26+15*reach;q.rt=-5-7*reach;
            q.wind+=4*reach;q.flare+=6*tail;
            return release;
        }

        float AirCharge(ref Style q,Clip c,float frame,float t){
            float thrusting,reverse,release;
            if(c.crest==Crest.Reaper){
                thrusting=Accent(t,-2.1f,2.49f,6.71f);
                reverse=1-2*Ramp(t,-.62f,3.32f);
                release=Ramp(t,5.08f,9.16f);
            }else{
                // Use the two native pulses. The shorter Wanderer clip
                // skips its opening two cells. RecoilStab is a single hit.
                thrusting=thrust;
                reverse=c.route==10?1:1-2*counter;
                release=Ramp(frame,c.Count-2.1f,c.Count-.08f);
            }
            jump.twist=reverse*(.3f+.6f*thrusting);
            q.lean+=6*thrusting-4;q.skew+=8*jump.twist;
            q.shift.y=-4+5*thrusting;
            q.left=new V(-30-20*thrusting,24+7*jump.twist+6*jump.fall);
            q.right=new V(15+12*thrusting,24-12*jump.twist+4*jump.rise);
            q.lt=22+15*thrusting;q.rt=-5+12*jump.twist;
            q.lift+=4*thrusting;q.flare+=6*thrusting;
            return release;
        }
    }
}
