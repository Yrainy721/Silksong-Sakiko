using System;

namespace Sakiko.Live {
    // Read-only inputs from the displayed player. A default cue on a shared
    // scene puppet, replay or loading frame leaves the authored pose intact.
    internal struct AttentionCue {
        internal bool live {get;set;}
        internal bool threat {get;set;}
        internal V aim {get;set;}
        internal bool contact {get;set;}
        internal bool hurt {get;set;}
        internal int hp {get;set;}
        internal int maximum {get;set;}
        internal int room {get;set;}
    }

    internal sealed partial class Motion {
        struct Feeling {
            internal float intent,lids,gold,bruise,resolve,breath,tired,sigh;
            internal float chain,waiting,clear,release,glint;
            internal bool fought;
            internal float fix,yaw,nod,quiet;
            internal V eyes;
        }
        Feeling feeling;
        internal float EyeShine {get{return feeling.gold;}}
        internal float BladeGleam {get{return feeling.glint;}}
        // Blend toward the last partial blink of the supplied Idle, in the
        // current nose frame. The clipping surfaces share the eyelid joints.
        // Don't squash or rotate the iris, the brows or the whole face.
        int[] lids;
        void NarrowEyes(float amount){
            Mat[] half=data.idle[28];
            Mat n=half[nose],p=source[nose];
            Mat move=Mat.Link(n.Pos,n.XY(20,0),p.Pos,p.XY(20,0));
            for(int i=0;i<lids.Length;i++){
                int k=lids[i];
                if(source[k].y-p.y<half[k].y-n.y)
                    source[k]=Mat.Blend(source[k],half[k].Then(move),amount);
            }
        }
        void FocusEyes(int bone,float amount){
            // The highlight stays clipped by the same moving eye mask.
            Mat a=source[bone];
            source[bone]=a.Then(Mat.Map(a.Pos,a.Pos,0,1+.62f*amount));
        }
        static float Fatigue(AttentionCue sense){
            if(sense.hp<=0||sense.maximum<1||sense.hp>=sense.maximum)return 0;
            if(sense.hp==1)return 1;
            if(sense.hp==2)return .68f;
            return sense.hp*5<sense.maximum*2?.38f:0;
        }
        bool ReadFeeling(ref Style q,Input u,bool turn,float speed,float dt,bool holding){
            AttentionCue s=u.attention;
            if(!s.live||!started||s.room!=before.attention.room||u.equipped!=before.equipped)feeling=new Feeling();
            if(!s.live)return false;
            string n=u.clip.name;Act a=u.clip.kind;
            bool roar=n=="Roar Lock"||n=="Roar To LookUp";
            bool defensive=a==Act.Guard||n.StartsWith("Parry ",StringComparison.Ordinal);
            bool windup=holding||Charging||a==Act.Charge||a==Act.LungePrep;
            bool cut=a==Act.Attack||a==Act.SilkRush||a==Act.Storm||a==Act.SilkBurst||
                a==Act.Volley||a==Act.Cast||u.score.Attack;
            bool combat=cut||defensive||windup;
            bool normal=u.canIdle&&grounded&&!turn&&!Stowed&&!holding&&!collecting&&!combat&&
                speed<=.16f&&Math.Abs(u.vy)<.35f&&hold<=0&&(n=="Idle"||n=="Idle Windy");
            ObserveLife(u,dt,normal,turn,combat);
            bool other=ScenePose||Interaction(a)||a==Act.Seat||a==Act.Music||
                a==Act.Collapse||a==Act.Revive||a==Act.Water||a==Act.Bind;
            if(other){
                feeling=new Feeling();
                // Keep each healing clip's authored beat and cancellation.
                // Ease into the closed-eye attachment as her grip settles.
                if(a==Act.Bind){
                    feeling.lids=.83f*M.Smooth(q.shut/.50f);
                    q.look+=1.45f*q.shut;
                }
                return false;
            }
            feeling.glint=0;
            float low=Fatigue(s);
            feeling.tired=M.Mix(feeling.tired,low,M.Response(dt,low>feeling.tired?5.8f:3.8f));
            if(s.hurt)feeling.bruise=.235f;
            else feeling.bruise=Math.Max(0,feeling.bruise-dt);
            float shock=M.Smooth(feeling.bruise/.165f);
            bool hurt=shock>0&&!cut&&!defensive&&!u.score.armored;
            if(hurt)q.shut=Math.Max(q.shut,shock);
            if(n=="Parry Clash")q.shut=Math.Max(q.shut,1-M.Smooth(u.frame/Math.Max(1,u.clip.fps*.092f)));
            // Hold a single expression through a flurry, including short
            // native Idle cells between attacks. No repeated torso impulse.
            if(combat)feeling.resolve=.24f;
            else feeling.resolve=Math.Max(0,feeling.resolve-dt);
            float guard=roar?.91f:defensive?.86f:windup?.78f:cut?.69f:.64f*M.Smooth(feeling.resolve/.18f);
            if(hurt)guard=.39f*shock;
            feeling.intent=M.Mix(feeling.intent,guard,M.Response(dt,guard>feeling.intent?31:11));
            bool crown=u.score.full&&!u.score.Attack&&windup;
            feeling.gold=M.Mix(feeling.gold,crown?1:0,M.Response(dt,crown?27:16));
            float narrow=crown?0:roar?.36f:windup?.53f:defensive?.29f:cut?.13f:
                Math.Max(.13f*M.Smooth(feeling.resolve/.17f),feeling.tired*(normal?.65f:.26f));
            if(hurt)narrow=Math.Max(narrow,.89f*shock);
            feeling.lids=M.Mix(feeling.lids,narrow,M.Response(dt,crown||cut?30:16));
            if(roar&&n=="Roar Lock")Mouth=Math.Max(Mouth,.17f+.09f*(1-M.Smooth(roarTime/.3f)));
            if(a==Act.Stagger&&!roar&&n.Contains("Hurt"))feeling.lids=Math.Max(feeling.lids,.46f);

            // A second real contact arms one short after-battle gesture.
            // Do not store a gesture across an interaction, scene or F8.
            feeling.chain=Math.Max(0,feeling.chain-dt);
            if(s.contact){
                if(feeling.chain>0)feeling.fought=true;
                feeling.chain=2.25f;feeling.waiting=0;
            }
            if(feeling.fought){
                feeling.waiting+=dt;
                if(feeling.waiting>5.5f)feeling.fought=false;
            }
            bool calm=normal&&!s.threat&&!s.contact&&!hurt;
            feeling.clear=calm?feeling.clear+dt:0;
            if(feeling.release>0&&!calm){
                feeling.release=0;
                current.shut=current.glance=current.eye=0;
            }
            if(feeling.fought&&feeling.clear>.47f&&feeling.waiting>.82f){
                feeling.release=.001f;feeling.fought=false;feeling.chain=0;
            }
            if(feeling.release>0){
                feeling.nod=feeling.yaw=0;feeling.eyes=new V();
                AfterBattle(ref q,feeling.release,feeling.tired);
                feeling.release+=dt;
                if(feeling.release>=1.57f)feeling.release=0;
                return true;
            }

            if(!normal){
                if(feeling.sigh>0&&combat)current.shut=0;
                feeling.fix=feeling.yaw=feeling.nod=feeling.quiet=feeling.sigh=0;
                feeling.eyes=new V();
                return false;
            }
            feeling.quiet+=dt;
            if(s.threat)feeling.fix+=dt;
            else feeling.fix=0;
            float tired=feeling.tired;
            if(tired>.012f)TiredRest(ref q,dt,s.threat);
            bool brief=s.threat||feeling.fought||feeling.chain>0||tired>.012f;
            if(brief&&quietTime>=QuietWait)current.shut=current.glance=current.eye=0;
            if(IdleLife(ref q,u,dt,brief||hurt))return true;
            if(quietTime<QuietWait-.42f||brief)FollowEyes(ref q,s,dt,u.ambient.edge&&!brief&&u.rehearsal!=-1);
            return brief;
        }

