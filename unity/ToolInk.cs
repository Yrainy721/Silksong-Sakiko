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
                case Act.Hurl:case Act.Rod:case Act.ThrowHigh:case Act.ThrowWall:{
                    bool high=kind==Act.ThrowHigh,wall=kind==Act.ThrowWall;
                    bool alternate=m.VisualInput.clip.name=="ToolThrowAlt Q";
                    bool rod=kind==Act.Rod;
                    V socket=high||alternate?m.FreeHand:m.ThrowSocket;
                    float angle=high?-81:wall?184:alternate?-8:rod?-4:0;
                    item=Mat.Map(new V(),socket,angle,1);
                    if(t<0){
                        Wash(tint,.68f*load);
                        Glint(new V(12+5*load,-4),3+3*load,rod?frost:gilt);
                        break;
                    }
                    bool heavy=m.VisualInput.clip.name=="ToolThrow M";
                    float length=heavy?54:rod?49:36;
                    float fade=1-M.Smooth(t);
                    for(int i=-1;i<=1;i++){
                        Wash(tint,(i==0?.92f:.56f)*fade);
                        float x=9+19*t;
                        Quill(new V(x,i*3),new V(x+length*(i==0?1:.66f),i*(10+7*t)),
                              i==0?2.8f:1.3f,rod?frost:iris,i==0?pearl:gilt);
                    }
                    if(rod){
                        for(int k=-1;k<=1;k+=2){
                            V p=new V(12,0);
                            for(int j=1;j<=5;j++){
                                V next=new V(12+8*j,k*(j%2==0?3:9+6*M.Wave(t*.5f+j*.3f)));
                                Strip(frost,1.55f,p.x,p.y,next.x,next.y);p=next;
                            }
                        }
                    }
                    ToolDust(tint,t,length*1.45f,39,rod?frost:iris,heavy?7:5);
                    break;
                }
                case Act.Trap:{
                    if(t<0)break;
                    // A low inset sparkle traces the latch, never a false
                    // circle around the trap's actual trigger radius.
                    item=Mat.Map(new V(),new V(m.GripCentre.x,Motion.Floor-4),0,1);
                    for(int side=-1;side<=1;side+=2){
                        float x=side*(9+20*t);
                        Wash(tint,.87f*(1-t));
                        Quill(new V(0,0),new V(x,-2),1.8f,iris,gilt);
                        Glint(new V(x,-3-7*t),5*(1-t),pearl);
                    }
                    break;
                }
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
                    // Two interrupted helices taper onto the real white blade.
                    for(int side=-1;side<=1;side+=2){
                        V prev=new V();
                        for(int j=0;j<=20;j++){
                            float u=j*.05f,f=u*1.6f-3*m.clock;
                            V p=new V((.09f+.85f*u)*d.Mag,side*M.Wave(f)*(21-17*u));
                            float v=.5f+.5f*side*M.Cos(f);
                            if(j>0&&v>.15f){
                                Wash(tint,load*v*M.Wave(.5f*u));
                                Strip(side<0?gilt:iris,1.2f+2*v,prev.x,prev.y,p.x,p.y);
                                Strip(pearl,.83f,prev.x,prev.y,p.x,p.y);
                            }
                            prev=p;
                        }
                    }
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
                    for(int i=0;i<4;i++){
                        float u=flowing?M.Wrap(m.clock*2+i*.25f):M.Sat(1.42f*t-i*.14f);
                        float wave=M.Wave(.5f*u);
                        float x=drain?end+13-(end-7)*u:end+3+12*u;
                        float y=(i%2==0?-1:1)*(3+3*i)*wave;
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
                    ToolDust(tint,t,26,78,frost,4);
                    break;
                }
            }
            item=frame;baseColor=tint;
        }
    }
}
