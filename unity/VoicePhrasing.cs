using System;

namespace Sakiko.Voices {
    // Select a take once at release. The action, not the individual recording,
    // owns the cooldown. Each skill can borrow a short nonverbal sword accent
    // through the silk mixer without changing the player's combat slider.
    internal sealed partial class Breath {
        static readonly int[] effortA={52,0,3,50,52,5},effortB={5,50,0,3,50,52};
        readonly int[] lastSkill=new int[6],lastWords=new int[6];
        readonly double[] skillWordsAt=new double[6];
        int lastCut,lastGold,lastEffort;
        bool heardSupport,hasCharge,supportPause;
        double leftChargeAt,longRuneAt;
        internal void ResetPhrasing(){
            for(int i=0;i<6;i++)lastSkill[i]=lastWords[i]=-1;
            Array.Clear(skillWordsAt,0,skillWordsAt.Length);
            lastCut=lastGold=lastEffort=-1;
            longRuneAt=0;
            EndCharge();
        }
        internal void EndCharge(){
            heardSupport=hasCharge=false;
            leftChargeAt=-100;supportPause=false;
        }
        // The native charge flag can disappear for a frame before commit or
        // during a turn. Keep one accent for the whole wind/brace/cut sequence.
        internal void TrackCharge(bool active,double now){
            if(active){
                hasCharge=true;
                leftChargeAt=now;
            }else if(hasCharge&&now-leftChargeAt>.28)EndCharge();
        }
        static bool Has(CueMask mask,int i){return i>=0&&i<Slots.Id.Length&&mask.Has(i);}
        void RecordAction(double now,bool combat=true){
            if(combat)lastCombat=now;
            action[actionCursor]=now;actionCursor=(actionCursor+1)%action.Length;
        }
        int Either(CueMask bank,int a,int b,int avoid,int odds){
            bool first=Has(bank,a),second=Has(bank,b);
            if(!first)return second?b:Absent;
            if(!second||avoid==b)return a;
            if(avoid==a)return b;
            return rng.Next(100)<odds?a:b;
        }
        int Skill(int id,CueMask bank,double now){
            int i=id-24,shortCue=40+i;
            bool repeat=featured[i]>0;
            // A fresh cast after a lull gets its own line. If cast again
            // before the words are ready, only a brief effort is eligible.
            if(repeat&&!Opening(now)&&rng.Next(100)>=78)return Quiet;
            bool phrase=now>=wordAt&&now>=skillWordsAt[i];
            // No substitute grunts if the whole silk bank has been removed.
            if(!Has(bank,id)&&!Has(bank,shortCue))return Absent;
            int chosen=Quiet;
            if(phrase&&(!repeat||Opening(now)||rng.Next(100)<73)){
                int main=id==28&&now<longRuneAt?-1:id;
                chosen=Either(bank,main,shortCue,lastWords[i],id==28?32:47);
                // A single surviving recording should not speak on every roll.
                if(chosen==lastSkill[i]&&repeat)chosen=Quiet;
            }
            if(chosen<0){
                if(now<shared||!phrase&&!Opening(now)&&rng.Next(100)>=48)return Quiet;
                int previous=lastSkill[i];
                int avoid=previous>=0&&Slots.Group(previous)!=Part.Silk?previous:lastEffort;
                chosen=Either(bank,effortA[i],effortB[i],avoid,62);
                if(chosen<0||chosen==lastSkill[i])return Quiet;
                lastEffort=chosen;
                last[(int)Slots.Group(chosen)]=chosen;
                shared=now+2.8;clear=now+1.35;
            }else{
                lastWords[i]=chosen;skillWordsAt[i]=now+15;
                if(chosen==28)longRuneAt=now+45;
                wordAt=now+9;shared=now+3.25;clear=now+(chosen==28?2.45:1.85);
            }
            supportPause=false;lastSkill[i]=chosen;featured[i]=now+7.5;
            RecordAction(now);
            return chosen;
        }
        int Support(int id,CueMask bank,double now){
            // The next-oldest entry must be free too. Spending the last of
            // three accents on a breath could otherwise veto the finisher.
            if(!hasCharge||heardSupport||now<shared||now-action[(actionCursor+1)%action.Length]<10)return Quiet;
            if(rng.Next(100)>=(id==30?30:43))return Quiet;
            int selected=id==30?46:49;
            // 4.2-only banks retain their original cue. It never consumes the
            // phrase timer reserved for the cut.
            if(!Has(bank,selected))selected=id;
            if(!Has(bank,selected))return Absent;
            heardSupport=true;supportPause=true;
            shared=now+1.6;clear=now+.72;featured[id-24]=now+30;
            RecordAction(now);
            return selected;
        }
        internal bool GoldCooling(double now){return now<featured[8];}
        internal bool CanFinish(CueMask bank,double now){
            if(!Has(bank,31)&&!Has(bank,47))return false;
            // Bypass only THIS charge's short inhale/brace, never an injury,
            // previous sentence, per-finisher timer or the global burst cap.
            bool ownPause=heardSupport&&supportPause;
            return (now>=clear||ownPause)&&now>=wordAt&&now>=featured[7]&&now-action[actionCursor]>=10;
        }
        internal int Featured(int id,CueMask bank,double now,bool reserved=false,bool connected=false){
            if(id<24||id>=40||now<featured[id-24])return Quiet;
            if(id==31){
                if(!CanFinish(bank,now))return Quiet;
                int pick=Either(bank,31,47,lastCut,connected?80:20);
                if(pick<0)return pick;
                supportPause=false;lastCut=pick;featured[7]=now+18;
                wordAt=now+9;shared=now+3.3;clear=now+(pick==31?2.18:1.65);
                RecordAction(now);
                return pick;
            }
            if(now<clear)return Quiet;
            if(id>=34){
                if(!Has(bank,id)||now<contextAt||now<wordAt)return Quiet;
                supportPause=false;contextAt=now+7;wordAt=now+5;shared=now+2.5;clear=now+1.25;
                featured[id-24]=now+(id==34?45:id==35?12:24);
                return id;
            }
            if(now-action[actionCursor]<10)return Quiet;
            if(id<30)return Skill(id,bank,now);
            if(id==30||id==33)return Support(id,bank,now);
            // Only a confirmed enhanced hit qualifies. A reserved charge gets
            // a soft accent, leaving both a slot and the words for its cut.
            if(now<shared||(!Opening(now)&&rng.Next(100)>=31)||reserved&&now-action[(actionCursor+1)%action.Length]<10)return Quiet;
            bool shortOnly=reserved||now<wordAt;
            int gold=Either(bank,shortOnly?-1:32,48,lastGold,34);
            if(gold<0||gold==lastGold&&shortOnly)return Quiet;
            supportPause=false;lastGold=gold;featured[8]=now+30;
            if(gold==32)wordAt=now+9;
            shared=now+2.9;clear=now+(gold==32?1.9:.78);
            RecordAction(now);
            return gold;
        }
    }
}
