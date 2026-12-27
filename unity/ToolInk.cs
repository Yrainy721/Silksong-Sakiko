using System;
using UnityEngine;

namespace Sakiko.Live {
    internal sealed partial class Stage {
        // Short, tapered strokes. Local +X follows the tool or the throwing
        // hand. No particle objects or independent clocks to survive a cancel.
        void Quill(V a,V b,float width,int edge,int core){
            V d=b-a;
            V n=new V(-d.y,d.x)*(width/Math.Max(.01f,d.Mag));
            V ridge=a+d*.28f;
            Quad(edge,a,ridge+n,b,ridge-n);
            Quad(core,a,ridge+n*.34f,V.Mix(a,b,.88f),ridge-n*.48f);
        }
        void ToolDust(Color32 tint,float t,float reach,float arc,int hue,int count){
            float fly=1-(1-t)*(1-t);
            for(int i=0;i<count;i++){
                float z=M.Wrap(.618034f*i+.23f);
                float theta=arc*((i+.24f+.52f*z)*2/count-1);
                V dir=V.Ray(theta,1);
                V at=dir*(reach*(.18f+.74f*fly)*(.62f+.43f*z));
                at.y+=t*t*(4+10*z);
                Wash(tint,(1-M.Smooth((t-.19f)/.81f))*(.65f+.34f*z));
                Chip(at,theta+t*(i%2==0?78:-56),(2+4*z)*(1-.51f*t),i%3==0?gilt:hue,pearl);
                if(i==1||i==5)Glint(at,4*(1-t),light);
            }
        }
        // Split each strand at its depth crossings. Both passes follow the
        // solved guard-tip axis, so a short grounded blade cannot grow a tail.
        void Corkscrew(Motion m,Color32 tint,bool front){
            V axis=m.tip-m.guard;
            float power=m.ToolLoad;
            if(axis.Mag<9||power<=.015f)return;
            item=Mat.Map(new V(),m.guard,axis.Bearing,1);
            float phase=m.ToolBeat<0?0:m.ToolBeat;
            for(int strand=0;strand<2;strand++){
                V last=new V();
                for(int j=0;j<=32;j++){
                    float u=j/32f,turns=u*1.55f-phase+.5f*strand;
                    float depth=M.Cos(turns-.02422f);
                    V p=new V((.08f+.90f*u)*axis.Mag,(21-18*u)*M.Wave(turns)*power);
                    if(j>0&&(depth>=0)==front){
                        float fade=power*(front?.93f:.52f)*M.Wave(.5f*(u-.015625f));
                        float h=Math.Abs(depth);
                        Wash(tint,fade*(.5f+.5f*h));
                        Strip(strand==0?iris:gilt,1.3f+2.3f*h,last.x,last.y,p.x,p.y);
                        Wash(tint,fade*.91f);
                        Strip(pearl,.75f+.55f*h,last.x,last.y,p.x,p.y);
                    }
                    last=p;
                }
            }
            if(front&&m.ToolBeat>=0){
                for(int j=0;j<3;j++){
                    float u=M.Wrap(phase+j/3f);
                    float shine=M.Wave(u*.5f);
                    Wash(tint,.91f*shine);
                    V p=new V(axis.Mag*(.66f+.32f*u),(j==1?-1:1)*(12-8*u));
                    Quill(p-new V(15,0),p,(1.1f+shine)*.84f,j==1?gilt:iris,pearl);
                }
            }
        }
        // A quick throw cuts one short line. A weighted one leaves a broader
        // pressure wedge. Both start AT the fingers and end before recoil.
        void CastWake(Motion m,Color32 tint){
            var kind=m.ToolType;
            string name=m.VisualInput.clip.name;
            bool high=kind==Act.ThrowHigh,wall=kind==Act.ThrowWall,rod=kind==Act.Rod;
            bool alt=name=="ToolThrowAlt Q",heavy=name=="ToolThrow M";
            float t=m.ToolBeat,load=m.ToolLoad;
            V socket=high||alt?m.FreeHand:m.ThrowSocket;
            float angle=high?-81:wall?184:alt?-8:rod?-5:0;
            item=Mat.Map(new V(),socket,angle,1);
            if(t<0){
                if(load<.02f)return;
                Wash(tint,.75f*load);
                Glint(new V(6,-2),2.4f+3.3f*load,rod?frost:gilt);
                return;
            }
            float length=heavy?60:rod?49:37,fly=1-(1-t)*(1-t);
            float fade=1-M.Smooth(t);
            int edge=rod?frost:iris;
            float head=length*(.52f+.48f*fly);
            Wash(tint,.28f*fade);
            Quill(new V(1,0),new V(head+6,0),heavy?9:5,edge,pearl);
            Wash(tint,.98f*fade);
            Quill(new V(2+14*fly,0),new V(head,0),heavy?3.6f:1.85f,edge,pearl);
            if(heavy||high||wall){
                for(int side=-1;side<=1;side+=2){
                    float h=side*(heavy?12:7);
                    Wash(tint,(side==1?.85f:.63f)*fade);
                    Quill(new V(3+6*fly,side*2),new V(head*(side==1?.81f:.56f),h*(.7f+fly)),heavy?1.85f:1.1f,iris,gilt);
                }
            }
            if(rod){
                for(int k=-1;k<=1;k+=2){
                    V prev=new V(5,0);
                    for(int j=1;j<=5;j++){
                        V p=new V(5+8*j,k*(j%2==0?2:7+4*M.Wave(t*.5f+j*.3f)));
                        Wash(tint,.95f*fade);
                        Strip(frost,2,prev.x,prev.y,p.x,p.y);
                        Strip(pearl,.78f,prev.x,prev.y,p.x,p.y);prev=p;
                    }
                }
            }
            ToolDust(tint,t,length*1.24f,heavy?46:29,edge,heavy?7:4);
        }
        void LatchWake(Motion m,Color32 tint){
            float t=m.ToolBeat;
            if(t<0)return;
            item=Mat.Map(new V(),new V(29,Motion.Floor-3-displayY),0,1);
            float glow=1-M.Smooth(t);
            Wash(tint,glow);
            Glint(new V(0,-3),8*glow,gilt);
            for(int side=-1;side<=1;side+=2){
                float x=side*(11+21*(1-(1-t)*(1-t)));
                Wash(tint,.92f*glow);
                Quill(new V(0,0),new V(x,-1),1.8f,iris,gilt);
                Chip(new V(x*.68f,-2-10*M.Wave(.5f*t)),side*(45+80*t),3.7f*glow,gilt,pearl);
                Glint(new V(x,-2-6*t),3.7f*glow,pearl);
            }
        }
        internal int FlintFlash;
        internal bool FlintPoison;
        // Local +X runs from the solved guard to the current white sword tip.
        // Keep a bright core along the steel and taper the bloom past its end.
        void EdgeFire(float length,float t,float load,Color32 tint){
            if(FlintFlash==0)return;
            bool burst=FlintFlash==2;
            float age=M.Sat(t),power=burst?1-M.Smooth((age-.18f)/.71f):load;
            if(power<.01f)return;
            int outer=FlintPoison?0x8d4ac9:0xff6824,mid=FlintPoison?0xda9cff:0xffb435;
            int hot=FlintPoison?0xffefff:0xfff6cd;
            float from=.17f*length,to=length*(1+(burst?.78f:.24f)*power);
            float width=(burst?10.5f:5.6f)*power;
            for(int j=4;j>=1;j--){
                Wash(tint,power*(j==1?.86f:.28f/j));
                Quill(new V(from,0),new V(to+j*2,0),width*j*.76f,outer,j==1?hot:mid);
            }
            Wash(tint,.92f*power);
            Glint(new V(length,0),8*power,hot);
        }
        // Most wakes sit under the silhouette. Flint follows the raised hand.
        // Emission anchors use the actual solved wrist, guard or blade point.
        void ToolWake(Motion m,Color32 tint){
            Act kind=m.ToolType;
            float t=m.ToolBeat,load=m.ToolLoad;
            switch(kind){
                case Act.Hurl:case Act.Rod:case Act.ThrowHigh:case Act.ThrowWall:
                    CastWake(m,tint);break;
                case Act.Trap:LatchWake(m,tint);break;
                case Act.Flint:case Act.Screw:{
                    bool drill=kind==Act.Screw;
                    V d=m.tip-m.guard;
                    if(d.Mag<8)break;
                    item=Mat.Map(new V(),m.guard,d.Bearing,1);
                    if(!drill){
                        EdgeFire(d.Mag,t,load,tint);
                        Wash(tint,.72f*load);
                        Glint(new V(.71f*d.Mag,0),6*load,gilt);
                        if(t<0)break;
                        float sweep=M.Smooth(t*1.7f);
                        Wash(tint,1-M.Smooth(t));
                        // Start at the brush beside the guard, then resume the blade trail.
                        float start=M.Mix(.17f,.52f,M.Smooth(t/.32f));
                        Quill(new V(7,2),new V(d.Mag*(start+.48f*sweep),0),3,0xff9d54,pearl);
                        item=Mat.Map(new V(),V.Mix(m.guard,m.tip,start+.42f*sweep),d.Bearing-22,1);
                        ToolDust(tint,t,48,89,0xffac58,8);
                        break;
                    }
                    Corkscrew(m,tint,false);
                    break;
                }
            }
        }
        // Already in CombatProp local coordinates, behind the closed glove.
        // Leave the projection and lifetime of every projectile to the game.
        void ToolSocket(Motion m,Color32 tint){
            float t=m.ToolBeat,load=m.ToolLoad,k=m.Extension;
            Mat frame=item;
            switch(m.ToolType){
                case Act.Cannon:{
                    float x=Muzzle(k);
                    item=Mat.Map(new V(),new V(x,0),0,1).Then(frame);
                    if(t<0){
                        Wash(tint,.67f*load);
                        Glint(new V(0,-7),load*6,gilt);
                        break;
                    }
                    float flash=1-M.Smooth(t/.62f);
                    if(flash>.005f){
                        Wash(tint,.34f*flash);
                        Jewel(0xffaf52,14,0,27*flash,19*flash);
                        Wash(tint,flash);
                        for(int j=-2;j<=2;j++){
                            V tip=V.Ray(j*21,(j==0?54:Math.Abs(j)==1?34:19)*(.49f+.51f*flash));
                            Quill(new V(-2,j*1.4f),tip,j==0?7:3.4f,0xffb94f,0xfffce8);
                        }
                        Glint(new V(3,0),16*flash,pearl);
                    }
                    ToolDust(tint,t,82,64,gilt,9);
                    break;
                }
                case Act.Injector:case Act.Siphon:case Act.Brew:{
                    bool drain=m.ToolType==Act.Siphon,bottle=m.ToolType==Act.Brew;
                    int hue=m.Venom?0xb1ef7d:drain?0xff9597:0x90e9ff;
                    float end=bottle?18:NeedlePoint(drain,k);
                    Wash(tint,.81f*load);
                    Glint(new V(end,-1),3.4f*load,hue);
                    if(t<0)break;
                    bool flowing=drain&&m.VisualInput.clip.name=="Extractor Extracting";
                    if(!bottle&&!drain){
                        // A single pulse follows the fluid through the seated
                        // needle. Do not spray a second projectile into the body.
                        float sync=1-M.Smooth(t),reach=M.Mix(7,end,M.Smooth(t/.48f));
                        Wash(tint,.71f*sync);
                        Quill(new V(6,0),new V(reach,0),4.6f,hue,pearl);
                        Glint(new V(end,0),6*sync,pearl);
                        for(int j=-1;j<=1;j+=2){
                            float f=M.Sat((t-.1f)*1.18f);
                            Wash(tint,M.Wave(f*.5f)*.83f);
                            Chip(new V(end-2+5*f,j*(4+8*f)),j*(34+75*f),2.8f,hue,pearl);
                        }
                        break;
                    }
                    for(int i=0;i<4;i++){
                        float u=flowing?M.Wrap(t+i*.25f):M.Sat(1.42f*t-i*.14f);
                        float wave=M.Wave(.5f*u);
                        float x=drain?end+10-(end-6)*u:end+1+5*u;
                        float y=(i%2==0?-1:1)*(bottle?3+i:3+3*i)*wave;
                        Wash(tint,.85f*wave);
                        Chip(new V(x,y),drain?165:44*i,2.5f+1.2f*wave,hue,pearl);
                    }
                    break;
                }
                case Act.Web:{
                    if(t<0)break;
                    for(int j=0;j<3;j++){
                        float x=24+9*j+16*t,h=8+3*j+6*t;
                        Wash(tint,(.88f-.16f*j)*(1-t));
                        for(int side=-1;side<=1;side+=2){
                            Strip(j==0?gilt:pearl,1.27f,x,side*h,x+9,0);
                            Strip(iris,1.1f,x,side*h,x+9,side*(h+3));
                        }
                        Glint(new V(x+9,0),3.6f,gilt);
                    }
                    break;
                }
                case Act.Line:{
                    float bend=7*k-4;
                    Wash(tint,.65f*load);
                    Glint(new V(66,bend),3+3*load,frost);
                    if(t<0)break;
                    item=Mat.Map(new V(),new V(66,bend),0,1).Then(frame);
                    float snap=1-M.Smooth(t);
                    Wash(tint,.83f*snap);
                    Quill(new V(0,0),new V(20+11*t,1),1.85f,iris,pearl);
                    Glint(new V(0,0),5*snap,gilt);
                    ToolDust(tint,t,24,58,frost,4);
                    break;
                }
            }
            item=frame;baseColor=tint;
        }
    }
}
