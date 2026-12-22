using System;
using System.IO;

namespace Sakiko.Live {
    // One unwrapped rotation track per native clip. Duplicate sprite names
    // still have their own body cells. Never derive phase from deltaTime.
    internal sealed class WheelGuide {
        readonly float[] angle;
        readonly V[] rim=new V[8];
        public WheelGuide(BinaryReader r,int count){
            angle=M.Array(r,count+1);
            for(int i=1;i<angle.Length;i++)M.Check(angle[i]>angle[i-1]&&angle[i]-angle[i-1]<=121,"wheel turn");
            for(int i=0;i<8;i++)rim[i]=V.Read(r);
            for(int i=0;i<8;i++)M.Check(V.Cross(rim[i],rim[(i+1)%8])>0,"wheel perimeter");
        }
        public float Degrees(float frame){
            int n=angle.Length-1,i=Math.Min(n-1,(int)frame);
            float f=frame-i,d=angle[i+1]-angle[i];
            float left=i==0?d:.5f*(angle[i+1]-angle[i-1]);
            float right=i==n-1?d:.5f*(angle[i+2]-angle[i]);
            return angle[i]+f*(d+(1-f)*((left-d)*(1-f)+(d-right)*f));
        }
        // Intersect a ray from the gloved hand with the active polygon, in
        // the character plane. Only steel length changes with Longneedle.
        public V Rim(V hand,float direction,Reach gear){
            V axis=V.Ray(direction,1);
            float sx=1+gear.axes.x,sy=1+gear.axes.y;
            V a=new V(rim[7].x*sx,rim[7].y*sy);
            for(int i=0;i<8;i++){
                V b=new V(rim[i].x*sx,rim[i].y*sy);
                V edge=b-a;
                float divisor=V.Cross(axis,edge);
                if(Math.Abs(divisor)>.0001f){
                    float d=V.Cross(a-hand,edge)/divisor;
                    float w=V.Cross(a-hand,axis)/divisor;
                    if(d>0&&w>=-.0001f&&w<=1.0001f)return hand+axis*d;
                }
                a=b;
            }
            return hand+axis*78;
        }
    }
}
