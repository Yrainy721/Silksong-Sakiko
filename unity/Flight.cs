using System;
using UnityEngine;

namespace Sakiko.Live {
    // Runtime ownership follows a single hero and three exact child paths.
    // No search through scene renderers. Never touch thread, damage or FX.
    internal sealed class Flight {
        internal const string Hook="Effects/Harpoon Needle";
        internal const string Spear="Special Attacks/Needle Throw/needle_throw_simple/needle";
        internal const string Hit="Special Attacks/Needle Throw/Needle Thunk/Thunk";
        struct Span {
            public float tip,end,y,slope;
            public Span(float point,float eye,float mid,float tilt=0){tip=point;end=eye;y=mid;slope=tilt;}
        }
        // Visible endpoints in the native renderer's own plane (64 px/unit),
        // measured in the isolated fixture. The wide first four attack cells
        // contain a motion streak. Stop the pommel at the thread, not at the
        // back of the streak. The native animation still moves the parent.
        static readonly Span[] hookFrames={
            new Span(-108,155,0),new Span(-120,140,-1),new Span(-78,134,0),
            new Span(-93,119,5,.046f),new Span(-85,127,-5,-.047f),
            new Span(-85,128,2,.027f),new Span(-77,134,-2,-.019f),
            new Span(-71,144,0),new Span(-20,201,-1),new Span(57,277,-1)
        };
        static readonly Span[] spearFrames={
            new Span(-186,103,1),new Span(-187,111,-3),new Span(-182,106,-7),
            new Span(-138,101,-5),new Span(-123,83,-3),new Span(-105,91,-3),
            new Span(-104,91,-3),new Span(-106,90,-3),new Span(-106,94,-3),
            new Span(-106,106,-3),new Span(-138,128,-3),new Span(-112,98,-3)
        };
        static readonly Span[] impacts={
            new Span(69,370,-1),new Span(-335,7,-5),
            new Span(-94,118,-8,-.063f),new Span(-92,120,8,.063f)
        };
        Transform owner;
        tk2dSprite hook,thunk;
        SpriteRenderer spear;
        MeshRenderer hookRenderer,thunkRenderer;
        Renderer hidden;
        MeshRenderer picture;
        Mesh geometry;
        readonly Layer blade;
        readonly V point;
        readonly Vector3[] positions;
        readonly Vector2[] uv;
        readonly Color32[] ink;
        readonly int[] tris;
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        int main;
        bool prior;
        public MeshRenderer Layer {get{return picture;}}
        public bool IsOut {get{return hidden&&picture&&picture.enabled;}}
        public Vector2 Tip {get;private set;}
        // The two silk passes use the same resolved span and renderer as
        // the blade, including the short wall impact and the return cells.
        internal bool IsSpear {get{return IsOut&&(hidden==spear||hidden==thunkRenderer);}}
        internal bool IsThunk {get{return IsOut&&hidden==thunkRenderer;}}
        internal Vector2 Tail {get;private set;}
        internal float Opacity {get;private set;}
        public Flight(Bank rig,int texture){
            blade=rig.layers[116];point=rig.tipPoint;main=texture;
            int count=blade.points.Length;
            positions=new Vector3[count];uv=new Vector2[count];ink=new Color32[count];
            tris=new int[blade.triangles.Length];
            for(int i=0;i<count;i++){
                V a=blade.points[i].uv;
                uv[i]=new Vector2(a.x,a.y*Bank.BodyV);
                M.Check(blade.points[i].count==1,"flight bind");
            }
        }
        public void Return(){
            if(picture)picture.enabled=false;
            if(hidden)hidden.forceRenderingOff=prior;
            hidden=null;
        }
        public void Dispose(){
            Return();
            if(picture)UnityEngine.Object.Destroy(picture.gameObject);
            if(geometry)UnityEngine.Object.Destroy(geometry);
            owner=null;hook=thunk=null;spear=null;
        }
        static T Child<T>(Transform t,string path) where T:Component {
            var tr=t.Find(path);return tr?tr.GetComponent<T>():null;
        }
        public void Bind(Transform t){
            if(owner==t)return;
            Return();owner=t;
            hook=Child<tk2dSprite>(t,Hook);spear=Child<SpriteRenderer>(t,Spear);thunk=Child<tk2dSprite>(t,Hit);
            hookRenderer=hook?hook.GetComponent<MeshRenderer>():null;
            thunkRenderer=thunk?thunk.GetComponent<MeshRenderer>():null;
        }
        static int Key(string a,string prefix,int count){
            if(a==null||!a.StartsWith(prefix,StringComparison.Ordinal))return -1;
            int k=prefix.Length,j=0;
            if(a.Length<k+4||a.Length>k+4&&a[k+4]!='#')return -1;
            for(int i=0;i<4;i++){int d=a[k+i]-'0';if(d<0||d>9)return -1;j=10*j+d;}
            return j<count?j:-1;
        }
        bool CanRead(Renderer r){
            return r&&r.enabled&&r.gameObject.activeInHierarchy&&(hidden==r||!r.forceRenderingOff);
        }
        public bool Update(Transform root,Clip clip,Material material,Texture2D sheet){
            Bind(root);
            // The hook's final return cells sometimes outlive Harpoon Catch.
            // Only follow an already-owned needle and only its three return
            // sprites. A pooled effect must never hide the sword in a new pose.
            bool closing=clip.kind==Act.LineEnd&&hidden&&hidden==hookRenderer;
            if(clip.kind!=Act.Cast&&!closing){if(hidden||picture&&picture.enabled)Return();return false;}
            if(closing||clip.name.StartsWith("Harpoon ",StringComparison.Ordinal)){
                if(!hook){hook=Child<tk2dSprite>(owner,Hook);hookRenderer=hook?hook.GetComponent<MeshRenderer>():null;}
                if(hook&&CanRead(hookRenderer)&&hook.CurrentSprite!=null){
                    int k=Key(hook.CurrentSprite.name,"attack_harpoon_throw_needle",10);
                    if(k>=(closing?7:0)&&hook.VertexColor.a>0)
                        return Present(hookRenderer,hookFrames[k],hook.scale,hook.VertexColor,material,sheet);
                }
            }else{
                if(!spear)spear=Child<SpriteRenderer>(owner,Spear);
                if(!thunk){thunk=Child<tk2dSprite>(owner,Hit);thunkRenderer=thunk?thunk.GetComponent<MeshRenderer>():null;}
                if(CanRead(spear)&&spear.sprite&&spear.color.a>0){
                    int k=Key(spear.sprite.name,"needle_throw_in_place",12);
                    if(k>=0)return Present(spear,spearFrames[k],new Vector3(spear.flipX?-1:1,spear.flipY?-1:1,1),spear.color,material,sheet);
                }
                if(thunk&&CanRead(thunkRenderer)&&thunk.CurrentSprite!=null&&thunk.VertexColor.a>0){
                    int k=Key(thunk.CurrentSprite.name,"needle_throw_new_object",2);
                    if(k<0){
                        int j=Key(thunk.CurrentSprite.name,"needle_throw_object_donk",3);
                        if(j>0)k=j+1;
                    }
                    if(k>=0)return Present(thunkRenderer,impacts[k],thunk.scale,thunk.VertexColor,material,sheet);
                }
            }
            Return();return false;
        }
        // One Flight instance per homing needle. The native marker and
        // damage polygon both point along local -X, even on a turn.
        internal bool Claw(MeshRenderer source,MeshRenderer hero,Texture2D atlas,
                           Color32 color,float length,bool behind){
            if(!CanRead(source)||color.a==0||!Present(source,new Span(-102,204*length-102,0),
                Vector3.one,color,hero.sharedMaterial,atlas)){Return();return false;}
            picture.sortingLayerID=hero.sortingLayerID;picture.sortingOrder=hero.sortingOrder;
            Vector3 p=source.transform.position;
            p.z=hero.transform.position.z+(behind?.013f:-.012f);
            picture.transform.position=p;
            return true;
        }
        bool Present(Renderer r,Span s,Vector3 flip,Color32 color,Material mat,Texture2D sheet){
            if(!mat||!sheet||Math.Abs(flip.x)<.001f||Math.Abs(flip.y)<.001f){Return();return false;}
            if(hidden!=r)Return();
            if(!geometry){geometry=new Mesh();geometry.name="Sakiko | In flight";geometry.hideFlags=HideFlags.HideAndDontSave;geometry.MarkDynamic();}
            if(!picture){
                var obj=new GameObject("Sakiko | Thrown rapier");obj.hideFlags=HideFlags.HideAndDontSave;
                obj.AddComponent<MeshFilter>().sharedMesh=geometry;
                picture=obj.AddComponent<MeshRenderer>();picture.enabled=false;
                picture.receiveShadows=false;picture.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if(picture.transform.parent!=r.transform){
                picture.transform.SetParent(r.transform,false);picture.transform.localPosition=Vector3.zero;
                picture.transform.localRotation=Quaternion.identity;picture.transform.localScale=Vector3.one;
            }
            picture.gameObject.layer=r.gameObject.layer;
            // The existing blade mesh has a marked rigid grip and a flexible
            // exposed section. Use exactly that vertex weighting in flight.
            const float metal=.54f,tail=-39;
            float extra=(s.end-s.tip)-(point.x-tail)*metal;
            for(int j=0;j<positions.Length;j++){
                Vertex v=blade.points[j];Bind b=blade.binds[v.start];
                float x=s.end-(b.x-tail)*metal-v.edge*extra;
                float y=s.y+(b.y-point.y)*metal+s.slope*(x-(s.tip+s.end)*.5f);
                positions[j]=new Vector3(flip.x*x/64f,flip.y*y/64f,0);ink[j]=color;
            }
            for(int j=0;j<tris.Length;j+=3){
                int a=blade.triangles[j],b=blade.triangles[j+1],c=blade.triangles[j+2];
                Vector3 ab=positions[b]-positions[a],ac=positions[c]-positions[a];
                bool invert=ab.x*ac.y>ab.y*ac.x;
                tris[j]=a;tris[j+1]=invert?c:b;tris[j+2]=invert?b:c;
            }
            geometry.Clear(true);geometry.vertices=positions;geometry.uv=uv;geometry.colors32=ink;geometry.triangles=tris;
            geometry.RecalculateNormals();geometry.RecalculateBounds();
            picture.sharedMaterial=mat;picture.sortingLayerID=r.sortingLayerID;picture.sortingOrder=r.sortingOrder;
            r.GetPropertyBlock(block);block.SetTexture(main,sheet);picture.SetPropertyBlock(block);
            Tip=new Vector2(flip.x*s.tip,flip.y*(s.y+s.slope*(s.tip-s.end)*.5f));
            Tail=new Vector2(flip.x*s.end,flip.y*(s.y+s.slope*(s.end-s.tip)*.5f));
            Opacity=color.a/255f;
            if(hidden!=r){hidden=r;prior=r.forceRenderingOff;}
            picture.enabled=true;r.forceRenderingOff=true;
            return true;
        }
    }
}
