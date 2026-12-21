using System;
using UnityEngine;

namespace Sakiko.Live {
    internal sealed partial class Stage {
        // Keep the same layer order as the costume. The near glove works
        // against the binding. The other arm and the skirt stay underneath it.
        void BindingGoo(Motion p,Color32 tint){
            CaptureCell c=p.Captured;
            V pivot=V.Mix(p.Lap,p.head,.19f);
            item=Mat.Map(new V(),pivot,c.roll,1);
            baseColor=tint;
            int edge=c.group=='G'?0x695750:0x383b43;
            int fill=c.group=='G'?0xab9382:0x727984;
            int glint=c.group=='G'?0xe3c7a3:0xabbbbf;
            float r=c.Balled?43:32;
            for(int i=0;i<2;i++){
                float y=-11+15*i;
                Strip(edge,13,-r,y-3,0,y+6);
                Strip(edge,13,0,y+6,r,y-5);
                Strip(fill,9,-r,y-3,0,y+6);
                Strip(fill,9,0,y+6,r,y-5);
                Strip(glint,1.7f,-r+5,y-5,-r+16,y-2);
            }
            if(c.Balled){
                for(int k=-1;k<=1;k+=2){
                    Strip(edge,12,k*r,-17,k*(r+4),11);
                    Strip(fill,8,k*r,-16,k*(r+4),11);
                }
                Strip(fill,10,-26,17,22,-21);
                Strip(glint,2,-21,10,-9,1);
            }
            for(int i=-1;i<=1;i++){
                float x=i*21+4,tip=20+(i==0?7:0);
                Strip(fill,5,x,7,x,tip);
                Jewel(fill,x,tip,3.7f,4);
                Jewel(glint,x-1,tip-1,1,1.6f);
            }
        }
        // The shell closes over the face before the skirt disappears.
        // Do not bring an entire head back just to replace a strip of cloth.
        void CaughtHem(Motion p,Color32 tint){
            CaptureCell c=p.Captured;
            baseColor=tint;
            item=Mat.Map(new V(),p.head,c.group=='T'?180:0,1);
            if(c.group=='T'){
                Strip(outline,14,-11,-3,-19,-36);
                Strip(night,10,-11,-3,-19,-36);
                Strip(outline,14,8,-2,17,-29);
                Strip(night,10,8,-2,17,-29);
                Strip(blue,5,12,-27,22,-29);
                Strip(blue,5,-24,-33,-13,-36);
                Strip(outline,9,-22,-38,-11,-39);
                Strip(outline,9,15,-31,24,-35);
            }
            for(int k=-1;k<=1;k++){
                float x=17*k,y=(k==0?-16:-10)-(c.id%2)*2;
                Quad(outline,new V(x-15,11),new V(x-8,y+6),new V(x+6,y-1),new V(x+14,11));
                Quad(night,new V(x-12,9),new V(x-7,y+7),new V(x+4,y+2),new V(x+11,9));
                Strip(blue,3.8f,x-7,y+9,x+5,y+5);
                Jewel(silver,x+3,y+6,1.7f,2.4f);
            }
        }
        void CaptiveFront(Motion p,Color32 tint){
            CaptureCell c=p.Captured;
            if(c.group!='J'&&c.group!='F')return;
            // Positions below are in the original actor's plane. Do not
            // rotate the bars or the closing blades with the captive.
            V a=c.pin-c.top;
            float x=c.face/(c.scale*p.TurnWidth),y=1/c.scale;
            item=new Mat{a=x,d=y,x=p.head.x-a.x*x,y=p.head.y-a.y*y};
            baseColor=tint;
            if(c.group=='J'){
                int i=c.id;
                float left=i==2?24:32,right=i==3?126:116;
                float up=i==3?152:101,down=i==0?260:i==3?281:245;
                for(int j=0;j<3;j++){
                    float k=left+(right-left)*j*.5f;
                    Strip(0x15151f,6,k,up,k-6,down);
                    Strip(0x4b4e57,1.3f,k-1,up,k-7,down-3);
                }
                float mid=(up+down)*.5f;
                Strip(0x171723,6,left-10,mid-4,right+3,mid+3);
                Strip(0x454754,1.6f,left-10,mid-6,right+3,mid+1);
            }else if(c.id==2){
                Strip(0xe8f3f8,5,115,195,204,123);
            }else if(c.id>=5&&c.id<=7){
                float l=c.id==5?64:104,r=c.id==5?174:204,b=c.id==5?212:175;
                Strip(0x20222b,8,l,b+17,r,b-31);
                Strip(0xb6c4ce,4,l,b+16,r,b-32);
                Strip(0xe9eff5,1.6f,l,b+15,r,b-33);
            }
        }
    }
}
