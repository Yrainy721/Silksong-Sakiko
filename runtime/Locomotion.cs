using System;
namespace Sakiko.Live {
    internal sealed partial class Motion {
        // Sole centres in the Relax pose, relative to the waist. The near
        // shin slopes outward while both knees face the viewer.
        const float NearSole=-14.626f,FarSole=6.860f;
        static void Carry(ref Style q,float effort,float swing,float lift){
            // Relax starts at 110.3 / 112.6 degrees. Open the near arm a
            // little to clear the skirt. The point leads the step by a few
            // degrees and rises when the torso sinks on landing.
            q.carry=1;
            float pace=M.Sat((effort-.32f)/.68f);
            q.armTop=119.3f+5.2f*swing-7.5f*pace-.21f*lift;
            q.armLow=120.14f+3.5f*swing-18*pace-.55f*lift;
            q.angle=23-4.6f*effort-6*pace-1.65f*swing-.65f*lift;
        }
        // Sole space, +X toward the toe. Gait phase runs heel strike to heel
        // strike on the near foot. Opposite feet follow the same contact law.
        float stridePixels,stance,walkGain,runGain;
        bool collecting,plantLeft,steppingCut;
        float stoppingTime;
        Style lastStride;
        static void ShoePath(float p,float length,float contact,float height,float pitch,
                             float toeLift,float kick,out V foot,out float angle) {
            // Constant -worldSpeed on the planted interval. The recovery curve
            // meets the stance with the same position and derivative at both ends.
            float t=M.Sat((p-contact)/(1f-contact));
            float forward=(contact*.5f-p+M.Smooth(t))*length;
            float wave=M.Wave(.5f*t);
            // A running heel rises behind the hip. By the time it passes
            // underneath the body the boot is already extending to land.
            // Both curves have zero height and slope at each ground contact.
            float cos=M.Cos(.5f*t),back=1f+.83f*cos;
            float up=height*wave*wave*M.Mix(1f+.28f*cos,.68f*back*back,kick);
            if(p<contact) {
                angle=-toeLift*(1-M.Smooth(p/(contact*.20f)))+
                      pitch*.46f*M.Smooth((p/contact-.74f)/.26f);
            }else{
                angle=pitch*(.46f+.54f*M.Smooth(t/.23f))-
                      (pitch+toeLift*1.35f)*M.Smooth((t-.23f)/.56f)+
                       toeLift*.35f*M.Smooth((t-.79f)/.21f);
            }
            foot=new V(forward,up);
        }
        void Stride(Act mode,float speed,float dt,bool entry,bool turn,float signedVelocity){
            bool slow=mode==Act.Walk,fast=mode==Act.Sprint;
            float v=Math.Min(22,speed);
            float len=slow?M.Clamp(101+v*7,93,151):fast?M.Clamp(180+6.8f*v,208,321):M.Clamp(142+v*7,149,236);
            float duty=slow?.53f:fast?.31f:.37f;
            float follow=entry?1:M.Response(dt,19);
            float prevDuty=stance;
            walkGain=M.Mix(walkGain,slow?1:0,follow);
            runGain=M.Mix(runGain,fast?1:0,follow);
            stridePixels=M.Mix(stridePixels,len,follow);
            stance=M.Mix(stance,duty,follow);
            // A horizontal flip retains which boot bears the weight. Reflect
            // the contact phase instead of switching to the other leg.
            if(entry){
                bool left=current.left.y<current.right.y ||
                          current.left.y==current.right.y&&current.left.x>current.right.x;
                float soleX=left?current.left.x+2.6f:current.right.x-2.6f;
                float p=M.Clamp(stance*.5f-soleX/stridePixels,.04f,stance-.03f);
                step=M.Wrap(p+(left?0:.50f));
            }
            else if(turn)step=M.Wrap(stance-step);
            else step=M.Wrap(step+.5f*(stance-prevDuty));
            float advance=dt*v/stridePixels*64f;
            step=M.Wrap(step+(signedVelocity<-.5f?-advance:advance));
        }
        static V Limited(V a,V b,float distance){
            V d=b-a;float length=d.Mag;
            return length>distance?a+d*(distance/length):b;
        }
        static void FlipFeet(ref Style q){
            q.left.x=-q.left.x;q.right.x=-q.right.x;
            q.lt=-q.lt;q.rt=-q.rt;
        }
        static float RollLimit(float a,float b,float amount){
            return a+M.Clamp(b-a,-amount,amount);
        }
        void MatchFootSpeed(ref Style q,float speed,float dt){
            float rate=1.54f+.9f*walkGain-.20f*runGain;
            float d=Math.Max(540f,64*speed*rate)*dt;
            q.left=Limited(current.left,q.left,d);q.right=Limited(current.right,q.right,d);
            float r=dt*(822-388*walkGain+346*runGain);
            q.lt=RollLimit(current.lt,q.lt,r);q.rt=RollLimit(current.rt,q.rt,r);
        }
        void CollectFeet(ref Style q,float dt,bool start,bool stanceTarget){
            if(start){
                lastStride=current;stoppingTime=0;collecting=true;
                plantLeft=current.left.y<current.right.y ||
                      current.left.y==current.right.y&&Math.Abs(current.left.x)<Math.Abs(current.right.x);
            }
            if(!collecting)return;
            stoppingTime+=dt;
            float free=M.Smooth(stoppingTime/.091f);
            float pivot=M.Smooth((stoppingTime-.091f)/.094f);
            float l=plantLeft?pivot:free,r=plantLeft?free:pivot;
            // Stop directly in the stance of this cut, including short
            // rests between successive strikes of a planted combo.
            q.left=V.Mix(lastStride.left,stanceTarget?q.left:new V(NearSole,0),l);
            q.right=V.Mix(lastStride.right,stanceTarget?q.right:new V(FarSole,0),r);
            q.lt=M.Mix(lastStride.lt,stanceTarget?q.lt:0,l);
            q.rt=M.Mix(lastStride.rt,stanceTarget?q.rt:0,r);
            float land=1-M.Smooth(stoppingTime/.049f);
            if(plantLeft)q.left.y*=land;else q.right.y*=land;
            // Ease off the old support only once the free foot has arrived.
            float lift=4.7f*Pulse(pivot);
            float freeLift=4.3f*Pulse(free);
            if(plantLeft){q.left.y+=lift;q.right.y+=freeLift;}
            else {q.right.y+=lift;q.left.y+=freeLift;}
            if(stoppingTime>=.185f)collecting=false;
        }
        // Only the feet borrow the stride. Include the horizontal and
        // upward hook releases, but never a plunge, dash or charged art.
        static bool StrideCut(Clip c){
            return c.kind==Act.Attack&&(c.route==1||c.route==2||c.route==3||
                   c.Family==Crest.Seafarer&&c.route>=18&&c.route<=20);
        }
        void GroundFeet(ref Style q,float phase,float speed){
            float slow=walkGain,fast=runGain,mid=1f-slow-fast;
            float drive=M.Smooth((speed-.08f)/1.6f);
            float stride=stridePixels*drive;
            float peak=(10f*slow+26.5f*mid+34f*fast)*drive;
            float roll=17*slow+30*mid+37*fast,toe=6*slow+8*mid+10*fast;
            float kick=.67f*mid+fast;
            ShoePath(phase,stride,stance,peak,roll,toe,kick,out q.left,out q.lt);
            ShoePath(M.Wrap(phase+.5f),stride,stance,peak,roll,toe,kick,out q.right,out q.rt);
            q.left.x+=M.Mix(NearSole,-2.6f,drive);
            q.right.x+=M.Mix(FarSole,2.6f,drive);
            q.open=1-drive;
            q.lt*=drive;q.rt*=drive;
        }
        void Ground(ref Style q,float phase,float speed){
            GroundFeet(ref q,phase,speed);
            float slow=walkGain,fast=runGain,mid=1f-slow-fast;
            float drive=M.Smooth((speed-.08f)/1.6f);
            // Load the body over the supporting shoe. Walk has a high passing
            // position; running reaches its high point in the flight phase.
            float pass=M.Cos(phase*2f-stance);
            float swing=M.Wave(phase-.5f*stance);
            float accent=M.Wave(phase*2f-stance);
            float load=slow*(4f-2.4f*pass)+mid*(8.3f+2.95f*pass)+fast*(12.2f+3.85f*pass);
            float effort=slow*.32f+mid*.68f+fast;
            q.shift=new V(2.6f*effort,load)*drive;
            q.lean=(slow*3.5f+mid*11.8f+fast*21f+.88f*accent*effort)*drive;
            q.look=-q.lean*.58f-.43f*effort*pass;
            q.wind=(4*slow+17*mid+29*fast+.9f*accent)*drive;
            q.lift=effort*6.9f*drive;
            q.flare=(effort*5+.7f*accent)*drive;
            q.free=-effort*4f*drive;
            q.skew=effort*swing*5.3f*drive;
            // The near wrist of Move trails the opposite step. Sample the
            // same shoe track as the lifted sleeve, allowing for arm follow.
            float move=Gait(M.Wrap(phase+.46f)*(data.gaitFrames-1),1)*Scale;
            float trail=M.Clamp((move-3.4f)/17.5f,-1,1);
            Carry(ref q,effort*drive,trail*drive,0);
        }
    }
}
