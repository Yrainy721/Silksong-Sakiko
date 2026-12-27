using System;
using System.Collections.Generic;
namespace Sakiko.Live {
    internal sealed partial class Motion {
        internal static float GestureSpan(int id){return phraseLengths[id];}
        // Special is an absolute mesh track, so dragging to frame 570 must
        // never run nineteen seconds of unused standing physics first.
        internal void SeekRecord(float seconds){
            if(phrase==IdleAct.Listen)phraseTime=seconds;
        }
    }
    // Independent, visual-only timeline. The source-frame list honors loop
    // entries and fractional rates. Physics uses the same fixed subdivisions
    // regardless of render FPS, play rate, or direction of the last seek.
    internal sealed class RehearsalTrack {
        internal struct Frame {
            internal Clip clip;
            internal int cell,steps,first,segment;
            internal double start,span;
            internal bool air;
            internal double flightStart,flightEnd;
        }
        readonly Frame[] frames;
        readonly Bank bank;
        internal readonly Selection item;
        internal readonly Crest family;
        internal readonly double duration;
        internal readonly int ticks;
        internal Motion model {get;private set;}
        internal int index {get;private set;}
        internal int sub {get;private set;}
        internal double position {get;private set;}
        internal int Count {get{return frames.Length;}}
        internal Frame Current {get{return frames[index];}}
        internal int Tick {get{return Current.first+sub;}}
        internal int SourceIndex {get{return Current.cell;}}
        internal float Rate {get{return (float)(1/Current.span);}}
        internal float Progress {get{return (float)(position/duration);}}
        internal bool AtEnd {get{return position>=duration;}}
        internal readonly float face;
        int rendered=-1,drawFrame,drawSub;
        internal RehearsalTrack(Bank rig,CuePage page,int choice,float facing){
            bank=rig;item=page.list[choice];family=page.crest;face=facing;
            var list=new List<Frame>(64);
            string[] names=item.path.Split('|');
            for(int part=0;part<names.Length;part++){
                string name=names[part];bool air=name[0]=='^';
                if(air)name=name.Substring(1);
                int times=1,mark=name.LastIndexOf('*');
                if(mark>0){times=int.Parse(name.Substring(mark+1));name=name.Substring(0,mark);}
                Clip c;
                if(family!=Crest.None)c=bank.Armory(family)[name];
                else if(!bank.tools.TryGetValue(name,out c))c=bank.knight[name];
                bool idle=item.gesture>0,still=c.kind==Act.Rest;
                float rate=idle||still?30:c.fps;
                int cells=idle?(int)Math.Ceiling(Motion.GestureSpan(item.gesture)*30-.0001f):
                    still?(int)Math.Round(c.Count*30/c.fps):c.Count;
                int steps=Math.Max(1,(int)Math.Ceiling(60.0/rate-.000001));
                for(int pass=0;pass<times;pass++){
                    int first=pass>0&&!still&&c.repeat<c.Count?c.repeat:0;
                    for(int k=first;k<cells;k++){
                        list.Add(new Frame{clip=c,cell=k,air=air,first=ticks,steps=steps,segment=part,
                            start=duration,span=1.0/rate});
                        duration+=1.0/rate;ticks+=steps;
                    }
                }
            }
            // Group consecutive airborne clips. The inspection offset ramps
            // once per flight, not once per clip or loop. Kept out of Motion.
            for(int i=0;i<list.Count;){
                if(!AboveGround(list[i])){i++;continue;}
                int first=i;
                while(i<list.Count&&AboveGround(list[i]))i++;
                double begin=first==0?-1:list[first].start,end=i==list.Count?duration+1:list[i].start;
                for(int j=first;j<i;j++){
                    Frame cell=list[j];cell.flightStart=begin;cell.flightEnd=end;list[j]=cell;
                }
            }
            frames=list.ToArray();
            M.Check(frames.Length!=0&&duration>0,"empty rehearsal");
        }
        internal void Jump(int at,int micro){
            index=Math.Max(0,Math.Min(at,Count-1));
            Frame f=Current;
            sub=Math.Max(0,Math.Min(micro,f.steps-1));
            position=f.start+sub*f.span/f.steps;
        }
        internal void StepBy(int direction,bool fine){
            if(!fine){Jump(index+direction,0);return;}
            if(direction<0&&sub==0){
                if(index>0)Jump(index-1,frames[index-1].steps-1);
            }else if(direction>0&&sub+1>=Current.steps){
                if(index+1<Count)Jump(index+1,0);
            }else Jump(index,sub+direction);
        }
        internal void Seek(double at){
            position=Math.Min(duration,Math.Max(0,at));
            int left=0,right=Count;
            while(left+1<right){
                int middle=(left+right)/2;
                if(frames[middle].start<=position+1e-9)left=middle;else right=middle;
            }
            index=left;Frame f=Current;
            sub=Math.Max(0,Math.Min(f.steps-1,(int)((position-f.start)*f.steps/f.span+1e-6)));
        }
        internal void Advance(float delta,bool loop){
            double goal=position+Math.Max(0,delta);
            if(loop&&goal>=duration)goal%=duration;
            Seek(goal);
        }
        internal int FlintPass {
            get{
                if(Current.clip.kind!=Act.Flint)return 0;
                if(Current.clip.name.EndsWith("Pt2",StringComparison.Ordinal))return 2;
                return Current.cell>=Current.clip.repeat?1:0;
            }
        }
        static bool AboveGround(Frame f){
            Act a=f.clip.kind;
            return f.air||a==Act.Hang||a==Act.ThrowWall||a==Act.Wall||
                   a==Act.Double||a==Act.Storm||a==Act.Lift;
        }
        internal float Raise {
            get{
                // Move only the preview layer, never the player, camera or
                // hitboxes. Leave enough space below a descending sword.
                Frame f=Current;
                if(f.flightEnd<=0)return 0;
                double t=f.start+f.span*sub/f.steps;
                return 1.58f*M.Smooth((float)(t-f.flightStart)/.17f)*
                    M.Smooth((float)(f.flightEnd-t)/.19f);
            }
        }
        internal bool Render(){
            int goal=Tick;
            if(rendered==goal)return false;
            bool record=item.gesture==5;
            if(model==null||(!record&&goal<rendered)){
                model=new Motion(bank);drawFrame=drawSub=0;rendered=-1;
            }
            if(record){
                if(rendered<0)Sample(0,0);
                model.SeekRecord((float)(Current.start+sub*Current.span/Current.steps));
                rendered=goal;return true;
            }
            while(rendered<goal){
                Sample(drawFrame,drawSub);rendered++;
                if(++drawSub>=frames[drawFrame].steps){drawFrame++;drawSub=0;}
            }
            return true;
        }
        void Sample(int row,int tick){
            Frame f=frames[row];
            Clip c=f.clip;
            float phase=tick/(float)f.steps;
            float frame=c.kind==Act.Rest?((f.cell+phase)*c.fps/30)%c.Count:f.cell+phase;
            float second=(float)(f.start+f.span*phase);
            bool first=row==0&&tick==0;
            double dt=first?0:tick==0?frames[row-1].span/frames[row-1].steps:f.span/f.steps;
            var u=new Input{clip=c,frame=frame,dt=(float)dt,face=face,air=f.air,equipped=family,
                canIdle=c.kind==Act.Rest,rehearsal=item.gesture>0?item.gesture:-2,replayStart=first};
            if(c.kind==Act.Sprint)u.vx=face*14;
            else if(c.kind==Act.Run)u.vx=face*8;
            else if(c.kind==Act.Brake)u.vx=face*9*(1-M.Smooth(frame/c.Count));
            if(c.kind==Act.Air)u.vy=-19;
            if(c.kind==Act.Screw&&f.air||c.name=="Snare Set Fall")u.vy=-13;
            if(c.kind==Act.Double)u.vy=16-26*frame/c.Count;
            if(c.kind==Act.Lift)u.vy=12;
            if(c.kind==Act.Glide)u.vy=-3;
            // Match the real tool stand-in, which does not own health or weather.
            if(c.kind<Act.Injector||c.kind>Act.Line)
                Cues(ref u,second,row,tick,f.segment);
            M.Check(model.Step(u),"rehearsal step");
        }
        void Cues(ref Input u,float t,int row,int tick,int part){
            var a=new AttentionCue{live=true,hp=7,maximum=7,room=-23};
            var w=new AmbientCue();
            switch(item.life){
                case LifeCue.Watch:
                    a.threat=t>.26f&&t<3.34f;
                    a.aim=new V(3.9f-2.45f*M.Smooth((t-.55f)/1.55f),-2.4f+4.35f*M.Smooth((t-.8f)/1.01f));
                    break;
                case LifeCue.Behind:
                    a.threat=t>.29f&&t<2.21f;a.aim=new V(-3.5f,-.7f);break;
                case LifeCue.Alarm:
                    a.threat=t>.78f&&t<2.68f;a.aim=new V(1.61f,-1.21f);break;
                case LifeCue.Edge:w.edge=true;break;
                case LifeCue.Wind:w.windy=true;w.flow=-face*(.81f+.17f*M.Wave(.52f*t));break;
                case LifeCue.WindLift:w.column=true;break;
                case LifeCue.Rain:w.rain=true;break;
                case LifeCue.Shore:w.immersed=part==0;break;
                case LifeCue.Relief:a.hp=part==0?4:7;break;
                case LifeCue.Tired:a.hp=2;break;
                case LifeCue.Last:case LifeCue.Talk:a.hp=1;break;
                case LifeCue.Battle:a.contact=tick==0&&(row==0||row==10);break;
                case LifeCue.Hit:a.hp=5;a.hurt=row==0&&tick==0;break;
                case LifeCue.Drop:if(part==0)u.vy=-24;break;
                case LifeCue.Rest:w.flow=-.30f*face;break;
            }
            u.attention=a;u.ambient=w;
        }
    }
}
