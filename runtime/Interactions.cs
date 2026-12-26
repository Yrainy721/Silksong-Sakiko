using System;
namespace Sakiko.Live {
    internal sealed partial class Clip {
        // Keep the native timeline and frame count. Route only the wounded
        // conversation cells through the same arm, lace and prop path as Talk.
        Clip ordinaryConversation;
        internal Clip DialoguePose(){
            if(kind!=Act.Listen||!name.Contains("Hurt")||
                !(name.Contains("Talk")||name.Contains("Listen")))return this;
            if(ordinaryConversation==null){
                ordinaryConversation=(Clip)MemberwiseClone();
                ordinaryConversation.kind=Act.Talk;
            }
            return ordinaryConversation;
        }
    }
    internal sealed partial class Motion {
        // These are body clips. Their phases are supplied by tk2d. The mod
        // creates no item, inventory, dialogue, movement or travel events.
        public bool BackVisible {get;private set;}
        public bool HandsBusy {get;private set;}
        public bool ReadingMap {get{return activity==Act.Chart||
            Stowed&&current.page>=.04f&&current.page>=Math.Max(current.mend,current.song);}}
        public float PaperRoll {get{return spin;}}
        public float TurnWidth {get;private set;}
        public float Mouth {get;private set;}
        public float HeadTurn {get;private set;}
        public V Collar {get{return pose[headId].Pos;}}
        float depthStep,depthWalk,depthTurn,throwPhase;
        Spring doorLag;
        Act activity;
        static bool Interaction(Act a){return a>=Act.Chart&&a<=Act.Craft;}
        static bool ReadingStep(Input u){
            return u.clip.kind==Act.Chart&&(u.clip.name=="Map Walk"||
                u.clip.name=="Map Turn"&&Math.Abs(u.vx)>.14f);
        }
        void BeginAction(Input u){
            activity=u.clip.kind;
            BackVisible=false;TurnWidth=1;HeadTurn=Mouth=throwPhase=0;
            HandsBusy=activity==Act.Chart||activity==Act.Craft;
        }
        static void Poise(ref Style q){
            q.left=new V(NearSole,0);q.right=new V(FarSole,0);q.open=1;
            Carry(ref q,0,0,0);
        }
        void ReadChart(ref Style q,Input u,bool walk,float speed){
            string name=u.clip.name;
            bool open=name=="Map Open",away=name=="Map Away";
            float f=u.frame,t=f/u.clip.Count;
            float flip=name=="Map Turn"?Pulse(t):0;
            if(walk)Ground(ref q,step,speed);else Poise(ref q);
            // Slightly lift the forearms before the first page is visible.
            // A held map keeps its grip on both sides of a direction change.
            float show=open?M.Smooth((f+.20f)/1.63f):away?1-M.Smooth((f+.12f)/1.63f):1;
            float raise=open?M.Smooth((f+.72f)/1.47f):away?1-M.Smooth(f/1.92f):1;
            float read=walk?M.Wave(2*step-.1f):M.Wave(clock*.75f);
            q.page=show;q.gesture=.68f*read-.75f*flip;
            q.lean+=2.6f*raise+2.5f*flip;q.look+=raise*(11+.75f*read)-3*flip;
            q.eye=.89f*raise;q.glance=raise*(-.42f+.42f*M.Wave(clock*.5f));
            q.skew+=6*flip;q.free=-7*raise;
            q.armTop=M.Mix(q.armTop,132-5*flip+1.4f*read,raise);
            q.armLow=M.Mix(q.armLow,6-4*flip+2*read,raise);
            q.angle=M.Mix(q.angle,9,raise);
        }
        void Doorway(ref Style q,Input u,float dt,bool init){
            Poise(ref q);
            string n=u.clip.name;float f=u.frame;
            bool entering=n=="Enter",outward=n=="Exit",last=n=="Exit Door To Idle";
            bool toBack=entering||n=="TurnToBG"||n=="TurnToBG Loop";
            bool fromBack=n=="TurnToFG"||n=="TurnFromBG"||n=="TurnFromBG Loop";
            float spinIn=M.Smooth((f+.12f)/(entering?2.65f:1.92f));
            float facing=toBack?spinIn:fromBack?1-spinIn:n=="Idle BG"?1:0;
            float pivot=Pulse(facing);
            depthTurn=pivot*(toBack?1:-1);
            BackVisible=facing>=.5f;
            TurnWidth=1-.21f*pivot;
            // Enter has three lead frames followed by a nine-cell loop.
            // Exit has two lead frames. The short exit reuses its last step.
            float loop=entering?3:2;
            depthStep=last?(f+4)/9f:M.Wrap((f-loop)/9f);
            depthWalk=entering||outward?M.Smooth(f/loop):last?1-M.Smooth((f-.8f)/4.1f):0;
            float stepWave=M.Wave(depthStep)*depthWalk;
            float l=Math.Max(stepWave,0),r=Math.Max(-stepWave,0);
            q.left.x+=4*l+4*pivot;q.right.x+=3*depthWalk-4*r;
            q.left.y=8*l*l+4*pivot;q.right.y=8*r*r;
            q.lt=8*l;q.rt=-7*r;q.open=1-.52f*depthWalk;
            q.shift=new V(2.4f*stepWave-2.2f*depthTurn,1.5f*depthWalk+1.45f*M.Cos(2*depthStep)*depthWalk);
            q.lean=2.8f*stepWave+4*depthTurn;q.look=-q.lean*.63f+3*pivot;
            q.glance=depthTurn;q.eye=-.25f*depthWalk;
            q.skew=10*depthTurn+4*stepWave;q.flare=5*pivot+2*depthWalk;
            q.wind=7*depthTurn+2*stepWave;q.armTop+=10*stepWave;q.armLow+=6*stepWave;
            bool start=init||before.clip.kind!=Act.Door;
            doorLag.Follow(depthTurn-.31f*stepWave,3.8f,dt,start);
        }
        void Converse(ref Style q,Input u){
            Poise(ref q);
            string n=u.clip.name;
            float f=u.frame,t=f/u.clip.Count;
            bool half=n.StartsWith("Look Up Half",StringComparison.Ordinal);
            bool saying=n=="Talking Standard"||n=="Talking Backward"||n.EndsWith(" Talk",StringComparison.Ordinal)||
                n.Contains("Hurt Talk")&&!n.Contains("Turn");
            float turn=M.Smooth((f+.08f)/1.92f);
            HeadTurn=n=="Turn Head Backward"||n=="Idle Hurt Talk Turn Backward"?turn:
                n=="Turn Head Forward"||n=="Idle Hurt Talk Turn Forward"?1-turn:
                n.EndsWith(" Backward",StringComparison.Ordinal)?1:0;
            // Do not restart the look when a six-cell hold loops.
            float look=n=="Look Up Talk"||n.Contains(" Up")&&!half?-15:
                n=="Look Down Talk"||n.Contains(" Down")?12:half?-7.4f:0;
            if(n.Contains("Windy"))q.wind=11;
            if(n=="Look Up Half")look*=M.Smooth((f+.23f)/1.23f);
            if(n=="Look Up Half End"||n=="Look Up Half End ToIdle")look*=1-M.Smooth(f);
            float turnBeat=Pulse(HeadTurn);
            float inflection=saying?M.Wave(t)*.77f+.23f*M.Wave(2*t):0;
            // The supplied alternate lip is on the F_Mouth bone. Two short
            // syllables share the clip clock and leave silent loop seams.
            Mouth=saying?Math.Max(Pulse((t-.03f)/.36f),.69f*Pulse((t-.47f)/.27f)):0;
            q.lean=-2.8f*HeadTurn+1.15f*inflection;
            q.look=look+1.1f*inflection+2.3f*turnBeat+.48f*M.Wave(clock*.75f);
            q.eye=look/19f+.11f*inflection;q.glance=.42f-.61f*turnBeat;
            q.skew=-4*HeadTurn;q.shut=.61f*turnBeat;
            q.armTop+=1.4f*inflection;q.armLow-=2.6f*inflection;
        }
        void CollectItem(ref Style q,Input u){
            Poise(ref q);
            string n=u.clip.name;float f=u.frame;
            bool standing=n.StartsWith("Collect Stand",StringComparison.Ordinal);
            bool first=n.Contains(" 1"),last=n.Contains(" 3"),quick=n.EndsWith(" Q",StringComparison.Ordinal);
            if(standing){
                float reach=first?M.Smooth((f+.25f)/4.65f):last?1-M.Smooth((f+.2f)/3.55f):1;
                q.offer=reach;q.lean=5*reach;q.look=4*reach;q.eye=.72f*reach;
                q.shift.x+=2.7f*reach;q.skew=3.2f*reach;
                q.armTop=M.Mix(q.armTop,64,reach);q.armLow=M.Mix(q.armLow,-22,reach);
                q.angle=M.Mix(q.angle,-5,reach);q.open-=.34f*reach;
                return;
            }
            // Quick entries start at pickup cell 2. Quick exits start at 7.
            // Hold the same contact throughout the middle clip, including
            // its repeated stills and any time spent waiting on the prompt.
            float phase=first?f+(quick?2:0):last?f+(quick?2:0):0;
            float down=first?M.Smooth((phase+.24f)/5.4f):last?1-M.Smooth((phase-.12f)/4.8f):1;
            float grip=!first&&!last?Pulse((f-1.05f)/4.5f):0;
            float lift=last?Pulse(phase/5.9f):0;
            q.bend=down;q.offer=lift;q.shift=new V(3*down,47*down+1.4f*grip);
            q.lean=49*down-5*lift;q.look=-21*down+4*lift;q.eye=.91f*down;
            q.skew=5.5f*down;q.open=1-down;q.free=-23*down;
            q.left.x-=24*down;q.right.x+=18*down;q.lt=19*down;q.rt=-6*down;
            q.lift=4*lift;q.flare=9*down;q.wind=-5*down+6*lift;
            q.armTop=M.Mix(q.armTop,82,down)-27*lift;
            q.armLow=M.Mix(q.armLow,94-10*grip,down)-85*lift;
            q.angle=M.Mix(23,37,down);
        }
        void CraftTool(ref Style q,Input u,bool air){
            if(!air)Poise(ref q);
            // Both variants end on cell 19. Air has two extra anticipation
            // frames. The strand drawn by the game stays on its own object.
            float f=u.frame+(air?3:5);
            float draw=M.Smooth((f-4.33f)/3.1f)*(1-M.Smooth((f-16.1f)/3.46f));
            float tug=M.Wave((f-7)/4.05f)*draw,snap=Pulse((f-14)/4);
            q.mend=draw;q.gesture=tug;q.look=11*draw-4*snap;
            q.eye=.76f*draw;q.lean+=6*draw-3*snap;q.skew+=3*tug;
            q.carry=1;q.armTop=M.Mix(116,102-8*tug,draw);
            q.armLow=M.Mix(109,4+14*tug-9*snap,draw);q.angle=M.Mix(21,6,draw);
            if(air){
                q.left.y+=10*draw;q.right.x+=7*draw;q.rt-=7*draw;
                q.flare+=4*draw;
            }else{
                q.shift.y+=4.3f*draw;q.right.x+=8*draw;q.open-=.52f*draw;
            }
        }
        void ThrowTool(ref Style q,Input u,bool air){
            float f=u.frame;
            if(u.clip.kind==Act.ThrowWall){
                WallContact(ref q,u,0);
                // Keep the bracing fingers and both boots fixed. Only the
                // glove swings out into open space opposite the surface.
                float cast=M.Smooth((f+.25f)/2.34f)*(1-M.Smooth((f-3.1f)/3.9f));
                ToolCue((f-2.05f)/3.7f,cast);
                skill.openThrow=f>=2.05f&&f<4.45f;
                q.armTop+=29*cast;q.armLow+=57*cast;q.angle+=42*cast;
                q.look+=9*cast;q.skew-=4*cast;q.wind-=8*cast;
                q.flare+=5*Pulse((f-2.1f)/4.9f);
                return;
            }
            if(!air)Poise(ref q);
            // Up-throw is just 8 cells at 40 fps. Lead the release with
            // the bare hand and keep the glove low as a counterweight.
            throwPhase=M.Smooth((f+.28f)/3.16f)*(1-M.Smooth((f-4.36f)/3.52f));
            ToolCue((f-2.92f)/4.2f,throwPhase);
            float gaze=M.Smooth((f+.65f)/2.4f)*(1-M.Smooth((f-4.7f)/3.3f));
            float trail=Pulse((f-2.6f)/5.4f);
            q.free=-19*throwPhase;q.carry=1;
            q.armTop=114+17*throwPhase;q.armLow=111+10*throwPhase;
            q.angle=28;q.lean-=8*throwPhase;q.look-=17*gaze;
            q.eye=-1.4f*gaze;q.flare+=7*trail;q.wind+=6*trail;q.skew+=6*throwPhase;
            if(!air){q.left.x-=5*throwPhase;q.right.x+=4*throwPhase;}
            else{q.left.y+=8*throwPhase;q.right.x+=6*trail;q.rt+=7*trail;}
        }
    }
}
