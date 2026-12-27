using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// One packed local resource. Nothing is loaded by the game from a browser, network or save file.
public sealed partial class SakikoMotion {
    sealed class InterfaceArt : IDisposable {
        sealed class Page {
            public int w,h,start,length;
            public Texture2D texture;
        }
        readonly Dictionary<string,Page> pages=new Dictionary<string,Page>(StringComparer.Ordinal);
        static Stream Open(){
            var stream=typeof(SakikoMotion).Assembly.GetManifestResourceStream("Sakiko.Nocturne");
            if(stream==null)throw new InvalidDataException("Missing UI artwork");
            return stream;
        }
        public InterfaceArt(){
            using(var r=new BinaryReader(Open())){
                int magic=r.ReadInt32(),count=r.ReadInt32();
                if(magic!=0x33495553||count<24||count>96)throw new InvalidDataException("SUI3 header");
                int min=int.MaxValue;
                for(int i=0;i<count;i++){
                    var name=r.ReadString();
                    var p=new Page{w=r.ReadInt32(),h=r.ReadInt32(),start=r.ReadInt32(),length=r.ReadInt32()};
                    if(p.w<=0||p.w>4096||p.h<=0||p.h>4096||p.length<32||p.start<8||(long)p.start+p.length>r.BaseStream.Length)
                        throw new InvalidDataException("SUI3 "+name);
                    min=Math.Min(min,p.start);pages.Add(name,p);
                }
                if(r.BaseStream.Position!=min)throw new InvalidDataException("SUI3 index");
            }
        }
        public Texture2D Image(string name){
            var p=pages[name];
            if(p.texture)return p.texture;
            byte[] data;
            using(var r=new BinaryReader(Open())){
                r.BaseStream.Position=p.start;
                data=r.ReadBytes(p.length);
            }
            bool small=p.w<=512;
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,small);
            try{
                tex.name="Sakiko | "+name;tex.hideFlags=HideFlags.HideAndDontSave;
                if(!ImageConversion.LoadImage(tex,data,true)||tex.width!=p.w||tex.height!=p.h)
                    throw new InvalidDataException(tex.name);
                tex.wrapMode=TextureWrapMode.Clamp;
                tex.filterMode=small?FilterMode.Trilinear:FilterMode.Bilinear;
                if(small)tex.mipMapBias=-.35f;
                return p.texture=tex;
            }catch{Destroy(tex);throw;}
        }
        public void ReleaseMenu(){
            foreach(var pair in pages)if(pair.Value.w>512||pair.Key=="clock")Release(pair.Value);
        }
        static void Release(Page p){if(p.texture)Destroy(p.texture);p.texture=null;}
        public void Dispose(){foreach(var p in pages.Values)Release(p);}
        public static readonly string[] CrestIds={
            "Wanderer","Hunter","Hunter_v2","Hunter_v3","Reaper","Warrior",
            "Spell","Toolmaster","Witch","Seafarer","Seafarer_v2"
        };
        public static string CrestKey(string id){
            switch(id){
                case "Hunter":case "Hunter_v2":case "Hunter_v3":case "Default":return "hunter";
                case "Wanderer":return "wanderer";
                case "Reaper":case "Scythe":return "reaper";
                case "Warrior":case "Beast":return "beast";
                case "Spell":case "Shaman":return "shaman";
                case "Toolmaster":case "Architect":return "architect";
                case "Witch":return "witch";
                case "Seafarer":case "Seafarer_v2":return "seafarer";
                default:return null;
            }
        }
        public static string CrestTitle(string key){
            switch(key){
                case "hunter":return "猎手";
                case "wanderer":return "漫游者";
                case "reaper":return "收割者";
                case "beast":return "野兽";
                case "shaman":return "萨满";
                case "architect":return "建筑师";
                case "witch":return "女巫";
                case "seafarer":return "Seafarer";
                default:return "";
            }
        }
        public static readonly string[] SkillIds={
            "Thread Sphere","Silk Spear","Parry","Silk Charge","Silk Bomb","Silk Boss Needle"
        };
        public static string SkillKey(string id){
            switch(id){
                case "Thread Sphere":return "thread-storm";
                case "Silk Spear":return "silkspear";
                case "Parry":return "cross-stitch";
                case "Silk Charge":return "sharpdart";
                case "Silk Bomb":return "rune-rage";
                case "Silk Boss Needle":return "pale-claws";
                default:return null;
            }
        }
    }
    InterfaceArt uiArt;
    ScoreMenu scoreMenu;
    Insignia insignia;
    bool artError,menuError,iconsError,menuLoaded,inOpening;
    int openingHandle=int.MinValue;
    void DropScores(){
        if(scoreMenu!=null){scoreMenu.Close();scoreMenu=null;}
    }
    void DropInsignia(){
        if(insignia!=null){insignia.Close();insignia=null;}
    }
    void StopNocturne(){
        DropMenuBuild();
        DropScores();DropInsignia();
        if(uiArt!=null){uiArt.Dispose();uiArt=null;}
    }
    void UpdateNocturne(){
        if(artError)return;
        if(uiArt==null){
            try{uiArt=new InterfaceArt();}
            catch(Exception e){artError=true;Logger.LogWarning("UI resources unavailable. "+e);return;}
        }
        var next=SceneManager.GetActiveScene();
        if(next.handle!=openingHandle){
            openingHandle=next.handle;inOpening=next.name=="Menu_Title";
        }
        SyncMenuBuild(inOpening?UIManager.instance:null);
        if(!menuError)try{
            var ui=inOpening?UIManager.instance:null;
            if(scoreMenu!=null&&(!ui||!scoreMenu.BelongsTo(ui)))DropScores();
            if(!ui){if(menuLoaded){uiArt.ReleaseMenu();menuLoaded=false;}}
            else if(ScoreMenu.ListVisible(ui)){
                menuLoaded=true;
                if(scoreMenu==null)scoreMenu=new ScoreMenu(ui,uiArt);
                scoreMenu.Sync();
            }else DropScores();
        }catch(Exception e){
            menuError=true;DropScores();uiArt.ReleaseMenu();menuLoaded=false;Logger.LogWarning("Native profiles restored. "+e);
        }
        if(!iconsError)try{
            var gc=inOpening?null:GameCameras.SilentInstance;
            Camera camera=gc?gc.hudCamera:null;
            if(insignia!=null&&(!camera||insignia.Camera!=camera))DropInsignia();
            if(camera){
                if(insignia==null)insignia=new Insignia(camera,uiArt);
                insignia.Sync();
            }
        }catch(Exception e){
            iconsError=true;DropInsignia();Logger.LogWarning("Native tool icons restored. "+e);
        }
    }
}
