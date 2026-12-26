using UnityEngine;
using Sakiko.Live;
using ActivePose=Sakiko.Live.Motion;

// A grab can overlap its cutaway and an object pool can reuse an inactive
// child on the next cast. Cache one mesh per *matched* performer only.
public sealed partial class SakikoMotion {
    sealed partial class SceneView {
        static readonly int flashAmount=Shader.PropertyToID("_FlashAmount");
        static readonly int flashColor=Shader.PropertyToID("_FlashColor");
        public readonly ActivePose pose;
        readonly Stage stage=new Stage();
        readonly RingContact hoop=new RingContact();
        readonly MaterialPropertyBlock props=new MaterialPropertyBlock();
        Mesh bodyMesh,armMesh;
        MeshRenderer body,arm;
        public SceneView(Bank bank,Renderer src){
            pose=new ActivePose(bank.ForScene());
            body=NewLayer(src,"Sakiko | Scene performer",out bodyMesh);
        }
        public static MeshRenderer NewLayer(Renderer src,string label,out Mesh mesh){
            var node=new GameObject(label);
            node.hideFlags=HideFlags.HideAndDontSave;node.transform.SetParent(src.transform,false);
            mesh=new Mesh();mesh.MarkDynamic();mesh.hideFlags=HideFlags.HideAndDontSave;
            node.AddComponent<MeshFilter>().sharedMesh=mesh;
            var layer=node.AddComponent<MeshRenderer>();
            layer.enabled=false;layer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            layer.receiveShadows=false;
            return layer;
        }
        public void Hide(){
            ReleaseFlint();
            hoop.Clear();
            if(foreground)foreground.enabled=false;
            if(body)body.enabled=false;
            if(arm)arm.enabled=false;
        }
        public void Dispose(){
            Hide();hoop.Dispose();
            if(foreground)Destroy(foreground.gameObject);
            if(foregroundMesh)Destroy(foregroundMesh);
            if(body)Destroy(body.gameObject);
            if(arm)Destroy(arm.gameObject);
            if(bodyMesh)Destroy(bodyMesh);
            if(armMesh)Destroy(armMesh);
        }
        void Show(Renderer src,MeshRenderer layer,Material mat,Vector3 offset,int order){
            layer.transform.localPosition=offset;
            layer.gameObject.layer=src.gameObject.layer;
            layer.sortingLayerID=src.sortingLayerID;layer.sortingOrder=order;
            if(layer.sharedMaterial!=mat)layer.sharedMaterial=mat;
            layer.SetPropertyBlock(props);layer.enabled=true;
        }
        public bool Draw(StandIn s,Sakiko.Live.Input cue,Material mat,Texture2D atlas,int key,
                         Vector3 size,Vector3 offset,Color32 tint){
            hoop.Track(s.body,ref cue);
            if(!body||!pose.Step(cue))return false;
            Renderer src=s.native;
            var capture=pose.Captured;
            if(capture!=null&&!Compose(s,capture,ref size,ref offset,tint))return false;
            if(foreground)foreground.enabled=false;
            if(s.drawing){
                props.Clear();
                if(cue.clip.kind>=Act.CrossCut){
                    V h;
                    if(cue.clip.kind>=Act.RedFall){
                        MemoryCell cell=s.picture.memory;
                        h=cell.Origin(pose);
                        if(cell.flash>0&&mat.HasProperty(flashAmount)&&mat.HasProperty(flashColor)){
                            props.SetFloat(flashAmount,cell.flash);
                            props.SetColor(flashColor,Color.white);
                        }
                    }else h=pose.head+new V(pose.WallShift+pose.SkillOffset.x,
                                     pose.Dip+pose.BodyOffset+pose.SkillOffset.y);
                    offset.x+=h.x*size.x*pose.TurnWidth/64f;
                    offset.y+=h.y*size.y/64f;
                }
            }else src.GetPropertyBlock(props);
            props.SetTexture(key,atlas);
            CarryCell plate=new CarryCell();
            bool split=s.body&&CarryCell.Resolve(cue.clip,(int)cue.frame,out plate);
            int order=src.sortingOrder;
            if(split){
                if(s.carry==null)s.carry=new CarryLayers(s.body);
                if(!s.carry.Prepare((MeshRenderer)src,plate,out order))return false;
                if(!arm)arm=NewLayer(src,"Sakiko | Supporting forearm",out armMesh);
                stage.Stream(pose,armMesh,size,tint,false,Stage.Pass.InFrontOfLace);
            }else{
                if(arm)arm.enabled=false;
                if(s.carry!=null)s.carry.Clear();
            }
            bool contact=!split&&hoop.CanSplit(pose,cue);
            if(s.toolBody&&cue.clip.kind==Act.Flint&&!pose.Stowed&&!split&&!contact&&capture==null)
                TrackFlint(src);
            else if(maskedLight!=null&&maskedLight.Count>0)ReleaseFlint();
            stage.Stream(pose,bodyMesh,size,tint,false,split?Stage.Pass.BehindLace:
                         contact?Stage.Pass.OverRing:Stage.Pass.Whole);
            Show(src,body,mat,offset,src.sortingOrder);
            hoop.Paint(contact,stage,pose,body,size,tint,props);
            if(split)Show(src,arm,mat,offset+new Vector3(0,0,-.004f),Mathf.Min(32767,order+1));
            if(capture!=null&&capture.retained!=null){
                // A fresh copy keeps the original shader overrides and texture.
                src.GetPropertyBlock(props);
                Show(src,foreground,src.sharedMaterial,new Vector3(0,0,-.003f),Mathf.Min(32767,src.sortingOrder+1));
            }
            s.owned=true;src.forceRenderingOff=true;
            return true;
        }
    }
}
