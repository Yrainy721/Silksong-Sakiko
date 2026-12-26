using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Sakiko.Live;
using Cue=Sakiko.Live.Input;

// Some rooms replace the hero with a local performer. Only bind a renderer
// after verifying the actual frame. No edits to clips, atlases or scene FSMs.
public sealed partial class SakikoMotion {
    sealed class StandIn {
        public Renderer native;
        public int scene;
        public SpriteRenderer drawing;
        public Sprite last;
        public Picture picture;
        public tk2dSpriteAnimator animation;
        public tk2dSprite body;
        public bool disabled,owned,toolBody;
        public Transform muzzle;
        public SceneView view;
        public CarryLayers carry;
        public void Hide(){
            if(view!=null)view.Hide();
            if(carry!=null)carry.Clear();
            if(owned&&native)native.forceRenderingOff=false;
            if(owned&&view!=null)view.pose.Reset();
            owned=false;
        }
        public void Dispose(){
            Hide();
            if(carry!=null)carry.Dispose();
            if(view!=null)view.Dispose();
        }
    }
    readonly List<StandIn> performers=new List<StandIn>(24);
    readonly HashSet<Renderer> bound=new HashSet<Renderer>();
    readonly List<GameObject> roomRoots=new List<GameObject>(48);
    readonly List<tk2dSpriteAnimator> tkBuffer=new List<tk2dSpriteAnimator>(40);
    readonly List<SpriteRenderer> srBuffer=new List<SpriteRenderer>(80);
    readonly HashSet<int> registered=new HashSet<int>();
    bool scenesActive,sceneWarned;
    int refreshRooms;
    void StartScenes(){
        if(scenesActive||bank==null||failed)return;
        scenesActive=true;
        SceneManager.sceneLoaded+=RoomLoaded;
        SceneManager.sceneUnloaded+=RoomLeft;
        refreshRooms=2;
    }
    void StopScenes(){
        if(!scenesActive)return;
        scenesActive=false;
        SceneManager.sceneLoaded-=RoomLoaded;
        SceneManager.sceneUnloaded-=RoomLeft;
        if(heldPlayer!=null){heldPlayer.Dispose();heldPlayer=null;}
        foreach(var s in performers)s.Dispose();
        registered.Clear();bound.Clear();performers.Clear();roomRoots.Clear();tkBuffer.Clear();srBuffer.Clear();
        toolOwner=null;toolStandIn=null;toolRetry=0;
        ForgetEntry();ResetSearch();
    }
    void RoomLoaded(Scene room,LoadSceneMode mode){refreshRooms=2;}
    void RemoveStandIn(int j){
        var s=performers[j];
        if(s==toolStandIn){toolStandIn=null;toolRetry=0;}
        s.Dispose();bound.Remove(s.native);performers.RemoveAt(j);
    }
    void RoomLeft(Scene room){
        registered.Remove(room.handle);
        if(memoryHandle==room.handle)ForgetEntry();
        for(int i=performers.Count-1;i>=0;i--){
            var s=performers[i];
            if(!s.native||s.native.gameObject.scene.handle==room.handle)RemoveStandIn(i);
            else if(s.scene==room.handle)s.scene=s.native.gameObject.scene.handle;
        }
    }
    bool SceneLibrary(tk2dSpriteAnimator anim){
        var lib=anim.Library;
        if(!lib)return false;
        string label=lib.name;
        if(label=="Hornet Heart Grab Anim")return true;
        if(lib.clips==null)return false;
        // Filter by actual clip and library, not a generic object name
        // such as "Idle" or "Wake". Single-use controllers can have aliases.
        foreach(var c in lib.clips){
            if(c==null||c.name==null)continue;
            List<Clip> variants;
            if(!bank.scenes.TryGetValue(c.name,out variants))continue;
            foreach(var v in variants)if(v.stage==label)return true;
        }
        return false;
    }
    static bool NamedForHero(string key){
        return key.IndexOf("hornet",StringComparison.OrdinalIgnoreCase)>=0||
               key.IndexOf("needolin",StringComparison.OrdinalIgnoreCase)>=0||
               key.IndexOf("dummy",StringComparison.OrdinalIgnoreCase)>=0||
               key.IndexOf("hero",StringComparison.OrdinalIgnoreCase)>=0;
    }
    void AddPictures(GameObject root,bool known,bool memoryRoom=false){
        root.GetComponentsInChildren<SpriteRenderer>(true,srBuffer);
        foreach(var sr in srBuffer){
            if(!sr||bound.Contains(sr))continue;
            // Tut_04 has many Hornet_Core bone decorations. Both ritual
            // actors and the four memory actors are named exactly Hornet.
            if(!known){
                if(memoryRoom){
                    if(!string.Equals(sr.name,"Hornet",StringComparison.OrdinalIgnoreCase))continue;
                }else if(!NamedForHero(sr.name)&&(!sr.sprite||!bank.pictures.ContainsKey(sr.sprite.name)))continue;
            }
            if(bound.Add(sr))performers.Add(new StandIn{native=sr,scene=sr.gameObject.scene.handle,drawing=sr});
        }
        srBuffer.Clear();
    }
    // The regular throw uses Knight. Other tools switch to an initially
    // inactive sibling of the effects on the persistent player prefab.
    // It is outside regular scene root scans. Never bind by Tools Anim
    // alone: the same library also drives missiles, flashes and fishing line.
    readonly HashSet<Act> loggedTools=new HashSet<Act>();
    HeroController toolOwner;
    StandIn toolStandIn;
    float toolRetry;
    void BindToolBody(){
        if(hero==toolOwner&&toolStandIn!=null&&toolStandIn.native&&toolStandIn.animation)return;
        if(toolStandIn!=null){
            int i=performers.IndexOf(toolStandIn);
            if(i>=0)RemoveStandIn(i);
            toolStandIn=null;
        }
        if(!hero)return;
        if(hero==toolOwner&&Time.unscaledTime<toolRetry)return;
        toolOwner=hero;toolRetry=Time.unscaledTime+.4f;
        Transform child=hero.transform.Find("Tool Effects/Tool Hornet");
        if(!child)return;
        var sprite=child.GetComponent<tk2dSprite>();
        var anim=child.GetComponent<tk2dSpriteAnimator>();
        var renderer=child.GetComponent<MeshRenderer>();
        if(!sprite||!anim||!renderer||sprite==source)return;
        if(!bound.Add(renderer))return;
        toolStandIn=new StandIn{native=renderer,scene=child.gameObject.scene.handle,
                                body=sprite,animation=anim,toolBody=true,muzzle=child.parent.Find("Rosary Cannon Point")};
        performers.Add(toolStandIn);
        Logger.LogInfo("Tool Hornet bound / "+bank.tools.Count+" body clips");
    }
    void BindSceneBody(tk2dSpriteAnimator anim){
        if(anim.name=="Tool Hornet")return;
        var s=anim.Sprite as tk2dSprite;
        if(!s)s=anim.GetComponent<tk2dSprite>();
        if(!s||s==source)return;
        var meshRenderer=s.GetComponent<MeshRenderer>();
        if(!meshRenderer||!bound.Add(meshRenderer))return;
        performers.Add(new StandIn{native=meshRenderer,scene=s.gameObject.scene.handle,body=s,animation=anim});
    }
    void FindRoomActors(Scene room){
        if(!room.IsValid()||!room.isLoaded||!registered.Add(room.handle))return;
        string id=room.name.ToLowerInvariant();
        bool memoryRoom=id=="tut_04"||id=="memory_red";
        bool pictures=id.StartsWith("room_diving_bell",StringComparison.Ordinal)||
            id.StartsWith("peak_",StringComparison.Ordinal)||id.StartsWith("last_dive",StringComparison.Ordinal)||
            id=="abyss_05"||id=="abyss_cocoon"||id.Contains("summit")||
            id=="bay_cave_10"||id=="cradle_03"||id=="organ_01"||memoryRoom;
        room.GetRootGameObjects(roomRoots);
        for(int j=0;j<roomRoots.Count;j++){
            GameObject root=roomRoots[j];if(!root)continue;
            root.GetComponentsInChildren<tk2dSpriteAnimator>(true,tkBuffer);
            foreach(var anim in tkBuffer){
                if(!anim||(!NamedForHero(anim.name)&&!SceneLibrary(anim)))continue;
                BindSceneBody(anim);
            }
            if(pictures)AddPictures(root,false,memoryRoom);
            if(id=="memory_red")FindEntry(root,room.handle);
        }
        roomRoots.Clear();tkBuffer.Clear();
    }
    bool SceneCell(StandIn s,out Cue u,out Vector3 size,out Color32 dye,out Vector3 offset){
        u=new Cue();size=Vector3.one;offset=Vector3.zero;dye=new Color32(255,255,255,255);
        var src=s.native;
        if(!src||s.disabled||!src.enabled||!src.gameObject.activeInHierarchy||src==hidden||
           (src.forceRenderingOff&&!s.owned))return false;
        if(s.drawing){
            SpriteRenderer r=s.drawing;
            Sprite image=r.sprite;
            if(!image)return false;
            Rect rect=image.rect;
            if(image!=s.last){
                s.last=image;s.picture=null;
                Picture p;
                if(!bank.pictures.TryGetValue(image.name,out p))return false;
                if(Math.Abs(image.pixelsPerUnit-64)>.1f||
                    Math.Abs(rect.width-p.width)>1||Math.Abs(rect.height-p.height)>1)return false;
                s.picture=p;
            }
            if(s.picture==null)return false;
            Clip c=s.picture.clip;int i=s.picture.cell;
            float shrink=1,dx=0,dy=0,sign=1;
            if(c.kind==Act.Bell){
                // Seat only. Raise the seated waist by 16 local sprite pixels
                // in all eight cells, keeping the same scale and pivot.
                const float seatedY=190f-16f;
                shrink=.96f;dx=-2;dy=seatedY-c.height*.5f-Sakiko.Live.Motion.SeatPivot.y*shrink;
            }else if(c.kind==Act.Summit){
                float kneel=M.Smooth(i/2f),look=M.Smooth((i-6)/2f);
                shrink=.94f;sign=-1;
                dx=173-8*kneel+8*look-c.width*.5f;
                dy=(i==0?271:245)-c.height*.5f-98.8f*shrink;
            }else if(c.kind==Act.Music){
                float x=i==0?139:i==1?131:i<6?126:i==6?137:i==7?149:156;
                shrink=.92f;sign=i<7?-1:1;
                dx=x-c.width*.5f;dy=222-c.height*.5f-98.8f*shrink;
            }else if(c.kind==Act.Dive){
                sign=-1;
            }else if(c.kind>=Act.RedFall){
                MemoryCell key=s.picture.memory;
                shrink=key.scale;sign=key.face;
                dx=key.anchor.x-.5f*rect.width;dy=key.anchor.y-.5f*rect.height;
            }else if(c.kind>=Act.CrossCut){
                // Derive the final translation after posing, not from the
                // centre of a padded texture. The grab changes rectangle size.
                if(c.kind==Act.Angel)shrink=c.name=="BA_hornet_dummy_"?.88f:.95f;
                else if(c.kind==Act.SilkCatch||c.kind==Act.HeartBreak)shrink=.92f;
                else shrink=.94f;
                dx=s.picture.pin.x-.5f*rect.width;dy=s.picture.pin.y-.5f*rect.height;
            }
            float xflip=r.flipX?-1:1,yflip=r.flipY?-1:1;
            size=new Vector3(-sign*shrink*xflip,shrink*yflip,1);
            offset=new Vector3((dx+rect.width*.5f-image.pivot.x)*xflip/64f,
                          (rect.height*.5f-image.pivot.y-dy)*yflip/64f,0);
            u.clip=c;u.frame=i;u.face=sign*xflip*(r.transform.localToWorldMatrix.m00<0?-1:1);dye=r.color;
        }else{
            if(!s.body||s.body==source||!s.animation)return false;
            var c=s.animation.CurrentClip;var d=s.body.CurrentSprite;
            if(c==null||c.frames==null||c.name==null||d==null)return false;
            int i=s.animation.CurrentFrame,n=c.frames.Length;
            if(i==n&&c.wrapMode==tk2dSpriteAnimationClip.WrapMode.Once)i--;
            if(i<0||i>=n||c.frames[i]==null||s.body.spriteId!=c.frames[i].spriteId||
                s.body.Collection!=c.frames[i].spriteCollection)return false;
            Clip match;
            if(!s.body.Collection)return false;
            if(s.toolBody){
                if(s!=toolStandIn||!hero||hero!=toolOwner||!s.body.transform.IsChildOf(hero.transform)||
                   !bank.tools.TryGetValue(c.name,out match)||!match.Match(i,n,d.name))return false;
                var state=hero.cState;
                if(state!=null){
                    u.air=!state.onGround&&!state.swimming&&!state.wallSliding&&!state.wallClinging&&!state.wallScrambling;
                    u.hitPush=state.recoilingLeft||state.recoilingRight||state.recoilFrozen;
                }
                if(body){var speed=body.linearVelocity;u.vx=speed.x;u.vy=speed.y;}
            }else if(!bank.SceneTrack(c.name,i,n,d.name,s.body.Collection.spriteCollectionName,out match)&&
               !(bank.hearts.TryGetValue(c.name,out match)&&match.Match(i,n,d.name))&&
               !(s.animation.name=="Hornet Grab Point"&&bank.knight.TryGetValue(c.name,out match)&&
                 match.kind==Act.Hang&&match.Match(i,n,d.name)))return false;
            if(match.captures!=null&&match.captures[i].mode==0)return false;
            float fps=s.animation.ClipFps>0?s.animation.ClipFps:c.fps;
            float raw=s.animation.ClipTimeSeconds*fps;
            if(!(raw>=0)||float.IsInfinity(raw))return false;
            float frac=ClockIndex(c,(int)raw)==i?raw-(int)raw:0;
            u.clip=match;u.frame=i+frac;size=s.body.scale;dye=s.body.VertexColor;
            if(s.toolBody&&match.kind==Act.Cannon&&s.muzzle&&Mathf.Abs(size.y)>.001f){
                // Native point and tool body are siblings. Only sample the launch lane.
                float y=-64f*s.body.transform.InverseTransformPoint(s.muzzle.position).y/size.y;
                if(Mathf.Abs(y)<96)u.cannonHeight=y;
            }
            if(CarryCell.IsRescue(match))size.x=-size.x;
            u.face=s.body.transform.localToWorldMatrix.m00*size.x>0?-1:1;
            if(match.captures!=null){
                u.face*=-match.captures[i].face;
                u.frame=i+Math.Min(frac,.9999f);
            }
        }
        u.dt=Time.deltaTime;
        return dye.a>0;
    }
    bool RenderExtra(StandIn s){
        Cue u;Vector3 size,offset;Color32 dye;
        if(!SceneCell(s,out u,out size,out dye,out offset))return false;
        var src=s.native;
        Material mat=s.drawing&&native&&native.sharedMaterial?native.sharedMaterial:src.sharedMaterial;
        if(!mat||!mat.HasProperty(main))return false;
        if(s.view==null)s.view=new SceneView(bank,src);
        bool first=s.toolBody&&!s.owned;
        bool drawn=s.view.Draw(s,u,mat,sheet,main,size,offset,dye);
        if(first&&drawn&&loggedTools.Add(u.clip.kind))Logger.LogInfo("Tool Hornet active / "+u.clip.name);
        return drawn;
    }
    void SceneWarning(Exception e){
        if(sceneWarned)return;
        sceneWarned=true;Logger.LogWarning("Scene performer restored. "+e.Message);
    }
    void UpdateScenes(){
        if(!scenesActive)return;
        try{
            if(refreshRooms>0){
                refreshRooms--;
                for(int i=0;i<SceneManager.sceneCount;i++)FindRoomActors(SceneManager.GetSceneAt(i));
            }
            BindToolBody();FindCombatActors();WatchEntry();
        }catch(Exception e){SceneWarning(e);}
        for(int j=performers.Count-1;j>=0;j--){
            var s=performers[j];
            if(!s.native){RemoveStandIn(j);continue;}
            try{
                if(RenderExtra(s))continue;
                if(s.owned)s.Hide();
            }catch(Exception e){
                s.disabled=true;s.Hide();SceneWarning(e);
            }
        }
    }
}
