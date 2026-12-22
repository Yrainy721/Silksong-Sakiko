using System;

namespace Sakiko.Live {
    // Original Wanderer body timing (2.3.0). An earlier blade entry
    // must not shorten the stance or feed FX time into the hips.
    internal struct PairBeat {
        public readonly float turn,returning,drive;
        public PairBeat(bool low,float frame){
            float end=low?2.22f:2.81f,ready=low?3.95f:4.56f;
            float t=M.Sat(frame/end);
            // The second trail holds its leading edge longer. Pass through
            // the narrow view of the blade briskly, then brake at the rim.
            float phase=t*M.Mix(low?.52f:.36f,1,t);
            returning=.5f-.5f*M.Cos(.5f*M.Sat((frame-end)/(ready-end)));
            turn=(.5f-.5f*M.Cos(.5f*phase))*(1-returning);
            drive=1-M.Smooth((t-.12f)/.88f);
        }
    }
    // Sword-only timing. The stripe may advance independently of the body.
    internal struct CutSweep {
        readonly Clip clip;
        readonly float settle;
        public readonly float turn,returning,drive,entry;
        public CutSweep(Clip c,float frame){
            clip=c;
            bool low=c.route==1;
            if(c.Classic){
                PairBeat original=new PairBeat(low,frame);
                turn=original.turn;returning=original.returning;drive=original.drive;
                entry=1;settle=low?0:M.Smooth((frame-4.56f)/(c.Count-4.56f));
                return;
            }
            float end=low?2.22f:2.81f,reach=low?.76f:.83f;
            // The outer edge is already painted in the first cell. Move
            // through the missing quarter-turn *inside* that cell.
            entry=M.Sat(frame/reach);
            float t=M.Sat((frame-reach)/(end-reach));
            float stop=M.Sat((frame-end)/((low?3.97f:4.64f)-end));
            returning=M.Smooth(stop);
            turn=(.5f-.5f*M.Cos(.5f*t))*(1-returning);
            settle=low?0:M.Smooth((frame-4.02f)/.93f);
            drive=(.54f+.46f*M.Smooth(entry))*(1-M.Smooth(t));
        }
        public V Aim(Reach gear){
            Mark[] k=clip.keys;
            bool low=clip.route==1;
            V a=k[0].Aim(gear);
            if(entry<1){
                // Bezier tangent at the leading edge points into the next
                // quadrant. A longer needle grows outwards from the same hand.
                V diff=a-k[0].goal;
                V origin=low?new V(-24,-106):new V(-42,64);
                V near=low?new V(94,-100):new V(85,85);
                V rim=new V(a.x,low?-48:66);
                float t=entry,b=1-t;
                return origin*(b*b*b)+(near+diff*.54f)*(3*b*b*t)+rim*(3*b*t*t)+a*(t*t*t);
            }
            if(returning>0){
                V e=V.Mix(k[2].goal,k[3].goal,returning);
                e.y+=clip.Classic?(low?20:-12)*4*returning*turn:(low?13:-24)*4*returning*(1-returning);
                return settle>0?V.Mix(e,k[4].goal,settle):e;
            }
            V band=k[1].Aim(gear),tail=k[2].goal;
            return V.Mix(a,tail,turn)+(band-(a+tail)*.5f)*(4*turn*(1-turn));
        }
    }
    internal sealed partial class Motion {
        PairBeat beatPair;
        CutSweep cut;
        int cutExit;
        float lowerSpan,upperSpan,cutAge;
        public float CupWeight {get{
            return (attacking&&(before.clip.curve!=null||before.clip.wheel!=null||lastPath==1||lastPath==2||lastPath==3||lastPath==7||lastPath==8)||cutExit!=0||current.ring>0)?
                1-M.Smooth((lengthMemory-37)/29):0;
        }}
        public bool BelowChin {get{
            if(attacking&&Basic(before.clip)&&!before.clip.Classic&&before.clip.crest!=Crest.Reaper)return BehindLocks;
            if(attacking)return before.clip.curve!=null||before.clip.wheel!=null?coverSteel:lastPath==2||lastPath==3;
            if(leavingCrest&&cutExit!=0)return (coverSteel||Math.Abs(blade)>90)&&blade< -12;
            return (cutExit==2||cutExit==3)&&blade< -15;
        }}
        // A cancel can arrive at the far end of the sweep. Keep its elbow
        // on the same side of the shoulder until the point comes forward.
        // Only the render pose follows through. Player motion is immediate.
        void ReleaseCut(float dt,float original,ref float top,ref float la,ref float lb){
            cutAge+=dt;
            float behind=M.Smooth((Math.Abs(blade)-33)/42);
            float side=M.Smooth((Math.Abs(blade)-65)/80);
            float rear=M.Mix(cutExit==1?69:102,cutExit==1?136:123,side);
            float rate=M.Response(dt,M.Mix(21,35,M.Smooth(cutAge/.10f)));
            top=M.Turn(upperBend,M.Turn(top,rear,behind),rate);
            la=upperSpan=M.Mix(upperSpan,la,rate);
            lb=lowerSpan=M.Mix(lowerSpan,lb*(1-.46f*behind*(1-side)),rate);
            float length=M.Mix(original,40+30*side,behind);
            lengthMemory=M.Mix(lengthMemory,length,M.Response(dt,34));
            if((cutAge>=.084f&&behind==0&&lengthMemory>.92f*original)||cutAge>=.21f)cutExit=0;
        }
        void SweepArm(Input u,float la,float lb){
            bool low=u.clip.route==1;
            V plain=cut.Aim(new Reach());
            float previousUpper=upperBend;
            // Keep the elbow on one branch. As the point crosses the camera
            // axis, the glove approaches the elbow in projection, never inverts.
            float back=cut.turn;
            float side=M.Smooth((back-.18f)/.75f);
            float into=1-M.Smooth(Math.Abs(plain.x-shoulder.x)/109f);
            // Lead with the same elbow coming above and below the head.
            float start=u.clip.Classic?(low?16+37*cut.returning:59-45*cut.returning):
                M.Mix(low?-48:105,low?16:59,M.Smooth(cut.entry));
            upperBend=M.Mix(start,low?136:123,side);
            if(low)upperBend-=22*into;else upperBend+=10*into;
            if(!u.clip.Classic){
                if(carryOver>0)upperBend=M.Turn(upperBend,entryBend,carryOver);
                else if(started)upperBend=M.Turn(previousUpper,upperBend,M.Response(u.dt,128));
            }
            upperSpan=la*(1+(low?-.36f:.09f)*into);
            elbow=shoulder+V.Ray(upperBend,upperSpan);
            V toward=plain-elbow;
            float bend=low?-6:9;
            foreBend=toward.Bearing+bend*M.Smooth((toward.Mag-48)/67);
            float span=M.Clamp(toward.Mag-37,lb*.43f,lb);
            lowerSpan=span;cutAge=0;
            wrist=elbow+V.Ray(foreBend,span);
            actualGoal=cut.Aim(u.gear);
            V aim=u.clip.Classic?plain:actualGoal;
            blade=(aim-wrist).Bearing;
            lengthMemory=(aim-wrist).Mag;
        }
    }
}
