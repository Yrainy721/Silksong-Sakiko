using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        // The game chooses charge, burst, interruption and the reserve
        // variants. No timers here advance a heal or trigger a silk effect.
        void MendSilk(ref Style q,Input u,bool air){
            string n=u.clip.name;
            bool sky=n.EndsWith(" Air",StringComparison.Ordinal)||
                     (air&&!n.EndsWith(" Ground",StringComparison.Ordinal)&&n!="BindCharge GrabNeedle");
            bool twirl=n.Contains("Twirl"),kneel=n=="BindCharge GrabNeedle";
            bool burst=n.Contains("Burst")||n=="Bind Flash",cancel=n.Contains("Cancel");
            bool loop=n=="Bind Silk Loop",wrap=n=="Bind Silk"||n=="Bind Silk Quick";
            float t=M.Sat(u.frame/u.clip.Count),wave=M.Wave(clock*.75f);
            float fold=loop||burst||cancel?1:M.Smooth((t+.08f)/(wrap?.27f:.53f));
            float release=burst?M.Smooth((t+.15f)/.70f):wrap?M.Smooth((t-.77f)/.21f):0;
            bool first=n.StartsWith("Bind First",StringComparison.Ordinal),cursed=n.StartsWith("Bind Cursed",StringComparison.Ordinal);
            bool witch=n.StartsWith("BindCharge Witch",StringComparison.Ordinal);
            if(first){
                kneel=true;
                fold=n=="Bind First"?M.Smooth(u.frame/5):1;
                if(n=="Bind First End")release=.34f+.32f*M.Smooth(t);
                if(n=="Bind First Stand")release=.66f+.34f*M.Smooth(t);
            }
            if(cursed){
                fold=n=="Bind Cursed Start"?M.Smooth(t):1;
                if(n=="Bind Cursed End")release=M.Smooth(t);
            }
            if(witch)fold=M.Smooth(u.frame/(u.clip.Count-4));
            float stop=cancel?M.Smooth(t+.18f):0;
            float draw=fold*(1-release)*(1-stop);
            float flare=burst?Pulse(.10f+.86f*t):wrap?Pulse((t-.69f)/.31f):0;
            float twist=twirl?M.Wave(t)*Pulse(t):0;
            float thread=loop?M.Wave(t):wrap?M.Wave(t*3)*Pulse(t):.36f*wave;
            if(witch)thread=M.Wave(Math.Max(0,u.frame-u.clip.Count+4)*.25f);
            if(cursed){twist=draw*M.Wave(clock*2.5f);thread+=2*twist;}
            float bow=draw*(kneel?17:9);
            q.gather=1;q.unwind=M.Sat(.70f*(1-fold)+release+.6f*stop);
            q.carry=1;q.armTop=100-13*draw-21*release+6*twist;
            q.armLow=46-73*draw-29*release+3.4f*thread;
            q.angle=q.armLow-4;q.grip=new V(15,12);
            q.lean=bow-9*flare+4*twist;q.look=6*draw-6*release-q.lean*.26f;
            q.shift=new V(1.8f*draw+3*twist,draw*(sky?1.5f:kneel?22:10)-4.7f*flare);
            q.skew=13*twist-4*draw+2.7f*thread;
            q.shut=.98f*draw;q.eye=.78f*draw-.34f*release;
            q.free=-5*draw;q.lift+=7*flare-3*draw;
            q.flare+=11*flare+4*Math.Abs(twist);q.wind+=4*twist-2*flare;
            if(witch){q.skew+=7*draw;q.armLow-=10*draw;q.lift+=6*draw;}
            if(cursed){q.lean+=8*draw;q.look-=4*draw;q.shift.y+=6*draw;}
            if(sky){
                q.left=V.Mix(q.left,new V(-24,39),draw);
                q.right=V.Mix(q.right,new V(22,25),draw);
                q.lt+=17*draw;q.rt+=14*draw;q.left.x-=14*flare;q.right.x+=8*flare;
            }else{
                q.left=new V(NearSole-10*draw-(kneel?10:0),0);
                q.right=new V(FarSole+9*draw,0);
                q.lt=kneel?16*draw:0;q.open=1-.78f*draw;
            }
        }
        void GatherSilk(ref V e,ref V h,ref float angle){
            // The glove covers the bare fingers while the arms meet.
            // Release on separate arcs as the silk unwinds.
            float k=current.gather,t=current.unwind;
            e=V.Mix(e,new V(23-2*t,-12-4*t),k);
            h=V.Mix(h,new V(19+16*t,-26+5*t),k);
            angle=M.Turn(angle,-145+103*t,k);
        }
        void React(ref Style q,Input u,bool air){
            string n=u.clip.name;
            if(n=="Roar Lock"||n=="Roar To LookUp"){BraceRoar(ref q,u,air);return;}
            if(n=="Stun"||n=="Weakened Stun"){Dazed(ref q,u,air);return;}
            if(n.Contains("Hurt")){Wounded(ref q,u,air);return;}
            bool bonk=n.Contains("Bonk"),rush=n.StartsWith("Sprint",StringComparison.Ordinal);
            float t=M.Sat(u.frame/u.clip.Count);
            float snap=1-M.Smooth((t-.10f)/.50f);
            float fold=Pulse((t-.22f)/.75f);
            float kick=(rush?1.17f:1)*(bonk?1.06f:1);
            // A short recoil leads the head and the near shoulder. The coat
            // and hair catch up through the standard material response.
            q.lean=kick*((bonk?-26:-20)*snap+11*fold);
            q.look=-10*snap+5*fold;q.skew=12*snap-7*fold;
            q.shift=new V(-9*kick*snap+2*fold,(air?2:11)*fold-3*snap);
            q.shut=M.Sat(1.35f*snap+.35f*fold);q.eye=.69f*fold;
            q.wind=-18*kick*snap+5*fold;q.lift+=8*snap;q.flare+=12*snap+3*fold;
            q.free=-14*snap-4*fold;
            q.carry=1;q.angle=19-34*snap+3*fold;
            q.armTop=116-33*snap+5*fold;q.armLow=106-57*snap+5*fold;
            if(air){
                q.left+=new V(12*snap,12*fold);q.right+=new V(12*snap,7*snap);
                q.lt+=22*snap;q.rt-=10*snap;
            }else{
                q.left=new V(NearSole-14*snap-5*fold,0);
                q.right=new V(FarSole+16*snap+7*fold,(bonk?9:4)*snap);
                q.open=1-.76f*snap-.62f*fold;q.rt=-13*snap;
            }
        }
        void Wounded(ref Style q,Input u,bool air){
            string n=u.clip.name;
            bool windy=n.Contains("Windy"),back=n=="Hurt To Idle";
            float t=M.Sat(u.frame/u.clip.Count);
            float weak=back?1-M.Smooth(t):1;
            float glance=n.Contains("Up")?-1:n.Contains("Down")?1:0;
            glance*=n.EndsWith(" End",StringComparison.Ordinal)?1-M.Smooth(t):M.Smooth((t+.12f)/.52f);
            float breath=M.Wave(clock*.75f);
            q.lean=weak*(12+1.8f*breath);q.look=weak*(4-1.4f*breath+18*glance);
            q.eye=weak*(.45f+1.09f*glance);
            q.shift=new V(-2*weak,weak*((air?2:8)+1.35f*breath));
            q.skew=-3*weak;q.wind+=windy?13:2*weak;
            q.free=-4*weak;
            Carry(ref q,0,0,9*weak);q.angle-=2.5f*weak;
            if(!air){
                q.left=new V(NearSole-6*weak,0);q.right=new V(FarSole+5*weak,0);
                q.open=1-.48f*weak;
            }
        }
        void Dazed(ref Style q,Input u,bool air){
            // Stun is a single held cell. Animate on the pose clock, which
            // also stops during hit-stop. Never loop the original impact.
            bool weak=u.clip.name=="Weakened Stun";
            float heavy=weak?1:.69f,sway=M.Wave(clock*.5f),breath=M.Wave(clock*.75f-.12f);
            q.lean=heavy*(20+2.4f*sway);
            q.look=11+2.8f*breath-q.lean*.22f;q.shut=.96f;
            q.skew=4*sway;q.shift=new V(-3+2.4f*sway,(air?3:17)*heavy+1.6f*breath);
            q.free=-3;q.wind+=1.7f*sway;q.lift-=2;q.flare+=4;
            Carry(ref q,0,0,heavy*16);
            q.angle+=1.1f*sway;q.armLow+=6*heavy;
            if(air){q.left.y+=11;q.right.y+=6;q.lt+=21;q.rt+=14;}
            else{
                q.left=new V(NearSole-10*heavy,0);q.right=new V(FarSole+6*heavy,0);
                q.open=.28f;q.rt=-5;
            }
        }
        void BraceRoar(ref Style q,Input u,bool air){
            bool exit=u.clip.name=="Roar To LookUp";
            float t=M.Sat(u.frame/u.clip.Count);
            float lockIn=exit?1-M.Smooth((t+.02f)/.60f):1;
            // A repeated lock can start at the same sprite. The brace is
            // stable across loops, with no independent arm oscillation.
            float hit=exit?0:1-M.Smooth(roarTime/.17f);
            float gaze=exit?M.Smooth((t-.10f)/.68f):0;
            q.lean=-8*lockIn-9*hit-3*gaze;
            q.look=-5*lockIn-4*hit-17*gaze;q.eye=-.72f*lockIn-1.10f*gaze;
            q.shut=.88f*hit;
            q.shift=new V(-4*lockIn-4*hit,(air?2:9)*lockIn+4*hit);
            q.skew=-6*lockIn;q.wind=12*lockIn+13*hit;q.flare+=7*lockIn+6*hit;
            q.lift+=6*hit;q.free=-8*lockIn;
            // Keep the elbow below the shoulder and bring the basket out
            // in front of the waist. The point, palm and guard turn together.
            Carry(ref q,0,0,0);
            q.raisedGrip=lockIn;
            q.armTop=M.Mix(q.armTop,85+5*hit,lockIn);
            q.armLow=M.Mix(q.armLow,21-8*hit,lockIn);
            q.angle=M.Mix(q.angle,-9-8*hit,lockIn);
            if(!air){
                q.left=new V(NearSole-16*lockIn,0);q.right=new V(FarSole+12*lockIn,0);
                q.open=1-.84f*lockIn;
            }
        }
        float roarTime;
    }
}
