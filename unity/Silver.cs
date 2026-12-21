using System;
using System.Collections.Generic;
using UnityEngine;
using Sakiko.Live;

// Keep tk2d's own draw, sprite, UVs, sorting, opacity and exact combat clock.
// The colour stream is private to the renderer, never the shared asset.
public sealed partial class SakikoMotion {
    sealed class Tone {
        public tk2dSprite sprite;
        public MeshRenderer renderer;
        public MeshFilter filter;
        public int palette;
        Mesh colors;
        public void Clear(){
            if(colors&&renderer&&renderer.additionalVertexStreams==colors)renderer.additionalVertexStreams=null;
        }
        public void End(){Clear();if(colors)Destroy(colors);}
        public void Apply(List<Vector3> vertices,List<Color32> rgba){
            if(!sprite||!renderer||!filter||!renderer.enabled||!renderer.gameObject.activeInHierarchy||
               renderer.forceRenderingOff||!filter.sharedMesh||!filter.sharedMesh.isReadable){Clear();return;}
            if(renderer.additionalVertexStreams&&renderer.additionalVertexStreams!=colors)return;
            Mesh original=filter.sharedMesh;
            int count=original.vertexCount;
            if(count<3||count>512){Clear();return;}
            var def=sprite.CurrentSprite;
            if(def==null||string.IsNullOrEmpty(def.name)){Clear();return;}
            int mode=palette;
            string n=def.name;
            if(mode==0){
                if(n.StartsWith("hornet_dagger_charge_slash_effect",StringComparison.Ordinal))mode=2;
                else if(n.StartsWith("hornet_dagger_slash_effect",StringComparison.Ordinal)||
                        n.StartsWith("hornet_dagger_down_thrust_effect",StringComparison.Ordinal)||
                        n.StartsWith("Hornet_slash_up_effect",StringComparison.Ordinal)||
                        n.StartsWith("Hornet_wall_slash_effect",StringComparison.Ordinal))mode=1;
                else {Clear();return;}
            }
            original.GetVertices(vertices);original.GetColors(rgba);
            if(vertices.Count!=count){Clear();return;}
            if(rgba.Count!=count){
                rgba.Clear();Color32 tint=sprite.VertexColor;
                for(int i=0;i<count;i++)rgba.Add(tint);
            }
            var bounds=original.bounds;var size=bounds.size;
            bool narrow=size.x<size.y;
            float length=narrow?size.y:size.x;
            if(length<.04f){Clear();return;}
            var lo=bounds.min;
            Color32 ice=new Color32(233,248,255,255);
            Color32 violet=new Color32(152,158,242,255);
            Color32 amber=new Color32(255,211,131,255);
            for(int i=0;i<count;i++){
                var v=vertices[i];
                float t=Mathf.Clamp01((narrow?v.y-lo.y:v.x-lo.x)/length);
                Color32 tone=mode==1?Color32.Lerp(violet,ice,t):
                    mode==2?Color32.Lerp(amber,ice,t):Color32.Lerp(ice,amber,t);
                Color32 c=rgba[i];
                rgba[i]=new Color32((byte)((c.r*tone.r+127)/255),(byte)((c.g*tone.g+127)/255),
                    (byte)((c.b*tone.b+127)/255),c.a);
            }
            if(!colors){
                colors=new Mesh();colors.name="Sakiko | Silver and amber";
                colors.hideFlags=HideFlags.HideAndDontSave;colors.MarkDynamic();
            }
            if(colors.vertexCount!=count){Clear();colors.Clear();}
            colors.SetVertices(vertices);colors.SetColors(rgba);
            if(renderer.additionalVertexStreams!=colors)renderer.additionalVertexStreams=colors;
        }
    }
    readonly List<Tone> tones=new List<Tone>();
    readonly List<tk2dSprite> blades=new List<tk2dSprite>(32);
    readonly List<Vector3> effectVertices=new List<Vector3>(48);
    readonly List<Color32> effectColors=new List<Color32>(48);
    Transform effectHero;
    GameObject weaponRoot;
    bool effectFault;
    void AddTone(tk2dSprite s,int palette){
        if(!s||s==source)return;
        for(int i=0;i<tones.Count;i++)if(tones[i].sprite==s)return;
        var mr=s.GetComponent<MeshRenderer>();var mf=s.GetComponent<MeshFilter>();
        if(mr&&mf)tones.Add(new Tone{sprite=s,renderer=mr,filter=mf,palette=palette});
    }
    void AddTone(string path,int palette){
        var node=effectHero.Find(path);
        if(node)AddTone(node.GetComponent<tk2dSprite>(),palette);
    }
    void BindBlades(GameObject origin,int palette){
        if(!origin)return;
        blades.Clear();origin.GetComponentsInChildren<tk2dSprite>(true,blades);
        for(int j=0;j<blades.Count;j++)AddTone(blades[j],palette);
        blades.Clear();
    }
    void StopTones(){
        for(int i=0;i<tones.Count;i++)tones[i].End();
        tones.Clear();effectHero=null;weaponRoot=null;
    }
    void UpdateTones(){
        if(effectFault)return;
        try{
            if(!shown||hidden!=native||!hero||!source){
                if(tones.Count>0)for(int i=0;i<tones.Count;i++)tones[i].Clear();
                if(!hero||!source)StopTones();
                return;
            }
            var group=hero.CurrentConfigGroup;
            GameObject root=group!=null?group.ActiveRoot:null;
            if(effectHero!=source.transform||weaponRoot!=root){
                StopTones();effectHero=source.transform;weaponRoot=root;
                AddTone("Effects/NA Charge",2);AddTone("Effects/NA Charged",2);
                AddTone("Special Attacks/Parry Stance Flash",1);
                AddTone("Special Attacks/Parry Thread",1);
                AddTone("Special Attacks/Parry DashBurst",1);
                AddTone("Special Attacks/Parry Clash Effect",3);
                AddTone("Bind Effects/Bind Silk",3);
                if(root&&root.name=="Wanderer"){
                    BindBlades(group.NormalSlashObject,1);BindBlades(group.AlternateSlashObject,1);
                    BindBlades(group.UpSlashObject,1);BindBlades(group.DownSlashObject,1);
                    BindBlades(group.AltDownSlashObject,1);BindBlades(group.WallSlashObject,1);
                    BindBlades(group.DashStab,1);BindBlades(group.DashStabAlt,1);
                    BindBlades(group.ChargeSlash,2);BindBlades(root,0);
                    AddTone("Effects/Wanderer DashCombo Burst",1);
                }
            }
            for(int i=0;i<tones.Count;i++)tones[i].Apply(effectVertices,effectColors);
        }catch(Exception ex){
            effectFault=true;StopTones();Logger.LogWarning("Native slash colours restored. "+ex.Message);
        }
    }

