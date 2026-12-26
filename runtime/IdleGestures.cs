using System;
namespace Sakiko.Live {
    internal sealed partial class Motion {
        enum IdleAct { None, Blade, Sky, Conduct, Bow, Listen, Sleep }
        IdleAct phrase,previousPhrase;
        internal int ActivePhrase {get{return (int)phrase;}}
        internal float PhraseProgress {get{return phrase==IdleAct.None?0:M.Sat(phraseTime/phraseLengths[(int)phrase]);}}
        static readonly float[] phraseLengths={0,3.75f,3.5f,3.42f,2.58f,583f/30f,4.85f};
        const int recordBit=1<<(int)IdleAct.Listen, sleepBit=1<<(int)IdleAct.Sleep;
        float phraseTime,nextPhrase;
        int restBag;
        // Private selection state: never consume the game's random stream.
        uint idleSeed=unchecked((uint)Environment.TickCount)|1u;
        float RestRandom(){
            idleSeed^=idleSeed<<13;idleSeed^=idleSeed>>17;idleSeed^=idleSeed<<5;
            return (idleSeed&65535)/65536f;
        }
        void ResetRecital(){
            phrase=IdleAct.None;phraseTime=nextPhrase=0;restBag=0;
            idleArt=new IdleDetail();
        }
        IdleAct ChooseRest(){
            // Sliding windows, without replacement. Prefer a first gramophone
            // performance after 25 seconds, reserve the drowsy pose for 45+.
            IdleAct lastAllowed=quietTime<10?IdleAct.Sky:quietTime<25?IdleAct.Bow:quietTime<45?IdleAct.Listen:IdleAct.Sleep;
            int pool=(2<<(int)lastAllowed)-2;
            if(quietTime>=25&&(restBag&recordBit)==0&&previousPhrase!=IdleAct.Listen)return IdleAct.Listen;
            int choices=pool&~restBag;
            if(choices==0){
                restBag=0;choices=pool;
            }
            int last=1<<(int)previousPhrase;
            if((choices&~last)!=0)choices&=~last;
            int count=0;
            IdleAct chosen=IdleAct.None;
            for(int i=1;i<phraseLengths.Length;i++){
                if((choices&(1<<i))==0)continue;
                if(RestRandom()*++count<1)chosen=(IdleAct)i;
            }
            return chosen;
        }
        bool ScheduleRest(float dt){
            if(nextPhrase==0)nextPhrase=QuietWait+1.12f*RestRandom();
            if(phrase!=IdleAct.None){
                phraseTime+=dt;
                if(phraseTime<phraseLengths[(int)phrase])return true;
                phrase=IdleAct.None;
                nextPhrase=quietTime+3.8f+3.85f*RestRandom();
                // Preserve the long-idle reveal even on a fast series of short poses.
                if(quietTime>=17&&(restBag&recordBit)==0)nextPhrase=Math.Max(nextPhrase,25.1f);
                if(quietTime>=36&&(restBag&sleepBit)==0)nextPhrase=Math.Max(nextPhrase,45.1f);
            }
            if(quietTime<nextPhrase)return false;
            phrase=previousPhrase=ChooseRest();
            restBag|=1<<(int)phrase;
            phraseTime=0;
            return true;
        }

