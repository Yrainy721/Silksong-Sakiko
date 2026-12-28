using System;
using System.IO;
using BepInEx;
using UnityEngine;
using Sakiko.Live;
using Motion=Sakiko.Live.Motion;
using InputSample=Sakiko.Live.Input;

// F8 switches the local presentation. The optional F9 practice toggle
// requests a normal silent refill without changing the maximum silk.
[BepInPlugin("local.sakiko.motion","Sakiko Motion","5.0.0")]
[DefaultExecutionOrder(31585)]
public sealed partial class SakikoMotion : BaseUnityPlugin {
    public static SakikoMotion Instance {get;private set;}
    Bank bank;
    Motion actor;
    ListeningClip record;
    bool showingRecord;
    Stage stage;
    Flight flight;
    bool away,flightFailed;
    readonly CrestWeapons strikes=new CrestWeapons();
    HeroController hero;
    // The native controller sets this for both short and full stab bounces.
    // Read it only in the attack window. Fallbacks use the two public flags
    // and the dedicated recoil clips if a different game build omits it.
    static readonly System.Reflection.FieldInfo stabBounce=typeof(HeroController).GetField(
        "isDashStabBouncing",System.Reflection.BindingFlags.Instance|
        System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public);
    bool StabBounce(){
        if(stabBounce==null||stabBounce.FieldType!=typeof(bool))return false;
        try{return (bool)stabBounce.GetValue(hero);}
        catch(MemberAccessException){return false;}
    }
    tk2dSprite source;
    MeshRenderer native,hidden,layer;
    readonly RingContact hoop=new RingContact();
    Rigidbody2D body;
    MaterialPropertyBlock block;
    Mesh mesh;
    Texture2D sheet;
    bool previous,shown,failed,active,noted;
    Crest lastCrest;
    int main,revision=-1;
    Vector3 scale;
    Color32 tint;
    public bool Ready {get{return active&&!nativeView&&!failed&&sheet&&bank!=null;}}
    public MeshRenderer LiveLayer {get{return layer;}}
    public MeshRenderer FlightLayer {get{return flight!=null?flight.Layer:null;}}
    public bool BladeInFlight {get{return away&&flight!=null&&flight.IsOut;}}
    public bool Stowed {get{return actor!=null&&actor.Stowed;}}
    public Vector2 FlightTip {get{return flight.Tip;}}
    public Vector2 RenderedTip {get{return new Vector2(actor.tip.x+actor.WallShift,actor.tip.y);}}
    public Vector2 Hand {get{return new Vector2(actor.wrist.x+actor.WallShift,actor.wrist.y);}}
    public int GeometryCount {get{return mesh?mesh.vertexCount:0;}}
    public string[] ClipNames(bool dagger){
        var d=dagger?bank.wanderer:bank.knight;
        var answer=new string[d.Count];d.Keys.CopyTo(answer,0);return answer;
    }
    void Awake(){
        Instance=this;
        try{StartVoiceGate();SyncVoiceHooks();}
        catch(Exception ex){Logger.LogWarning("Voice routing setup: "+ex.Message);}
        try{
            var timer=System.Diagnostics.Stopwatch.StartNew();
            main=Shader.PropertyToID("_MainTex");block=new MaterialPropertyBlock();
            bank=new Bank(Path.Combine(Path.GetDirectoryName(Info.Location),"Sakiko.skr"));
            actor=new Motion(bank);stage=new Stage();flight=new Flight(bank,main);
            sheet=new Texture2D(2,2,TextureFormat.RGBA32,false);
            sheet.name="Sakiko | Oblivionis | White";
            sheet.hideFlags=HideFlags.HideAndDontSave;
            if(!ImageConversion.LoadImage(sheet,bank.png,true)||sheet.width!=1664||sheet.height!=2048)
                throw new InvalidDataException("Sakiko atlas");
            bank.png=null;sheet.wrapMode=TextureWrapMode.Clamp;sheet.filterMode=FilterMode.Bilinear;
            try{record=new ListeningClip();}
            catch(Exception ex){Logger.LogWarning("Gramophone unavailable. "+ex.Message);}
            active=true;
            StartMutsumi();
            StartVoiceBank();
            Logger.LogInfo("Sakiko rig ready / "+bank.names.Length+" joints / Knight "+bank.knight.Count+" / Wanderer "+bank.wanderer.Count+" / Hunter "+bank.hunter.Count+" / Reaper "+bank.reaper.Count+" / Beast "+bank.beast.Count+" + Rage "+bank.rage.Count+" / Shaman "+bank.shaman.Count+" / Architect "+(bank.architect.Count+bank.oldDrill.Count+bank.poweredDash.Count)+" / Witch "+(bank.witch.Count+bank.oldLash.Count)+" / Seafarer "+bank.seafarer.Count+" / Cloakless "+bank.cloakless.Count+" / Tools "+bank.tools.Count+" / Heart Grab "+bank.hearts.Count+" / white rapier / "+timer.ElapsedMilliseconds+"ms");
        }catch(Exception ex){Fail(ex);}
    }
    void OnEnable(){active=true;if(!nativeView)StartScenes();}
    void OnDisable(){HidePanel();active=false;practicePlayer=null;silkUntil=viewUntil=0;ReleaseAppearance();}
    void ReleaseAppearance(){
        Restore();ReleaseBody();ForgetCirclet();strikes.Reset();
        StopScenes();StopDesign();
    }
    void OnDestroy(){
        EndVoiceBank();
        DropVoiceGate();
        EndMutsumi();
        StopRecord();
        if(record!=null&&record.sheet)Destroy(record.sheet);
        if(recordPlayer)Destroy(recordPlayer);
        if(recordAudio)Destroy(recordAudio);
        HidePanel();if(cueFont)Destroy(cueFont);
        StopDesign();StopScenes();Restore();hoop.Dispose();if(flight!=null)flight.Dispose();if(layer)Destroy(layer.gameObject);if(mesh)Destroy(mesh);if(sheet)Destroy(sheet);
        if(Instance==this)Instance=null;
    }
    void Fail(Exception e){failed=true;StopDesign();StopScenes();Restore();Logger.LogError("Sakiko disabled, native renderer restored. "+e);}
    public bool Restore(){
        if(panel){StopCue();canSample=false;}
        StopRecord();showingRecord=false;
        ForgetAttention();
        if(flight!=null)flight.Return();away=false;
        hoop.Clear();if(layer)layer.enabled=false;
        if(heldPlayer!=null&&heldPlayer.owned)heldPlayer.Hide();
        if(shown&&hidden)hidden.forceRenderingOff=previous;
        hidden=null;shown=false;revision=-1;
        if(actor!=null)actor.Reset();
        return false;
    }
    void Attach(tk2dSprite s){
        if(layer&&layer.transform.parent==s.transform)return;
        Restore();
        if(layer)Destroy(layer.gameObject);
        if(!mesh){mesh=new Mesh();mesh.name="Sakiko real-time mesh";mesh.MarkDynamic();mesh.hideFlags=HideFlags.HideAndDontSave;}
        var obj=new GameObject("Sakiko | White rapier");
        obj.hideFlags=HideFlags.HideAndDontSave;obj.transform.SetParent(s.transform,false);obj.layer=s.gameObject.layer;
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        layer=obj.AddComponent<MeshRenderer>();layer.enabled=false;
        layer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;layer.receiveShadows=false;
        revision=-1;
    }
    static bool Same(Color32 u,Color32 v){return u.r==v.r&&u.g==v.g&&u.b==v.b&&u.a==v.a;}
    bool Present(tk2dSprite s,MeshRenderer target,InputSample u){
        if(heldPlayer!=null&&heldPlayer.owned)Restore();
        var mat=target.sharedMaterial;
        if(!mat||!mat.HasProperty(main)||(!shown&&target.forceRenderingOff))return Restore();
        if(shown&&hidden!=target)Restore();
        if(!shown&&target.forceRenderingOff)return false;
        Attach(s);
        hoop.Track(s,ref u);
        if(s==source&&hero&&hero.cState!=null){
            ReadScore(ref u);
            u.downKick=hero.cState.downSpikeBouncing||hero.cState.downSpikeBouncingShort;
            // An enemy or a wall can push a stationary attacker backwards.
            // A recoil velocity on its own must not start a new stride.
            u.hitPush=hero.cState.recoilingLeft||hero.cState.recoilingRight||hero.cState.recoilFrozen;
            if(actor.WatchingStab||Motion.RunningStroke(u.clip))u.dashKick=StabBounce();
        }
        actor.Charging=s==source&&hero&&hero.cState!=null&&hero.cState.nailCharging;
        u.canIdle=u.clip.kind==Act.Rest&&s==source&&hero&&hero.cState!=null&&
            !hero.controlReqlinquished&&!hero.cState.isCaptured&&!hero.cState.dead&&
            !hero.cState.hazardDeath&&!hero.cState.hazardRespawning&&!actor.Charging;
        if(s==source&&hero&&hero.cState!=null){
            ReadAttention(ref u);
            ReadSurroundings(ref u);
        }
        InputSample display=u;
        if(panel&&s==source&&target==native&&hero&&hero.cState!=null)SamplePanel(ref display);
        if(!actor.Step(display))return Restore();
        bool contact=hoop.CanSplit(actor,u);
        var sc=s.scale;var color=s.VertexColor;
        bool outNow=false;
        if(u.clip.kind==Act.Collapse||u.clip.kind==Act.Revive){
            if(flight!=null)flight.Return();
        }else if(!flightFailed){
            try{outNow=flight.Update(s.transform,u.clip,mat,sheet);}
            catch(Exception ex){
                flight.Return();flightFailed=true;
                Logger.LogWarning("Needle returned to the game renderer. "+ex);
            }
        }
        bool previewRecord=false;
        if(rehearsal!=null&&(s!=source||target!=native||contact||outNow))StopCue();
        bool preview=rehearsal!=null&&PaintRehearsal(sc,color,out previewRecord);
        bool listen=!preview&&record!=null&&actor.RecordTime>=0&&s==source&&target==native&&!contact&&!outNow;
        if(listen){
            try{stage.Listen(record,actor,mesh,sc,color);}
            catch(Exception ex){
                Logger.LogWarning("Gramophone mesh unavailable. "+ex.Message);
                Destroy(record.sheet);record=null;listen=false;revision=-1;
            }
        }
        if(!preview&&(listen||showingRecord||actor.revision!=revision||scale!=sc||!Same(color,tint)||away!=outNow||contact!=hoop.split)){
            if(!listen)stage.Stream(actor,mesh,sc,color,outNow,contact?Stage.Pass.OverRing:Stage.Pass.Whole);
            away=outNow;
            revision=actor.revision;scale=sc;tint=color;
        }
        layer.gameObject.layer=target.gameObject.layer;
        layer.sortingLayerID=target.sortingLayerID;layer.sortingOrder=target.sortingOrder;
        if(layer.sharedMaterial!=mat)layer.sharedMaterial=mat;
        showingRecord=listen;
        if(listen)RecordSound(actor.RecordTime);else StopRecord();
        target.GetPropertyBlock(block);block.SetTexture(main,(listen||previewRecord)?record.sheet:sheet);layer.SetPropertyBlock(block);
        hoop.Paint(contact,stage,actor,layer,sc,color,block);
        if(!shown){hidden=target;previous=target.forceRenderingOff;}
        shown=true;layer.enabled=true;
        target.forceRenderingOff=true;
        if(u.clip.route!=0&&lastCrest!=u.clip.crest){
            lastCrest=u.clip.crest;
            Logger.LogInfo(lastCrest+" active / "+u.clip.name);
        }
        return true;
    }
    public bool Draw(tk2dSprite s,MeshRenderer target,tk2dSpriteAnimationClip clip,int i,float t,bool air,
        HeroController.ConfigGroup group,Vector2 velocity,float face,float dt){
        if(!Ready||!s||!target||!target.enabled||!target.gameObject.activeInHierarchy||
            clip==null||clip.name==null||clip.frames==null||i<0||i>=clip.frames.Length||!(t>=0&&t<=1))return Restore();
        var f=clip.frames[i];var def=s.CurrentSprite;
        if(f==null||def==null||s.spriteId!=f.spriteId||s.Collection!=f.spriteCollection)return Restore();
        Clip track=null;
        bool fury=hero&&s==source&&group!=null&&group.ActiveRoot&&
            group.ActiveRoot.name=="Warrior"&&hero.WarriorState.IsInRageMode;
        bool weapon=strikes.Select(group,bank,clip.name,i,clip.frames.Length,def.name,s,fury,out track);
        if(!weapon&&!BodyTrack(clip.name,i,clip.frames.Length,def.name,out track,
                                s.Collection?s.Collection.spriteCollectionName:null))return Restore();
        if(track.captures!=null){
            try{return ShowHeld(s,target,track,i,t,face,dt);}
            catch(Exception e){
                if(heldPlayer!=null)heldPlayer.Hide();
                SceneWarning(e);return Restore();
            }
        }
        Reach gear=track.route!=0?strikes.Read(track,i+t,hero&&s==source):new Reach();
        // ClipTimeSeconds can be one tick ahead of CurrentFrame at a
        // hold or a loop. Never select the next painted wrist prematurely.
        float frame=track.art!=null&&t>=1?i+.9999f:i+t;
        if(s==source){
            // Binding and VFX clocks always refer to the original bank clip.
            float trail=strikes.OnTrail(track,frame);
            if(!track.Paired)frame=trail;
            else gear.Stamp(trail);
        }
        bool fromBack=false;
        float tooth=s==source?ReadCirclet(track,i+t,face,out fromBack):0;
        return Present(s,target,new InputSample{clip=track,frame=frame,dt=dt,vx=velocity.x,vy=velocity.y,
            circlet=tooth,ringFromBack=fromBack,
            face=face,air=air,gear=gear,equipped=strikes.Equipped});
    }
    static int ClockIndex(tk2dSpriteAnimationClip c,int k){
        int n=c.frames.Length;
        if(c.wrapMode==tk2dSpriteAnimationClip.WrapMode.Loop)return k%n;
        if(c.wrapMode==tk2dSpriteAnimationClip.WrapMode.LoopSection&&k>=n&&c.loopStart>=0&&c.loopStart<n)
            return c.loopStart+(k-c.loopStart)%(n-c.loopStart);
        return k;
    }
    public bool Follow(tk2dSprite s,MeshRenderer target,tk2dSpriteAnimator a,bool air,HeroController.ConfigGroup group,Vector2 v,float face,float dt){
        if(!a||a.CurrentClip==null)return Restore();
        var c=a.CurrentClip;
        if(c.frames==null||c.frames.Length==0)return Restore();
        int i=a.CurrentFrame;
        float fps=a.ClipFps>0?a.ClipFps:c.fps,raw=a.ClipTimeSeconds*fps;
        if(!(raw>=0f)||float.IsInfinity(raw))return Restore();
        if(i==c.frames.Length&&c.wrapMode==tk2dSpriteAnimationClip.WrapMode.Once)
            return Draw(s,target,c,i-1,1,air,group,v,face,dt);
        int tick=(int)raw;float t=raw-tick;
        if(ClockIndex(c,tick)!=i)t=t>.5f?0:1;
        return Draw(s,target,c,i,t,air,group,v,face,dt);
    }
    void StopDesign(){
        StopVoices();
        StopMutsumi();
        StopOvertureArts();StopDuel();StopSilk();StopStrokes();RestoreFeathers();StopTones();DropTitle();DropHud();StopNocturne();
    }
    void LateUpdate(){
        ReadViewKey();
        try{ReadPanel();}catch(Exception ex){HidePanel();Logger.LogWarning("Action panel unavailable. "+ex.Message);}
        if(nativeView){if(voiceNext!=null)TickVoices();return;}
        UpdatePlayer();
        TickVoices();
        if(Ready){
            UpdateMutsumi();
            UpdateScenes();
            UpdateFeathers();UpdateTones();UpdateStrokes();AcceptScore();UpdateSilk();UpdateDuel();UpdateOvertureArts();UpdateTitle();UpdateHud();UpdateNocturne();
        }
    }
    void UpdatePlayer(){
        if(!Ready)return;
        try{
            var h=HeroController.UnsafeInstance;
            if(!h||h.cState==null){
                ReleaseBody();
                if(shown)Restore();return;
            }
            if(hero!=h||!source||!native){
                ReleaseBody();
                Restore();hero=h;source=h.GetComponent<tk2dSprite>();native=h.GetComponent<MeshRenderer>();
                body=h.GetComponent<Rigidbody2D>();strikes.Reset();
            }
            var state=h.cState;
            bool visible=source&&native&&native.enabled&&source.gameObject.activeInHierarchy;
            if((state.dead||state.hazardDeath||state.hazardRespawning||watching)&&!visible){
                // The pooled clip may finish a frame after the state changes.
                // Contain a missing or recycled prefab to this event only.
                try{
                    if(!PooledFrame(h,state.dead,Time.deltaTime)&&shown)Restore();
                }catch(Exception ex){
                    Restore();
                    if(!reportedBodyError){
                        Logger.LogWarning("Restored native hazard body. "+ex.Message);
                        reportedBodyError=true;
                    }
                }
                return;
            }
            if(watching)ReleaseBody();
            if(!visible){if(shown)Restore();return;}
            bool air=!state.swimming&&!state.onGround&&!state.wallSliding&&!state.wallClinging&&!state.wallScrambling;
            float face=source.transform.localToWorldMatrix.m00*source.scale.x>0?-1f:1f;
            var ctrl=h.AnimCtrl;Vector2 v=body?body.linearVelocity:Vector2.zero;
            bool ok=Follow(source,native,ctrl?ctrl.animator:null,air,h.CurrentConfigGroup,v,face,Time.deltaTime);
            if(ok&&!noted){noted=true;Logger.LogInfo("Live player bound / "+source.CurrentSprite.name);}
        }catch(Exception ex){Fail(ex);}
    }
}