    // Spawned by DoDoubleJump. The separate BrollySpikeObject_dj carries
    // damage and is never muted, re-parented or otherwise modified here.
    struct Flake {
        public Renderer draw;
        public GameObject owner;
    }
    readonly List<Flake> flakes=new List<Flake>(6);
    readonly List<GameObject> leaps=new List<GameObject>(3);
    bool featherFault;
    void Unmute(int i){
        var r=flakes[i].draw;if(r)r.forceRenderingOff=false;
        flakes.RemoveAt(i);
    }
    void RestoreFeathers(){
        for(int i=flakes.Count-1;i>=0;i--)Unmute(i);
        leaps.Clear();
    }
    void Mute(GameObject go,string part){
        var child=go.transform.Find(part);
        if(!child)return;
        var r=child.GetComponent<Renderer>();
        if(!r||r.forceRenderingOff)return;
        for(int i=0;i<flakes.Count;i++)if(flakes[i].draw==r)return;
        flakes.Add(new Flake{owner=go,draw=r});r.forceRenderingOff=true;
    }
    void MuteJump(GameObject go){
        if(!go||!go.activeInHierarchy||!go.transform.IsChildOf(hero.transform))return;
        Mute(go,"debris_particle_fling");
        Mute(go,"jump_double_glow");
        Mute(go,"haze flash");
    }
    void UpdateFeathers(){
        if(featherFault)return;
        try{
            if(!hero||!shown||hidden!=native||!hero.doubleJumpEffectPrefab){
                if(flakes.Count>0)RestoreFeathers();return;
            }
            for(int i=flakes.Count-1;i>=0;i--){
                Flake f=flakes[i];
                if(!f.draw||!f.owner||!f.owner.activeInHierarchy||!f.owner.transform.IsChildOf(hero.transform))Unmute(i);
            }
            if(!actor.wings.jump&&!hero.cState.doubleJumping)return;
            leaps.Clear();ObjectPool.GetSpawned(hero.doubleJumpEffectPrefab,leaps,false);
            for(int i=0;i<leaps.Count;i++)MuteJump(leaps[i]);
            if(flakes.Count==0){
                var t=hero.transform;
                for(int i=t.childCount-1;i>=0;i--){
                    var node=t.GetChild(i);
                    if(node.childCount>=3&&node.gameObject.activeInHierarchy&&
                        node.name.StartsWith("hornet d jump effect",StringComparison.Ordinal))MuteJump(node.gameObject);
                }
            }
        }catch(Exception ex){
            featherFault=true;RestoreFeathers();Logger.LogWarning("Native jump effects restored. "+ex.Message);
        }
    }
}
