using System;
namespace Sakiko.Live {
    internal sealed partial class Motion {
        // Gather over one toe, turn the shoulders against the hips, open the
        // leading knee and let the back leg lengthen. The face leads the turn
        // and spots forward before the hem has settled. No root flip or spin.
        void SecondJump(ref Style q,Input u,float v,float speed){
            float t=u.frame/u.clip.fps;
            if(u.clip.name=="Updraft Antic DJ")t*=.57f;
            float rush=M.Sat(speed/15);
            float tuck=M.Smooth((t+.024f)/.088f)*(1-M.Smooth((t-.082f)/.10f));
            float rise=M.Smooth((t-.044f)/.127f)*(1-M.Smooth((t-.208f)/.23f));
            float reach=M.Smooth((t-.129f)/.165f)*(1-M.Smooth((t-.318f)/.225f));
            float fan=M.Smooth((t-.065f)/.154f)*(1-M.Smooth((t-.246f)/.265f));
            float close=Pulse((t-.32f)/.305f);
            float knee=M.Smooth((t+.008f)/.088f)*(1-M.Smooth((t-.125f)/.178f));
            q.twirl=-.73f*tuck+rise-.48f*close;
            q.shift+=new V(-3.4f*tuck+4.4f*rise,6*tuck-5*rise+2*close);
            q.lean+=14*tuck-24*rise+8*close;
            q.look+=-6*tuck+9*rise+3*reach-6*close;
            q.eye+=-.86f*tuck-.73f*rise+.34f*close;
            q.skew+=-14*tuck+21*rise-9*close;
            // The two feet never trade attachment order. The rear toe draws
            // up first, sweeps behind, then points down on the descent.
            q.left+=new V(15*tuck-21*rise+11*close,8*tuck+3*rise-16*reach);
            q.right+=new V(-7*knee+14*reach-6*close,-9*tuck+5*knee-14*reach+5*close);
            q.lt+=9*tuck+20*rise+6*close;q.rt+=19*tuck-10*knee+27*reach+7*close;
            q.flare+=3*tuck+21*fan;q.lift+=5*tuck-10*rise+14*reach;
            q.free-=9*tuck+24*fan;q.wind+=12*tuck+3*rise+5*close;
            q.carry=1;
            q.angle=16+3*v-4*rush+10*tuck-45*rise-8*reach+6*close;
            q.armTop=116+5*v-6*rush-14*tuck-47*rise-12*reach;
            q.armLow=107+9*v-8*rush-26*tuck-67*rise-18*reach;
        }
        // The slash is a flat ring, not a somersault. Tick 2 opens its
        // first collider, ticks 4..6 overlap and tick 7 leaves just the far
        // side. Sample the current tooth, even when the player clip changes.
        void SweepCirclet(ref Style q,Input u){
            if(u.clip.kind!=Act.Double&&u.clip.kind!=Act.Glide&&u.clip.kind!=Act.Air)return;
            float t=M.Sat(u.circlet),sense=u.ringFromBack?-1:1;
            float weight=M.Smooth((t+.01f)/.185f)*(1-M.Smooth((t-.78f)/.34f));
            float load=Pulse((t+.025f)/.446f);
            float cross=Pulse((t-.235f)/.412f),open=Pulse((t-.385f)/.528f);
            float drift=Pulse((t-.57f)/.49f);
            // Eyes lead the near shoulder. Hips and hem continue after
            // the hilt has passed the waist. Do not reflect the skeleton.
            float side=sense*M.Cos(.5f*M.Sat((t-.217f)/.445f));
            float shoulders=sense*(1-2*M.Smooth((t-.138f)/.416f));
            float hips=sense*(1-2*M.Smooth((t-.295f)/.448f));
            float turn=-shoulders;
            q.ring=weight;q.coil=load;q.fan=open;q.ringSide=side;
            q.twirl=M.Mix(q.twirl,turn,weight);
            q.lean=M.Mix(q.lean,20*shoulders+5*load-6*open+7*drift,weight);
            q.look=M.Mix(q.look,-14*shoulders-4*cross+4*drift,weight);
            q.skew=M.Mix(q.skew,22*turn-12*hips,weight);
            q.eye=M.Mix(q.eye,sense*(.83f-1.81f*M.Smooth((t-.105f)/.362f)),weight);
            q.shift=V.Mix(q.shift,new V(-5*hips+2*turn,7*load-8*open-2*cross),weight);
            q.left=V.Mix(q.left,new V(-21+7*load-34*open,18+22*load-9*open+10*drift),weight);
            q.right=V.Mix(q.right,new V(18-13*load+10*cross,15+29*open+12*cross),weight);
            q.lt=M.Mix(q.lt,20+21*load+23*open,weight);
            q.rt=M.Mix(q.rt,9-28*open-10*cross,weight);
            q.flare=M.Mix(q.flare,11+18*cross+17*open+7*drift,weight);
            q.lift=M.Mix(q.lift,1+10*load-13*open+9*drift,weight);
            q.wind=M.Mix(q.wind,5+sense*(-22*load+28*open-12*drift),weight);
            q.free-=9*load+7*cross;
            if(q.glide>0)q.bank=M.Clamp(q.bank+.36f*turn*weight,-1,1);

            // The blade becomes foreshortened as it points towards the
            // viewer. The same glove passes over the belt on both takes.
            // Unfold into the original jump or glide at the last tooth.
            float fore=1-side*side;
            V dir=new V(141*side,10+4*side+34*fore);
            q.angle=M.Mix(q.angle,dir.Bearing,weight);
            q.carry*=(1-weight)*(1-M.Smooth((Math.Abs(q.angle-dir.Bearing)-27)/74));
            q.grip=V.Mix(q.grip,new V(34*side,12+17*fore),weight);
        }
        // A third down-spike rebound is picked at random. Use real seconds
        // since recoil so the 15 Hz and cloakless 40 Hz takes lift together.
        // Follow the incoming sword through the first few ticks, then allow
        // Air to take over completely. No lingering pose on the long tail.
        void TuckedRebound(ref Style q,Input u){
            float t=u.frame/u.clip.fps;
            float load=1-M.Smooth((t-.012f)/.092f);
            float lift=Pulse((t-.022f)/.273f);
            float knee=Pulse((t+.016f)/.238f);
            float trail=Pulse((t-.068f)/.287f);
            float blend=1-M.Smooth((t-.156f)/.204f);
            q.lean=M.Mix(q.lean,16*load-20*lift+3*trail,blend);
            q.look=M.Mix(q.look,-4*load+11*lift,blend);
            q.eye+=.85f*load-.46f*lift;
            q.skew=diveSide*(-15*load+19*lift-5*trail);
            q.shift+=new V(diveSide*(5*lift-3*load),5*load-7*lift);
            q.left+=new V(-11*lift,8*load-9*lift);
            q.right+=new V(-15*knee,23*knee+6*lift);
            q.lt+=19*lift;q.rt-=24*knee;
            q.free-=6*knee;q.wind+=5*load+11*trail;
            q.flare+=6*load+19*trail;q.lift+=8*load-11*trail;
            q.angle=M.Mix(16,M.Clamp(diveExit,10,112),load)-17*lift;
            q.grip=new V(24+4*lift,13+18*load);
            q.carry=M.Smooth((t-.080f)/.188f);
            q.armTop=116-25*lift;q.armLow=107-45*lift;
        }
        void Rebound(ref Style q,Input u){
            float t=u.frame/u.clip.fps;
            float press=1-M.Smooth((t-.018f)/.104f);
            float extend=Pulse((t-.028f)/.295f);
            float lift=Pulse((t-.058f)/.352f);
            float balance=1-M.Smooth((t-.135f)/.212f);
            q.lean+=18*press-19*extend;q.look+=2*press+5*extend;
            q.eye+=1.24f*press-.67f*extend;
            q.shift+=new V(-diveSide*4*press,7*press-7*extend);
            q.skew=diveSide*(-22*press+16*extend);
            q.left+=new V(-15*press-18*extend,19*press-14*extend);
            q.right+=new V(-10*press+9*extend,20*press+13*extend);
            q.lt+=14*press+10*extend;q.rt-=8*press+19*extend;
            q.wind+=8*press+9*lift;q.flare+=15*press+21*lift;q.lift+=9*press-13*lift;
            q.free-=6*balance;
            q.angle=M.Mix(16,Math.Min(109,diveExit),press)-18*extend;
            q.grip=new V(25,12+22*press);
            q.carry=M.Smooth((t-.08f)/.196f);q.armTop=116-26*extend;q.armLow=107-42*extend;
        }
        void FollowDown(ref Style q,Input u,bool air){
            // A spent cut keeps falling. Only the native bounce pushes up.
            float t=M.Sat(u.frame/u.clip.Count),stay=1-M.Smooth(t);
            q.skew=-14*diveSide*stay;q.free-=6*stay;
            q.shift+=new V(-4*diveSide*stay,(air?3:10)*stay);
            q.wind+=9*stay;q.flare+=14*stay;q.lift+=9*stay;
            q.lean+=(air?13:19)*stay;q.look-=6*stay;q.eye+=.82f*stay;
            if(air){
                q.left+=new V(-12*stay,8*stay);q.right+=new V(4*stay,5*stay);
            }else{
                q.left=new V(NearSole-18*stay,0);q.right=new V(FarSole+16*stay,0);
                q.open=1-stay;q.lt=11*stay;q.rt=-4*stay;
            }
            q.angle=M.Mix(air?16:23,Math.Min(air?95:46,diveExit),stay);
            q.grip=new V(22,13+12*stay);
            q.carry=M.Smooth((t-.16f)/.74f);q.armTop=air?116:113;q.armLow=air?107:113;
        }
    }
}