        void FollowEyes(ref Style q,AttentionCue s,float dt,bool ledge){
            // Small saccade, then a softer follow from the neck. Rear targets
            // only draw the eyes sideways. Nothing drives the actor facing.
            float dx=s.aim.x,dy=s.aim.y;
            bool rear=dx<-.4f;
            float weight=s.threat?1:0;
            if(s.threat){
                float t=feeling.fix%3.56f;
                weight=M.Smooth(t/.09f)*(1-.84f*Ramp(t,1.85f,2.35f))*(1-Ramp(t,3.24f,3.56f));
            }
            if(s.threat){
                // A brief shoulder catch follows the gaze. No auto-facing,
                // and no second pulse as another nearby target takes over.
                float notice=Envelope(feeling.fix,.065f,.21f,.28f,.71f);
                q.look-=1.87f*notice;q.lean+=.94f*notice;
                q.free-=1.62f*notice;
                feeling.intent=Math.Max(feeling.intent,.36f*weight);
            }
            float horizontal=rear?-1.48f:M.Clamp(dx*.45f,-.35f,.95f);
            float height=M.Clamp(dy/(1+.22f*Math.Abs(dx)),-1,1);
            V goal=new V(horizontal*weight,height*weight*(rear?.5f:1.64f));
            // A small look around during the gap before the conducting pose.
            if(ledge){
                // Look down after stopping. The eyes find the drop first;
                // the chin catches up without moving either foot.
                float t=feeling.quiet;
                float eyes=Envelope(t,.91f,1.18f,2.47f,3.13f);
                float chin=Envelope(t,1.07f,1.78f,2.51f,3.66f);
                goal=new V(.63f*eyes,1.54f*eyes);
                q.look+=10.7f*chin;
                q.shut=Math.Max(q.shut,Envelope(t,2.66f,2.73f,2.79f,2.91f));
            }else if(!s.threat&&feeling.quiet<4.1f&&feeling.tired<.12f){
                float look=Envelope(feeling.quiet,2.19f,2.38f,2.79f,3.12f);
                goal=new V(-.71f*look,-.42f*look);
            }
            feeling.eyes=V.Mix(feeling.eyes,goal,M.Response(dt,22));
            float delay=M.Smooth((feeling.fix-.09f)/.22f);
            feeling.yaw=M.Mix(feeling.yaw,rear?0:65*weight*horizontal*delay,M.Response(dt,7));
            feeling.nod=M.Mix(feeling.nod,rear?0:height*7.8f*weight*delay,M.Response(dt,8));
            q.glance+=feeling.eyes.x;q.eye+=feeling.eyes.y;q.look+=feeling.nod;
        }
        void TiredRest(ref Style q,float dt,bool alert){
            float amount=feeling.tired*M.Smooth(feeling.quiet/.43f);
            feeling.breath=M.Wrap(feeling.breath+dt*(.42f+.29f*amount));
            float breath=.5f-.5f*M.Cos(feeling.breath);
            float deep=M.Smooth((amount-.4f)/.6f);
            float sigh=0;
            if(!alert&&amount>.86f){
                feeling.sigh=(feeling.sigh+dt)%5.4f;
                sigh=Envelope(feeling.sigh,.97f,1.36f,1.62f,2.09f);
                q.shut=Math.Max(q.shut,sigh);
                Mouth=Math.Max(Mouth,(.14f+.20f*sigh)*breath);
            }else feeling.sigh=0;
            float sink=amount*(1-breath);
            q.lean+=deep*3.55f+sink*1.72f+1.33f*sigh;
            q.look+=deep*1.9f+sink*1.48f+2.35f*sigh;
            q.shift.y+=1.45f*sink+.8f*deep;
            // Lower the hand at the elbow and flatten the point to preserve
            // ground clearance. Keep the skirt grip and both soles planted.
            q.armTop-=3.2f*deep;q.armLow-=4.8f*deep+1.7f*sink;
            q.angle-=4*deep+1.9f*sink;
            q.free+=1.6f*sink;q.flare+=.85f*amount*breath;
        }
        void AfterBattle(ref Style q,float t,float tired){
            float ready=Envelope(t,0,.34f,.57f,1.39f);
            float flick=Envelope(t,.46f,.585f,.603f,.81f);
            float echo=Envelope(t,.588f,.78f,.81f,1.15f);
            float outBreath=Envelope(t,.75f,1.07f,1.15f,1.55f);
            float power=1-.36f*tired;
            q.armTop+=power*(4.1f*ready-2.3f*flick);
            q.armLow-=power*(27*ready+6.3f*flick-3.8f*echo);
            q.angle-=power*(31*ready-19*flick+5*echo);
            q.look+=3.8f*ready+2.3f*outBreath;
            q.lean+=1.55f*flick+1.45f*outBreath;
            q.skew-=3*ready-1.85f*flick;
            q.eye+=.72f*ready;q.shut=Envelope(t,.84f,.95f,1.07f,1.24f);
            q.free-=4.8f*ready;q.flare+=1.6f*echo;
            q.wind+=1.6f*echo-.8f*outBreath;
            q.shift.y-=.93f*ready-.78f*outBreath;
            Mouth=Math.Max(Mouth,.23f*outBreath);
            feeling.glint=Envelope(t,.466f,.568f,.59f,.692f)*power;
        }
    }
}
