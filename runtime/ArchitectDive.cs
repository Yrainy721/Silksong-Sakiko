namespace Sakiko.Live {
    internal sealed partial class Motion {
        // Use the same local plane as the Hunter dive. The drill locks to
        // its own contact line, including when it grinds in place at zero
        // velocity. Retraction only starts on the real recovery animation.
        static bool DrillPrep(Clip c){
            return c.Family==Crest.Architect&&
                (c.name=="DownSpike Antic"||c.name=="DownSpike Charge");
        }
        static bool DrillAction(Clip c){
            return c.Family==Crest.Architect&&(c.DownCut||DrillPrep(c));
        }
        float drillEntry;
        void WindDrill(ref Style q,Input u){
            Clip c=u.clip;
            bool charge=c.kind==Act.Charge;
            bool entering=!started||before.clip!=c;
            if(entering)drillEntry=started?pitch:0;
            float phase=u.frame/c.Count;
            float load=Ramp(phase,-.07f,charge?.40f:.94f);
            float gather=charge?1:load;
            float spring=charge?Pulse(phase):0;
            // Keep the point down the lane as the heels rise. The charged
            // hold tucks the lead knee without making another full turn.
            pitch=M.Mix(drillEntry,charge?76:69,load);
            q.shift=new V(2*gather,-4-3*spring);
            q.lean=5+3*gather;q.look=-6-13*gather;q.eye=.75f*gather;
            q.skew=7*gather;q.free=-9-3*gather;
            q.left=new V(-22+4*gather,20+7*gather);
            q.right=new V(17-5*gather,24+12*gather+6*spring);
            q.lt=25;q.rt=-13;
            q.angle=M.Mix(18,44,gather)-pitch;
            q.grip=V.Ray(q.angle,33-6*spring);
            q.wind=9+4*gather;q.lift=9+5*spring;q.flare=14+4*gather;
            jump.twist=.35f*gather;clothBeat=-.54f*gather;clothLoad=.72f*gather;
        }
        void DrillStrike(ref Style q,Input u){
            Clip c=u.clip;
            bool grind=c.name.StartsWith("Drill Grind",System.StringComparison.Ordinal);
            bool release=c.name=="DownSpike Recovery";
            bool charged=c.route==14;
            float phase=u.frame/c.Count;
            float axis=M.Clamp(edge.point.Bearing,28,71);
            float target=90+axis-4;
            if(!started||before.clip!=c){
                drillEntry=started&&DrillAction(before.clip)?pitch:
                    release||grind?target:started?pitch:target;
            }
            // The exit clip bends the point back toward the guard. Keep
            // the original body angle at the join instead of following it.
            float exit=release?Ramp(phase,.04f,.90f):0;
            float push=release||grind?1:Ramp(u.frame,-.20f,charged?1.02f:1.24f);
            float tuck=1-push;
            float give=release?Accent(phase,.02f,.31f,.71f):0;
            pitch=release?drillEntry*(1-exit):M.Mix(drillEntry,target,push);
            q.shift=new V(tuck*2,-4*tuck+3*give);
            q.lean=4+4*tuck+5*give;q.look=-29+10*tuck+7*give;
            q.eye=.81f;q.skew=2+5*tuck;
            q.free=-8-3*tuck;q.open=.70f*push*(1-give);
            q.left=new V(-10-8*tuck-9*give,2+25*tuck+18*give);
            q.right=new V(9+3*tuck,8+28*tuck+13*give);
            q.lt=7+18*tuck+12*give;q.rt=3-16*tuck-8*give;
            q.wind=4+9*tuck+6*give;q.flare=8+10*tuck+9*give;
            q.lift=4+7*tuck+10*give;
            float beat=grind?M.Wave(phase):0;
            // Keep the drill axis fixed. Let the heels and loose fabric
            // take the motor vibration instead of oscillating the head.
            float torque=(charged?1.24f:1)*push*(1-exit);
            q.left.y+=(7+1.7f*beat)*torque;q.right.y-=3*torque;
            q.lt+=8*torque;q.rt-=6*torque;
            q.lift+=(6+1.3f*beat)*torque;q.flare+=6*torque;
            thrust=edge.pressure;turnChest=.19f;coverSteel=false;
            reachTwist=6+2*tuck+(charged?1.8f:1.1f)*beat;
            jump.twist=.35f*tuck-.24f*give;
            clothBeat=-.84f*tuck-.17f*push+.68f*give+.09f*beat;
            clothLoad=.26f+.57f*tuck+.67f*give+(charged?.14f:0);
            airRelease=exit;
            if(release&&jump.active)AirBlend(ref q,ref jump.pose,exit);
        }
    }
}
