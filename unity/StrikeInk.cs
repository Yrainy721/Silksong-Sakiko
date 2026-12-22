using System;
using UnityEngine;

namespace Sakiko.Live {
    // Reuse the white texel and material of the supplied character sheet.
    // Poses arrive in local pixels but the trail and hit marks live in the
    // room. A bounce, mirror or camera pan cannot pull them along with her.
    internal sealed class StrikeInk {
        readonly Vector3[] pos,norm;
        readonly Vector2[] uv;
        readonly Color32[] pigment;
        readonly int[] faces;
        readonly MaterialPropertyBlock properties=new MaterialPropertyBlock();
        readonly int order;
        int n,indices;
        Matrix4x4 inverse;
        Color32 light;
        float depth;
        Mesh buffer;
        MeshRenderer view;
        readonly string label;
        internal bool HasInk {get{return indices>0;}}
        public StrikeInk(int capacity,int sort,string name=null){
            order=sort;label=name;
            pos=new Vector3[capacity];norm=new Vector3[capacity];
            uv=new Vector2[capacity];pigment=new Color32[capacity];
            faces=new int[capacity*2];
            V white=Stage.SolidUV;
            for(int i=0;i<capacity;i++){
                uv[i]=new Vector2(white.x,white.y);norm[i]=Vector3.back;
            }
        }
        public void Begin(MeshRenderer owner,Color32 tint){
            n=indices=0;
            inverse=owner.transform.worldToLocalMatrix;
            depth=owner.transform.position.z;
            light=tint;
        }
        void Vertex(V p,int tone,float alpha){
            pos[n]=inverse.MultiplyPoint3x4(new Vector3(p.x/64,-p.y/64,depth));
            pigment[n++]=new Color32((byte)(((tone>>16)*light.r+127)/255),
                (byte)((((tone>>8)&255)*light.g+127)/255),
                (byte)(((tone&255)*light.b+127)/255),(byte)(light.a*M.Sat(alpha)));
        }
        void Face(int a,int b,int c){
            Vector3 p=pos[a],q=pos[b],s=pos[c];
            float area=(q.x-p.x)*(s.y-p.y)-(q.y-p.y)*(s.x-p.x);
            if(Math.Abs(area)<1e-9f)return;
            faces[indices++]=a;
            faces[indices++]=area>0?c:b;
            faces[indices++]=area>0?b:c;
        }
        // The outer seam and the inner wash have independent tints and
        // alpha. Shared end coordinates give an unbroken edge at turns.
        public void Band(V a,V b,V c,V d,int outer,int inner,float from,float to,float wash){
            if(n+4>pos.Length||Math.Max(from,to)<.006f)return;
            int i=n;
            Vertex(a,outer,from);Vertex(b,outer,to);
            Vertex(c,inner,to*wash);Vertex(d,inner,from*wash);
            Face(i,i+1,i+2);Face(i,i+2,i+3);
        }
        public void Thread(V a,V b,float width,int rgb,float alpha){
            V axis=b-a;
            V offset=new V(-axis.y,axis.x)*(.5f*width/Math.Max(.01f,axis.Mag));
            Band(a+offset,b+offset,b-offset,a-offset,rgb,rgb,alpha,alpha,1);
        }
        public void Facet(V center,V axis,float breadth,int core,int rim,float alpha){
            // Asymmetric cut crystal. The two facets share the long spine.
            V side=new V(-axis.y,axis.x)*(breadth/Math.Max(.01f,axis.Mag));
            V a=center-axis,b=center+axis;
            V bevel=center-axis*.24f;
            Band(a,b,bevel+side,bevel+side,core,rim,alpha,alpha*.93f,.73f);
            Band(b,a,bevel-side*.69f,bevel-side*.69f,core,rim,alpha*.68f,alpha*.60f,.45f);
        }
        public void Star(V at,float size,float phase,int color,float alpha){
            if(alpha<=.01f)return;
            for(int i=0;i<4;i++){
                V axis=V.Ray(phase+90*i,size*(i%2==0?1:.72f));
                V cross=new V(-axis.y,axis.x)*.15f;
                Band(at,at+axis*.14f+cross,at+axis,at+axis*.14f-cross,
                     0xfffcef,color,alpha,alpha,.88f);
            }
        }
        public void End(MeshRenderer owner,Texture2D page,int main){
            if(indices==0){Hide();return;}
            if(!buffer){
                buffer=new Mesh();
                buffer.name=label??(order<0?"Sakiko | Swing":"Sakiko | Contact");
                buffer.hideFlags=HideFlags.HideAndDontSave;buffer.MarkDynamic();
            }
            if(!view){
                var go=new GameObject(buffer.name);
                go.hideFlags=HideFlags.HideAndDontSave;
                go.transform.SetParent(owner.transform,false);
                go.AddComponent<MeshFilter>().sharedMesh=buffer;
                view=go.AddComponent<MeshRenderer>();view.enabled=false;
                view.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                view.receiveShadows=false;
                properties.SetTexture(main,page);
                view.SetPropertyBlock(properties);
            }
            if(view.transform.parent!=owner.transform)view.transform.SetParent(owner.transform,false);
            view.gameObject.layer=owner.gameObject.layer;
            view.sortingLayerID=owner.sortingLayerID;
            // The room also uses the hero's sorting order. Keep the thin
            // depth separation local, so scenery still occludes both passes.
            view.sortingOrder=owner.sortingOrder;
            Vector3 at=owner.transform.position;
            at.z+=order<0?.009f:-.019f;
            view.transform.position=at;
            if(view.sharedMaterial!=owner.sharedMaterial)view.sharedMaterial=owner.sharedMaterial;
            buffer.Clear(true);buffer.SetVertices(pos,0,n);buffer.SetUVs(0,uv,0,n);
            buffer.SetColors(pigment,0,n);buffer.SetNormals(norm,0,n);
            buffer.SetTriangles(faces,0,indices,0,false);
            buffer.bounds=new Bounds(Vector3.zero,new Vector3(22,22,2));
            view.enabled=true;
        }
        public void Hide(){if(view)view.enabled=false;}
        public void Dispose(){
            Hide();
            if(view)UnityEngine.Object.Destroy(view.gameObject);
            if(buffer)UnityEngine.Object.Destroy(buffer);
            view=null;buffer=null;
        }
    }
}
