using System;
using UnityEngine;

namespace Sakiko.Live {
    internal sealed partial class Stage {
        const int SkinEdge=0x281d2a,SkinShadow=0xc89b92,SkinLit=0xfff5eb;
        public int PageDigits {get;private set;}
        public int HangingDigits {get;private set;}

        // A small rounded finger in the plane of the prop. Both end caps
        // follow the local axis. The narrower second pass leaves a contact
        // shadow where the fingertips curl over paper or metal.
        void Pad(int rgb,V a,V b,float radius){
            V axis=b-a;axis=axis*(radius/Math.Max(.001f,axis.Mag));
            V across=new V(-axis.y,axis.x);
            V s=axis*.72f,t=across*.72f;
            Quad(rgb,a-across,b-across,b+across,a+across);
            Quad(rgb,a+across,a-s+t,a-s-t,a-across);
            Quad(rgb,a-s+t,a-axis,a-s-t,a);
            Quad(rgb,b-across,b+s-t,b+s+t,b+across);
            Quad(rgb,b+s-t,b+axis,b+s+t,b);
        }
        void Finger(V knuckle,V tip,float r){
            Pad(SkinEdge,knuckle,tip,r+.55f);
            Pad(SkinShadow,knuckle,tip,r);
            Pad(SkinLit,knuckle+new V(0,-.22f),tip+new V(.16f,-.26f),r*.81f);
        }
        void ReadingHand(Motion s,Color32 tint){
            var layers=s.data.layers;
            Surface(layers[45],tint);
            // The paper is supported from behind by the palm and thumb.
            // Never use the isolated fabric-pinch thumb (slot 21) here.
            V a=s.FreeHand,b=s.GripCentre;
            float shown=M.Smooth(s.Reading);
            float angle=s.PaperRoll+M.Clamp(M.Delta(s.PaperRoll,(a-b).Bearing),-12,12);
            V along=V.Ray(angle,1),down=new V(-along.y,along.x);
            V edge=a+along*7.7f+down*.6f;
            item=Mat.Map(new V(),edge,angle,1);
            baseColor=tint;
            Pad(SkinEdge,new V(-7,-1),new V(-2.8f,.1f),7.4f);
            Pad(SkinLit,new V(-7,-1),new V(-2.8f,.1f),6.35f);
            Surface(layers[50],tint);
            if(s.Reading>.025f){
                float half=10+10*shown;
                float span=M.Clamp((edge-b).Mag*.5f+1.2f,16,24);
                V x=along*(M.Mix(6,span,shown)/half),y=down*(.55f+.45f*shown);
                V at=edge-x*half-y*1.45f;
                item=new Mat{a=x.x,b=x.y,c=y.x,d=y.y,x=at.x,y=at.y};
                baseColor.a=(byte)(tint.a*M.Smooth(s.Reading*1.8f));
                Chart(shown,s.Gesture);
            }
            // Four pads enter from the outside and curl toward the fold.
            // The little finger is the shortest. Thumb and arm stay behind.
            item=Mat.Map(new V(),edge,angle,1);baseColor=tint;
            for(int i=0;i<4;i++){
                float y=-5.54f+i*3.65f,curve=(i-1.5f)*(i-1.5f);
                float reach=i==0?4.4f:i==1?5.15f:i==2?4.4f:3.15f;
                Finger(new V(1.72f-.38f*curve,y+.17f),
                       new V(-reach+.46f*(1-shown),y-.53f+.29f*i),i==3?1.48f:1.64f);
                PageDigits++;
            }
        }
        void RingPalm(Motion s,Color32 tint){
            V grip=s.RingGrip;
            baseColor=tint;
            item=new Mat{a=1,d=1};
            // Keep the palm joined to the sleeve even while turning or
            // pulling up. Only the short curl is drawn on the near side.
            Pad(SkinEdge,s.FreeHand,grip,7.1f);
            Pad(SkinLit,s.FreeHand,grip,6.05f);
            item=Mat.Map(new V(),grip,s.RingTilt,1);
            Pad(SkinEdge,new V(-5,-.5f),new V(4,-.6f),6f);
            Pad(SkinLit,new V(-5,-.5f),new V(4,-.6f),5.1f);
        }
        void RingKnuckles(Motion s,Color32 tint){
            baseColor=tint;
            item=Mat.Map(new V(),s.RingGrip,s.RingTilt,1);
            for(int i=0;i<4;i++){
                float x=(i-1.5f)*3.88f;
                float top=-5.25f-(i==1?1.2f:i==2?.72f:0);
                float bottom=i==3?1.15f:i==1?3.5f:2.9f;
                Finger(new V(x,top),new V(x-.38f,bottom),i==3?1.6f:1.82f);
                HangingDigits++;
            }
        }
    }
}
