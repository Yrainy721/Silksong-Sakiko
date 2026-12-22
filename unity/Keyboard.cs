using System;
using System.Collections.Generic;
using UnityEngine;
using Sakiko.Live;

public sealed partial class SakikoMotion {
    // One quad follows each actual slot. The native animator owns the slot's
    // colour, position, scale and lifetime, including extra and temporary HP.
    sealed class Tile {
        public tk2dSprite source;
        public MeshRenderer native;
        public bool heart;
        public int seen;
        Mesh mesh;
        MeshRenderer art;
        bool hidden;
        int cell=-1;
        Vector3 size;
        Color32 last;
        tk2dSpriteDefinition definition;
        int code=-1,note=-1;
        readonly Vector3[] vertices=new Vector3[4];
        readonly Vector2[] coords=new Vector2[4];
        readonly Color32[] tint=new Color32[4];
        static readonly int[] triangles={0,1,2,0,2,3};
        static readonly Vector3[] normals={Vector3.back,Vector3.back,Vector3.back,Vector3.back};
        const string Label="Sakiko | HUD";
        public void Hide(){
            if(art)art.enabled=false;
            if(hidden&&native)native.forceRenderingOff=false;
            hidden=false;
        }
        public void Close(){
            Hide();if(art)Destroy(art.gameObject);if(mesh)Destroy(mesh);
        }
        public void UnlinkCopy(){
            // A health clone can inherit the template's muted renderer and
            // child mesh. Only undo a mute when our own drawing was copied.
            var clone=source.transform.Find(Label);
            if(clone){
                var copy=clone.GetComponent<MeshRenderer>();
                var mf=clone.GetComponent<MeshFilter>();
                if(copy&&mf&&mf.sharedMesh&&mf.sharedMesh.name==Label){
                    copy.enabled=false;native.forceRenderingOff=false;Destroy(clone.gameObject);
                }
            }
        }
        void Open(){
            var obj=new GameObject(Label);obj.hideFlags=HideFlags.HideAndDontSave;
            obj.transform.SetParent(source.transform,false);obj.layer=source.gameObject.layer;
            art=obj.AddComponent<MeshRenderer>();art.enabled=false;
            art.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;art.receiveShadows=false;
            mesh=new Mesh();mesh.name=Label;mesh.hideFlags=HideFlags.HideAndDontSave;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;cell=-1;
        }
        void Layout(int id,Vector3 sc,Color32 color){
            bool first=cell<0;
            if(cell!=id||size!=sc){
                float w=80,h=80,cx=0,cy=5;
                if(id==48){w=82;h=34;cx=40;cy=0;}
                else if(id==49){w=36;h=48;cy=0;}
                else if(id==50){w=14;h=39;cx=-2;cy=0;}
                else if(id>=32){w=12.65f;h=42;cy=0;}
                float l=(cx-w*.5f)*sc.x/64,r=(cx+w*.5f)*sc.x/64;
                float t=(cy+h*.5f)*sc.y/64,b=(cy-h*.5f)*sc.y/64;
                float u=(id%8)/8f,v=1-(id/8)/8f;
                vertices[0]=new Vector3(l,t,0);vertices[1]=new Vector3(r,t,0);
                vertices[2]=new Vector3(r,b,0);vertices[3]=new Vector3(l,b,0);
                coords[0]=new Vector2(u,v);coords[1]=new Vector2(u+.125f,v);
                coords[2]=new Vector2(u+.125f,v-.125f);coords[3]=new Vector2(u,v-.125f);
                mesh.vertices=vertices;mesh.uv=coords;
                if(first){mesh.normals=normals;mesh.triangles=triangles;}
                mesh.RecalculateBounds();cell=id;size=sc;
            }
            if(first||!Same(color,last)){
                tint[0]=tint[1]=tint[2]=tint[3]=last=color;
                mesh.colors32=tint;
            }
        }
        public void Display(Texture2D sheet,int main,MaterialPropertyBlock props){
            if(!source||!native||!native.enabled||!native.gameObject.activeInHierarchy||
                (!hidden&&native.forceRenderingOff)){Hide();return;}
            var mat=native.sharedMaterial;
            if(!mat||!mat.HasProperty(main)||!source.Collection||source.Collection.spriteCollectionName!="HUD Cln"){
                Hide();return;
            }
            var shape=source.CurrentSprite;
            if(shape==null){Hide();return;}
            int index=heart?0:Mathf.RoundToInt((source.transform.localPosition.x-.085f)/.18f);
            if(shape!=definition||note!=index){
                definition=shape;note=index;
                code=heart?Keys.Heart(shape.name):Keys.Thread(shape.name,index);
            }
            if(code<0){Hide();return;}
            if(!art)Open();
            Layout(code,source.scale,source.VertexColor);
            art.gameObject.layer=native.gameObject.layer;
            art.sortingLayerID=native.sortingLayerID;art.sortingOrder=native.sortingOrder;
            if(art.sharedMaterial!=mat)art.sharedMaterial=mat;
            native.GetPropertyBlock(props);props.SetTexture(main,sheet);art.SetPropertyBlock(props);
            art.enabled=true;hidden=true;native.forceRenderingOff=true;
        }
    }
    Transform board,heartsPane,stringPane;
    Texture2D keyboard;
    readonly List<tk2dSprite> slots=new List<tk2dSprite>(56);
    readonly List<Tile> tiles=new List<Tile>(40);
    int inventory,maskCount,warmFrames;
    float nextCheck;
    bool hudFault;
    void DropHud(){
        for(int i=0;i<tiles.Count;i++)tiles[i].Close();
        tiles.Clear();slots.Clear();board=heartsPane=stringPane=null;
        if(keyboard)Destroy(keyboard);keyboard=null;nextCheck=0;
    }
    static Transform Board(){
        var spool=SilkSpool.Instance;
        if(spool){
            var node=spool.transform;
            for(int i=0;node&&i<6;i++,node=node.parent)if(node.name=="Hud Canvas")return node;
        }
        var cameras=GameCameras.SilentInstance;
        return cameras&&cameras.hudCamera?
            cameras.hudCamera.transform.Find("In-game/Anchor TL/Hud Canvas Offset/Hud Canvas"):null;
    }
    void Discover(Transform parent,bool health){
        if(!parent)return;
        parent.GetComponentsInChildren<tk2dSprite>(true,slots);
        for(int i=0;i<slots.Count;i++){
            var slot=slots[i];
            if(!slot)continue;
            if(health){
                // New-game slots can be cloned, assigned a sprite and named
                // in separate updates. Bind direct children even before setup.
                var host=slot.transform.parent;
                if(host!=parent&&!Keys.MaskLayer(slot.name,host?host.name:null)){
                    if(!slot.Collection||slot.Collection.spriteCollectionName!="HUD Cln")continue;
                    var shape=slot.CurrentSprite;
                    if(shape==null||!Keys.Backboard(shape.name))continue;
                }
            }else if(!slot.Collection||slot.Collection.spriteCollectionName!="HUD Cln")continue;
            if(!health&&slot.name.StartsWith("Health",StringComparison.Ordinal))continue;
            Tile tile=null;
            for(int k=0;k<tiles.Count;k++)if(tiles[k].source==slot){tile=tiles[k];break;}
            if(tile==null){
                var mr=slot.GetComponent<MeshRenderer>();
                if(!mr)continue;
                tile=new Tile{source=slot,native=mr,heart=health};
                tile.UnlinkCopy();tiles.Add(tile);
            }
            tile.seen=inventory;
        }
        slots.Clear();
    }
    void UpdateHud(){
        if(hudFault)return;
        try{
            if(atTitle){if(keyboard||tiles.Count!=0)DropHud();return;}
            float now=Time.unscaledTime;
            bool changed=heartsPane&&heartsPane.childCount!=maskCount;
            if(now>=nextCheck||changed||!board||!heartsPane){
                var next=Board();
                if(next!=board||!next&&(tiles.Count>0||keyboard))DropHud();
                nextCheck=now+.25f;
                if(next){
                    var hp=next.Find("Health");
                    if(changed||heartsPane!=hp)warmFrames=12;
                    board=next;heartsPane=hp;stringPane=board.Find("Thread/Spool");
                    maskCount=heartsPane?heartsPane.childCount:0;
                    inventory++;Discover(heartsPane,true);Discover(stringPane,false);
                    for(int i=tiles.Count-1;i>=0;i--)if(tiles[i].seen!=inventory||!tiles[i].source){
                        tiles[i].Close();tiles.RemoveAt(i);
                    }
                }
            }
            else if(warmFrames>0){
                // Track replacements with unchanged child count as the opening
                // HUD fills. Do not rescan the entire spool each frame.
                warmFrames--;Discover(heartsPane,true);
            }
            if(!board||tiles.Count==0)return;
            if(!keyboard){
                keyboard=ReadArt(bank.hud,1024,1024,"Nocturne");
                Logger.LogInfo("Sakiko HUD / "+tiles.Count+" native slots");
            }
            for(int j=0;j<tiles.Count;j++)tiles[j].Display(keyboard,main,block);
        }catch(Exception ex){
            hudFault=true;DropHud();Logger.LogWarning("Original HUD retained. "+ex.Message);
        }
    }
}
