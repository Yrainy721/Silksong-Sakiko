using UnityEngine;

namespace Sakiko.Live {
    internal sealed partial class Stage {
        // Freeze two already-posed frames. No extra rig step, texture,
        // Animator, readback or live reference to the player's mutable mesh.
        internal sealed class DartEcho {
            static readonly int flashAmount=Shader.PropertyToID("_FlashAmount");
            static readonly int flashColor=Shader.PropertyToID("_FlashColor");
            readonly MaterialPropertyBlock properties=new MaterialPropertyBlock();
            readonly Color32[] ink=new Color32[Limit];
            readonly byte[] opacity=new byte[Limit];
            Mesh snapshot;
            MeshRenderer view;
            float age;
            int count;
            internal bool Live {get{return count>0;}}
            internal void Take(Stage stage,MeshRenderer player,Texture2D atlas,int main,bool zap){
                if(stage.np==0||stage.ni==0||!player.sharedMaterial)return;
                if(!snapshot){
                    snapshot=new Mesh();snapshot.MarkDynamic();
                    snapshot.name="Sakiko | Sharpdart echo";snapshot.hideFlags=HideFlags.HideAndDontSave;
                }
                if(!view){
                    var node=new GameObject(snapshot.name);
                    node.hideFlags=HideFlags.HideAndDontSave;
                    node.AddComponent<MeshFilter>().sharedMesh=snapshot;
                    view=node.AddComponent<MeshRenderer>();view.enabled=false;
                    view.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    view.receiveShadows=false;
                }
                // Use the real handedness at capture. Parenting this to the
                // player would flip and drag old silhouettes on the next turn.
                Transform target=player.transform;
                Vector3 pos=target.position;pos.z+=.023f;
                view.transform.SetPositionAndRotation(pos,target.rotation);
                view.transform.localScale=target.lossyScale;
                view.gameObject.layer=player.gameObject.layer;
                view.sortingLayerID=player.sortingLayerID;view.sortingOrder=player.sortingOrder;
                view.sharedMaterial=player.sharedMaterial;
                properties.Clear();properties.SetTexture(main,atlas);
                if(view.sharedMaterial.HasProperty(flashAmount)&&view.sharedMaterial.HasProperty(flashColor)){
                    properties.SetFloat(flashAmount,.74f);
                    properties.SetColor(flashColor,zap?new Color(1,.89f,.86f,1):new Color(.74f,.72f,1,1));
                }
                view.SetPropertyBlock(properties);
                count=stage.np;age=0;
                for(int i=0;i<count;i++){
                    var c=stage.color[i];opacity[i]=c.a;
                    ink[i]=new Color32((byte)(c.r*(zap?.99f:.84f)),(byte)(c.g*.84f),c.b,0);
                }
                snapshot.Clear(true);
                snapshot.SetVertices(stage.pos,0,count);snapshot.SetUVs(0,stage.uv,0,count);
                snapshot.SetNormals(stage.norm,0,count);snapshot.SetColors(ink,0,count);
                snapshot.SetTriangles(stage.tri,0,stage.ni,0,false);
                snapshot.bounds=new Bounds(Vector3.zero,new Vector3(18,18,1));
                view.enabled=false;
            }
            internal void Tick(float dt,Vector3 now,float scale){
                if(count==0)return;
                age+=dt;
                if(!view||age>=.124f){Hide();return;}
                float gap=(now-view.transform.position).magnitude*64/scale;
                float opacityScale=.31f*M.Smooth((gap-16)/58)*(1-M.Smooth(age/.124f));
                view.enabled=opacityScale>.012f;
                if(!view.enabled)return;
                for(int i=0;i<count;i++)ink[i].a=(byte)(opacity[i]*opacityScale);
                snapshot.SetColors(ink,0,count);
            }
            internal void Hide(){count=0;if(view)view.enabled=false;}
            internal void Dispose(){
                Hide();
                if(view)Object.Destroy(view.gameObject);
                if(snapshot)Object.Destroy(snapshot);
                view=null;snapshot=null;
            }
        }
    }
}
