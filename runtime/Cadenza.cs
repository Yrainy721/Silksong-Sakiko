namespace Sakiko.Live {
    internal sealed partial class Motion {
        // A separate clock survives a loop of the six-cell Idle. Only the
        // controllable hero can start a phrase. Shared room actors cannot.
        const float QuietWait=4.5f;
        const float FirstTap=1.315f, SecondTap=2.035f, NoteLife=.63f;
        float quietTime;
        internal float NoteProgress {get;private set;}
        internal V NoteOrigin {get;private set;}
        internal bool LastBeat {get;private set;}

        void EndRest(){
            quietTime=0;NoteProgress=0;LastBeat=false;ResetRecital();
        }
        static float Envelope(float t,float start,float high,float release,float end){
            return M.Smooth((t-start)/(high-start))*M.Smooth((end-t)/(end-release));
        }
        void RestPhrase(ref Style q,Input u,bool turn,float speed,float dt){
            string clip=u.clip.name;
            if(!u.canIdle||u.clip.kind!=Act.Rest||(clip!="Idle"&&clip!="Idle Windy")||
               turn||!grounded||Charging||Stowed||hold>0||collecting||speed>.16f||
               u.vy<-.35f||u.vy>.35f){
                if(quietTime>=QuietWait){
                    // Give the incoming expression its eyelids on the first
                    // tick. Let the regular arm and cloth solvers take over.
                    current.shut=current.glance=current.eye=0;
                }
                EndRest();return;
            }
            if(u.rehearsal>0){
                if(u.rehearsal>=phraseLengths.Length){EndRest();return;}
                if(u.replayStart){
                    phrase=(IdleAct)u.rehearsal;phraseTime=0;quietTime=QuietWait;
                }else if(phrase==IdleAct.None)return;
                else phraseTime+=dt;
                if(phraseTime>=phraseLengths[(int)phrase]){EndRest();return;}
            }else{
                quietTime+=dt;
                if(!ScheduleRest(dt))return;
            }
            float t=phraseTime;
            switch(phrase){
                case IdleAct.Blade:StudyBlade(ref q,t,u.score);return;
                case IdleAct.Sky:LookSky(ref q,t);return;
                case IdleAct.Listen:return;
                case IdleAct.Sleep:NodOff(ref q,t);return;
                case IdleAct.Bow:Curtsey(ref q,t);return;
                case IdleAct.Conduct:break;
                default:return;
            }
            // Hear the pickup, raise the point, then count two soft beats.
            // The elbow opens first. The wrist answers a little later and
            // the tip decelerates below the eyes before each rebound.
            float listen=Envelope(t,0,.48f,.67f,1.14f);
            float lift=Envelope(t,.30f,.98f,2.39f,3.32f);
            float baton=Envelope(t,.44f,1.04f,2.5f,3.4f);
            float one=Envelope(t,1.065f,1.26f,1.303f,1.65f);
            float two=Envelope(t,1.76f,1.98f,2.046f,2.48f);
            float tap=one+.77f*two;
            float finish=Envelope(t,2.03f,2.43f,2.53f,3.26f);
            float nod=Envelope(t,1.14f,1.34f,1.38f,1.72f)+
                       .65f*Envelope(t,1.81f,2.05f,2.11f,2.47f);

            q.glance=.31f*listen+.38f*finish;
            q.eye=.85f*listen-.52f*finish;
            q.shut=Envelope(t,.42f,.64f,2.13f,2.36f);
            q.look+=4.6f*listen-4.2f*lift+5.5f*nod-2.4f*finish;
            q.lean+=1.4f*listen-2.4f*lift+2.2f*nod;
            q.shift+=new V(-2.2f*lift+1.7f*tap,-1.3f*lift+1.9f*nod);
            q.skew+=4.4f*lift-2.8f*tap;
            q.armTop+=-12.5f*lift+3.9f*tap+2.5f*finish;
            q.armLow+=-33*baton+12.5f*tap-3.5f*finish;
            q.angle+=-29*baton+15*tap+3.5f*finish;
            q.free-=12*lift+4*nod;
            q.flare+=2.5f*lift;
        }
        static void Curtsey(ref Style q,float t){
            // A smaller acknowledgement after a long rest. Gather the lace
            // before the bow. The feet stay planted while the torso rises.
            float hem=Envelope(t,0,.54f,1.64f,2.54f);
            float bow=Envelope(t,.28f,.99f,1.24f,2.12f);
            float head=Envelope(t,.22f,.86f,1.34f,2.19f);
            q.shut=Envelope(t,.41f,.68f,1.32f,1.63f);
            q.glance=-.42f*hem;q.eye=.75f*head;
            q.shift+=new V(-2.4f*bow,4.8f*bow);
            q.lean+=7.3f*bow;q.look+=5.6f*head;q.skew-=4.2f*hem;
            q.free-=35*hem;q.flare+=5*hem;q.lift+=2.2f*hem;
            q.armTop+=4.2f*hem;q.armLow-=9.5f*bow;
            q.angle-=7.3f*bow;
        }
        void PlaceBeat(){
            // Capture the solved tip once per beat. The note drifts from the
            // contact point instead of being dragged back up by the sword.
            if(phrase!=IdleAct.Conduct){NoteProgress=0;return;}
            float t=phraseTime;
            bool last=t>=SecondTap;
            float age=t-(last?SecondTap:FirstTap);
            if(age<0||age>=NoteLife){NoteProgress=0;return;}
            if(NoteProgress<=0||last!=LastBeat)NoteOrigin=tip;
            LastBeat=last;NoteProgress=age/NoteLife;
        }
    }
}
