using System;
using UnityEngine;

namespace Sakiko.Live {
    internal sealed partial class Stage {
        // All vertices still share the live body renderer and the same atlas.
        // A shoulder, an elbow and an outer joint carry the rigid silhouette.
        // The soft panels can lag behind the ribs without pulling on the arms.
        struct Sail {
            public Mat root,arm,hand;
            public V origin;
            public float span,rise,load,lag,ruffle;
            public V Project(float x,float y){
                V p=V.Mix(root.XY(x,y),arm.XY(x,y),M.Smooth((x-34)/37f));
                p=V.Mix(p,hand.XY(x,y),M.Smooth((x-72)/37f));
                // Distance from the three finger bones and upper rail.
                // Zero at a spar, maximum at the centre of each cloth panel.
                float h=M.Sat((y+67)/96f);
                float a=85-56*h+13*h*h,b=87+8*h-7*h*h,c=88+98*h-48*h*h;
                float edge=Math.Min(Math.Abs(x-a),Math.Min(Math.Abs(x-b),Math.Abs(x-c)));
                float lead=x<84?-.87f*x+6f:-68+.0061f*(x-86)*(x-86);
                float slack=M.Smooth((edge-1.3f)/13f)*M.Smooth((y-lead-2)/22f)*M.Smooth(x/48f);
                float hollow=slack*(load+ruffle*(x<87?1f:x<132?-.73f:.66f));
                p.y+=hollow+lag*h*h*M.Smooth(x/60f);
                p.x+=.31f*hollow;
                return origin+new V(span*p.x,rise*p.y);
            }
        }
        static Sail Frame(Motion.WingRig w,int side){
            float open=w.open,fold=(1-open)*61,bank=w.bank*side;
            float theta=fold+w.stroke+bank*7.7f;
            float mid=fold+w.elbow+bank*7;
            float end=fold+w.tip+bank*8;
            V pivot=new V(54,-40),joint=new V(87,-66);
            Mat a=Mat.Rotate(new V(),theta);
            Mat b=Mat.Map(pivot,a.XY(pivot),mid,1);
            Mat c=Mat.Map(joint,b.XY(joint),end,1);
            float depth=(side>0?.923f:1f)*(1-.074f*bank);
            float lag=M.Clamp((w.train-w.elbow)*.33f,-3.7f,3.7f);
            return new Sail{root=a,arm=b,hand=c,origin=w.root+new V(side*2,0),
                span=side*.925f*(.12f+.88f*open)*depth,rise=.62f+.38f*open,
                load=open*(-2.35f-1.3f*w.pressure+.75f*bank),
                lag=lag*open,ruffle=1.22f*open*M.Wave(.875f*w.clock+.11f*side)};
        }
        void WingVertex(V p,float x,float y){
            Emit(p,new V(x/1664f,1-y/2048f));
        }
        void WingPanel(Sail wing,int left,int top,int right,int bottom,bool plain){
            const int nx=24,ny=16;
            for(int j=top;j<=bottom;j++){
                float y=140f*j/ny;
                for(int i=left;i<=right;i++){
                    float x=188f*i/nx;
                    float u=12+3*x,v=6+2.625f*y;
                    V p=wing.Project(x-4,y-94);
                    if(plain)WingVertex(p,917+v-116,8+u-150);
                    else WingVertex(p,u,v);
                    if(i==left||j==top)continue;
                    int d=np-1,b=d-(right-left)-1;
                    Triangle(b-1,b,d);Triangle(b-1,d,d-1);
                }
            }
        }
        void Membrane(Sail wing,bool jump){
            if(!jump){WingPanel(wing,0,0,24,16,false);return;}
            // Coincident seam vertices use the same projected grid points.
            // Only the inner patch swaps UVs for the unmarked jump silk.
            WingPanel(wing,0,0,24,5,false);
            WingPanel(wing,0,5,6,10,false);
            WingPanel(wing,6,5,21,10,true);
            WingPanel(wing,21,5,24,10,false);
            WingPanel(wing,0,10,24,16,false);
        }
        void Ribbon(Motion.WingRig w,int side){
            // Both ribbons originate at the moving bow. The far end reacts
            // later than the raised wrist when the player banks or lets go.
            const int nx=12,ny=10;
            float folded=1-w.open,bank=w.bank*side;
            Mat a=Mat.Rotate(new V(),w.elbow*.40f+bank*3.2f+folded*21);
            V join=new V(37,34);
            Mat b=Mat.Map(join,a.XY(join),w.train+bank*5.2f+folded*30,1);
            V origin=w.bow+new V(3*side,0);
            float tail=(.4f+.60f*w.open)*side*(side>0?.89f:.97f);
            float air=4.8f*w.pressure+1.9f*M.Wave(w.clock*1.125f+.14f*side);
            float drift=1.42f*M.Wave(w.clock*1.5f-.08f*side);
            for(int j=0;j<=ny;j++){
                float y=108f*j/ny;
                for(int i=0;i<=nx;i++){
                    float x=100f*i/nx;
                    V local=new V(x-4,y-24);
                    float t=M.Sat((local.x+local.y)/137);
                    V p=V.Mix(a.XY(local),b.XY(local),M.Smooth((t-.24f)/.58f));
                    p.y+=t*(drift*(1-t)*4-air*t);
                    V point=origin+new V(tail*p.x,(.78f+.22f*w.open)*p.y);
                    WingVertex(point,608+3*x,8+3*y);
                    if(i==0||j==0)continue;
                    int d=np-1,before=d-nx-1;
                    Triangle(before-1,before,d);Triangle(before-1,d,d-1);
                }
            }
        }
        void Motif(Motion.WingRig w,Sail wing,int side,Color32 tint,float alpha){
            // A single dim note slides off the stave. Its head follows the
            // same cubic and the same deformed cloth as the middle thread.
            float time=w.clock-(side<0?1.03f:5.03f);
            if(time<=0||time>=1.52f||w.open<.77f)return;
            float show=M.Smooth(time/.32f)*(1-M.Smooth((time-.53f)/.99f));
            show*=alpha*M.Smooth((w.open-.77f)/.23f);
            if(show<.025f)return;
            float t=side<0?.535f:.632f,v=1-t;
            float x=51*v*v*v+237*v*v*t+351*v*t*t+151*t*t*t;
            float y=-17*v*v*v-132*v*v*t-45*v*t*t-39*t*t*t;
            float fall=M.Sat((time-.40f)/1.12f);
            V p=wing.Project(x,y)+new V(side*(3*fall+2*M.Wave(.5f*fall)),16*fall*fall);
            V right=V.Ray(8-17*fall,.56f-.1f*fall),down=new V(-right.y,right.x);
            right*=w.facing;
            V a=p-right*5.55f-down*15.15f;
            const float u=1064;
            float top=side<0?24:128;
            ink=new Color32(tint.r,tint.g,tint.b,(byte)(tint.a*.22f*show));
            int k=np;
            WingVertex(a,u,top);WingVertex(a+right*16,u+64,top);
            WingVertex(a+right*16+down*20,u+64,top+80);WingVertex(a+down*20,u,top+80);
            Triangle(k,k+1,k+2);Triangle(k,k+2,k+3);
        }
        void StageWings(Motion.WingRig w,Color32 tint){
            if(w.jump)Scatter(w,tint);
            float alpha=M.Smooth((w.open-.08f)/.59f);
            if(alpha<=.004f)return;
            float ties=alpha*M.Smooth((w.open-.15f)/.56f);
            if(ties>.004f){
                ink=new Color32(tint.r,tint.g,tint.b,(byte)(tint.a*.88f*ties));
                Ribbon(w.ForSide(1),1);Ribbon(w.ForSide(-1),-1);
            }
            for(int side=1;side>=-1;side-=2){
                Motion.WingRig shown=w.ForSide(side);
                Sail wing=Frame(shown,side);
                float amount=alpha*(side>0?.90f:.98f);
                ink=new Color32(tint.r,tint.g,tint.b,(byte)(tint.a*amount));
                Membrane(wing,w.jump);
                if(!w.jump)Motif(shown,wing,side,tint,alpha);
            }
        }
    }
}
