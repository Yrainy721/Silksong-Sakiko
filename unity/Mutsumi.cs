using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;
using FlightState=ClockworkHatchling.State;

// Visual adapter for the player's Cogflies. The two notifications only
// enqueue visuals, leaving the native FSM, sounds, particles and damage alone.
public sealed partial class SakikoMotion {
    Harmony mutsumiHooks;
    readonly List<MutsumiView> companions=new List<MutsumiView>(6);
    Texture2D mutsumiSheet;
    bool needCompanions=true,noCompanions,companionNotice;
    void StartMutsumi(){
        try{
            mutsumiHooks=new Harmony("local.sakiko.motion.mutsumi");
            var enabled=new HarmonyMethod(typeof(SakikoMotion),"MutsumiEnabled");
            mutsumiHooks.Patch(AccessTools.DeclaredMethod(typeof(ClockworkHatchling),"OnEnable"),postfix:enabled);
            mutsumiHooks.Patch(AccessTools.DeclaredMethod(typeof(ClockworkHatchlingDummy),"OnEnable"),postfix:enabled);
        }catch(Exception e){
            noCompanions=true;EndMutsumi();
            Logger.LogWarning("Cogfly adapter unavailable. "+e.Message);
        }
    }
    static void MutsumiEnabled(MonoBehaviour __instance){
        var mod=Instance;
        if(!mod||mod.noCompanions||!mod.Ready||!__instance)return;
        try{mod.AttachCompanion(__instance,true);}
        catch(Exception e){mod.MutsumiWarning(e);}
    }
    void MutsumiWarning(Exception e){
        if(companionNotice)return;
        companionNotice=true;
        Logger.LogWarning("Cogfly kept its original appearance. "+e.Message);
    }
    void AttachCompanion(MonoBehaviour owner,bool reset){
        if(!owner||!owner.isActiveAndEnabled)return;
        for(int i=0;i<companions.Count;i++){
            if(companions[i].owner!=owner)continue;
            if(reset)companions[i].Reset();
            return;
        }
        companions.Add(new MutsumiView(owner));
    }
    void StopMutsumi(){
        for(int i=0;i<companions.Count;i++)companions[i].Clear();
        companions.Clear();needCompanions=true;
    }
    void EndMutsumi(){
        StopMutsumi();
        if(mutsumiHooks!=null){
            try{mutsumiHooks.UnpatchSelf();}catch(Exception e){MutsumiWarning(e);}
            mutsumiHooks=null;
        }
        if(mutsumiSheet)Destroy(mutsumiSheet);
        mutsumiSheet=null;
    }
    static Texture2D ReadMutsumi(){
        byte[] bytes;
        using(var stream=typeof(SakikoMotion).Assembly.GetManifestResourceStream("Sakiko.Mutsumi")){
            if(stream==null||stream.Length>2097152)throw new InvalidDataException("Mutsumi sheet");
            using(var rd=new BinaryReader(stream))bytes=rd.ReadBytes((int)stream.Length);
        }
        var t=new Texture2D(2,2,TextureFormat.RGBA32,true);
        try{
            t.name="Sakiko | Mutsumi";t.hideFlags=HideFlags.HideAndDontSave;
            if(!ImageConversion.LoadImage(t,bytes,true)||t.width!=1024||t.height!=1024)
                throw new InvalidDataException(t.name);
            t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Trilinear;t.mipMapBias=-.5f;
            return t;
        }catch{Destroy(t);throw;}
    }
    void UpdateMutsumi(){
        if(noCompanions)return;
        try{
            // Once on entry or after F8. Pool reactivations enter via OnEnable.
            if(needCompanions&&hero){
                needCompanions=false;
                foreach(var bird in UnityEngine.Object.FindObjectsByType<ClockworkHatchling>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
                    AttachCompanion(bird,false);
                foreach(var echo in UnityEngine.Object.FindObjectsByType<ClockworkHatchlingDummy>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
                    AttachCompanion(echo,false);
            }
            if(companions.Count==0)return;
            if(!mutsumiSheet){
                mutsumiSheet=ReadMutsumi();
                Logger.LogInfo("Mutsumi / Cogfly active");
            }
            Transform listener=hero?hero.transform:null;
            for(int i=companions.Count-1;i>=0;i--){
                var view=companions[i];
                try{
                    if(view.owner&&view.owner.isActiveAndEnabled){
                        view.Draw(mutsumiSheet,main,listener,Time.deltaTime);continue;
                    }
                }catch(Exception e){MutsumiWarning(e);}
                view.Clear();companions.RemoveAt(i);
            }
        }catch(Exception e){
            noCompanions=true;StopMutsumi();MutsumiWarning(e);
        }
    }
    sealed class MutsumiView {
        public readonly MonoBehaviour owner;
        readonly ClockworkHatchling fly;
        MutsumiFlight motion;
        tk2dSprite sprite;
        tk2dSpriteAnimator animator;
        Rigidbody2D body;
        MeshRenderer source,copy;
        Mesh mesh;
        GameObject node;
        MaterialPropertyBlock props;
        Material basis,lit;
        Material CharacterMaterial(Material original){
            // The tool atlas is unlit. Use the ordinary character variant
            // on a private copy. The hero keyword would also apply hero-only
            // grading; the companion should sample its local ambient light.
            if(basis==original&&lit&&lit.shader==original.shader)return lit;
            if(lit)Destroy(lit);
            basis=original;lit=null;
            if(!original.HasProperty("_IsCharacter")||original.shader.name!="Sprites/Default-ColorFlash")
                return original;
            lit=new Material(original);
            lit.name="Sakiko | Mutsumi / ambient";
            lit.hideFlags=HideFlags.HideAndDontSave;
            lit.SetFloat("_IsCharacter",1f);lit.EnableKeyword("IS_CHARACTER");
            if(lit.HasProperty("_IsHero"))lit.SetFloat("_IsHero",0f);
            lit.DisableKeyword("IS_HERO");
            return lit;
        }
        static Color32 Porcelain(Color32 c){
            // Preserve alpha and the native SpriteFlash colour block. Reduce
            // the white level of the mint/ivory art, not the hit flashes.
            c.r=(byte)((c.r*240+127)/255);c.g=(byte)((c.g*240+127)/255);c.b=(byte)((c.b*240+127)/255);
            return c;
        }
        bool covered;
        internal bool IsDrawn {get{return covered&&copy&&copy.enabled;}}
        float look=-1;
        public MutsumiView(MonoBehaviour instance){
            owner=instance;fly=instance as ClockworkHatchling;
            Reset();
        }
        public void Reset(){
            Uncover();motion=null;look=-1;
        }
        void Uncover(){
            if(copy)copy.enabled=false;
            if(covered&&source)source.forceRenderingOff=false;
            covered=false;
        }
        public void Clear(){
            Uncover();
            if(lit)Destroy(lit);
            if(mesh)Destroy(mesh);
            if(node)Destroy(node);
        }
        void Bind(){
            var go=owner.gameObject;
            source=go.GetComponent<MeshRenderer>();sprite=go.GetComponent<tk2dSprite>();
            animator=go.GetComponent<tk2dSpriteAnimator>();body=go.GetComponent<Rigidbody2D>();
            if(!source||!sprite||!animator)return;
            if(!node){
                node=new GameObject("Sakiko | Mutsumi");
                node.hideFlags=HideFlags.HideAndDontSave;
                node.transform.SetParent(owner.transform,false);
                mesh=new Mesh();mesh.name="Mutsumi | Ear flight";mesh.hideFlags=HideFlags.HideAndDontSave;
                mesh.MarkDynamic();
                copy=node.AddComponent<MeshRenderer>();copy.enabled=false;
                node.AddComponent<MeshFilter>().sharedMesh=mesh;
                copy.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;copy.receiveShadows=false;
                props=new MaterialPropertyBlock();
            }
        }
        public void Draw(Texture2D sheet,int key,Transform listener,float dt){
            if(!source||!copy||!sprite||!animator){Uncover();Bind();}
            if(!source||!copy||!sprite||!animator||!source.enabled||(!covered&&source.forceRenderingOff)){
                Uncover();return;
            }
            var clip=animator.CurrentClip;
            string name=clip!=null?clip.name:null;
            var material=source.sharedMaterial;
            // Burst contains only the game's explosion, no creature frames.
            if(name=="Burst"||!material||!material.HasProperty(key)){
                Uncover();return;
            }
            if(motion==null)motion=new MutsumiFlight(owner.GetInstanceID());
            var state=fly?fly.CurrentState:FlightState.Follow;
            var sc=sprite.scale;
            if(state==FlightState.Sing&&listener){
                float dx=owner.transform.InverseTransformPoint(listener.position).x*sc.x;
                if(Mathf.Abs(dx)>.16f)look=dx>0?1:-1;
            }else look=-1;
            float floor=-.71f;
            if(fly&&fly.normalDetails.groundPoint)
                floor=owner.transform.InverseTransformPoint(fly.normalDetails.groundPoint.position).y;
            var velocity=body?body.linearVelocity:Vector2.zero;
            // The actor flips its transform, not sprite.scale. Read its sign
            // once for the turn accent, but never apply a second mirror to the art.
            float facing=Mathf.Sign(owner.transform.localToWorldMatrix.m00*sc.x*look);
            float nod=Instance?Instance.SpeakingAccent(fly):0;
            motion.Paint(mesh,state,name,velocity,sc,Porcelain(sprite.VertexColor),floor,look,facing,dt,nod);
            node.layer=source.gameObject.layer;
            copy.sortingLayerID=source.sortingLayerID;
            copy.sortingOrder=source.sortingOrder;
            material=CharacterMaterial(material);
            if(copy.sharedMaterial!=material)copy.sharedMaterial=material;
            source.GetPropertyBlock(props);props.SetTexture(key,sheet);copy.SetPropertyBlock(props);
            // Disable only the source draw, and only after we have a drawable
            // replacement. The controller still decides when to show or hide it.
            copy.enabled=true;
            covered=true;source.forceRenderingOff=true;
        }
    }
}
