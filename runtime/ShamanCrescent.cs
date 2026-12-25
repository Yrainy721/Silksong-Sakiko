namespace Sakiko.Live {
    internal sealed partial class Motion {
        // The crescent travels independently. The sword bears the load at
        // the near lip, then completes the cut while the projectile leaves.
        void MoonStrike(ref Style q,Input u,bool air){
            bool rising=u.clip.route==2;
            float t=edge.tick,frame=edge.sourceFrame,side=rising?-1:1;
            float[] src=rising?data.combat:data.attack;
            // Two dark preparation cells, then an edge-to-edge cut.
            // The sleeve leads the belly of the moon by a fraction of a cell.
            float raise=Accent(t,-.23f,1.76f,3.56f);
            float sweep=Accent(t,1.82f,3.68f,5.69f);
            float follow=Accent(t,3.58f,5.20f,7.64f);
            float tail=Accent(t,5.17f,6.89f,9.42f);
            float settle=Ramp(t,5.46f,9.28f);
            float active=1-settle;
            float body=(.39f+.61f*Ramp(t,0,.87f))*active;
            // Keep the actor's original hip travel out of the game motor.
            // The support foot is quiet, including a repeated casting pair.
            float hip=Sample(src,frame,0,12)*Scale;
            float shoulder=Sample(src,frame,5,12);
            float chin=Sample(src,frame,8,12);
            float wrist=Sample(src,frame,11,12);
            q.shift=new V(.20f*hip*body+2.5f*sweep,(air?-3:0)+
                .27f*Sample(src,frame,1,12)*body+side*(2.6f*follow-1.7f*raise));
            q.lean=(1.6f+.82f*shoulder)*body+4.8f*sweep+side*2.7f*follow;
            q.look=-.74f*q.lean+.34f*chin*body;
            q.skew=side*(-9*raise+12*sweep+6*follow-4*tail);
            q.eye=side*(-.39f*raise+.31f*follow);
            q.angle=23;
            thrust=.64f*edge.pressure+.36f*sweep;
            turnChest=(rising?.36f:.74f)*raise+(rising?.61f:.23f)*follow;
            sleevePitch=edge.arm.x;
            reachTwist=edge.advance*body+6*sweep+2*raise;
            coverSteel=edge.plain.y< -29&&edge.plain.x<83;
            // Keep the pinch closed. Its excursion is much smaller than
            // the free panel's, and reverses a little ahead of the hair.
            q.free=-5*active-4*sweep-2.8f*follow-.07f*wrist*body;
            q.wind=5*active-4*raise+13*sweep+6*follow-3*tail;
            q.lift=3*active+4*raise+5*sweep+(rising?7:3)*follow;
            q.flare=6*active+4*raise+8*sweep+5*follow+2*tail;
            jump.twist=side*(-.48f*raise+.54f*sweep+.26f*follow-.18f*tail);
            clothBeat=side*(-.52f*raise+.94f*sweep+.39f*follow-.42f*tail);
            clothLoad=.21f*raise+.47f*sweep+(rising?.54f:.34f)*follow+.12f*tail;
            if(air){
                // Leave the lower body free to turn under the casting arm.
                // The hand and torso rejoin the current ascent or descent,
                // not the pose that was sampled at the start of the swing.
                q.left=new V(-22-8*sweep-5*follow,17+6*raise+(rising?5:14)*sweep+5*follow);
                q.right=new V(13+6*sweep,18+6*raise+(rising?14:5)*sweep+8*follow);
                q.lt=23+10*sweep+4*follow;q.rt=5-8*raise+side*8*sweep;
                airRelease=settle;
            }else{
                q.left=new V(NearSole-4*active,0);
                q.right=new V(FarSole+10*active,0);
                q.lt=2.7f*sweep;q.rt=-1.4f*raise;
                q.open=1-.48f*active;
            }
        }
        // Keep the captured forearm angle as long as the projected wrist
        // can still point the rapier at the live target. Limit flexion near
        // the ellipse's short axis without reflecting the glove.
        float MoonForearm(float line){
            float wrist=M.Clamp(M.Delta(line,edge.arm.y),-39,39);
            return line+wrist*(.96f-.36f*edge.pressure);
        }
    }
}
