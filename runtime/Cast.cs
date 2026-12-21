using System;
namespace Sakiko.Live {
    internal sealed partial class Motion {
        // This is a player pose, despite its unrelated clip name. Let the
        // elbow catch the weight of the returned blade, then match Air or Idle.
        void ReturnFromLine(ref Style q,Input u,bool sky,float rise,float speed){
            float f=u.frame;
            float draw=1-M.Smooth((f-.2f)/3.55f);
            float check=Pulse((f+.12f)/4.8f);
            float rush=M.Sat(speed/15);
            if(sky){
                q.carry=1;
                q.angle=16+3*rise-4*rush;q.armTop=116+5*rise-6*rush;q.armLow=107+9*rise-8*rush;
                q.left+=new V(-8*draw,9*check);q.right+=new V(6*check,6*draw);
                q.lt+=11*draw;q.rt-=8*check;
            }else{
                Carry(ref q,0,0,0);
                q.left=new V(NearSole-13*draw,0);q.right=new V(FarSole+12*draw,0);
                q.open=1-draw;
            }
            q.armTop-=55*draw;q.armLow-=76*draw+9*check;
            q.angle=M.Turn(q.angle,6+9*check,draw);
            q.shift+=new V(4*draw,3*check);
            q.lean+=12*draw-7*check;q.look+=-8*draw+4*check;
            q.wind+=11*draw;q.free-=5*check;q.flare+=8*draw;q.skew-=6*check;
            if(rushReturn){
                q.armTop-=27*draw;q.armLow-=19*draw;
                q.angle=M.Turn(q.angle,2,draw);
                q.shift.x+=3*draw;q.lean+=7*draw;q.wind+=5*draw;
            }
        }
        // Hero_Hornet contains a separate needle and a separate thread. Only
        // the three owner-specific renderers in Flight.cs can take the blade.
        void ThrowLine(ref Style q,Input u,bool sky){
            string n=u.clip.name;
            bool hook=n.StartsWith("Harpoon ",StringComparison.Ordinal);
            bool antic=n.Contains("Antic"),catching=n.Contains("Catch");
            bool back=n=="Harpoon Catch Back",dash=n=="Harpoon Dash";
            float f=u.frame,progress=f/u.clip.Count;
            float tension=0,send=0,pull=0,returning=0;
            if(antic){
                // The guard lifts and the point stays on the throwing side.
                // Loosen the front knee before the elbow opens.
                tension=Pulse((progress+.12f)/1.07f);
                send=M.Smooth((progress-.61f)/.39f)*.62f;
                q.carry=1-M.Smooth((progress+.16f)/.92f);
                q.armTop=112+10*tension;q.armLow=87-23*tension;
            }else if(catching){
                // Catch Back is already mirrored by the game transform.
                returning=M.Smooth((progress+.03f)/.85f);
                send=1-returning;pull=(hook?.86f:.42f)*send;
                tension=Pulse(progress)*.48f;
            }else if(dash){
                // One held key. Do not restart the throw as that key repeats.
                send=pull=1;
            }else{
                send=.62f+.38f*M.Smooth((f+.12f)/.73f);
                // NeedleThrow Throwing loops from cell 1, so finish reaching
                // by the end of cell 0 and hold the palm over the thread.
                pull=hook?M.Smooth((f-1.05f)/1.92f):.36f*M.Smooth(f);
            }
            float tug=back?-.24f*pull:pull;
            q.shift=new V(-5*tension+6*send+3*tug,(sky?-2:5)+3*tension+(sky?-1:4)*send);
            q.lean=-9*tension+14*send+(dash?17:8)*tug-3*returning;
            q.look=-q.lean*.73f-2*tension;q.eye=-.19f*send;
            q.free=-9-12*send-6*pull;q.skew=5*tension-9*send+6*pull;
            q.flare=6+7*send+6*pull;q.wind=5-7*tension+12*send+17*tug;
            q.lift=2+5*send+4*pull;
            q.angle=10-26*tension-9*send-3*pull+10*returning;
            q.grip=new V(15-6*tension+23*send-4*pull,19-10*tension-9*send+6*pull);
            if(!sky){
                q.left=new V(-22-9*send,0);q.right=new V(14+18*send+6*tension,0);
                q.lt=8*send;q.rt=-6*tension;
            }else{
                q.left=new V(-32-16*send-5*pull,20+12*send-3*tension);
                q.right=new V(21+6*send-9*pull,24-11*send+16*pull+5*tension);
                q.lt=23+14*send;q.rt=9+17*pull-17*send;
            }
        }
    }
}
