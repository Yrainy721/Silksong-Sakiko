using System;
using System.IO;
using System.Collections.Generic;

namespace Sakiko.Live {
    // Indexed by the actual tk2d cell. The painted fist and its white sword
    // share one shoulder registration. All coordinates are authored offline.
    internal sealed class GuardCel {
        public readonly int id;
        public readonly V min,size,uv0,uv1,elbow,wrist,grip,guard,tip,extension;
        public readonly float angle,upper,lower;
        public readonly Mat weapon;
        public readonly V finger0,finger1;
        GuardCel(BinaryReader input,int number){
            id=number;
            min=V.Read(input);size=V.Read(input);uv0=V.Read(input);uv1=V.Read(input);
            elbow=V.Read(input);wrist=V.Read(input);grip=V.Read(input);
            angle=input.ReadSingle();upper=input.ReadSingle();lower=input.ReadSingle();
            guard=V.Read(input);tip=V.Read(input);extension=V.Read(input);
            weapon=Mat.Read(input);
            finger0=V.Read(input);finger1=V.Read(input);
            M.Check(finger0.x>=0&&finger1.x<=1&&finger0.y<=1&&finger1.y>=0&&
                    finger1.x>finger0.x&&finger1.y<finger0.y,"parry fingers");
            M.Check(size.x>0&&size.x<100&&size.y>0&&size.y<90&&
                    uv0.x>=0&&uv0.x<uv1.x&&uv1.x<=1&&uv1.y>=0&&uv1.y<uv0.y&&uv0.y<=1&&
                    (weapon.XY(7.51735f,-1.91579f)-grip).Mag<.001f&&
                    (tip-guard).Mag>55&&tip.x>guard.x&&tip.y>guard.y&&angle>0&&angle<90,"parry art");
        }
        public static void Read(BinaryReader r,Dictionary<string,Clip> tracks){
            int count=r.ReadByte();M.Check(count==9,"parry cels");
            var library=new GuardCel[count];
            for(int i=0;i<count;i++)library[i]=new GuardCel(r,i);
            int n=r.ReadByte();M.Check(n==6,"parry tracks");
            for(int j=0;j<n;j++){
                Clip c=tracks[M.Text(r)];
                M.Check(c.kind==Act.Guard&&c.art==null&&r.ReadByte()==c.Count,"parry timing");
                c.art=new GuardCel[c.Count];
                for(int i=0;i<c.Count;i++)c.art[i]=library[r.ReadByte()];
            }
        }
    }
    internal sealed partial class Motion {
        public GuardCel Painted {get; private set;}
        public V Fist {get{return shoulder+Painted.grip;}}
        // No wrist solver and no second clock here. Keep invisible links
        // registered so a cancellation can resume from the displayed pose.
        void PlaceGuard(Mat body){
            GuardCel c=Painted;
            V root=Point(upper),joint=Point(fore),palm=Point(hand);
            twist=5;
            shoulder=body.XY(root)+new V(twist,.8f);
            elbow=shoulder+c.elbow;wrist=shoulder+c.wrist;
            upperBend=c.upper;foreBend=c.lower;
            blade=current.angle=c.angle;
            current.grip=c.wrist;
            actualGoal=shoulder+c.tip;guard=shoulder+c.guard;
            lengthMemory=(c.tip-c.wrist).Mag;deltaBlade=c.extension;
            apply[(int)Part.Upper]=Mat.Link(root,joint,shoulder,elbow);
            apply[(int)Part.Sleeve]=Mat.Link(joint,palm,elbow,wrist);
            apply[(int)Part.Cuff]=apply[(int)Part.Grip]=apply[(int)Part.Sleeve];
            linked=0;
        }
    }
}
