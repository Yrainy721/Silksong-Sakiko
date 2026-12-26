using System;
namespace Sakiko.Live {
    internal struct HarvestCue {
        internal bool linked,available,full,waiting,live,strong,fx,armored;
        internal float load,wind,finish,release,guard,hit,reach,facing,endurance;
        internal V spot;
        internal bool hasGold,arc,reserved;
        internal int bonus,bonusId,contact,contactId;
        internal float contactTime,contactFace,readyTime;
        internal V contactPoint;
        internal bool resonance,golden;
        internal float weight,parry,pickup;
        internal V side,pickupPoint;
        internal float[] orbs;
        internal bool Attack {get{return linked&&(waiting||live);}}
        internal static bool Supports(Act a){
            return a==Act.Rest||a==Act.Run||a==Act.Walk||a==Act.Sprint||a==Act.Turn||
                a==Act.Brake||a==Act.Charge||a==Act.LungePrep||a==Act.Recovery||a==Act.Land;
        }
        internal bool Cut(Clip c){return Attack&&c.crest==Crest.Reaper&&c.route==9;}
    }
    internal sealed partial class Motion {
        float harvestWalk,walkBlend,guardPause;
        bool guardStepping;
        Style lastGuardGait;
        internal float WalkingCharge {get{return harvestWalk*current.harvestDraw;}}
        void GuardTravel(bool holding,bool stepping,bool init,float dt){
            if(!holding){harvestWalk=walkBlend=guardPause=0;return;}
            // A brief crossing through zero velocity during reversal should
            // neither lower the hips nor start another loaded squat.
            if(stepping){
                guardPause=0;
                walkBlend=init||started&&before.score.load<=0&&Moving(before.clip.kind)?
                    1:M.Sat(walkBlend+dt/.084f);
            }else{
                guardPause+=dt;
                if(guardPause>.032f)walkBlend=M.Sat(walkBlend-dt/.097f);
            }
            harvestWalk=M.Smooth(walkBlend);
        }
        void HoldFinale(ref Style q,HarvestCue f,bool moving,float speed){
            float set=Ramp(f.load,0,.55f),draw=Ramp(f.load,.25f,1);
            float brace=f.armored?M.Smooth(f.wind):0;
            float move=harvestWalk;
            // Use the ordinary gait as the moving pose, even when the
            // native controller presents Charge Up or Idle while traveling.
            Style gait=new Style();
            if(moving){
                Ground(ref gait,step,speed);
                lastGuardGait=gait;
            }else if(move>0){
                // Preserve the last passing height across a direction change.
                // Sampling Ground at zero would pop the hips up before the stop.
                gait=lastGuardGait;
            }
            if(moving){
                q.left=gait.left;q.right=gait.right;
                q.lt=gait.lt;q.rt=gait.rt;q.open=gait.open;
            }else{
                q.left=new V(NearSole-4*set-6*draw-5.4f*brace,0);
                q.right=new V(FarSole+6*set+7*draw+5.6f*brace,0);
                q.lt=2*draw+5*brace;q.rt=0;q.open=M.Mix(1,gait.open,move);
            }
            float breath=M.Wave(clock*1.25f);
            float load=.47f*set+.29f*draw+.24f*brace;
            q.guardPlant=load*(1-move);
            // The front ankle takes the load. Avoid carrying the old rearward
            // translation into the walk, especially at low analog speeds.
            V crouch=new V(-1.6f*set+.8f*draw+1.3f*brace,3*set+4*draw+4.2f*brace);
            q.shift=V.Mix(crouch,gait.shift,move);
            float rise=M.Wave(2*step-stance),swing=M.Wave(step-.5f*stance);
            float upright=3.5f+1.15f*M.Sat(speed/11)+.31f*rise;
            q.lean=M.Mix(7*set+7*draw+6*brace,M.Mix(gait.lean,upright,set),move);
            q.look=-q.lean+M.Mix(2*set+5*brace,-.66f+.24f*rise,move);
            q.eye=M.Mix(-.4f*set-.63f*brace,-.23f*set,move);
            q.skew=M.Mix(-7*set-7*draw-7*brace,gait.skew,move);
            // Retain the v2.8.2 rigid glove/guard bind. A small elbow
            // opening carries the wrist forward without rolling the palm.
            q.carry=1;q.harvestDraw=load;
            q.armTop=M.Mix(119.3f,125+6*draw+4*brace,set)-move*set*(8+1.3f*swing);
            q.armLow=M.Mix(120.14f,87-22*draw-21*brace,set)+move*set*(2.8f-.9f*swing);
            q.angle=M.Mix(23,22-4*draw-4*brace,set)+move*set*(2.8f-.9f*swing);
            q.grip=V.Mix(q.grip,new V(-1,28),set);
            q.free=M.Mix(-4*set-4*brace,gait.free,move);
            q.wind=M.Mix(5*draw+(15+2*breath)*brace,gait.wind+2*load,move);
            q.lift=M.Mix(5*draw+(14+1.6f*breath)*brace,gait.lift+1.4f*load,move);
            q.flare=M.Mix(7*draw+12*brace,gait.flare+1.2f*load,move);
            clothBeat=M.Mix(-.35f*draw-.43f*brace,.12f*load+.07f*swing,move);
            clothLoad=M.Mix(.3f*draw+.66f*brace,.17f*load,move);
        }
        // Measured reaper light is in 25 fps cells. Scale about its actual
        // pivot (the offset is already in the bank), not about the hero twice.
        internal static Stroke FinalEdge(Clip c,Reach gear,float tick,float reach){
            gear.Stamp(tick);
            gear.axes=new V(reach-1,reach-1);
            Stroke s=c.curve.Sample(c,0,gear);
            s.point.y=Math.Min(Floor-5,s.point.y);
            return s;
        }
        V leadStart;
        float leadTop,leadFore,leadSocket;
        Style leadStance;
        void CaptureLead(){
            bool held=started&&before.score.linked&&current.harvestDraw>0&&HarvestCue.Supports(before.clip.kind);
            leadStart=held?tip:new V(99,57);
            leadTop=held?upperBend:135;
            leadFore=held?foreBend:44;
            leadSocket=held?twist:-6;
            leadStance=held?current:new Style{shift=new V(-18,16),lean=20,look=-13,
                skew=-21,wind=20,lift=19,flare=19,free=-15,left=new V(-36,0),right=new V(29,0)};
        }
        static V LeadCurve(V a,V b,V c,V d,float t){
            V e=V.Mix(b,c,t);
            return V.Mix(V.Mix(V.Mix(a,b,t),e,t),V.Mix(e,V.Mix(c,d,t),t),t);
        }
        // One continuous curve for both the point and its light. The opening
        // contact is at 45 ms; the native charge emitter owns the second cut.
        internal V LeadPoint(float t,float reach){
            V touch=new V(183,2),lift=new V(107,-92),over=new V(-69,-147);
            V back=new V(-194,-32)+new V(-108.24f,-76.8f)*(reach-1);
            if(t<.045f)return LeadCurve(leadStart,leadStart+new V(12,0),new V(180,32),touch,M.Sat(t/.045f));
            if(t<.108f)return LeadCurve(touch,new V(187.2f,-40),new V(152,-66),lift,(t-.045f)/.063f);
            if(t<.18f)return LeadCurve(lift,new V(55.57f,-121.71f),new V(-8,-153),over,(t-.108f)/.072f);
            return LeadCurve(over,new V(-135,-140.5f),back+new V(17,-29),back,M.Sat((t-.18f)/.078f));
        }
        void LeadPosture(ref Style q,float t){
            // Transfer the initial load to the front foot without resetting
            // the stance or letting the elbow flip at the overhead crossing.
            float open=Ramp(t,0,.065f),push=Ramp(t,0,.052f);
            reachTwist=M.Mix(leadSocket,reachTwist,push);
            sleevePitch=t<.064f?M.Mix(leadTop,43,Ramp(t,0,.064f)):
                t<.126f?M.Mix(43,-21,Ramp(t,.064f,.126f)):
                M.Mix(-21,-219,Ramp(t,.126f,.258f));
            q.shift=V.Mix(leadStance.shift,q.shift,open);
            q.eye=M.Mix(leadStance.eye,q.eye,open);
            q.skew=M.Mix(leadStance.skew,q.skew,open);
            q.lean=M.Mix(leadStance.lean,q.lean,open);
            q.look=M.Mix(leadStance.look,q.look,open);
            q.left=V.Mix(leadStance.left,q.left,open);q.right=V.Mix(leadStance.right,q.right,open);
            q.lt=M.Mix(leadStance.lt,q.lt,open);q.rt=M.Mix(leadStance.rt,q.rt,open);
            q.open=M.Mix(leadStance.open,q.open,open);
            q.guardPlant=leadStance.guardPlant*(1-open);
            q.free=M.Mix(leadStance.free,q.free,open);
            q.wind=M.Mix(leadStance.wind,q.wind,open);
            q.lift=M.Mix(leadStance.lift,q.lift,open);
            q.flare=M.Mix(leadStance.flare,q.flare,open);
        }
        internal float finalTick;
        void StrikeFinale(ref Style q,Input u){
            HarvestCue f=u.score;
            float t=f.release;
            float tick=f.live?Math.Max(0,u.gear.timed?u.gear.time:f.finish*25):-1;
            if(f.live&&started&&before.score.live&&before.score.Cut(before.clip))tick=Math.Max(finalTick,tick);
            // Once the last cell has passed the blade must continue home
            // even if the emitter is disabled before the player clip ends.
            if(f.live&&f.finish>f.endurance+.01f)tick=Math.Max(tick,5+(f.finish-f.endurance-.01f)*25);
            finalTick=tick;
            if(f.waiting){
                if(!started||!before.score.waiting||!before.score.Cut(before.clip)||before.score.release>t)CaptureLead();
                edge.plain=LeadPoint(t,1);edge.point=LeadPoint(t,f.reach);
                edge.pressure=Accent(t,.013f,.049f,.118f);
            }else edge=FinalEdge(u.clip,u.gear,tick,f.reach);
            if(f.waiting){
                float probe=Accent(t,.006f,.051f,.16f);
                float rear=Ramp(-edge.plain.x,-30,147);
                float crown=Ramp(-edge.plain.y,28,182);
                float seat=Ramp(t,.167f,.24f);
                turnChest=rear;thrust=.63f*probe;
                coverSteel=crown>.23f||rear>.48f;
                elbowBias=-6*rear;reachTwist=5-13*rear;
                q.lean=-12+36*(1-Ramp(t,0,.151f))+14*probe-3*seat;
                q.skew=-23*rear+10*probe-4*seat;
                q.look=-.71f*q.lean-6*crown-4*seat;
                q.eye=-.56f-.49f*crown;
                q.shift=new V(-8+22*probe-7*seat,16-12*crown+3*seat);
                q.left=new V(-32,0);q.right=new V(32,0);
                q.lt=0;q.rt=-3;q.open=.21f;
                q.free=-15;q.wind=5+16*probe-9*rear-4*seat;
                q.flare=7+8*rear;q.lift=4+9*rear;
                clothBeat=-.91f*rear+.68f*probe-.24f*seat;
                clothLoad=.75f+.14f*seat;
                LeadPosture(ref q,t);
                return;
            }
            // Contact is still driven by the native light. Stagger the
            // weight transfer, chest, shoulder and sleeve inside those cells.
            float hip=Ramp(tick,0,2.26f);
            float chest=Ramp(tick,.32f,2.89f);
            float shoulderTurn=Ramp(tick,.54f,3.06f);
            float drop=Ramp(tick,2.2f,4.26f);
            float pressure=Accent(tick,.08f,2.86f,5.85f);
            float coast=Accent(tick,2.55f,4.68f,7.27f);
            float release=Ramp(tick,5.08f,9.86f);
            float load=1-release;
            float high=Ramp(-edge.plain.y,28,182);
            turnChest=1-shoulderTurn;
            thrust=pressure;
            coverSteel=high>.22f||edge.plain.x<0;
            // Continue the same arm around the *outside* of the head.
            // At the handoff the lead is at -219, the rear knot of this swing.
            sleevePitch=-219+46*Ramp(tick,0,.57f)+92*Ramp(tick,.35f,1.48f)
                +68*Ramp(tick,1.25f,2.55f)+51*Ramp(tick,2.45f,4.1f)+10*release;
            elbowBias=M.Mix(-6,6,shoulderTurn)*load;
            reachTwist=M.Mix(-8+16*shoulderTurn+3*pressure,4,release);
            q.skew=load*(-27+43*hip+6*pressure-6*drop);
            q.lean=4+load*(-19+40*chest+5*drop)+5*coast;
            q.look=-.73f*q.lean-4*load-5*high+6*drop*load;
            q.eye=load*(-.56f-.52f*high+.97f*drop);
            q.shift=new V(load*(-15+33*hip+4*pressure),4+load*(15-13*hip+11*drop)+4*coast);
            // Both supports stay planted through contact. Roll the rear heel,
            // then bring that foot in before easing back to the guard.
            float gather=Ramp(tick,5.3f,8.7f);
            q.left=new V(-32+10*gather,3.4f*Pulse(gather));
            q.right=new V(32-15*Ramp(tick,7.1f,9.95f),0);
            q.lt=14*pressure+5*coast;q.rt=-3*(1-hip);q.open=.21f;
            q.free=-8-7*load;
            q.wind=5+load*(-13+10*hip)+31*pressure+11*coast;
            q.flare=7+8*load+11*pressure+6*coast;
            q.lift=4+9*load+9*pressure+4*coast;
            // Wind-up pulls the locks forward. The high-speed pass and
            // braking impulse ring out on the existing damped cloth springs.
            clothBeat=-1.15f*(1-hip)+1.52f*pressure-.76f*coast+.17f*Accent(tick,6,7,9);
            clothLoad=.89f*load+.69f*pressure+.26f*coast;
        }
    }
}
