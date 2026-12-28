using System;

namespace Sakiko.Voices {
    internal sealed partial class Breath {
        // A shared hush covers travel, rest and replies. A combat release
        // consumes the same three-action budget as a strike or a silk skill.
        double ringAt,callAt,lastStandAt,toolAt,nextTrial,quietAt,restAt,lossAt;
        readonly double[] sceneAt=new double[32];
        int previousLoss,previousBench,lastRing;
        internal void ResetScenes(){
            Array.Clear(sceneAt,0,sceneAt.Length);
            ringAt=callAt=lastStandAt=toolAt=nextTrial=quietAt=restAt=lossAt=0;
            lastRing=previousLoss=previousBench=-1;
        }
        internal void BreakQuiet(double now){
            quietAt=Math.Max(quietAt,now+3.5);
        }
        internal void Greeted(double now){
            // D1 starts with the same words. Leave room for an immediate
            // attack, skill or summon without booking a combat slot.
            featured[10]=now+45;
            featured[14]=featured[15]=now+4;BreakQuiet(now);
        }
        internal int Circlet(CueMask bank,double now){
            if(now<ringAt||now<clear||now<shared||now<toolAt||hasCharge||now-action[actionCursor]<10)return Quiet;
            // Prefer the dedicated ring cue, falling back to older banks.
            int pick=bank.Has(91)?91:Either(bank,51,5,lastRing<0?lastEffort:lastRing,65);
            if(pick<0)return Absent;
            if(pick!=91)last[(int)Slots.Group(pick)]=lastEffort=pick;
            lastRing=pick;
            ringAt=now+16;toolAt=now+10;clear=now+.72;shared=now+1.9;
            supportPause=false;RecordAction(now);
            return pick;
        }
        internal int Tool(int id,CueMask bank,double now){
            if(id<56||id>63||!Has(bank,id)||now<nextTrial||now<toolAt||now<sceneAt[id-56])return Quiet;
            if(now<shared||now<clear||now-action[actionCursor]<10||hasCharge||id!=62&&now<wordAt)return Quiet;
            nextTrial=now+3.25;
            if(!Opening(now)&&rng.Next(100)>=(id==56?39:id==62?35:67))return Quiet;
            RecordAction(now);supportPause=false;
            sceneAt[id-56]=now+(id==56?24:29);
            toolAt=now+10+rng.NextDouble()*3;
            clear=now+1.16;shared=now+2.8;
            if(id!=62)wordAt=now+9;
            return id;
        }
        internal int Death(CueMask bank,double now){
            if(now<lossAt)return Quiet;
            int picked=Quiet,count=0;
            for(int i=69;i<=71;i++){
                if(i==previousLoss||!Has(bank,i))continue;
                if(rng.Next(++count)==0)picked=i;
            }
            if(picked<0&&Has(bank,previousLoss))picked=previousLoss;
            if(picked<0)return Absent;
            previousLoss=picked;lossAt=now+4;
            clear=now+2;shared=now+3;wordAt=Math.Max(wordAt,now+6);
            BreakQuiet(now);
            return picked;
        }
        internal int Rest(int id,CueMask bank,double now){
            if(id<72||id>87||id==80||now<quietAt||now<clear||now<shared||
               now<wordAt||now<sceneAt[id-56]||hasCharge)return Quiet;
            bool duet=id==81||id==82,world=id>=83,bench=id==78||id==79;
            if(!world&&now<restAt||duet&&now<duetAt)return Quiet;
            if(bench)id=Either(bank,78,79,previousBench,54);
            if(!Has(bank,id))return Absent;
            int chance=duet?76:bench?72:world?(id==87?34:49):id==76?57:32;
            if(rng.Next(100)>=chance){quietAt=now+5;return Quiet;}
            if(bench)previousBench=id;
            quietAt=now+(world?32:44)+rng.NextDouble()*12;
            if(!world)restAt=now+60+rng.NextDouble()*18;
            sceneAt[id-56]=now+(world?90:140);
            if(duet)duetAt=now+90;
            // A line can yield to action immediately. No pending speech
            // survives an interrupt. Only hold off another long sentence.
            shared=now+1.65;wordAt=now+5;
            return id;
        }
        internal bool CompanionRest(double now){return now>=duetAt&&now>=restAt;}
    }
    // A negative sample rearms a physical condition. Holding it or entering
    // the pause menu cannot cause a second draw on that same gesture.
    internal struct VoiceEdge {
        bool consumed;
        float age;
        internal bool Rise(bool inState,float dt,float delay){
            if(!inState){age=0;consumed=false;return false;}
            if(consumed)return false;
            age+=Math.Max(0,Math.Min(.12f,dt));
            if(age<delay)return false;
            consumed=true;return true;
        }
    }
}
