using System;
using UnityEngine;

namespace Sakiko.Live {
    internal sealed partial class Stage {
        // Small procedural props in the same dynamic mesh. The UV is an
        // opaque white 5x5 area of the supplied atlas. No texture allocation.
        static readonly V paperUV=new V(1371.5f/1664f,1-15.5f/1664f);
        internal static V SolidUV {get{return new V(paperUV.x,paperUV.y*Bank.BodyV);}}
        const int outline=0x181925,night=0x323449,blue=0x829bc8,silver=0xe2eefb;
        const int gold=0xd6ae65,light=0xffdf96,shade=0x825f46;
        Color32 baseColor;
        Mat item;
        void Pigment(int rgb){
            ink=new Color32(Mul((byte)(rgb>>16),baseColor.r),Mul((byte)(rgb>>8),baseColor.g),Mul((byte)rgb,baseColor.b),baseColor.a);
        }
        void Quad(int rgb,V a,V b,V c,V d){
            Pigment(rgb);
            int j=np;
            Push(item.XY(a),paperUV);Push(item.XY(b),paperUV);Push(item.XY(c),paperUV);Push(item.XY(d),paperUV);
            Triangle(j,j+1,j+2);Triangle(j,j+2,j+3);
        }
        void Strip(int rgb,float width,float x1,float y1,float x2,float y2){
            V a=new V(x1,y1),b=new V(x2,y2),u=b-a;
            V normal=new V(-u.y,u.x)*(width*.5f/Math.Max(.01f,u.Mag));
            Quad(rgb,a-normal,b-normal,b+normal,a+normal);
        }
        void Jewel(int rgb,float x,float y,float w,float h){
            Quad(rgb,new V(x-w,y),new V(x,y-h),new V(x+w,y),new V(x,y+h));
        }
        void SewThread(Motion state,Color32 tint){
            item=new Mat{a=1,d=1};baseColor=tint;
            float pull=state.NeedlePull;
            V a=state.GripCentre,b=state.FreeHand;
            V needle=V.Ray(18+29*pull,12);
            V eye=a+needle*.52f;
            Strip(night,2.5f,a.x,a.y,a.x+needle.x,a.y+needle.y);
            Strip(silver,1.35f,a.x,a.y,a.x+needle.x,a.y+needle.y);
            V prev=eye;
            for(int j=1;j<=6;j++){
                float t=j/6f;
                V next=V.Mix(eye,b,t);
                next.y+=(1.5f+6*(1-pull))*(4*t*(1-t));
                Strip(light,1.3f,prev.x,prev.y,next.x,next.y);
                prev=next;
            }
        }
        void Die(Motion state,Color32 tint){
            float k=state.HoldingDice;
            item=Mat.Map(new V(),state.GripCentre+new V(10,-6),12+17*k,.65f+.35f*k);
            baseColor=tint;baseColor.a=(byte)(tint.a*k);
            Strip(outline,12,-6,0,6,0);Strip(light,9,-4.5f,0,4.5f,0);
            for(int i=-1;i<=1;i++)Jewel(night,i*2.7f,i*2.7f,1.22f,1.22f);
        }
        void Chart(float amount,float pen){
            float edge=10+10*amount;
            Quad(outline,new V(-edge-2,-13),new V(0,-10),new V(1,15),new V(-edge-2,12));
            Quad(outline,new V(-1,-10),new V(edge+2,-14),new V(edge+2,11),new V(0,15));
            Quad(0xe1cfb2,new V(-edge,-11),new V(0,-8),new V(0,13),new V(-edge,10));
            Quad(0xffedcb,new V(0,-8),new V(edge,-12),new V(edge,9),new V(0,13));
            Strip(0x8f7c6b,1,-.4f,-8,-.4f,13);
            Strip(0x938b7d,1.4f,-11,3,-4,4);
            Strip(0x938b7d,1.4f,-4,4,4,-2);
            Strip(0x938b7d,1.4f,4,-2,11,-2);
            Strip(0x9b9182,1,-2,3,3,8);
            Jewel(0x9f4c4b,11,-2,2.3f,2.8f);
            Jewel(shade,5,8,1.6f,1.6f);
            Strip(0x675f66,1.6f,-9+3*pen,-5,-3+5*pen,3);
        }
        void Lyre(float pluck){
            // Outline and inlay of a five-string folding lyre. The far hand
            // holds the right post while the front glove crosses the strings.
            for(int k=0;k<2;k++){
                int rim=k==0?outline:gold;float size=k==0?6:3;
                for(int side=-1;side<=1;side+=2){
                    // Reflect the rail that clears the thumb about the centre
                    // string. The socket, finger clearance and height stay put.
                    Strip(rim,size,side*6,15,side*18.65f,7.65f);
                    Strip(rim,size,side*18.65f,8.65f,side*18,-11);
                    Strip(rim,size,side*18,-10,side*14,-16);
                    Strip(rim,size,side*14,-16,side*10,-12);
                }
                Strip(rim,size,-17,-8,17,-8);
                Strip(rim,size,-7,14,7,14);
            }
            for(int i=-2;i<=2;i++){
                float top=i*4.2f,bottom=i*2.3f;
                // Let the three inner strings move, keeping both outer
                // margins identical even at the peak of a pluck.
                Strip(i==0?light:silver,1f,top,-7,bottom+pluck*(1-.5f*Math.Abs(i))*.85f,10);
                Jewel(light,top,-8,1.15f,1.6f);
            }
            Quad(outline,new V(-13,7),new V(13,7),new V(7,18),new V(-7,18));
            Quad(night,new V(-10,9),new V(10,9),new V(6,16),new V(-6,16));
            Jewel(gold,0,12,5,6);Jewel(blue,0,12,3,4);Jewel(silver,-.7f,11,1,1.6f);
        }
        void Spool(float pull){
            Strip(outline,15,-6,-5,5,5);
            Strip(blue,11,-6,-5,5,5);
            for(int j=-2;j<3;j++)Strip(silver,.88f,j*1.7f-4,j*1.5f+4,j*1.7f+4,j*1.5f-4);
            Strip(outline,5,-13,0,0,-13);Strip(gold,2.7f,-13,0,0,-13);
            Strip(outline,5,-1,13,13,-1);Strip(gold,2.7f,-1,13,13,-1);
            Strip(silver,1.5f,-3,-7,-13,-9+pull*3);
            Strip(light,1.5f,-12,-8+3*pull,2,-16);
        }
        static V Centre(Layer a){return (a.xy[0]+a.xy[2])*.5f;}
        void HandProp(Motion s,Color32 tint){
            if(s.ReadingMap){ReadingHand(s,tint);return;}
            // Crafting retains the original grip on the round spool.
            var l=s.data.layers;
            Surface(l[45],tint);Surface(l[18],tint);Surface(l[50],tint);
            V far=Centre(l[21]);
            float amount=s.Crafting;
            if(amount>.025f){
                float a=M.Smooth(amount);
                baseColor=tint;baseColor.a=(byte)(tint.a*M.Smooth(amount*1.8f));
                item=Mat.Map(new V(10,2),far,12-8*s.Gesture,.5f+.52f*a);
                Spool(s.Gesture);
            }
            Surface(l[21],tint);
        }
        void Props(Motion s,Color32 tint){
            float amount=Math.Max(s.Playing,s.Crafting);
            if(amount<.04f)return;
            // Only the spool keeps the fabric grip. The lyre uses
            // the model's complete grasp, in its original occlusion order.
            V h=s.FreeHand;
            float a=M.Smooth(amount);
            baseColor=tint;baseColor.a=(byte)(baseColor.a*M.Smooth(amount*1.7f));
            if(s.HasLyre){
                Surface(s.data.layers[45],tint);
                Surface(s.data.layers[46],tint);
                Surface(s.data.layers[50],tint);
                item=s.Instrument;
                Lyre(s.Gesture);
                Surface(s.data.layers[47],tint);
                return;
            }else{
                item=Mat.Map(new V(9,4),h+new V(2,-1),11-9*s.Gesture,.5f+.46f*a);
                Spool(s.Gesture);
            }
            // Keep the actual supplied fingertip in front of the support edge.
            Surface(s.data.layers[21],tint);
        }
    }
}
