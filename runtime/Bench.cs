using System;
namespace Sakiko.Live {
    internal sealed partial class Motion {
        // The native hero pivot is moved by the bench FSM. It does not sit on
        // the walking floor. Keep the contact under the rear thigh at ~70 px,
        // accounting for the short bench where the floor rises to y=116.
        internal static readonly V SeatPivot=new V(-6.8f,45.5f);
        float sitClock;
        float benchTime,benchLids,benchFoot;
        void QuietBench(ref Style q,Input u,float dt,bool first){
            // Only the ordinary seated loop. Leave sleep/wake, directed
            // glances, inventory, Needolin and the menu performer alone.
            bool entering=first||before.clip.name!="Sit Idle"||
                before.attention.room!=u.attention.room;
            benchTime=entering?0:(benchTime+dt)%20f;
            float t=benchTime;
            float breath=M.Wave(.25f*t-.09f)*M.Smooth(t/.85f);
            float rest=Envelope(t,1.52f,2.72f,4.18f,5.35f);
            float nod=Envelope(t,1.94f,3.26f,3.98f,5.85f);
            float listen=Envelope(t,7.63f,8.51f,9.29f,10.85f);
            float droop=Envelope(t,12.01f,13.82f,15.39f,17.11f);
            float drowse=Envelope(t,12.64f,14.46f,15.37f,17.48f);
            float lift=Envelope(t,15.72f,16.47f,16.77f,17.92f);
            float exhale=Envelope(t,2.04f,3.38f,3.66f,5.2f);
            float ease=Envelope(t,0,1.05f,18.66f,20);
            benchLids=Math.Max(rest,droop);
            benchFoot=Envelope(t,6.43f,6.91f,7.02f,7.83f)-.25f*Envelope(t,7.54f,7.93f,8.03f,8.53f);
            q.shut=Math.Max(q.shut,Math.Max(rest,droop));
            q.look+=4.5f*nod-3.1f*listen+7.85f*drowse-2.95f*lift+.66f*breath*ease;
            q.lean+=1.56f*exhale+2.22f*drowse-.53f*breath*ease;
            q.glance+=.155f*listen-.086f*drowse;
            q.eye+=.54f*nod-.69f*listen+.6f*drowse;
            // Counter the small shoulder roll so the gloved hand rests
            // on the lap while the collar and loose locks settle.
            q.armTop-=.91f*exhale+1.37f*drowse;
            q.armLow-=.69f*exhale+.92f*drowse;
            q.wind+=.71f*breath*ease+.8f*listen-1.2f*lift;
        }
        internal bool Recital {get;set;}
        int trainRoot;
        // At a bench the long pendant already rests against the skirt. The
        // standing clip swings it almost vertically once per breath. Pin its
        // root to the belt and let the last three links sway over the edge.
        void DrapeTrain(){
            float k=current.seat;
            if(k<=0)return;
            if(trainRoot==0)trainRoot=I("F_Tail");
            Mat[] basePose=data.idle[0];
            V adjust=source[waistId].Pos-basePose[waistId].Pos;
            float wave=M.Wave(sitClock*.4f);
            for(int j=0;j<9;j++){
                int id=trainRoot+j;
                Mat m=basePose[id];m.x+=adjust.x;m.y+=adjust.y;
                float c=M.Smooth(j*.125f);
                m.x-=(8*c+1.8f*c*wave)/Scale;m.y-=(13*c+2.5f*c*wave)/Scale;
                source[id]=Mat.Blend(source[id],m,k);
            }
        }
        float SitValue(int col){return Sample(data.seat,sitClock*30,col,Bank.SeatWidth);}
        V SitPoint(int col){return new V(SitValue(col),SitValue(col+1));}
        public float Seated {get{return current.seat;}}
        public bool Stowed {get;private set;}
        public bool Binding {get;private set;}
        void Holster(Input u){
            Binding=u.clip.kind==Act.Bind;
            if(Special){
                Stowed=skill.stow;
            }else if(InRecovery){
                Stowed=activity==Act.Collapse||down.release>.012f||current.bend>.064f;
            }else if(Binding||u.clip.kind==Act.Water||u.clip.kind==Act.Music||Interaction(u.clip.kind)){
                Stowed=true;
            }else if(u.clip.kind==Act.Seat){
                // Keep the blade out of the draw list for every seated cell.
                // Do not bring it back while the palm is still on the dress.
                bool stand=u.clip.name=="Get Off"||u.clip.name=="Wake";
                Stowed=!(stand&&current.seat<.10f&&current.armLow>108);
            }else{
                Stowed=Stowed&&(current.seat>.13f||current.song>.075f)&&!attacking&&u.clip.kind!=Act.Cast
                    &&u.clip.kind!=Act.LineEnd&&u.clip.kind!=Act.Guard;
            }
        }
        public float Reading {get{return current.page;}}
        public float Playing {get{return current.song;}}
        public float Crafting {get{return current.mend;}}
        public float Gesture {get{return current.gesture;}}
        public V Lap {get{return pose[waistId].Pos;}}
        public V FreeHand {get{return pose[skirtHand].Pos;}}
        static float LookCell(Clip clip,float key){
            string n=clip.name;
            if(n=="Sit Look Left"||n=="Sit Look Left Idle")return -1;
            if(!n.StartsWith("SitLook ",StringComparison.Ordinal))return 0;
            // All four directions and their holds are encoded by the body
            // sprites. Do not repeat a head turn in the long idle tail.
            string slot=clip.names[Math.Min(clip.Count-1,(int)key)];
            int j=slot.Length-2;
            int v=(slot[j]-'0')*10+slot[j+1]-'0';
            return v<5||v>10?0:v<=7?-(v-4)/3f:(v-7)/3f;
        }
        void Bench(ref Style q,Input u,float dt,bool init){
            Clip c=u.clip;
            string n=c.name;float f=u.frame,t=f/c.Count;
            bool first=init||before.clip.kind!=Act.Seat;
            if(first)sitClock=0;
            else sitClock=(sitClock+dt)%10f;
            float drop=1,pitch=0,down=0,closed=0;
            if(n=="Sit"||n=="Sit Impact"){
                drop=M.Smooth((f+.35f)/2.55f);
                pitch=14*Pulse(t);down=3*Pulse(t);
            }else if(n=="Sit Lean"){
                drop=.18f+.35f*M.Smooth(t);pitch=14;down=4;
            }else if(n=="Get Off"){
                drop=1-M.Smooth((f+.08f)/1.57f);pitch=16*Pulse(t);down=4*Pulse(t);
            }else if(n=="Wake"||n=="Respawn Wake"||n=="Wake To Sit"){
                bool stand=n=="Wake";
                float wake=M.Smooth((f-(n=="Respawn Wake"?9.8f:0))/2.55f);
                down=12*(1-wake)-3*Pulse(wake);
                pitch=8*(1-wake);closed=1-wake;
                if(stand){drop=1-M.Smooth((f-8)/2.1f);pitch+=15*Pulse((f-7.8f)/3.3f);}
            }else if(n=="Sitting Asleep"||n=="Sit Fall Asleep"){
                closed=n=="Sitting Asleep"?1:M.Smooth((f+.25f)/1.1f);
                pitch=8*closed;down=closed*(12+1.8f*M.Wave(sitClock*.5f));
            }
            float page=n=="Sit Map Open"?M.Smooth((f+.12f)/2.75f):n=="Sit Map Close"?1-M.Smooth((f+.24f)/2.41f):
                       n=="Map Update"?M.Smooth((f+.45f)/1.9f)*(1-M.Smooth((f-10)/2)):0;
            float craft=n=="Sit Craft"?M.Smooth((f+.5f)/1.7f)*(1-M.Smooth((f-9.6f)/1.4f)):
                        n=="Charge Up Bench"?Pulse(t):0;
            float song=n=="NeedolinSit Play"||n=="NeedolinSit Turn"?1:n=="NeedolinSit Start"?M.Smooth(f/3.3f):
                       n=="NeedolinSit End"?1-M.Smooth(f/3.4f):0;
            float stroke=n=="Map Update"?M.Wave(f*.25f):n=="Sit Craft"?M.Wave((f-1)*.2f):n=="NeedolinSit Play"?M.Wave(2*t):0;
            q.seat=drop;q.glance=LookCell(c,f);q.shut=Math.Max(closed,song*.78f);
            q.page=page;q.mend=craft;q.song=song;q.gesture=stroke;
            float browse=page+craft;
            float rest=1-drop;
            q.lean=pitch+drop*(SitValue(23)-data.seat[23])+5*browse+(2+2*stroke)*song;
            q.look=down+drop*(SitValue(22)-data.seat[22])+7*browse-8*Math.Abs(q.glance)+(4+2*stroke)*song;
            q.eye=.82f*browse-.58f*Math.Abs(q.glance)+.25f*song;
            q.shift.y=6*Pulse(drop);q.open=1-.66f*drop;
            q.left=new V(NearSole-5*Pulse(drop),0);q.right=new V(FarSole+8*Pulse(drop),0);
            q.wind=2*Pulse(drop);q.free=1;q.lift=3*drop;q.flare=4*drop;
            V joint=SitPoint(14),palm=SitPoint(16);
            float upper=(joint-SitPoint(24)).Bearing;
            float lower=(palm-joint).Bearing;
            // Settle the glove on the near knee. These values come from the
            // unarmed base model. The stowed weapon is not submitted.
            q.carry=1;
            q.armTop=M.Mix(upper+1,119.3f,rest)-8*page-5*craft-14*song;
            q.armLow=M.Mix(lower+6,120.14f,rest)-page*(38-7*stroke)-craft*(27+12*stroke)-song*(41+11*stroke);
            q.angle=M.Mix(4+.6f*M.Wave(sitClock*.5f),23,rest)+2*page+3*song-2*craft;
            q.grip=new V(8,32);
            if(Recital){
                float breath=M.Wave(.3f*sitClock);
                q.armTop-=5;q.armLow-=24;
                q.lean+=1.1f*breath;q.look+=2+1.5f*M.Wave(.3f*sitClock-.1f);
                q.wind+=1.5f*M.Wave(.4f*sitClock);
            }
            if(!Recital&&n=="Sit Idle"&&u.attention.live)
                QuietBench(ref q,u,dt,first);
            if(song>0)PlayLyre(ref q);
        }
        void SeatedLeg(bool near,V waist,V ankle,float seam,ref V socket,ref V knee,ref V shoe,ref Mat boot){
            int i=near?0:7;float k=current.seat;
            V hip=SitPoint(i),mid=SitPoint(i+2),foot=SitPoint(i+4);
            // Preserve the authored bend, with foreshortening into the
            // screen. The lace of the near foot must stay clear of the floor.
            hip.y*=.82f;mid.y*=.78f;foot.y*=.765f;
            if(near){foot.x-=4;mid.x-=1.5f;}
            else {foot.x+=4;mid.x+=1.25f;}
            float angle=SitValue(i+6)*.66f;
            if(near&&benchFoot!=0){
                foot.x+=2.35f*benchFoot;foot.y-=.62f*benchFoot;
                angle-=3.65f*benchFoot;
            }
            if(Recital){
                float arc=M.Wave(sitClock*.6f+(near?0:.39f));
                foot.x+=6*arc;foot.y-=1.4f*arc*arc;angle-=6*arc;
            }
            V direction=boot.XY(ankle+new V(1,0))-boot.XY(ankle);
            float roll=M.Turn(direction.Bearing,M.Delta(seam,angle),k);
            // The belt has already travelled toward the bench in Trunk.
            // Blend offsets in that moving frame to avoid advancing the
            // thighs a second time relative to the skirt on entry and exit.
            socket=V.Mix(socket,waist+hip,k);
            knee=V.Mix(knee,waist+mid,k);
            shoe=V.Mix(shoe,SeatPivot+foot,k);
            boot=Mat.Map(ankle,shoe,roll,1);
        }
        void SeatedLace(ref V e,ref V h,ref float angle,ref float drop){
            Style q=current;
            V j=SitPoint(18),p=SitPoint(20);
            p.x+=4.4f+4*q.page+1.8f*q.song;
            p.y-=2+12*q.page+6*q.mend+10*q.song;
            j.x+=2+2*q.page+2*q.song;
            j.y-=2*q.page+3*q.mend+2*q.song;
            if(Recital){p.x-=12;p.y-=2;j.x-=3;}
            e=V.Mix(e,j,q.seat);h=V.Mix(h,p,q.seat);
            angle=M.Turn(angle,30-8*q.page-5*q.song,q.seat);
            drop=M.Turn(drop,72,q.seat);
        }
    }
}
