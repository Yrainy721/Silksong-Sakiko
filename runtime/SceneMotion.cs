using System;
namespace Sakiko.Live {
    internal sealed partial class Motion {
        static bool SceneAir(Input u){
            string n=u.clip.name;
            switch(u.clip.kind){
                case Act.Captive:return !n.Contains("Land")&&!n.Contains("Shake");
                case Act.Uncloaked:return n.StartsWith("DownSpike",StringComparison.Ordinal)||n=="Wall Slash"||u.air;
                case Act.Journey:return n=="Bay Ship Escape";
                case Act.Caged:case Act.Slab:case Act.Caught:case Act.Dive:case Act.ThreadCatch:
                case Act.RedFall:case Act.Ritual:return true;
                case Act.BeastMemory:return n=="hornet_red_memory_beast_end"&&u.frame>=8;
                case Act.Hive:return n=="death_cutscene_hornet";
                case Act.CrossCut:case Act.Angel:case Act.SilkCatch:case Act.Crystal:
                case Act.Fatal:case Act.HeartBreak:return true;
                case Act.Abyss:return n=="Hornet Catch"||n=="Hornet Entry Fall"||n=="Hornet Superjump";
                case Act.Cradle:return !n.Contains("Land")&&!n.Contains("Needolin");
                case Act.Phantom:return n=="DC Hornet Kickback"||n=="DC Hornet Recover";
                case Act.Shrine:return n=="Leap Up"||n=="Stab"||n=="Crest Return LeapDown";
                default:return false;
            }
        }
        void PlayScene(ref Style q,Input u,bool sky,float t,float wave){
            skill.stow=true;
            switch(activity){
                case Act.Captive:CapturedPose(ref q,u,wave);break;
                case Act.Listen:QuietTalk(ref q,u,t,wave);break;
                case Act.Kneel:Kneeling(ref q,u,t,wave);break;
                case Act.Prostrate:FromGround(ref q,u,t);break;
                case Act.Votive:Offering(ref q,u,t,wave);break;
                case Act.Journey:Crossing(ref q,u,t,wave);break;
                case Act.Caged:BreakFree(ref q,u,t,wave);break;
                case Act.Uncloaked:BareStrike(ref q,u,sky,t);break;
                case Act.Shrine:ClaimCrest(ref q,u,t,wave);break;
                case Act.Phantom:LastParry(ref q,u,t);break;
                case Act.House:AtHome(ref q,u,t,wave);break;
                case Act.Dice:DiceThrow(ref q,u,t,wave);break;
                case Act.Caught:Snagged(ref q,u,t,wave);break;
                case Act.Slab:GuardEscape(ref q,u,t);break;
                case Act.Abyss:DeepFight(ref q,u,wave);break;
                case Act.Cradle:Finale(ref q,u,t,wave);break;
                case Act.Voyage:WakeOnShip(ref q,u,t,wave);break;
                case Act.Bell:BellSeat(ref q,u);break;
                case Act.Summit:Peak(ref q,u);break;
                case Act.Dive:DeepDive(ref q,u);break;
                case Act.ThreadCatch:ThreadGrip(ref q,u);break;
                case Act.CrossCut:CrossCut(ref q,u);break;
                case Act.Angel:LensGrip(ref q,u);break;
                case Act.SilkCatch:SilkGrip(ref q,u);break;
                case Act.Crystal:Crystallize(ref q,u);break;
                case Act.Fatal:case Act.HeartBreak:FinalStrike(ref q,u);break;
                case Act.RedFall:case Act.BeastMemory:case Act.Palace:case Act.Roots:
                case Act.Sewing:case Act.Hive:case Act.Ritual:Remember(ref q,u);break;
            }
        }
        static void AtKnee(ref Style q,float amount,float lean,float nod){
            q.bend=amount;q.open=1-amount;
            q.shift=new V(-5.1f*amount,43*amount);
            q.left=new V(M.Mix(NearSole,-35,amount),0);
            q.right=new V(M.Mix(FarSole,23,amount),0);
            q.lt=23*amount;q.rt=1.5f*amount;
            q.lean=lean*amount;q.look=nod*amount;q.flare+=6*amount;
            q.skew=-3*amount;q.wind+=2*amount;
            Arm(ref q,118-32*amount,116-48*amount,19);
        }
        void BackGlance(ref Style q,float amount,float nod){
            HeadTurn=M.Sat(amount);
            float pivot=Pulse(amount);
            TurnWidth=1-.13f*pivot;
            q.lean-=4*amount;q.skew+=11*amount;
            q.look+=3*pivot+nod*amount;q.eye-=.75f*amount;q.wind+=5*pivot;
            q.glance=-amount;
        }
        void QuietTalk(ref Style q,Input u,float t,float wave){
            string n=u.clip.name;
            bool hurt=n.Contains("Hurt"),saying=n.Contains("Talk")&&!n.Contains("Turn");
            bool turn=n.Contains("Back")||n.Contains("Forward"),flinch=n=="Look Up Half Flinch";
            bool slight=n.Contains("Slight"),end=n.Contains("End")||n.Contains("Forward");
            float look=slight?end?t:1:n.Contains("Down")?1:n.Contains("Up")?-1:0;
            float w=hurt?1:flinch?1-Lead(u):0;
            float tremor=flinch?Pulse(u.frame/3):0;
            float swing=turn?(n.Contains("Turn")||n.Contains("Quarter")?end?1-Lead(u):Lead(u):1):0;
            if(slight)look=end?1-M.Smooth(t):Lead(u);
            skill.stow=hurt||flinch;
            Plant(ref q,5*w,3*w,8*w+2*tremor);
            q.lean=11*w+3*look-8*tremor;q.look=look*(slight?7:flinch?10:15)+4*w+1.25f*wave;
            q.shut=.36f*w+.12f*wave+.86f*tremor;
            q.wind=n.Contains("Windy")?14+3*wave:2*w;q.skew=3*w;
            q.eye=.53f*look+.2f*w;
            if(hurt){
                Arm(ref q,99,50+2*wave,14);
                Palm(22,-6,15,-13+1.4f*wave,127,.84f);
            }
            if(saying)Mouth=(.37f+.29f*M.Cos(2*t))*M.Smooth(.7f+.3f*wave);
            if(turn)BackGlance(ref q,swing,-4);
        }
        void Kneeling(ref Style q,Input u,float t,float wave){
            string n=u.clip.name;
            bool injured=n.Contains("Hurt")||n.Contains("Wound"),arise=n.Contains("Stand")||n.Contains("End");
            bool lower=n=="Kneel Front"||n=="Kneel Front Hurt"||n=="Abyss Kneel"||n=="DropToWounded";
            float level=arise?1-M.Smooth(t):lower?Lead(u):1;
            if(n=="DropToWounded")level=.35f+.65f*level;
            float hit=injured?1:0;
            AtKnee(ref q,level,12+16*hit+2*wave,5-8*hit+1.2f*wave);
            q.shut=hit*(.58f+.17f*wave);q.lift=6*Pulse(level);q.shift.y+=level*wave;
            q.lean+=5*Pulse(level);
            float glance=n.Contains("Back")?n.Contains("Turn")?M.Smooth(t):1:n=="Abyss Kneel TurnToIdle"?1-Lead(u):0;
            if(glance>0)BackGlance(ref q,glance,-7);
            if(n.Contains("Talk"))Mouth=.41f+.38f*M.Cos(2*t);
            Arm(ref q,116-29*level,115-79*level+29*hit*level,10);
            Palm(18,-3,28,9-5*hit,59,.88f*level);
        }
        void FromGround(ref Style q,Input u,float t){
            string n=u.clip.name;float f=u.frame;
            bool full=n=="Prostrate Rise"||n=="Prostrate Rise Slow";
            bool fall=n=="FallToProstrate"||n=="Kneel To Prostrate";
            bool still=n=="Prostrate"||n=="Prostrate NoNeedle";
            float lie=still?1:fall?M.Smooth(t):1-M.Smooth(f/(n.Contains("ToKneel")?4:5));
            float up=full?M.Smooth((f-u.clip.Count+6)/5.7f):0;
            float knee=(1-up)*(1-lie);
            AtKnee(ref q,knee,38,-6);
            q.shift+=new V(-3*lie,4*lie+1.1f*knee*M.Wave(clock*.75f));
            q.look+=10*lie;q.lean+=10*lie;q.shut=lie+.63f*knee;
            q.left=V.Mix(q.left,new V(-15,16),lie);
            q.right=V.Mix(q.right,new V(9,30),lie);
            q.lt+=24*lie;q.rt+=17*lie;
            q.flare+=5*lie;q.wind+=6*Pulse(lie);
            skill.roll=84*lie;skill.contact=lie;skill.brace=knee;
            Arm(ref q,118-12*knee,115-38*knee-102*lie,16);
            Palm(25-10*lie,-9,26-9*lie,8-21*lie,21-56*lie,1-up);
        }
        void Offering(ref Style q,Input u,float t,float wave){
            string n=u.clip.name;
            bool pray=n.StartsWith("Weaver",StringComparison.Ordinal),end=n.EndsWith("End",StringComparison.Ordinal);
            bool dress=n.StartsWith("Give",StringComparison.Ordinal),orb=n=="Collect Memory Orb";
            bool prepare=n.Contains("Prepare");
            float fold=prepare?Lead(u):end?1-M.Smooth(t):n=="Give Dress"?M.Smooth(t):pray||n.Contains("Idle")?1:Lead(u);
            float lift=pray?.37f*fold:orb?.91f*fold:fold;
            float pulse=M.Wave(clock*.75f);
            if(pray){
                AtKnee(ref q,.94f*fold,19+3*pulse,7+1.4f*pulse);q.shut=fold;
                if(prepare&&!n.Contains("Front"))BackGlance(ref q,1-fold,5);
                if(n=="Weaver Pray End"){
                    // The last cell goes back to the ground pickup, not idle.
                    AtKnee(ref q,.94f,22+9*t,6);
                }
            }else{
                Plant(ref q,5*fold,7*fold,dress?4*fold:-2*fold);
                q.lean=(dress?6:-9)*fold;q.look=(dress?6:-13)*fold+1.4f*wave;
                q.skew=6*fold;q.lift+=7*fold;q.flare+=7*fold+2*wave;
                q.shut=dress?.24f*fold:.79f*fold;q.wind+=4*fold;
            }
            Arm(ref q,116-48*fold-35*lift,111-127*fold-34*lift+3*wave,12);
            Palm(20,-11-9*lift,23+6*lift,-14-23*lift+2*wave,-41+8*wave,fold);
        }
        void Crossing(ref Style q,Input u,float t,float wave){
            string n=u.clip.name;
            if(n=="Bellway Call"){
                float call=M.Smooth(t*2.7f)*(1-M.Smooth((t-.67f)/.33f));
                q.lean=-7*call;q.look=-16*call;q.eye=-.8f*call;
                q.wind=5*call;q.skew=4*call;Mouth=.84f*call;
                Arm(ref q,113-67*call,113-178*call,11);
                Palm(20,-19,24,-38,-72,call);return;
            }
            if(n=="Into Steer"){
                float reach=M.Smooth(t);
                Plant(ref q,10*reach,8*reach,4*reach);
                q.lean=10*reach;q.look=-4*reach;q.wind=12*reach;q.skew=-8*reach;
                Arm(ref q,115-87*reach,115-132*reach,11);
                Palm(23,-17,41,-18,-15,reach);return;
            }
            if(n=="Bay Ship Escape"){
                float force=1-Lead(u);
                q.lean=13+14*force;q.look=-8-3*force;q.lift=8-14*force;
                q.wind+=15;q.flare+=9;q.left.x-=14;q.right.y+=16*force;
                Arm(ref q,119+26*force,109+30*force,10);
                Palm(21,-23,41,-28-13*force,-19,1);
            }else{
                float load=1-Lead(u);
                Plant(ref q,22*load,13*load,21*load);
                q.lean=10+18*load;q.look=-.6f*q.lean;q.flare=11*load;q.wind=11+4*wave;
                Arm(ref q,109+15*load,68+13*load,17);
            }
        }
    }
}
