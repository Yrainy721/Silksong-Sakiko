using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        // Blade contact and body mechanics have different clocks. The actual
        // target always comes from the native clip and the equipped reach.
        // The body can continue stepping through a hit, even on frame zero.
        float thrust,counter,turnChest;
        int lastPath;
        float diveSide,diveExit;
        static float Contact(Clip c,float f){
            int i=Math.Min((int)f,c.Count-1),j=Math.Min(i+1,c.Count-1);
            return M.Mix(c.keys[i].amount,c.keys[j].amount,M.Smooth(f-i));
        }
        // Wanderer has no CrestCurve. Sample the same illuminated cells as
        // the rapier so the trail stops before the return to idle.
        internal float DaggerLight {get{
            Clip c=before.clip;
            float t=before.BladeFrame;
            if(c.Paired){
                float end=c.route==1?2.22f:2.81f;
                return 1-M.Smooth((t-end+.22f)/.44f);
            }
            if(c.DaggerDown)return t<1?0:1-M.Smooth((t-3.52f)/.48f);
            if(c.Directed){
                float cell=c.route==3?t:(t-2)*(25f/c.fps);
                return cell<0?0:1-M.Smooth((cell-2.38f)/.62f);
            }
            return Contact(c,t);
        }}
        void Fight(ref Style q,Input u,float progress,bool leap){
            Clip c=u.clip;int path=c.route;
            if(c.wheel!=null){WheelPose(ref q,u);return;}
            if(c.curve!=null){CrestFight(ref q,u,leap);return;}
            bool high=path==3,down=path==4||path==5,wall=path==6;
            bool dash=path==7||path==8,charged=path==9,low=path==10;
            float frame=u.frame;
            float beat=charged?frame-(c.Count==12?2:0):dash||down||low?frame-2:frame;
            float second=charged?M.Smooth((beat-2.05f)/1.85f):0;
            if(charged&&beat>=3.5f)beat-=5;
            float reverse=charged?second:path==2||path==5||path==8?1:0;
            // Attack and Combat are the two authored strokes on the supplied rig.
            // Its event is frame eight. Only sample the supporting joints.
            float f=M.Clamp(8+beat*(beat<0?2.25f:3.65f),0,39);
            float[] body=reverse>.5f?data.combat:data.attack;
            float wx=M.Clamp(Sample(body,f,0,12)*Scale,-12,26);
            float wy=M.Clamp(Sample(body,f,1,12)*Scale,-8,9);
            float roll=M.Clamp(Sample(body,f,5,12),-16,16);
            float chin=M.Clamp(Sample(body,f,8,12),-15,15);
            if(c.Directed)directed=new DirectedCut(c,frame);
            float force=c.Directed?directed.reach:Contact(c,frame);
            float close=M.Smooth((frame-c.Count+2.6f)/1.85f);
            float follow=Pulse(M.Sat((beat+.2f)/2.7f));
            float punch=M.Sat(.77f*force+.23f*follow);
            float sink=M.Sat(punch+.35f*follow);
            counter=reverse;thrust=punch;lastPath=path;
            turnChest=reverse*(1-close);
            q.shift=new V(1+.10f*wx,leap?-3:4+.14f*wy);
            q.wind=7+14*punch;q.flare=5+7*sink;q.lift=3+6*sink;
            q.free=-6-8*reverse;q.eye=0;
            float front=22,rear=24;
            if(path==1||path==2){
                bool first=path==1;
                beatPair=new PairBeat(first,frame);
                cut=new CutSweep(c,u.BladeFrame);
                float sweep=beatPair.turn,drive=beatPair.drive,pull=beatPair.returning;
                if(c.take==CutVersion.Full231){sweep=cut.turn;drive=cut.drive;pull=cut.returning;}
                // The torso leads the point. Keep the skirt hand on the hem.
                float wind=M.Smooth((frame-.16f)/(first?1.50f:2.00f))*(1-.82f*pull);
                q.shift.x+=(first?10:6)*drive-4*wind+2.4f*pull;
                q.shift.y+=first?2+6*wind:7+4*wind;
                q.lean=first?4+9*drive+8*follow-4*wind:3+7*drive-11*wind;
                q.lean+=4*pull;
                q.shift.y-=(first?0:3)*pull;
                q.skew=first?13*drive-17*wind:-12*drive+16*wind;
                q.eye=first?.18f+.45f*wind:.21f-.75f*wind;
                q.wind+=first?8*follow-10*sweep:3*follow+8*sweep;
                q.lift+=3*wind;q.flare+=6*wind;
                front=29+(first?9:6)*sink;rear=26+(first?6:4)*punch;
                if(leap){
                    q.shift.y=first?-4+6*wind:5+6*wind-3*pull;
                    q.left=new V(-35-(first?15:5)*punch,24+(first?5:13)*punch);
                    q.right=new V(22+(first?7:-9)*punch,20+(first?16:4)*punch);
                    q.lt=24+14*punch;q.rt=8-16*punch;
                }
            }else if(high){
                float trace=directed.follow,back=directed.returning;
                q.shift.x=-3-5*force-2*trace+5*back;
                q.shift.y=(leap?-4:2)-5*force+5*trace;
                q.lean=-5-18*force-6*trace+10*back;
                q.eye=-1.1f*force-.56f*trace;
                q.skew=-11*force+13*trace;
                q.wind=6+5*force-6*trace;q.lift=(leap?3:-3)+6*trace;q.free=-13;
                front=22+7*trace;rear=25+5*force;
                if(leap){
                    q.left=new V(-32,20-7*punch);q.right=new V(23-13*punch,20+19*punch);
                    q.rt=7+8*punch;q.lt=19+12*punch;
                }
            }else if(down){
                // Both Wanderer cuts cross below the belt on cell 2. Lead
                // with the eyes, drop the near shoulder into the crossing,
                // and let the hips and free hand finish a fraction later.
                diveSide=path==4?1:-1;
                float load=1-M.Smooth((frame+.06f)/1.83f);
                float pass=M.Smooth((frame-.42f)/1.65f);
                float deep=pass*(1-M.Smooth((frame-2.11f)/2.5f));
                float arc=diveSide*(1-2*M.Smooth((frame-.45f)/3.09f))*(1-close);
                float through=Pulse((frame-1.86f)/3.55f);
                float exit=M.Smooth((frame-3.34f)/3.39f);
                q.shift=new V(3+6*arc+4*deep,-4-7*load+11*deep-3*through);
                q.lean=5-12*load+24*deep-9*arc+7*through;
                q.eye=.32f+1.16f*(1-exit);q.skew=25*arc-11*diveSide*deep;
                q.flare=7+9*load+14*deep+16*through;
                q.lift=6+7*deep+13*through;q.wind=9+11*arc+12*deep-7*diveSide*through;
                // Keep the authored pinch and cuff at the hip. The dress
                // follows the free wrist, with a small lift at the crossing.
                q.free=-6-13*deep-4*through;
                if(leap){
                    q.left=new V(-24-10*load-25*deep-6*through,15+6*load+15*deep+6*through-4*arc);
                    q.right=new V(19-9*load+11*through+6*arc,13+29*load-9*deep+17*through+5*arc);
                    q.lt=21+7*load+12*deep+5*through;
                    q.rt=9-25*load+9*deep-15*arc;
                }
            }else if(wall){
                q.shift=new V(-5-6*punch,0);q.lean=-5-13*punch;
                q.wind=-16*punch;q.flare=7;q.free=-11;
                // Both boots stay on the wall. The sword works into open space.
                q.left=new V(13-8*punch,11+5*punch);q.right=new V(28,30+2*punch);
                q.lt=-9;q.rt=-27;
            }else if(dash){
                float drive=directed.reach,trace=directed.follow,back=directed.returning,side=1-2*reverse;
                float load=(1-drive)*(1-trace)*(1-back);
                q.shift.x=3+13*drive+8*trace;
                q.shift.y=(leap?-1:6)+5*drive+4*reverse*load+4*side*trace;
                q.lean=14+15*drive+side*(7*trace-3*load)-7*back;
                q.skew=side*(13*load+6*drive-17*trace);
                q.wind=16+17*drive+10*trace;q.eye=side*(.42f*trace-.25f*load);
                q.free=-8-10*drive;q.flare=9+6*drive+7*trace;q.lift+=4*trace;
                rear=32+18*drive+9*trace;front=25+20*drive+12*trace;
                if(leap){
                    q.left=new V(-43-12*drive,28+4*drive);
                    q.right=new V(25+8*drive,22-9*drive);q.lt=36;q.rt=-13;
                }
            }else if(charged){
                float pocket=1-M.Smooth(Math.Abs(beat+1.05f)/1.05f);
                q.shift.x+=13*punch-5*pocket;
                q.shift.y+=(leap?.5f:6-8*second)*sink+2*pocket;
                q.lean=4+(19-13*second)*punch-5*pocket;
                q.eye=(.18f-.61f*second)*punch;q.skew=(9-17*second)*punch;
                q.free=-11-9*second;q.wind=9+19*punch;q.flare=8+6*punch;
                front=35+9*punch;rear=35+4*punch;
                if(leap){q.left.y+=8*punch;q.right.y+=12*second;q.left.x-=7*punch;}
            }else{
                q.shift.x=6*punch-6*close;q.shift.y+=6*punch;
                q.lean=7+18*force-14*close;q.eye=.55f*punch;
                q.wind=6+13*punch-11*close;q.free=-16;
                front=27+7*punch;rear=27+6*close;
            }
            q.lean+=roll*.10f;
            q.look=-q.lean*(high?.52f:.78f)+q.eye*11.2f+chin*.13f;
            if(down)q.look-=4*M.Smooth((frame-2.9f)/2.4f);
            if(!leap&&!wall){
                float draw=close*(dash?.24f:.42f);
                q.left=new V(-M.Mix(rear,20,draw),0);q.right=new V(M.Mix(front,23,draw),0);
                q.lt=dash?17*thrust:high?4*force:8*thrust;q.rt=-3*(1-close);
            }
            // Handover hint only. DriveHand solves the displayed arm below.
            q.angle=wall?165:down?65:high?-70:9;
            q.grip=wall?new V(-33,8):new V(27,11);
        }
        // The blade may have a calibrated world-space end on the *first*
        // frame. Ease the elbow from its current bend, never the attack clock.
        void FenceArm(Input u,bool init,float dt,float la,float lb){
            int path=u.clip.route;
            if(u.clip.wheel!=null){WheelArm(u,init,dt,la,lb);return;}
            if(u.clip.curve!=null){CrestArm(u,init,dt,la,lb);return;}
            if(u.clip.Paired){SweepArm(u,la,lb);return;}
            if(u.clip.Directed){DirectedArm(u,la,lb);return;}
            V plain=u.clip.Target(u.frame,new Reach());
            V line=plain-shoulder;
            float close=1-M.Smooth((line.Mag-101)/84);
            float bias=28+32*close,inner=4;
            if(path==4||path==5){
                // Bend in the preparation and trail the tip on the way out.
                // At contact, straighten both links along the impact axis.
                float press=M.Smooth((u.frame-.55f)/1.51f)*(1-M.Smooth((u.frame-2.05f)/1.1f));
                bias=(1-press)*(10+18*close+6*diveSide);
                inner=(1-press)*(6-10*counter);
            }
            if(path==6){bias=-8-22*close;inner=-2;}
            if(path==9){bias=12-24*counter+53*(1-thrust);inner=4-8*counter;}
            float alpha=line.Bearing+bias;
            if(!init){
                bool entered=before.clip!=u.clip||u.frame+.25f<before.frame;
                float ease=M.Response(dt,entered?(path==6?99:39):87);
                // In a chain keep the previous elbow as the entry tangent.
                alpha=M.Turn(upperBend,alpha,ease);
            }
            upperBend=alpha;
            elbow=shoulder+V.Ray(alpha,la);
            foreBend=(plain-elbow).Bearing+inner;
            wrist=elbow+V.Ray(foreBend,lb);
            actualGoal=u.clip.Target(u.frame,u.gear);
            blade=(plain-wrist).Bearing;
            lengthMemory=(plain-wrist).Mag;
        }
        void FinishStroke(ref Style q,Act a,bool leap,bool move){
            // Open the guard into the walk / fall without first returning
            // to full rest. A re-strike can interrupt any part of this path.
            // These strokes already return to the sampled flight pose or
            // standing guard. Do not add a second step or tug the hem again.
            if(followPose&&(jump.free||a==Act.Rest&&!leap))return;
            float t=M.Sat((.20f-hold)/.20f);
            if(jump.free){
                // The point is already coming out of a slash. Fold the elbow
                // toward a moving airborne target, never a standing hold.
                float duration=jump.crest==Crest.Wanderer?.118f:jump.crest==Crest.Hunter?.142f:
                    jump.crest==Crest.Beast?.106f:jump.crest==Crest.Rage?.096f:jump.crest==Crest.Shaman?.164f:
                    jump.crest==Crest.Architect?.121f:jump.crest==Crest.Witch?.157f:jump.crest==Crest.Seafarer?.139f:.183f;
                float ret=Ramp(t*.20f,.015f,duration);
                if(!directReturn){
                    q.grip=V.Mix(new V(27,11),q.grip,ret);
                    q.carry*=ret;
                }
                q.free-=4*(1-ret);
                return;
            }
            float mix=M.Smooth((t-.17f)/.79f);
            bool high=lastPath==3||lastPath==17||lastPath==20;
            float tilt=high?-4:lastPath==2?2:lastPath==1?20:lastPath==7||lastPath==8?7:14;
            if(q.carry>0&&!directReturn){
                q.angle=M.Mix(tilt+(leap?0:3),q.angle,mix);
                q.grip=V.Mix(new V(23,13),new V(11,28),mix);
                // Keep a level fencing grip while the forearm comes down.
                // Relax the palm only when the pommel clears the skirt hand.
                q.carry*=M.Smooth((t-.37f)/.63f);
            }
            if(a==Act.Rest&&!leap){
                float weight=1-M.Smooth((t-.04f)/.76f);
                q.left.x-=8*weight;q.right.x+=12*weight;
                q.shift.y+=3*weight;q.lean+=3*weight;q.look-=2*weight;
                q.open*=1-.68f*weight;
            }
            if(move)q.wind+=3*(1-mix);
        }
    }
}
