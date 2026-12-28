namespace Sakiko.Voices {
    // These edges are consumed even if a take is muted, busy, or on cooldown.
    // RepeatAntic, a looping cast and multiple targets never queue another roll.
    internal sealed class VoiceEvents {
        int family=-1,contact;
        bool released,winding,finishing,wounded;
        internal void Reset(){
            family=-1;released=false;
            ForgetHarvest();
        }
        internal void ForgetHarvest(){contact=0;winding=finishing=wounded=false;}
        internal int Silk(string name){
            int slot=-1;
            bool active=false;
            switch(name){
                case "AirSphere Antic":case "AirSphere RepeatAntic":case "AirSphere End":slot=24;break;
                case "AirSphere Attack":slot=24;active=true;break;
                case "NeedleThrow AnticG":case "NeedleThrow AnticA":case "NeedleThrow Catch":slot=25;break;
                case "NeedleThrow Throwing":slot=25;active=true;break;
                case "Parry Stance":case "Parry Stance Ground":case "Parry Ready":
                case "Parry Recover":case "Parry Recover Ground":slot=26;break;
                case "Parry Clash":case "Parry Dash":slot=26;active=true;break;
                case "Silk Charge Antic":case "Silk Charge Antic Zap":
                case "Silk Charge Recover":case "Silk Charge Recover Zap":slot=27;break;
                case "Silk Charge":case "Silk Charge Zap":slot=27;active=true;break;
                case "Silk Bomb Antic":case "Silk Bomb Recover":slot=28;break;
                case "Silk Bomb Loop":case "Silk Bomb Antic Q":slot=28;active=true;break;
                case "Silk Boss Needle Cast":slot=29;active=true;break;
            }
            if(family!=slot){family=slot;released=false;}
            if(!active||released)return -1;
            released=true;
            return slot;
        }
        internal int Harvest(bool wind,bool live,float finish,int hitId,float age,bool guarded){
            bool cut=live&&!finishing&&finish>=0&&finish<.2f;
            bool brace=guarded&&!wounded;
            bool gold=hitId>0&&hitId!=contact&&age>=0&&age<.15f;
            bool start=wind&&!winding;
            winding=wind;finishing=live;wounded=guarded;
            if(hitId>0)contact=hitId;
            return cut?31:brace?33:gold?32:start?30:-1;
        }
    }
}
