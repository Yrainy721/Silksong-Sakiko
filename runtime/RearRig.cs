using System;
using System.IO;
using System.Collections.Generic;

namespace Sakiko.Live {
    // This second Spine skeleton has no common bone numbering with the front.
    // Sample it only while the player is turned away in a doorway.
    internal sealed class RearRig {
        public readonly Layer[] layers;
        readonly Mat[][] tracks;
        readonly Mat[] source,pose;
        readonly Dictionary<string,int> ids=new Dictionary<string,int>(StringComparer.Ordinal);
        readonly int belt,neck;
        readonly int[] hair,dress;
        readonly Leg left,right;
        static readonly Mat View=new Mat{a=.512f,d=.512f,x=-5.75f,y=98.25f};
        sealed class Leg {
            public int thigh,shin,ankle,trim;
            public Layer shoe;
            public Leg(RearRig s,string side,int id){
                thigh=s.ids[side+"Leg"];shin=s.ids[side+"Calf"];
                ankle=s.ids[side+"Shoe"];trim=s.ids[side+"Shoes_B"];
                shoe=Array.Find(s.layers,a=>a.id==id);
                M.Check(shoe!=null&&shoe.name==side+"Shoes"&&shoe.points.Length==4,"rear shoe");
            }
        }
        public RearRig(BinaryReader r){
            int n=r.ReadUInt16(),count=r.ReadUInt16(),samples=r.ReadUInt16();
            M.Check(n==236&&count==67&&samples==121,"rear rig counts");
            source=new Mat[n];pose=new Mat[n];layers=new Layer[count];
            List<int> locks=new List<int>(),folds=new List<int>();
            for(int i=0;i<n;i++){
                string name=M.Text(r);ids.Add(name,i);
                if(name.Contains("Hair")||name.Contains("Head")||name.Contains("Horn")||
                   name.Contains("Ear")||name.Contains("_L_Tail")||name.Contains("_R_Tail")||
                   name.Contains("_Bow_Deco"))locks.Add(i);
                else if(name.Contains("Dress")||name.Contains("Bow_Back")||
                        name.StartsWith("B_Tail",StringComparison.Ordinal))folds.Add(i);
            }
            belt=ids["B_Hip"];neck=ids["F_Head2"];
            hair=locks.ToArray();dress=folds.ToArray();
            int last=-1;
            for(int i=0;i<count;i++){
                Layer a=layers[i]=new Layer(r,n,10);
                M.Check(a.id>last&&a.mask==0&&!a.isMask&&!a.name.StartsWith("C_Weapon",StringComparison.Ordinal),"rear attachment");
                last=a.id;
            }
            tracks=new Mat[n][];
            for(int i=0;i<n;i++){
                Mat[] row=tracks[i]=new Mat[r.ReadByte()==0?1:samples];
                for(int j=0;j<row.Length;j++)row[j]=Mat.Read(r);
            }
            left=new Leg(this,"B_L_",28);right=new Leg(this,"B_R_",32);
        }
        V Sole(Leg leg,int corner){
            Layer s=leg.shoe;
            Bind b=s.binds[s.points[corner].start];
            return source[b.bone].XY(b.x,b.y);
        }
        void Plant(Leg leg,float x,float raised,float pitch,float pump){
            V hip=source[leg.thigh].Pos,knee=source[leg.shin].Pos,ankle=source[leg.ankle].Pos;
            V a=Sole(leg,0),b=Sole(leg,3);
            V contact=new V(x,98.8f-raised-Math.Abs(V.Ray(pitch,(b-a).Mag*.5f).y));
            Mat roll=Mat.Map((a+b)*.5f,contact,M.Delta((b-a).Bearing,pitch),1);
            V toe=roll.XY(ankle),pivot=pose[leg.thigh].Pos;
            // Walking into depth shortens the shin's projection. Keep the
            // two hems on separate gait phases, with no sideways skating.
            V hinge=V.Mix(pivot,toe,.51f)+new V((knee.x-hip.x)*.22f+1.9f*pump,-2*pump);
            pose[leg.thigh]=source[leg.thigh].Then(Mat.Link(hip,knee,pivot,hinge));
            pose[leg.shin]=source[leg.shin].Then(Mat.Link(knee,ankle,hinge,toe));
            pose[leg.ankle]=source[leg.ankle].Then(roll);
            pose[leg.trim]=source[leg.trim].Then(roll);
        }
        public void Sample(float clock,float step,float walk,float turn,float train){
            float key=clock*30f;int k=Math.Min(119,(int)key);
            for(int i=0;i<tracks.Length;i++){
                var t=tracks[i];
                source[i]=(t.Length==1?t[0]:Mat.Blend(t[k],t[k+1],key-k)).Then(View);
            }
            float swing=M.Wave(step)*walk,bob=M.Cos(2*step)*walk;
            V root=source[belt].Pos;
            Mat body=Mat.Map(root,root+new V(1.65f*swing-2*turn,1.8f*bob+walk),2.4f*swing+4*turn,1);
            for(int i=0;i<pose.Length;i++)pose[i]=source[i].Then(body);
            V collar=pose[neck].Pos;
            Mat nod=Mat.Rotate(collar,-2.8f*swing-3.5f*turn);
            foreach(int i in hair){
                float end=M.Smooth((source[i].y+54f)/81f);
                pose[i]=pose[i].Then(nod).Then(Mat.Rotate(collar,(train*10f+2.3f*swing)*end));
            }
            foreach(int i in dress){
                float rim=M.Smooth((source[i].y-10f)/61f);
                pose[i]=pose[i].Then(Mat.Rotate(pose[belt].Pos,(-6.4f*train+3.6f*swing)*rim));
            }
            float l=Math.Max(0,swing),r=Math.Max(0,-swing);
            Plant(left,-13+2.6f*l,8.5f*l*l,8*l,l);
            Plant(right,9-2.6f*r,8.5f*r*r,8*r,r);
            foreach(Layer a in layers)a.Skin(pose,new V());
        }
    }
}
