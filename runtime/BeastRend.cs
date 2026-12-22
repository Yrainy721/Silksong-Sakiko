namespace Sakiko.Live {
    internal sealed partial class Motion {
        bool rendHold;
        int nearBrow,farBrow;
        // The brow pivots are at the inner ends. Lower both and lift
        // the two outer ends in opposite directions in character space.
        // ReadBreath supplies a fresh pose before every application.
        void RendBrow(int bone,float degrees,float pressure){
            Mat brow=source[bone];
            V p=brow.Pos;
            source[bone]=brow.Then(Mat.Map(p,p+new V(0,2.5f*pressure),degrees*pressure,1));
        }
        static bool IsRend(Clip c){
            return !c.Earlier&&c.Feral&&(c.route==1||c.route==2);
        }
        // Both native claw marks descend. The near shoulder reaches through
        // the first. The second folds back more tightly under the basket.
        // Keep hips, soles and gaze engaged while the arm circles for the
        // next cut. All times are cells of this weapon's visible effect.
        void Rend(ref Style q,Input u,bool air){
            bool alt=u.clip.route==2;
            float t=edge.tick;
            float rage=u.clip.crest==Crest.Rage||u.equipped==Crest.Rage?1:0;
            float side=alt?-1:1;
            float coil=Accent(t,-.04f,alt?.94f:.82f,alt?1.79f:1.64f);
            // Lead with the near shoulder. Sustain the reach until the
            // edge has crossed the target; snatch it back under the wrist.
            float strike=Ramp(t,alt?1.21f:1.05f,alt?2.16f:1.96f)*
                         (1-Ramp(t,alt?2.60f:2.76f,alt?3.39f:3.65f));
            float hook=Accent(t,alt?2.72f:2.89f,alt?3.68f:3.92f,alt?5.57f:5.93f);
            float bite=Ramp(t,1.49f,2.49f)*(1-Ramp(t,alt?2.82f:3,alt?3.85f:4.26f));
            float drive=1+.18f*rage;

            // No new step for each hit. As the elbow snaps back the hips
            // stay over the same support, ready to turn into the other cut.
            q.shift=new V(5+rage-1.8f*coil+drive*((alt?5:7)*strike-2.6f*hook),
                (air?-2:13)+1.6f*rage+1.5f*coil+2.6f*bite+2.1f*hook);
            q.lean=21+2.2f*rage-2*coil+drive*((alt?9:11)*strike+5*hook);
            q.skew=side*(-17*coil+(alt?22:18)*strike-13*hook);
            q.eye=-.44f-.13f*coil+.17f*bite;
            q.look=-.69f*q.lean+4*q.eye;
            q.free=-12-3*coil-5*bite-2*hook;
            q.wind=13+3*rage+drive*(20*strike-8*hook);
            q.lift=5+6*coil+5*bite+9*hook;
            q.flare=10+5*coil+drive*(10*bite+7*hook);
            thrust=M.Sat(.63f*edge.pressure+.37f*strike);
            turnChest=alt?.8f*coil+.48f*hook:.85f*strike;
            // The steel passes behind the locks on the rise. Solve both
            // arms on their original sides even when the point is behind us.
            float over=Ramp(t,.02f,.79f)*(1-Ramp(t,1.04f,alt?1.87f:1.73f));
            float pull=Accent(t,alt?2.68f:2.82f,alt?3.76f:4.02f,6.04f);
            float low=1-Ramp(t,0,.7f)+Ramp(t,4.36f,6.28f);
            sleevePitch=62+21*low-(alt?108:99)*over-56*strike+(alt?53:42)*pull;
            elbowBias=side*(4*strike-5*coil+3*hook);
            reachTwist=4*(1-low)-8*coil+drive*((alt?14:16)*strike-(alt?11:9)*hook);
            coverSteel=edge.plain.y< -20&&edge.plain.x<96;
            q.grip=new V(20,27);q.angle=22;
            if(air){
                // The forward knee folds on the long stroke. The short one
                // drives it down as the trailing leg folds behind the hem.
                q.left=new V(-29-(alt?13:23)*strike-4*rage*bite+7*hook,
                    24+6*coil+(alt?19:7)*bite+8*hook);
                q.right=new V(14+(alt?5:10)*strike-5*hook,
                    22+10*coil+(alt?-11:17)*bite+5*hook);
                q.lt=22+17*strike+6*hook;q.rt=-8*coil+(alt?9:-12)*bite+9*hook;
                airRelease=Ramp(t,3.92f,6.25f);
                jump.twist=side*(.64f*strike-.31f*coil-.43f*hook);
            }else{
                RendFeet(ref q,1);
            }
            // The locks finish the cut after the wrist has changed direction.
            // The held edge follows the far hand rather than the blade.
            clothBeat=side*drive*(1.23f*strike-.49f*coil-.91f*hook);
            clothLoad=drive*(.26f*coil+.63f*bite+.45f*hook);
        }
        static void RendFeet(ref Style q,float k){
            q.left=V.Mix(q.left,new V(-29,0),k);
            q.right=V.Mix(q.right,new V(31,0),k);
            q.lt=M.Mix(q.lt,4,k);q.rt=M.Mix(q.rt,-2,k);
            q.open*=1-k;
        }
        // A few idle ticks can occur between two cuts. Keep the low guard
        // through that seam. Movement, jumps and other actions own their
        // own feet and interrupt this release immediately.
        static void RendRelease(ref Style q,float age){
            float k=1-Ramp(age,.044f,.184f);
            RendFeet(ref q,k);
            q.shift=V.Mix(q.shift,new V(5,13),k);
            q.lean=M.Mix(q.lean,21,k);q.look=M.Mix(q.look,-16,k);
            q.eye=M.Mix(q.eye,-.44f,k);
            q.free=M.Mix(q.free,-12,k);
            q.wind=M.Mix(q.wind,13,k);q.lift+=5*k;q.flare+=10*k;
            q.grip=V.Mix(q.grip,new V(20,27),k);
            q.angle=M.Turn(q.angle,22,k);q.carry*=1-k;
        }
    }
}
