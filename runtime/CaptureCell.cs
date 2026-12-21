using System;
using System.IO;

namespace Sakiko.Live {
    // Coordinates are local to the unflipped original quad. The crop never
    // references texture pixels, a material id or the game's atlas layout.
    internal sealed class CaptureCell {
        public readonly char group;
        public readonly int id,mode;
        public readonly V pin,top,span;
        public readonly float roll,scale,face,stop;
        public readonly V[] retained;
        public bool Partial {get{return mode==3;}}
        public bool FaceOnly {get{return group=='W'&&id>=9;}}
        public bool Goo {get{return group=='G'||group=='V';}}
        public bool Balled {get{return group=='G'&&id>=16;}}
        public CaptureCell(BinaryReader r,char group){
            this.group=group;id=r.ReadByte();mode=r.ReadByte();
            M.Check(mode<=3&&"HTLSDRMFWVJPCBG".IndexOf(group)>=0,"capture group");
            if(mode==0)return; // no player left in the native cell
            pin=V.Read(r);roll=r.ReadSingle();scale=r.ReadSingle();face=r.ReadSingle();stop=r.ReadSingle();
            top=V.Read(r);span=V.Read(r);
            V at=pin-top;
            M.Check(scale>.25f&&scale<=1.2f&&Math.Abs(face)==1&&Math.Abs(roll)<=180&&
                    at.x>=0&&at.x<=span.x&&at.y>=0&&at.y<=span.y&&span.x<1024&&span.y<1024&&
                    stop>=0&&stop<=999,"capture pivot");
            int n=r.ReadByte();
            M.Check(mode==1?Goo&&n==0:!Goo&&n>1&&n<=12,"capture bands");
            if(n==0)return;
            // Emit only the retained strips, clockwise in screen coordinates.
            // Side edges meet at the exact same sampled positions each row.
            var vertices=new System.Collections.Generic.List<V>(8*n);
            float row=0,left=0,right=1;
            for(int i=0;i<n;i++){
                float y=r.ReadSingle()/span.y,l=r.ReadSingle()/span.x,b=r.ReadSingle()/span.x;
                M.Check(y<=1&&(i==0?y>=0:y>row)&&l>=0&&b<=1&&b>=l,"capture contours");
                if(i==0)Band(vertices,0,y,0,1,0,1);
                else{
                    Band(vertices,row,y,0,left,0,l);
                    Band(vertices,row,y,right,1,b,1);
                }
                row=y;left=l;right=b;
            }
            Band(vertices,row,1,0,1,0,1);
            retained=vertices.ToArray();
            M.Check(retained.Length>0,"missing foreground");
        }
        static void Band(System.Collections.Generic.List<V> v,float y,float end,float a,float b,float c,float d){
            if(y>=end||(a==b&&c==d))return;
            v.Add(new V(a,y));v.Add(new V(b,y));v.Add(new V(d,end));v.Add(new V(c,end));
        }
        public V Origin(Motion p){
            return p.head+new V(p.WallShift+p.SkillOffset.x,p.Dip+p.BodyOffset+p.SkillOffset.y);
        }
        // The pose is solved in its own facing. Mirror the solved head and
        // its anchor together, once, even when a parent flips in world space.
        public V Offset(Motion p){
            V h=Origin(p);
            return new V(pin.x-h.x*scale*face*p.TurnWidth,pin.y-h.y*scale);
        }
    }
}