        struct IdleDetail {
            internal float polish,reflection;
            internal bool golden;
        }
        IdleDetail idleArt;
        internal float RecordTime {get{return phrase==IdleAct.Listen?phraseTime:-1;}}
        internal float RecordPitch,RecordLids;
        internal float Shine {get{return idleArt.polish;}}
        internal float ShinePosition {get{return idleArt.reflection;}}
        internal bool GoldReflection {get{return idleArt.golden;}}
        // V5 render acknowledgement. Only transfer the visible pose, never
        // schedule another idle or retain a reference to the sibling plugin.
        internal void WritePortrait(float[] dst,float victoryAge){
            float tilt=0,drop=0,lids=0;
            bool active=before.attention.live&&!ScenePose&&!Interaction(activity)&&
                activity!=Act.Seat&&activity!=Act.Music&&activity!=Act.Collapse&&activity!=Act.Revive;
            bool follow=active&&phrase!=IdleAct.None;
            if(follow){
                float nod=M.Clamp(current.look,-16,19);
                tilt=.54f*nod*before.face;
                drop=.115f*nod;
                lids=current.shut;
                if(phrase==IdleAct.Listen){
                    tilt=.58f*RecordPitch*before.face;drop=.10f*RecordPitch;lids=RecordLids;
                }else if(phrase==IdleAct.Blade){
                    drop+=.66f*current.eye;
                    lids=Math.Max(lids,.53f*M.Sat(current.eye));
                }
            }
            dst[2]=follow?1:0;
            dst[3]=tilt;dst[4]=drop;dst[5]=lids;
            dst[6]=active?feeling.tired:0;
            dst[7]=active?M.Sat(feeling.bruise/.165f):0;
            dst[8]=active?Envelope(victoryAge,0,.055f,.32f,.54f):0;
        }
        static void StudyGrip(ref Style q,float lift,float wristTurn,float holdPoint){
            q.armTop-=11*lift;q.armLow-=57*lift+4*wristTurn;
            q.angle-=35*holdPoint+7*wristTurn;
        }
        void StudyBlade(ref Style q,float t,HarvestCue score){
            float lift=Envelope(t,.12f,.99f,2.65f,3.61f);
            float wristTurn=Envelope(t,.96f,1.81f,1.99f,2.71f);
            float tip=Envelope(t,1.31f,2.06f,2.24f,2.95f);
            float holdPoint=Envelope(t,.29f,1.1f,2.44f,3.53f);
            StudyGrip(ref q,lift,wristTurn,holdPoint);
            q.skew-=3*lift;q.lean-=1.55f*lift;
            q.look+=9*lift-9.7f*tip;q.glance+=1.07f*tip-.5f*lift;
            q.eye+=1.39f*lift-1.86f*tip;
            q.shut=Envelope(t,2.43f,2.54f,2.61f,2.75f);
            idleArt.polish=Envelope(t,1.04f,1.34f,1.83f,2.15f);
            idleArt.reflection=M.Mix(.12f,.97f,M.Smooth((t-1.02f)/1.09f));
            idleArt.golden=score.linked&&score.available;
        }
        static void LookSky(ref Style q,float t){
            float eyes=Envelope(t,.05f,.37f,2.12f,2.74f);
            float chin=Envelope(t,.24f,1.16f,2.19f,3.25f);
            float stretch=Envelope(t,.43f,1.38f,1.91f,3.38f);
            q.eye-=1.7f*eyes;q.glance+=eyes*(.7f-1.19f*M.Smooth((t-1.38f)/.48f));
            q.look-=15.2f*chin;q.lean-=2.95f*stretch;
            q.shut=Envelope(t,1.3f,1.41f,1.48f,1.64f);
            q.armLow+=2.3f*stretch;q.angle-=2*stretch;
            q.free-=3.1f*stretch;q.lift+=1.1f*stretch;
        }
        static void NodOff(ref Style q,float t){
            float fade=Envelope(t,.14f,1.03f,2.51f,2.68f);
            float first=Envelope(t,.47f,1.28f,1.39f,1.74f);
            float sink=Envelope(t,1.55f,2.47f,2.53f,2.82f);
            float start=Envelope(t,2.56f,2.84f,2.89f,3.36f);
            float neat=Envelope(t,3.06f,3.75f,3.86f,4.73f);
            q.shut=Math.Max(fade,Envelope(t,3.18f,3.28f,3.37f,3.52f));
            q.look+=3*fade+6*first+14*sink-8*start+2*neat;
            q.lean+=2.2f*first+6*sink-3.4f*start-1.3f*neat;
            q.shift.y+=1.4f*first+2.85f*sink-1.1f*start;
            q.armLow-=5*sink+9*start;q.angle-=4*sink+7*start;
            q.eye-=.92f*start;q.glance-=.72f*neat;
            q.free-=13*neat;q.flare+=2*neat;
            q.skew-=2.6f*start;
        }

    }
}
