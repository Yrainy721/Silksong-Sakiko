using System;

namespace Sakiko.Live {
    // One clock for the point, hilt, shoulder and follow-through. The 4/5
    // tk2d cells are 40 ms each. Keep the fractional part of the final cell.
    internal struct CutSweep {
        readonly Clip clip;
        readonly float settle;
        public readonly float turn,returning,drive;
        public CutSweep(Clip c,float frame){
            clip=c;
            bool low=c.route==1;
            float end=low?2.22f:2.81f,ready=low?3.95f:4.56f;
            float t=M.Sat(frame/end);
            // The second trail holds its leading edge longer. Pass through
            // the narrow view of the blade briskly, then brake at the rim.
            float phase=t*M.Mix(low?.52f:.36f,1,t);
            returning=.5f-.5f*M.Cos(.5f*M.Sat((frame-end)/(ready-end)));
            turn=(.5f-.5f*M.Cos(.5f*phase))*(1-returning);
            settle=low?0:M.Smooth((frame-ready)/(c.Count-ready));
            drive=1-M.Smooth((t-.12f)/.88f);
        }
        public V Aim(Reach gear){
            Mark[] k=clip.keys;
            if(returning>0){
                // The elbow folds in first. The point comes back on a smaller
                // ellipse and is already forward for the next attack.
                V e=V.Mix(k[2].goal,k[3].goal,returning);
                e.y+=(clip.route==1?20:-12)*4*returning*turn;
                return settle>0?V.Mix(e,k[4].goal,settle):e;
            }
            V a=k[0].Aim(gear),b=k[1].Aim(gear),c=k[2].goal;
            return V.Mix(a,c,turn)+(b-(a+c)*.5f)*(4*turn*(1-turn));
        }
    }
    internal sealed partial class Motion {
        CutSweep cut;
        int cutExit;
        float lowerSpan,upperSpan,cutAge;
        public float CupWeight {get{
            return (attacking&&(lastPath==1||lastPath==2||lastPath==3||lastPath==7||lastPath==8)||cutExit!=0||current.ring>0)?
                1-M.Smooth((lengthMemory-37)/29):0;
        }}
        public bool BelowChin {get{return attacking?lastPath==2||lastPath==3:(cutExit==2||cutExit==3)&&blade< -15;}}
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
            // Keep the elbow on one branch. As the point crosses the camera
            // axis, the glove approaches the elbow in projection, never inverts.
            float back=cut.turn,close=cut.returning;
            float side=M.Smooth((back-.18f)/.75f);
            float into=1-M.Smooth(Math.Abs(plain.x-shoulder.x)/109f);
            // Feed the next starting bend into the end of this stroke.
            // This is also a useful ready position if the player stops.
            float start=low?16+37*close:59-45*close;
            upperBend=M.Mix(start,low?136:123,side);
            if(low)upperBend-=22*into;else upperBend+=10*into;
            upperSpan=la*(1+(low?-.36f:.09f)*into);
            elbow=shoulder+V.Ray(upperBend,upperSpan);
            V toward=plain-elbow;
            float bend=low?-6:9;
            foreBend=toward.Bearing+bend*M.Smooth((toward.Mag-48)/67);
            float span=M.Clamp(toward.Mag-37,lb*.43f,lb);
            lowerSpan=span;cutAge=0;
            wrist=elbow+V.Ray(foreBend,span);
            actualGoal=cut.Aim(u.gear);
            blade=(plain-wrist).Bearing;
            lengthMemory=(plain-wrist).Mag;
        }
    }
}
