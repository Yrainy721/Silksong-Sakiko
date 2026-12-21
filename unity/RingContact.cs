using System;
using UnityEngine;
using Sakiko.Live;
using Cue=Sakiko.Live.Input;
using Performer=Sakiko.Live.Motion;

// The ring remains owned by the game. Measure the visible cell instead of
// moving the actual grab point, its rigid body or its renderer.
public sealed partial class SakikoMotion {
    sealed class RingContact {
        tk2dSprite ring;
        MeshRenderer metal,farArm;
        Mesh armMesh;
        int attempts;
        public bool split {get;private set;}
        public void Clear(){
            if(farArm)farArm.enabled=false;
            split=false;attempts=0;ring=null;metal=null;
        }
        public void Dispose(){
            Clear();
            if(farArm)Destroy(farArm.gameObject);
            if(armMesh)Destroy(armMesh);
            armMesh=null;farArm=null;
        }
        static bool Family(string name){
            return name!=null&&(name.StartsWith("Harpoon Ring ",StringComparison.Ordinal)||
                               name=="Harpoon_Ring_Steamstress Cln");
        }
        static float Distance(Transform root,Transform target){
            // Foreground/background ordering is independent of XY distance.
            Vector3 d=root.InverseTransformPoint(target.position);
            return d.x*d.x+d.y*d.y;
        }
        void Candidate(tk2dSprite body,tk2dSprite test,ref float best){
            if(!test||test==body||!test.Collection||!Family(test.Collection.spriteCollectionName))return;
            float dist=Distance(body.transform,test.transform);
            if(dist>=best)return;
            var r=test.GetComponent<MeshRenderer>();
            if(!r||!r.enabled||r.forceRenderingOff||!r.gameObject.activeInHierarchy)return;
            var def=test.CurrentSprite;
            if(def==null||def.positions==null||def.positions.Length<3)return;
            ring=test;metal=r;best=dist;
        }
        void Find(tk2dSprite s){
            float best=1.65f*1.65f;
            // A cutaway's grab point and the moving hoop are usually siblings.
            Transform up=s.transform.parent;
            for(int i=0;i<2&&up;i++,up=up.parent){
                var p=up.Find("Ring");
                if(p)Candidate(s,p.GetComponent<tk2dSprite>(),ref best);
                if(ring)return;
            }
            // The main player need not be parented. Only look on attachment
            // and one retry for a late pooled ring. Never scan in an idle loop.
            foreach(var t in UnityEngine.Object.FindObjectsByType<tk2dSprite>(
                      FindObjectsInactive.Exclude,FindObjectsSortMode.None))
                Candidate(s,t,ref best);
        }
        public void Track(tk2dSprite s,ref Cue u){
            if(u.clip.kind!=Act.Hang||!s){if(ring||attempts>0||split)Clear();return;}
            if(ring&&(!metal||!metal.enabled||metal.forceRenderingOff||!metal.gameObject.activeInHierarchy||
                Distance(s.transform,ring.transform)>3.24f))Clear();
            if(!ring&&attempts<3){
                if(++attempts!=2)Find(s);
            }
            if(!ring||!metal)return;
            var def=ring.CurrentSprite;
            if(def==null||def.positions==null||def.positions.Length<3)return;
            var v=def.positions;
            float lo=v[0].x,hi=lo,bottom=v[0].y;
            for(int i=1;i<v.Length;i++){
                lo=Math.Min(lo,v[i].x);hi=Math.Max(hi,v[i].x);bottom=Math.Min(bottom,v[i].y);
            }
            Vector3 sc=s.scale,rs=ring.scale;
            if(Math.Abs(sc.x*sc.y*rs.x*rs.y)<.0001f||hi-lo<.4f)return;
            var frame=ring.transform;
            // +x points forward in the actor's plane, +y downward. At
            // 64 px/unit the lower arc is about 28 px below the pivot at
            // x=22. The centre travels across the swung atlas cells.
            var toward=frame.InverseTransformVector(s.transform.TransformVector(new Vector3(-sc.x,0,0)));
            float side=toward.x<0?-1:1;
            var socket=new Vector3((lo+hi)*.5f*rs.x+side*22/64f*Math.Abs(rs.x),
                                   (.65f*bottom+3/64f)*rs.y,0);
            var p=s.transform.InverseTransformPoint(frame.TransformPoint(socket));
            var rim=new V(-64*p.x/sc.x,-64*p.y/sc.y);
            if(!(Math.Abs(rim.x)<105&&Math.Abs(rim.y)<100))return;
            var tangent=frame.TransformVector(new Vector3(side*Math.Abs(rs.x),.62f*rs.y,0));
            var a=s.transform.InverseTransformVector(tangent);
            u.rimSlope=M.Clamp(new V(-a.x/sc.x,-a.y/sc.y).Bearing,-65,30);
            u.rim=rim;u.ringBound=true;
        }
        public bool CanSplit(Performer p,Cue u){
            return p.OnRing&&u.ringBound&&metal&&metal.sortingOrder>-32768&&metal.sortingOrder<32767;
        }
        public void Paint(bool active,Stage stage,Performer p,MeshRenderer body,Vector3 size,
                          Color32 tint,MaterialPropertyBlock props){
            split=active;
            if(!active){if(farArm)farArm.enabled=false;return;}
            if(!farArm||farArm.transform.parent!=body.transform){
                if(farArm)Destroy(farArm.gameObject);
                if(armMesh)Destroy(armMesh);
                farArm=SceneView.NewLayer(body,"Sakiko | Far arm behind ring",out armMesh);
            }
            stage.Stream(p,armMesh,size,tint,false,Stage.Pass.UnderRing);
            int order=metal.sortingOrder;
            // Only the shoulder, sleeve, cuff and palm sit behind the rim.
            // The main mesh draws the fingertips first, then the hair,
            // face, torso and the near glove. Neither game object moves.
            farArm.gameObject.layer=body.gameObject.layer;
            farArm.sortingLayerID=metal.sortingLayerID;farArm.sortingOrder=order;
            Vector3 at=body.transform.position;at.z=metal.bounds.center.z+.008f;
            farArm.transform.position=at;
            if(body.sortingLayerID!=metal.sortingLayerID||body.sortingOrder<=order){
                body.sortingLayerID=metal.sortingLayerID;body.sortingOrder=order+1;
            }
            if(farArm.sharedMaterial!=body.sharedMaterial)farArm.sharedMaterial=body.sharedMaterial;
            farArm.SetPropertyBlock(props);farArm.enabled=true;
        }
    }
}
