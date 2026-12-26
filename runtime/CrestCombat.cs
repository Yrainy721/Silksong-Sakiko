using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        Stroke edge;
        float sleevePitch,elbowBias,reachTwist;
        bool coverSteel,leavingCrest;
        internal float EdgeWeight {get{return edge.pressure;}}
        // t is expressed in the effect's cells. Let the shoulders lead
        // the wrist, then let cloth and hair continue through the stop.
        static float Ramp(float t,float a,float b){return M.Smooth((t-a)/(b-a));}
        static float Accent(float t,float a,float b,float c){return Ramp(t,a,b)*(1-Ramp(t,b,c));}
        // Hunter body pressure from the original two strokes. The new
        // blade knots describe projection and reach, not leg travel.
        static readonly float[] hunterFirst={
            .58f,1, 1,.88f, 1.36f,.57f, 1.83f,.75f, 2.26f,.86f, 2.63f,.51f, 3.21f,.05f, 3.64f,0};
        static readonly float[] hunterSecond={
            .96f,1, 1.5f,.71f, 2.04f,.85f, 2.39f,.83f, 2.73f,.45f, 3.24f,.05f, 3.75f,0};
        static float HunterPressure(float tick,bool alt){
            float[] p=alt?hunterSecond:hunterFirst;
            if(tick<=p[0])return p[1];
            for(int i=2;i<p.Length;i+=2)
                if(tick<=p[i])return M.Mix(p[i-1],p[i+1],Ramp(tick,p[i-2],p[i]));
            return 0;
        }
        void CrestFight(ref Style q,Input u,bool air){
            Clip c=u.clip;
            edge=c.curve.Sample(c,u.frame,u.gear);
            if(c.crest==Crest.Shaman)MoonArc.Guide(c,u.gear,ref edge,air);
            if(c.BriarCut)BriarArc.Guide(c,u.gear,ref edge);
            bool reaper=c.crest==Crest.Reaper;
            float t=edge.tick,force=edge.pressure;
            int path=c.route;
            if(!c.Earlier&&c.crest==Crest.Hunter&&(path==1||path==2))force=HunterPressure(t,path==2);
            lastPath=path;counter=path==2?1:0;
            thrust=force;turnChest=0;
            coverSteel=path==3||path==17||path==9||path==2;
            reachTwist=5+6*force;elbowBias=5;sleevePitch=49;
            // The active hand stays on the white rapier. The opposite hand
            // follows the raised hem, even when the shoulder goes behind us.
            q.carry=0;q.open=0;q.free=-7-6*force;
            q.wind=6+10*force;q.flare=7+7*force;q.lift=4+5*force;
            q.shift=new V(1,air?-3:3);q.eye=0;q.skew=0;
            q.grip=new V(27,12);q.angle=9;
            if(u.score.Cut(c)){StrikeFinale(ref q,u);return;}
            if(c.Expansion){FinalStroke(ref q,u,air);return;}
            if(c.NewStyle){Flourish(ref q,u,air);return;}
            float front=25,rear=23;
            if(path==1||path==2){
                bool alt=path==2;
                float sign=alt?-1:1;
                if(reaper){
                    // Follow the shoulder-led cut with a rising return from
                    // under the guard. Use the same wrist for both strokes.
                    float gather=Accent(t,-.3f,1.55f,3.48f);
                    float sweep=Ramp(t,1.57f,4.84f);
                    float returnToGuard=Ramp(t,5,7.75f);
                    float push=Accent(t,1.72f,4.01f,7.18f);
                    float brake=sweep*(1-returnToGuard);
                    float across=Ramp(-edge.plain.x,-104,44);
                    thrust=M.Sat(.68f*force+.32f*push);
                    turnChest=alt?brake:.87f*gather;
                    q.shift.x=2-7*gather+14*push+3*brake;
                    q.shift.y+=alt?8*gather-5*push:2*gather+8*push;
                    q.lean=4+(alt?9:-13)*gather+(alt?5:18)*push+sign*4*brake;
                    q.skew=sign*(-19*gather+17*brake);
                    q.eye=sign*(-.84f*gather+.66f*brake);
                    q.free-=6*gather+4*brake;
                    q.wind=5-9*gather+22*push+8*brake;
                    q.flare+=7*gather+7*brake;q.lift+=6*brake;
                    front=28+14*push+4*brake;rear=27+10*push;
                    reachTwist=5-9*gather+10*push;
                    sleevePitch=alt?52+37*gather-35*push:42+102*across-23*push;
                    elbowBias=sign*(7-11*brake);
                    coverSteel=!alt||edge.plain.y<0;
                    if(air){
                        q.left=new V(-32-18*push,23+13*push-6*gather);
                        q.right=new V(16+13*push,20+19*gather+6*brake);
                        q.lt=17+22*push;q.rt=8-19*gather-12*brake;
                    }
                }else{
                    // The Hunter crosses the outer rim in cell 0. Track the tail
                    // through the camera and recover on a smaller ellipse.
                    float through=Ramp(t,.24f,2.32f)*(1-Ramp(t,2.39f,4.35f));
                    float reach=1-Ramp(t,.24f,1.97f);
                    float gather=Accent(t,2.39f,3.49f,4.92f);
                    float sweep=Pulse(t/2.41f);
                    thrust=M.Sat(.67f*force+.33f*reach);turnChest=alt?1-gather*.65f:through;
                    q.shift.x=1+11*reach-4*through+3*gather;
                    q.shift.y+=alt?6*reach-4*through:3*reach+7*through;
                    q.lean=3+12*reach+sign*10*sweep+(alt?-10:4)*through;
                    q.skew=sign*(14*reach-18*through+6*gather);
                    q.eye=sign*(.17f+.72f*through);
                    q.wind=8+16*reach-sign*8*through;
                    q.free-=5*through;q.lift+=4*through;q.flare+=7*sweep;
                    front=29+10*reach+5*through;rear=25+7*through;
                    reachTwist=5+7*reach-9*through;
                    sleevePitch=(alt?54:17)+(alt?77:122)*through+(alt?-28:34)*gather;
                    elbowBias=sign*(-6+10*through);
                    if(air){
                        q.left=new V(-33-(alt?9:15)*reach,23+(alt?13:6)*through);
                        q.right=new V(17+11*reach-6*through,21+(alt?5:16)*reach);
                        q.lt=22+15*reach;q.rt=8-15*through;
                    }
                }
            }else if(path==3){
                // Scythe starts BEHIND the near shoulder and sweeps upward.
                // Hunter travels the other way, catching the rear sliver
                // only after the point has passed the crown.
                float rearward=reaper?1-Ramp(t,4.46f,6.87f):Accent(t,1.28f,3.32f,5.85f);
                float rise=reaper?Accent(t,1.67f,4.24f,6.71f):Accent(t,-.47f,1.98f,3.78f);
                float tail=reaper?Accent(t,4.6f,5.73f,7.93f):Accent(t,2.28f,3.78f,5.81f);
                float coil=reaper?1-Ramp(t,.76f,3.83f):1-Ramp(t,.21f,1.74f);
                turnChest=rearward;
                q.shift.x=-2-7*rearward-3*rise+5*tail;
                q.shift.y+=6*coil-7*rise+3*tail;
                q.lean=-3-(reaper?17:12)*rise-9*rearward+6*tail;
                q.eye=-(.21f+.65f*coil+1.17f*rise+.33f*tail);
                q.skew=(reaper?-1:1)*(14*coil-16*tail);
                q.wind=5-12*rearward+10*tail;q.free=-10-6*rise;
                q.lift+=6*tail-5*rise;q.flare+=6*rise;
                front=24+10*rise+4*rearward;rear=25+7*rearward;
                reachTwist=6-10*rearward+(reaper?5:12)*rise;
                sleevePitch=reaper?42+104*rearward+16*rise:37+106*rearward+10*rise;
                elbowBias=reaper?-7+10*rise:9-13*tail;
                q.angle=-63;
                if(air){
                    q.left=new V(-29-12*tail,19+9*coil-8*rise);
                    q.right=new V(21-11*rise,20+23*rise+9*tail);
                    q.lt=19+13*rise;q.rt=10+8*rise-7*tail;
                }
            }else if(c.DownCut){
                diveSide=1;
                bool stab=!reaper||c.name=="DownSpike Old";
                if(stab){
                    // A held diagonal, not a cyclic slash. The skirt, elbow
                    // and feet reach the same state before the section loops.
                    float drive=Ramp(u.frame,-.37f,1.36f);
                    q.shift=new V(5+5*drive,-3+7*drive);
                    q.lean=13+14*drive;q.skew=13-20*drive;q.eye=1.23f;
                    q.free=-12-7*drive;q.wind=14+10*drive;q.flare=14+12*drive;q.lift=10+11*drive;
                    q.left=new V(-41-14*drive,31+9*drive);q.right=new V(15,16-5*drive);
                    q.lt=28+11*drive;q.rt=8-13*drive;
                    sleevePitch=52+9*drive;elbowBias=-4*(1-drive);
                    reachTwist=6+6*drive;
                }else{
                    float end=path==13?4:3;
                    float pull=1-Ramp(t,.12f,1.82f),press=Accent(t,.37f,1.98f,3.53f);
                    float turn=Ramp(t,1.6f,end)*(1-Ramp(t,end,end+2.34f));
                    float returnToGuard=Ramp(t,end,end+2.77f);
                    float side=pull-turn;
                    q.shift=new V(2+7*side+3*press,-5-5*pull+12*press+6*turn);
                    q.lean=5-10*pull+25*press+10*turn;
                    q.skew=21*side-10*press;q.eye=.17f+1.3f*(1-returnToGuard);
                    q.wind=9+9*side+15*press;q.free=-8-11*press-6*turn;
                    q.flare=8+9*pull+16*press+16*turn;q.lift=6+10*press+12*turn;
                    q.left=new V(-30-25*press-8*turn,22+15*press+10*turn);
                    q.right=new V(15+12*turn+6*side,16+21*pull-8*press+12*turn);
                    q.lt=20+16*press+9*turn;q.rt=9-22*pull+11*turn;
                    turnChest=turn;sleevePitch=53-28*pull+30*press+76*turn;
                    elbowBias=-5*side;reachTwist=6+7*pull-10*turn;
                    coverSteel=edge.plain.y<0;
                }
                q.angle=68;
            }else if(path==6){
                // Lock both boots to the wall; compensate the render offset
                // in the hand solve so it cannot add free blade reach.
                float wind=reaper?Accent(t,-.51f,1.97f,3.71f):0;
                float hit=reaper?Accent(t,1.61f,4.22f,6.99f):1-Ramp(t,.33f,2.93f);
                q.shift=new V(-4-8*hit,1-5*wind+4*hit);
                q.lean=-6-16*hit;q.skew=-13*wind+11*hit;
                q.wind=-8-14*hit;q.flare=9+6*hit;q.free=-13;
                q.left=new V(40,14+6*hit);q.right=new V(43,34-4*hit);
                q.lt=NearWallPitch;q.rt=FarWallPitch;
                q.angle=161;q.grip=new V(-29,12);
                sleevePitch=137+30*wind+15*hit;elbowBias=-6;reachTwist=-4*hit;
                coverSteel=reaper;
            }else if(path==7){
                float hit=reaper?Accent(t,-1.05f,1.13f,4.22f):1-Ramp(t,.65f,3.77f);
                float brake=Ramp(t,1.54f,reaper?4.41f:3.79f);
                float drive=.58f*force+.42f*hit;
                thrust=drive;
                q.shift=new V(4+14*drive+3*hit,(air?-1:5)+(reaper?10:6)*drive+3*brake);
                q.lean=10+(reaper?16:19)*drive+3*hit;
                q.skew=(reaper?16:9)*hit-10*brake;
                q.eye=reaper?.59f*hit:-.16f*hit;
                q.wind=13+23*drive+7*brake;q.flare+=7*hit;q.lift+=4*brake;
                q.free=-9-10*drive;front=26+23*drive+4*brake;rear=32+22*drive;
                sleevePitch=(reaper?28:17)+(reaper?28:25)*brake;
                elbowBias=reaper?4-9*brake:-5+6*brake;reachTwist=6+10*drive;
                if(air){
                    q.left=new V(-41-16*drive,26+8*drive);q.right=new V(25+9*drive,24-13*drive);
                    q.lt=32+9*drive;q.rt=-11;
                }
            }else if(path==17){
                // The rising run finisher has its own arc, distinct from
                // both the low dash stab and the rear up-cut.
                float scoop=1-Ramp(t,0,2.1f),rise=Ramp(t,.38f,3.79f),settle=Ramp(t,4,6);
                float open=rise*(1-settle);
                q.shift=new V(4+11*scoop+5*open,(air?-2:4)+9*scoop-11*open);
                q.lean=6+19*scoop-17*open;
                q.eye=.71f*scoop-1.38f*open;q.skew=14*scoop-16*open;
                q.free=-9-8*force;q.wind=10+18*scoop+8*open;
                q.flare+=9*open;q.lift+=7*open;
                front=30+12*scoop;rear=28+14*scoop;
                sleevePitch=30+31*scoop-27*open;elbowBias=4-10*open;
                reachTwist=9+7*force;q.angle=-50;
                if(air){
                    q.left=new V(-36-14*scoop,29-12*open);q.right=new V(21-9*open,17+27*open);
                    q.lt=31-18*open;q.rt=-11+22*open;
                }
            }else if(path==9){
                float load,drive,second,finish;
                if(reaper){
                    load=Accent(t,-6.9f,-1.91f,1.35f);
                    drive=Accent(t,-1.5f,2.53f,6.47f);
                    finish=Accent(t,2,4.04f,7.31f);
                    second=0;
                    float behind=Ramp(-edge.plain.x,-81,112);
                    turnChest=behind;
                    sleevePitch=46+115*behind-31*drive+11*finish;
                    elbowBias=-7*behind+8*drive;reachTwist=6-11*behind+10*drive;
                    q.skew=-23*load+20*drive-7*finish;
                    q.lean=-14*load+22*drive+9*finish;
                    q.eye=-1.1f*load-.69f*drive+.87f*finish;
                }else{
                    load=Accent(t,-.8f,1.91f,3.55f);
                    float first=Accent(t,2.17f,3.81f,5.97f);
                    second=Accent(t,5.64f,7.03f,9.31f);
                    drive=first+second;finish=Accent(t,7.12f,8.85f,11.51f);
                    counter=Ramp(t,5,7);turnChest=second;
                    sleevePitch=47-35*first-27*second+11*load;
                    reachTwist=5+12*first+10*second;elbowBias=-4*first+6*second;
                    q.skew=-9*load+14*first-16*second+5*finish;
                    q.lean=5-9*load+18*first+12*second-6*finish;
                    q.eye=-.67f*load+.42f*first-.54f*second;
                }
                thrust=M.Sat(.47f*force+.53f*drive);
                q.shift.x=1-6*load+16*drive+3*finish;
                q.shift.y+=5*load+7*drive-5*second+3*finish;
                q.wind=7-6*load+25*drive+6*finish;
                q.free=-9-7*load-9*drive;q.flare+=5*load+8*drive;q.lift+=6*finish;
                front=29+16*drive+6*finish;rear=29+12*drive+5*load;
                if(air){
                    q.left=new V(-27-19*drive,21+8*load+11*drive);
                    q.right=new V(17+12*drive,16+15*load+12*second);
                    q.lt=25+10*drive;q.rt=8-15*drive;
                }
            }
            // Only the torso borrows the source character's authored accents.
            // Keep the hand, point and time independent of the source clip.
            float sample=M.Clamp(3+9*thrust+4*turnChest,0,39);
            float[] body=counter>.5f?data.combat:data.attack;
            q.lean+=.10f*M.Clamp(Sample(body,sample,5,12),-16,16);
            q.look=-q.lean*(path==3||path==17?.54f:.76f)+q.eye*10.8f+
                .12f*M.Clamp(Sample(body,sample,8,12),-15,15);
            if(!air&&path!=6&&!c.DownCut){
                float gather=Ramp(u.frame/c.Count,.72f,1);
                q.left=new V(-M.Mix(rear,20,gather),0);q.right=new V(M.Mix(front,22,gather),0);
                q.lt=(path==7?17:9)*thrust;q.rt=-3*(1-gather);
            }
        }
        // A contact can start on the very first sprite. Only the elbow
        // eases from the previous pose. The point is never delayed or
        // filtered by that easing, including a dash cancelled by an up-cut.
        void CrestArm(Input u,bool init,float dt,float la,float lb){
            V offset=new V(WallShift,0);
            V plain=edge.plain-offset;
            actualGoal=edge.point-offset;
            float top=!u.clip.Classic&&carryOver>0?M.Turn(sleevePitch,entryBend,carryOver):sleevePitch;
            if(!init){
                bool change=u.clip!=before.clip||u.frame+.20f<before.frame;
                float respond=change?(u.clip.route==6?97:73):131;
                top=M.Turn(upperBend,top,M.Response(dt,respond));
            }
            upperBend=top;
            float fold=1-M.Smooth(((plain-shoulder).Mag-48)/71);
            upperSpan=la*(1-.19f*fold);
            bool liftOff=u.score.waiting&&u.score.Cut(u.clip);
            float opening=liftOff?Ramp(u.score.release,0,.045f):1;
            if(liftOff)upperSpan=M.Mix(20.62f,upperSpan,opening);
            bool joining=u.clip.ChainCut&&carryOver>0;
            if(joining)upperSpan=M.Mix(upperSpan,entryUpperSpan,carryOver);
            elbow=shoulder+V.Ray(top,upperSpan);
            V toward=plain-elbow;
            float distance=toward.Mag;
            foreBend=u.clip.MoonCut?MoonForearm(toward.Bearing):
                toward.Bearing+elbowBias*M.Smooth((distance-44)/67);
            if(joining)foreBend=M.Turn(foreBend,entryFore,carryOver);
            if(liftOff){
                // Keep the loaded elbow and glove on frame zero. Straighten
                // the wrist into the strike without delaying the hit point.
                foreBend=M.Turn(leadFore,foreBend,opening);
            }
            // Under the chin both links can point in opposite directions
            // in projection. Shorten the sleeve in depth instead of mirroring
            // the glove or swinging the elbow through the character's face.
            float folded=M.Smooth((Math.Abs(M.Delta(top,foreBend))-117)/55);
            lowerSpan=M.Clamp(distance-36,lb*.44f,lb*(1-.41f*folded));
            if(liftOff)lowerSpan=M.Mix(19.02f,lowerSpan,opening);
            if(joining)lowerSpan=M.Mix(lowerSpan,entryLowerSpan,carryOver);
            wrist=elbow+V.Ray(foreBend,lowerSpan);
            V steel=actualGoal-wrist;
            blade=steel.Bearing;lengthMemory=steel.Mag;
            cutAge=0;
        }

        // No damaging object is used during anticipation or recovery.
        // These poses meet the active wrist at its entry/exit inclination.
        void CrestLink(ref Style q,Input u,bool air){
            Clip c=u.clip;
            bool reaper=c.crest==Crest.Reaper;
            if(c.Expansion){FinalLink(ref q,u,air);return;}
            if(c.NewStyle){NewLink(ref q,u,air);return;}
            string n=c.name;
            float t=M.Sat(u.frame/c.Count),load=M.Smooth(t),left=1-load;
            if(n=="Downspike Recovery")return; // FollowDown inherits the actual exit.
            q.carry=0;q.open=0;
            if(n=="Dash Upper Antic"){
                q.shift=new V(7+5*load,(air?1:6)+7*load);
                q.lean=17+9*load;q.skew=10+5*load;q.eye=.56f*load;
                q.grip=new V(28-10*load,12+18*load);q.angle=15+56*load;
                q.wind=17+7*load;q.flare=11+7*load;q.lift=7;q.free=-11-7*load;
                if(!air){q.left=new V(-43,0);q.right=new V(41,0);q.lt=14;}
            }else if(n=="Dash Upper Recovery"){
                q.shift=new V(3*left,(air?-3:3)-7*left);
                q.lean=4-14*left;q.eye=-.96f*left;q.skew=-13*left;
                q.wind=8+11*left;q.lift=6+8*left;q.flare=7+10*left;q.free=-7-8*left;
                q.angle=16-57*left;q.grip=new V(27,13-24*left);
                if(!air){q.left=new V(-20-13*left,0);q.right=new V(22+9*left,0);}
                else{q.left.x-=9*left;q.right.y+=18*left;}
            }else if(n=="Dash Attack Recover"){
                q.shift=new V(3+9*left,(air?-1:5)+6*left);
                q.lean=7+14*left;q.eye=.23f*left;q.skew=-8*left;
                q.wind=11+18*left;q.lift=5+7*left;q.free=-8-7*left;q.flare=7+10*left;
                q.grip=new V(24+10*left,12);q.angle=(reaper?16:9)+7*load;
                if(!air){q.left=new V(-25-20*left,0);q.right=new V(27+15*left,0);q.lt=11*left;}
            }else if(n.StartsWith("Dash Attack Antic",StringComparison.Ordinal)){
                float ready=M.Smooth(.23f+.77f*t);
                q.shift=new V(2+4*ready,(air?1:6)+6*ready);
                q.lean=14+8*ready;q.skew=-11*ready;q.eye=-.28f*ready;
                q.wind=20+9*ready;q.flare=9+6*ready;q.lift=7;q.free=-8-6*ready;
                q.angle=(reaper?14:5)+7*left;q.grip=new V(12+9*ready,16-4*ready);
                if(!air){q.left=new V(-33-9*ready,0);q.right=new V(24+11*ready,0);q.lt=12;}
            }else{
                bool high=n=="DownSpike Antic"&&reaper;
                bool wide=n=="v3 Down Slash Antic";
                q.shift=new V(3*load,-3-6*load);
                q.lean=(high?-12:wide?-8:12)*load;q.eye=1.1f*load;
                q.skew=(wide?20:12)*load;
                q.angle=M.Mix(15,high?-55:wide?-4:61,load);
                q.grip=new V(19+9*load,15+(high?-33:wide?-9:12)*load);
                q.wind=9+6*load;q.free=-7-9*load;q.lift=7+5*load;q.flare=10+10*load;
                q.left=new V(-31-9*load,23+9*load);
                q.right=new V(14,19+(high||wide?15:-4)*load);
                q.lt=22+8*load;q.rt=5-16*load;
            }
            q.look=-.71f*q.lean+q.eye*9;
        }
    }
}
