using System;
namespace Sakiko.Live {
    internal sealed partial class Motion {
        // All observations belong to a single, controllable actor. A cue may
        // survive a short landing, never a room, hit, cut, dialogue or rest.
        enum Respite { None, Run, Bind, Shore }
        struct LivingState {
            internal Respite pending,playing;
            internal float run,wet,expiry,age,wind,rain,still;
            internal bool closing;
        }
        LivingState living;
        void ObserveLife(Input u,float dt,bool normal,bool turn,bool combat){
            AttentionCue s=u.attention;
            if(!started||!before.attention.live||before.attention.room!=s.room||
               before.equipped!=u.equipped||before.rehearsal>0||turn)
                living=new LivingState();
            Act a=u.clip.kind;
            // The quiet eyelids may not be carried into a new attack or talk.
            if(living.closing&&(!normal||s.hurt||s.threat||s.contact)){
                current.shut=0;living.closing=false;
            }
            bool run=a==Act.Sprint||a==Act.Run;
            bool swim=a==Act.Water||u.ambient.immersed;
            // Holster resolves *after* posture. On the first idle sample after
            // binding or wading the previous tool may still be stowed.
            bool returning=a==Act.Rest&&u.canIdle&&!u.air&&Math.Abs(u.vx)<.16f&&
                (u.clip.name=="Idle"||u.clip.name=="Idle Windy");
            bool transit=returning||a==Act.Brake||a==Act.Land||a==Act.Hard||a==Act.Air||a==Act.Walk;
            if(s.hurt||s.contact||combat||s.threat||u.rehearsal==-1||
               (!normal&&!run&&!swim&&!transit&&a!=Act.Bind)){
                living=new LivingState();return;
            }
            if(!normal){
                living.playing=Respite.None;
                living.age=living.still=living.rain=living.wind=0;
            }
            living.expiry=Math.Max(0,living.expiry-dt);
            if(living.expiry<=0)living.pending=Respite.None;
            if(swim){
                living.run=0;living.wet+=dt;
                if(living.wet>.38f){living.pending=Respite.Shore;living.expiry=1.18f;}
            }else if(a==Act.Bind){
                living.wet=living.run=0;
                if(living.pending!=Respite.Bind)living.pending=Respite.None;
                // A cancelled spool never produces a recovery gesture.
                if(before.attention.live&&s.hp>before.attention.hp){
                    living.pending=Respite.Bind;living.expiry=1.6f;
                }else if(u.clip.name.Contains("Cancel"))living.pending=Respite.None;
            }else if(run&&Math.Abs(u.vx)>3){
                living.wet=0;
                living.run+=dt*(a==Act.Sprint?1:.61f);
                if(living.run>.92f){living.pending=Respite.Run;living.expiry=.73f;}
            }else{
                living.wet=0;living.run=0;
                if(returning&&before.clip!=null&&before.clip.kind==Act.Bind&&s.hp>before.attention.hp){
                    living.pending=Respite.Bind;living.expiry=.75f;
                }
            }
            if(normal&&living.pending!=Respite.None){
                living.playing=living.pending;living.pending=Respite.None;living.age=0;
            }
        }
        // Subtle movements of the rib cage and chin around a planted pelvis.
        // Keep both hand attachments, and give the hair and lace their own lag.
        bool IdleLife(ref Style q,Input u,float dt,bool reserved){
            bool busy=reserved||u.ambient.edge||u.rehearsal==-1;
            if(busy){
                living.playing=Respite.None;
                living.still=living.rain=living.wind=0;
                return false;
            }
            living.still+=dt;
            float t=living.age;
            if(living.playing!=Respite.None){
                living.age+=dt;
                float breath=Envelope(t,.04f,.36f,.45f,1.31f);
                float exhale=Envelope(t,.42f,.83f,.94f,1.62f);
                float lace=Envelope(t,.51f,1.03f,1.09f,1.75f);
                if(living.playing==Respite.Run){
                    float catchUp=Envelope(t,.03f,.22f,.29f,.64f);
                    q.lean+=3.65f*catchUp+2.3f*exhale;
                    q.look+=2.8f*catchUp-2.55f*breath+2.45f*exhale;
                    q.shift.y+=1.45f*catchUp-1.26f*breath+.91f*exhale;
                    q.free-=3.5f*catchUp+2.2f*lace;
                    q.wind+=3.7f*catchUp-1.6f*lace;
                    Mouth=Math.Max(Mouth,.33f*catchUp+.22f*exhale);
                    q.shut=Math.Max(q.shut,Envelope(t,.66f,.76f,.81f,.97f));
                }else if(living.playing==Respite.Bind){
                    q.lean+=1.72f*exhale-1.45f*breath;
                    q.look+=4.1f*exhale-3.25f*breath;
                    q.shift.y+=1.2f*exhale-1.54f*breath;
                    q.shut=Math.Max(q.shut,Envelope(t,.24f,.42f,.73f,1.02f));
                    q.flare+=1.7f*lace;q.free-=2.4f*breath;
                    Mouth=Math.Max(Mouth,.28f*exhale);
                }else{
                    float tip=Envelope(t,.06f,.39f,.44f,.78f);
                    float toss=Envelope(t,.43f,.62f,.68f,.96f);
                    float driftBack=Envelope(t,.68f,1.01f,1.06f,1.52f);
                    q.look+=6.7f*tip-4.8f*toss+2.1f*driftBack;
                    q.glance-=.89f*tip;q.lean+=2.55f*tip-.92f*toss;
                    q.shut=Math.Max(q.shut,Envelope(t,.32f,.44f,.63f,.82f));
                    q.wind+=4*tip-6*toss+2.8f*driftBack;
                    q.lift+=4.7f*toss;q.flare+=3.2f*driftBack;
                    q.free-=5.3f*breath-1.3f*lace;
                }
                living.closing=q.shut>.15f;
                if(living.age>1.77f)living.playing=Respite.None;
                return true;
            }
            // Let longer, authored idle phrases have complete control.
            if(quietTime>QuietWait-.12f)return false;
            float entry=M.Smooth(living.still/.42f)*(1-M.Smooth((quietTime-3.66f)/.69f));
            float phase=living.still*.30f;
            float inhale=.5f-.5f*M.Cos(phase+.047f*M.Wave(phase));
            float lag=.5f-.5f*M.Cos(phase-.083f);
            q.look+=entry*(1.45f*lag-1.89f*inhale);
            q.lean+=entry*(.88f*lag-1.29f*inhale);
            q.shift.y-=entry*.89f*inhale;
            q.free-=entry*1.45f*lag;q.flare+=entry*1.33f*lag;
            float air=Math.Max(u.ambient.windy?.67f:0,Math.Abs(u.ambient.flow));
            living.wind=M.Mix(living.wind,air,M.Response(dt,5));
            living.rain=u.ambient.rain?living.rain+dt:0;
            float squint=entry*living.wind*(.78f+.20f*M.Wave(phase*1.6f));
            if(squint>.005f){
                q.look+=5.6f*squint;q.lean+=2.2f*squint;
                q.free-=3.6f*squint;feeling.lids=Math.Max(feeling.lids,.48f*squint);
            }
            if(living.rain>0){
                float tap=entry*Envelope(living.rain,1.41f,1.58f,1.69f,2.15f);
                float listen=entry*Envelope(living.rain,1.83f,2.43f,2.87f,3.72f);
                q.look+=3.7f*tap-7.3f*listen;q.glance+=.53f*listen;
                q.eye-=1.1f*listen;q.free-=1.7f*listen;
                q.shut=Math.Max(q.shut,entry*Envelope(living.rain,1.40f,1.49f,1.58f,1.78f));
                q.lift+=1.9f*tap;
            }
            living.closing=q.shut>.15f;
            return false;
        }
    }
}
