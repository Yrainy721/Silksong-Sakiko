using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        // A cancelled hook can start above, below, or straight ahead. Sample
        // the wrist once on entry so each next frame has a fixed start.
        V hookGrip;
        float hookPitch,hookLean;
        void FinalLink(ref Style q,Input u,bool air){
            Clip c=u.clip;
            string n=c.name;
            bool builder=c.Family==Crest.Architect,witch=c.Family==Crest.Witch;
            float t=M.Sat(u.frame/c.Count),s=M.Smooth(t),left=1-s;
            float ready=Ramp(t,-.21f,.88f),lift=Pulse(t);
            q.carry=0;q.open=0;
            if(builder&&DrillPrep(c)){WindDrill(ref q,u);return;}
            if(n=="Hook Cancel"){
                if(!started||before.clip!=c||u.frame+.1f<before.frame){
                    bool held=started&&before.clip.crest==Crest.Seafarer&&before.clip.kind==Act.Attack;
                    hookPitch=held?blade:4;
                    hookGrip=held?wrist-shoulder:new V(33,6);
                    hookLean=held?current.lean:-4;
                }
                float relax=Ramp(t,.015f,.84f);
                q.grip=V.Mix(hookGrip,new V(23,14),relax);
                q.angle=M.Turn(hookPitch,18,relax);
                q.lean=M.Mix(hookLean,4,relax)+5*lift;
                q.shift=new V(-4*left+4*lift,(air?-3:3)+3*lift);
                q.eye=M.Clamp(hookPitch/90,-1,1)*left;
                q.skew=-8*left+5*lift;q.free=-7-3*left;
                q.wind=-7*left+8*lift;q.lift=7+4*lift;q.flare=9+5*lift;
                clothBeat=.56f*lift-.34f*left;clothLoad=.38f*left;
            }else if(n=="DownSpike Antic"||n=="Downstab Antic"||n=="DownSpike Charge"){
                bool winding=c.kind==Act.Charge;
                float k=winding?.68f+.32f*ready:ready;
                float recoil=winding?M.Wave(t)*lift:0;
                q.lean=(builder?15:witch?-6:9)*k-4*lift;
                q.eye=.93f*k;q.shift=new V((witch?-6:3)*k,-3-7*lift);
                q.skew=(witch?-15:9)*k;q.free=-8-3*k;
                q.left=new V(-25-13*k,26+12*lift);
                q.right=new V(15+5*k,24+8*lift-6*k);
                q.lt=24+8*k;q.rt=4-13*k;
                q.grip=new V(21+(witch?-17:4)*k,14+12*k);
                q.angle=M.Mix(17,witch?114:82,k)+2*recoil;
                q.wind=(witch?-6:9)*k;q.lift=10+6*lift;q.flare=10+7*lift;
                clothBeat=(witch?-.53f:.46f)*k;clothLoad=.59f*lift+.19f*k;
                jump.twist=(witch?-.6f:.47f)*k;
            }else if(n=="Dash Attack Leap"){
                q.lean=13+11*s;q.eye=.36f*s;q.skew=-11+18*s;
                q.shift=new V(2+8*s,-3-7*lift);
                q.left=new V(-29-17*s,21+18*lift);q.right=new V(18+14*s,33-19*s+6*lift);
                q.lt=21+17*s;q.rt=4-19*s;q.free=-9-5*lift;
                q.grip=new V(20+12*s,9+8*s);q.angle=-13+33*s;
                q.wind=17+12*s;q.lift=8+7*lift;q.flare=10+7*lift;
                clothBeat=.76f*s;clothLoad=.41f+.33f*lift;jump.twist=.54f*s;
            }else if(n=="Needle Art Antic"){
                q.lean=4-12*ready;q.skew=-15*ready;q.eye=-.38f*ready;
                q.shift=new V(-7*ready,(air?-5:6)+5*lift);
                q.grip=new V(24-14*ready,15-13*ready);q.angle=17-27*ready;
                q.free=-8-4*lift;q.wind=-7*ready;q.flare=8+7*lift;q.lift=6+3*ready;
                clothBeat=-.46f*ready;clothLoad=.39f*lift;
            }else if(c.kind==Act.Recovery){
                bool down=n=="Downspike Followup",sprint=n=="Sprint Followup";
                q.lean=(down?10:sprint?19:13)*left+5;q.eye=(down?.84f:.22f)*left;
                q.skew=(sprint?11:-10)*left;q.shift=new V(10*left,(air?-3:5)+5*left);
                q.grip=new V(24+8*left,13+(down?11:3)*left);
                q.angle=18+(down?26:sprint?-33:11)*left;
                q.wind=7+14*left;q.free=-7-5*left;q.flare=7+9*left;q.lift=5+6*left;
                clothBeat=-.4f*lift;clothLoad=.57f*left;
            }else{
                bool second=n=="Dash Attack Antic 2",charge=n=="Dash Attack Charge";
                float draw=charge?ready:.58f+.42f*ready;
                q.lean=10+13*draw;q.skew=(second?13:-11)*draw;
                q.shift=new V(1+5*draw,(air?-2:5)+6*draw);
                q.eye=(second?.35f:-.2f)*draw;q.free=-8-5*draw;
                q.grip=new V(23-(witch?10:4)*draw,12+(second?11:witch?-12:1)*draw);
                q.angle=14+(second?27:witch?-61:charge?-21:-9)*draw;
                q.wind=14+12*draw;q.flare=10+6*draw;q.lift=6+5*draw;
                clothBeat=(second?-.54f:.54f)*draw;clothLoad=.39f*draw;
            }
            if(!air){
                float push=c.kind==Act.Recovery?left:ready;
                q.left=new V(-21-19*push,0);q.right=new V(23+13*push,0);
                q.lt=12*push;q.rt=-2*push;
            }else if(n!="Dash Attack Leap"&&!n.StartsWith("Down",StringComparison.Ordinal)){
                q.left=new V(-29-10*lift,23+9*lift);q.right=new V(16+8*lift,25-7*lift);
                q.lt=26+7*lift;q.rt=2-9*lift;
            }
            q.look=-.69f*q.lean+q.eye*9;
        }
    }
}
