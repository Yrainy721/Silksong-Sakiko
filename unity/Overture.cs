using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using Sakiko.Live;
using Motion=Sakiko.Live.Motion;
using Cue=Sakiko.Live.Input;

public sealed partial class SakikoMotion {
    static Texture2D ReadArt(byte[] bytes,int w,int h,string name){
        var t=new Texture2D(2,2,TextureFormat.RGBA32,false);
        try{
            t.name="Sakiko | "+name;t.hideFlags=HideFlags.HideAndDontSave;
            if(!ImageConversion.LoadImage(t,bytes,true)||t.width!=w||t.height!=h)
                throw new InvalidDataException(t.name);
            t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Bilinear;
            return t;
        }catch{Destroy(t);throw;}
    }
    // The menu continues to own the original renderer, layout, language
    // changes, background, particles, navigation and fades.
    sealed class Title {
        const float Ppu=54.5f,Baseline=-3.21f,Size=1.26f;
        public SpriteRenderer original;
        SpriteRenderer mark;
        MeshRenderer player;
        Mesh mesh;
        Motion pose;
        Stage stage;
        Clip idle;
        Sprite letters;
        Texture2D texture;
        bool hidden;
        float time;
        public void Clear(){
            if(hidden&&original)original.forceRenderingOff=false;
            hidden=false;
            if(mark){mark.enabled=false;Destroy(mark.gameObject);}
            if(player){player.enabled=false;Destroy(player.gameObject);}
            if(letters)Destroy(letters);if(texture)Destroy(texture);if(mesh)Destroy(mesh);
        }
        GameObject Child(string name,Vector3 offset){
            var go=new GameObject("Sakiko | "+name);
            go.hideFlags=HideFlags.HideAndDontSave;
            go.layer=original.gameObject.layer;
            go.transform.SetParent(original.transform,false);go.transform.localPosition=offset;
            return go;
        }
        public void Open(SpriteRenderer target,Bank bank,Texture2D atlas,int key){
            original=target;
            texture=ReadArt(bank.title,2176,1088,"Overture");
            letters=Sprite.Create(texture,new Rect(0,0,2176,1088),new Vector2(.5f,96f/544f),Ppu*2,0,SpriteMeshType.FullRect);
            letters.name="SILKSONG / SAKIKO";letters.hideFlags=HideFlags.HideAndDontSave;
            mark=Child("Marquee",new Vector3(0,Baseline,0)).AddComponent<SpriteRenderer>();
            mark.enabled=false;mark.sharedMaterial=original.sharedMaterial;mark.sprite=letters;
            // Separate layer coordinates so the seated actor can never change
            // the live hero, even while the next scene is loading.
            var copy=bank.ForScene();idle=copy.knight["Sit Idle"];
            pose=new Motion(copy){Recital=true};stage=new Stage();
            var guest=Child("Interlude",new Vector3(394/Ppu,Baseline+316/Ppu,-.005f));
            guest.transform.localScale=Vector3.one*(64f*Size/Ppu);
            mesh=new Mesh();mesh.name="Sakiko | Interlude";mesh.hideFlags=HideFlags.HideAndDontSave;mesh.MarkDynamic();
            player=guest.AddComponent<MeshRenderer>();player.enabled=false;
            guest.AddComponent<MeshFilter>().sharedMesh=mesh;
            player.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;player.receiveShadows=false;
            player.sharedMaterial=original.sharedMaterial;
            var prop=new MaterialPropertyBlock();
            prop.SetTexture(key,atlas);prop.SetColor("_RendererColor",Color.white);
            prop.SetVector("_Flip",new Vector4(1,1,1,1));
            player.SetPropertyBlock(prop);
            // Install atomically after both the lettering and pose are valid.
            Draw(0);hidden=true;original.forceRenderingOff=true;
        }
        void Draw(float dt){
            time=(time+dt)%(idle.Count/idle.fps);
            var u=new Cue{clip=idle,frame=Mathf.Min(idle.Count-.0001f,time*idle.fps),face=-1,dt=dt};
            if(!pose.Step(u))throw new InvalidDataException("Seat on title");
            Color c=original.color;
            Color32 tint=new Color(c.r*.96f,c.g*.96f,c.b*.98f,c.a);
            stage.Stream(pose,mesh,Vector3.one,tint,false);
        }
        public void Show(){
            bool visible=original.enabled&&original.gameObject.activeInHierarchy&&original.sprite&&original.color.a>.001f;
            if(visible){
                Draw(Mathf.Min(Time.unscaledDeltaTime,.065f));
                mark.color=original.color;
                mark.sortingLayerID=player.sortingLayerID=original.sortingLayerID;
                mark.sortingOrder=original.sortingOrder;
                player.sortingOrder=Mathf.Min(32767,original.sortingOrder+1);
            }
            mark.enabled=player.enabled=visible;
            if(!original.forceRenderingOff)original.forceRenderingOff=true;
        }
    }
    Title overture;
    int menuHandle=-1;
    bool atTitle,titleError;
    void DropTitle(){
        if(overture!=null){overture.Clear();overture=null;}
    }
    void UpdateTitle(){
        if(titleError)return;
        try{
            var scene=SceneManager.GetActiveScene();
            if(scene.handle!=menuHandle){
                DropTitle();menuHandle=scene.handle;atTitle=scene.name=="Menu_Title";
            }
            if(!atTitle)return;
            var ui=UIManager.instance;
            SpriteRenderer target=ui?ui.gameTitle:null;
            if(overture!=null&&(!target||overture.original!=target))DropTitle();
            if(!target||target.gameObject.scene.handle!=menuHandle)return;
            if(overture==null){
                if(!target.enabled||!target.gameObject.activeInHierarchy||!target.sprite||
                    target.forceRenderingOff||!target.sharedMaterial||!target.sharedMaterial.HasProperty(main))return;
                overture=new Title();overture.Open(target,bank,sheet,main);
                Logger.LogInfo("Menu_Title / Sakiko seated on the O");
            }
            overture.Show();
        }catch(Exception ex){
            titleError=true;DropTitle();Logger.LogWarning("Original menu retained. "+ex.Message);
        }
    }
}
