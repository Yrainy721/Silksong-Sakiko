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
                        n.StartsWith("Hornet_wall_slash_effect",StringComparison.Ordinal))mode=9;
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
            // Keep the original silhouette, fade and damage clock. A single
            // cool edge ties the crest palettes to the white rapier.
            // Leave enough white in the native silhouette to separate
            // a warm cutting edge from the translucent coloured wake.
            if(mode==4){violet=new Color32(165,212,250,255);ice=new Color32(253,254,255,255);}
            if(mode==5){violet=new Color32(215,200,249,255);ice=new Color32(255,250,239,255);}
            // Normal Beast keeps its cool native wash behind the red seam.
            // Only dedicated frenzy sprites take the deeper crimson tint.
            if(mode==6){violet=new Color32(186,16,40,255);ice=new Color32(255,235,193,255);}
            if(mode==7){violet=new Color32(189,186,245,255);ice=new Color32(252,249,255,255);}
            if(mode==8){violet=new Color32(255,220,155,255);ice=new Color32(255,255,249,255);}
            if(mode==9){violet=new Color32(202,210,251,255);ice=new Color32(245,253,255,255);}
            if(mode==10){violet=new Color32(126,139,236,255);ice=new Color32(226,253,255,255);}
            if(mode==12){violet=new Color32(222,166,95,255);ice=new Color32(255,252,231,255);}
            if(mode==13){violet=new Color32(62,133,204,255);ice=new Color32(183,255,247,255);}
            if(mode==11){violet=new Color32(140,54,116,255);ice=new Color32(255,213,202,255);}
            for(int i=0;i<count;i++){
                var v=vertices[i];
                float t=Mathf.Clamp01((narrow?v.y-lo.y:v.x-lo.x)/length);
                // Project onto local -X before the emitter rotates, including
                // down and reversed cuts. A mirrored hero keeps the lit rim.
                if(mode>=10&&size.x>.001f)t=Mathf.Clamp01((bounds.max.x-v.x)/size.x);
                Color32 tone=mode==1||mode>=4?Color32.Lerp(violet,ice,t):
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
    // Scythe charge. The spellblade renderers are bound with their emitters.
    // Preserve opacity, including changes made by the native Animator.
    SpriteRenderer chargeTrail;
    Color trailNative,trailApplied;
    bool trailTinted;
    void ChargeTone(bool live){
        var r=chargeTrail;
        if(!r){trailTinted=false;return;}
        Color c=r.color;
        bool same=trailTinted&&c.r==trailApplied.r&&c.g==trailApplied.g&&c.b==trailApplied.b;
        if(same){c.r=trailNative.r;c.g=trailNative.g;c.b=trailNative.b;}
        if(!live||!r.enabled||r.forceRenderingOff||!r.gameObject.activeInHierarchy||!r.sprite){
            if(same)r.color=c;
            trailTinted=false;return;
        }
        trailNative=c;
        if(!artFault&&actor!=null&&actor.VisualInput.score.live&&actor.VisualInput.score.fx){
            // Preserve the Animator's opacity and sprite so ChargeTick can
            // still read its cell. Reuse the native slash as the dark base.
            c.r*=.69f;c.g*=.087f;c.b*=.21f;
        }else{c.g*=.94f;c.b*=.80f;}
        r.color=c;trailApplied=r.color;trailTinted=true;
    }
    void StopTones(){
        ChargeTone(false);chargeTrail=null;
        for(int i=0;i<tones.Count;i++)tones[i].End();
        tones.Clear();effectHero=null;weaponRoot=null;
    }
    void UpdateTones(){
        if(effectFault)return;
        try{
            if(!shown||hidden!=native||!hero||!source){
                ChargeTone(false);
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
                AddTone("Special Attacks/Sphere Flash",9);
                AddTone("Special Attacks/Sphere Ball/Ball",9);
                AddTone("Bind Effects/Bind Silk",3);
                var crest=CrestWeapons.Identify(root);
                if(crest!=Crest.None){
                    int tone=crest==Crest.Wanderer?9:crest==Crest.Hunter?4:crest==Crest.Beast?5:crest==Crest.Reaper?7:
                             crest==Crest.Shaman?10:crest==Crest.Witch?11:
                             crest==Crest.Architect?12:crest==Crest.Seafarer?13:1;
                    BindBlades(group.NormalSlashObject,tone);BindBlades(group.AlternateSlashObject,tone);
                    BindBlades(group.UpSlashObject,tone);BindBlades(group.DownSlashObject,tone);
                    if(tone!=1)BindBlades(group.AltUpSlashObject,tone);
                    BindBlades(group.AltDownSlashObject,tone);BindBlades(group.WallSlashObject,tone);
                    BindBlades(group.DashStab,tone);BindBlades(group.DashStabAlt,tone);
                    BindBlades(group.ChargeSlash,tone>=10?tone:tone==1?2:8);
                    if(crest==Crest.Reaper){
                        var upper=root.transform.Find("DashUpper Slash");
                        var down=root.transform.Find("DownSlash New");
                        if(upper)BindBlades(upper.gameObject,tone);
                        if(down)BindBlades(down.gameObject,tone);
                        if(group.ChargeSlash)chargeTrail=group.ChargeSlash.GetComponent<SpriteRenderer>();
                    }else if(crest==Crest.Beast||crest==Crest.Shaman){
                        foreach(string id in new[]{"DashSlash","SpinSlash","SpinSlashRage","Slash Rage",
                               "AltSlash Rage","UpSlash Rage","WallSlash Rage","DashSlash Rage"}){
                            var effect=root.transform.Find(id);
                            if(effect)BindBlades(effect.gameObject,
                                crest==Crest.Beast&&id.EndsWith("Rage",StringComparison.Ordinal)?6:tone);
                        }
                    }else if(crest==Crest.Architect||crest==Crest.Witch||crest==Crest.Seafarer){
                        string[] names=crest==Crest.Architect?
                            new[]{"DownSlash New","DownSlash New Charged","Dash Stab Charged"}:
                            crest==Crest.Witch?new[]{"DownSlash New","RevengeSlash","Dash Stab Parent"}:
                            new[]{"Downstab","Dash Stab","Slash Tear","AltSlash Tear","UpSlash Tear","Downstab Tear","Dash Attack Tear"};
                        foreach(string id in names){
                            var effect=root.transform.Find(id);
                            if(effect)BindBlades(effect.gameObject,tone);
                        }
                    }else if(crest==Crest.Wanderer){
                        BindBlades(root,0);
                        AddTone("Effects/Wanderer DashCombo Burst",9);
                    }
                }
            }
            ChargeTone(true);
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
