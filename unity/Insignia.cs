using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Bind the artwork to the game's actual sprite identities. Never replace the tool list,
// the crest definitions or the objects that own unlock, equip or silk-cost decisions.
public sealed partial class SakikoMotion {
    sealed class Insignia {
        public readonly Camera Camera;
        readonly InterfaceArt art;
        readonly Dictionary<Sprite,Motif> designs=new Dictionary<Sprite,Motif>();
        readonly Dictionary<Sprite,Sprite> originals=new Dictionary<Sprite,Sprite>();
        sealed class Motif {
            public string name;
            public float size;
            public Sprite regular,insert;
            public bool skill;
        }
        readonly List<SpriteRenderer> renderers=new List<SpriteRenderer>(180);
        readonly List<SpriteMask> masks=new List<SpriteMask>(32);
        readonly List<SpriteRenderer> found=new List<SpriteRenderer>(512);
        readonly List<SpriteMask> foundMasks=new List<SpriteMask>(64);
        readonly List<ToolHudIcon> buttons=new List<ToolHudIcon>(4);
        readonly List<BadgeSlot> hud=new List<BadgeSlot>(4);
        readonly List<ToolCrestUIMsg> popups=new List<ToolCrestUIMsg>();
        Transform tools;
        ToolItemSkill sentinel;
        ToolItem flier;
        Texture2D flierIcon;
        const string FlierKey="mutsumi-flier";
        float nextFind,nextScan;
        int scene=-1;
        bool wasTools;
        public Insignia(Camera c,InterfaceArt a){Camera=c;art=a;}
        sealed class BadgeSlot {
            public ToolHudIcon host;
            public SpriteRenderer icon;
            public Image[] rings;
            public bool[] previous;
            bool changed;
            public void Ring(bool mute){
                if(changed==mute)return;
                for(int i=0;i<rings.Length;i++)if(rings[i]){
                    if(mute)previous[i]=rings[i].enabled;
                    if(mute||!rings[i].enabled)rings[i].enabled=mute?false:previous[i];
                }
                changed=mute;
            }
        }
        void Add(Sprite s,string key,float size,bool skill){
            if(!s||string.IsNullOrEmpty(key)||designs.ContainsKey(s))return;
            designs.Add(s,new Motif{name=key,size=size,skill=skill});
        }
        static float Span(Sprite s,float ratio){
            if(!s)return 1;
            var r=s.rect;
            return Mathf.Sqrt(r.width*r.height)*ratio/Mathf.Max(1,s.pixelsPerUnit);
        }
        void CatalogFlier(){
            var t=ToolItemManager.GetToolByName("Cogwork Flier");
            if(!t)return;
            flier=t;
            // Preserve the native widths (64/100 on the HUD and 157/100 in
            // inventory), including the small transparent border on this sheet.
            AddFlierSprite(t.HudSpriteBase);
            AddFlierSprite(t.HudSpriteModified);
            AddFlierSprite(t.InventorySpriteBase);
            AddFlierSprite(t.InventorySpriteModified);
        }
        void AddFlierSprite(Sprite s){
            if(s)Add(s,FlierKey,s.rect.width/(.91f*Mathf.Max(1,s.pixelsPerUnit)),false);
        }
        Texture2D FlierPortrait(){
            if(flierIcon)return flierIcon;
            using(var stream=typeof(SakikoMotion).Assembly.GetManifestResourceStream("Sakiko.MutsumiEmblem")){
                if(stream==null||stream.Length>524288)throw new InvalidOperationException("Missing flier emblem");
                var t=new Texture2D(2,2,TextureFormat.RGBA32,true);
                try{
                    t.hideFlags=HideFlags.HideAndDontSave;t.name="Sakiko | Mutsumi emblem";
                    using(var r=new System.IO.BinaryReader(stream)){
                        if(!ImageConversion.LoadImage(t,r.ReadBytes((int)stream.Length),true)||t.width!=256||t.height!=256)
                            throw new InvalidOperationException("Invalid flier emblem");
                    }
                    t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Trilinear;t.mipMapBias=-.35f;
                    return flierIcon=t;
                }catch{Destroy(t);throw;}
            }
        }
        void Catalog(){
            // Every upgrade keeps the same emblem, but not the same slot layout.
            foreach(var id in InterfaceArt.CrestIds){
                var c=ToolItemManager.GetCrestByName(id);
                if(!c)continue;
                string k=InterfaceArt.CrestKey(id);
                float size=Span(c.CrestSprite,.98f);
                Add(c.CrestSprite,k,size,false);
                Add(c.CrestSilhouette,k+"-ink",size*.5f,false);
                Add(c.CrestGlow,k+"-ink",size*.39f,false);
            }
            foreach(var id in InterfaceArt.SkillIds){
                var t=ToolItemManager.GetToolByName(id) as ToolItemSkill;
                if(!t)continue;
                var k=InterfaceArt.SkillKey(id);
                Add(t.InventorySpriteBase,k,1.28f,true);
                Add(t.InvGlowSprite,k,1.28f,true);
                // The HUD sets a scale of 1.4 for both ready and empty icons. Give
                // both sprites the same physical extent so a refill cannot cause a jump.
                Add(t.HudSpriteBase,k,.86f,true);
                Add(t.HudGlowSprite,k,.86f,true);
                sentinel=t;
            }
        }
        Sprite Draw(Sprite source,bool inset){
            if(!source)return source;
            Sprite raw;
            if(originals.TryGetValue(source,out raw))source=raw;
            Motif motif;
            if(!source||!designs.TryGetValue(source,out motif))return source;
            inset=inset&&motif.skill;
            var s=inset?motif.insert:motif.regular;
            if(s)return s;
            Texture2D tex=motif.name==FlierKey?FlierPortrait():art.Image(motif.name+(inset?"-mark":""));
            float width=inset?1.36f:motif.size;
            s=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),
                tex.width/Mathf.Max(.01f,width),0,SpriteMeshType.FullRect);
            if(!s)throw new InvalidOperationException("Cannot create "+motif.name);
            s.name="Sakiko | "+motif.name+(inset?" / socket":"");
            s.hideFlags=HideFlags.HideAndDontSave;
            if(inset)motif.insert=s;else motif.regular=s;
            originals.Add(s,source);
            return s;
        }
        void RestoreSprite(SpriteRenderer sr){
            if(!sr)return;var sprite=sr.sprite;Sprite raw;
            if(sprite&&originals.TryGetValue(sprite,out raw))sr.sprite=raw;
        }
        void RestoreMask(SpriteMask mask){
            if(!mask)return;var sprite=mask.sprite;Sprite raw;
            if(sprite&&originals.TryGetValue(sprite,out raw))mask.sprite=raw;
        }
        void Paint(SpriteRenderer sr,bool inset){
            if(!sr)return;var src=sr.sprite;if(!src)return;
            var dst=Draw(src,inset);if(src!=dst)sr.sprite=dst;
        }
        void PaintHud(){
            for(int i=0;i<hud.Count;i++){
                var b=hud[i];
                var item=b.host?b.host.CurrentTool:null;
                // Unlike the self-framed silk skills, the Cogfly keeps both
                // radial images, its native colour, counters and cooldowns.
                if(b.icon&&flier&&item==flier){
                    b.Ring(false);Paint(b.icon,false);continue;
                }
                var t=item as ToolItemSkill;
                if(!b.icon||!t||InterfaceArt.SkillKey(t.name)==null){
                    b.Ring(false);RestoreSprite(b.icon);continue;
                }
                Paint(b.icon,false);
                // Only replace the plain circular border of a known skill. The
                // two ammo meters, native zap overlay, failed flash and tint stay live.
                var image=b.icon.sprite;
                b.Ring(image&&originals.ContainsKey(image));
            }
        }
        void FindRoots(){
            var view=Camera.transform;
            if(!tools)tools=view.Find("In-game/Inventory/Tools");
            if(!tools){
                var manager=view.GetComponentInChildren<InventoryItemToolManager>(true);
                if(manager)tools=manager.transform;
            }
            view.GetComponentsInChildren<ToolHudIcon>(true,buttons);
            foreach(var h in buttons){
                if(!h)continue;
                bool exists=false;
                for(int i=0;i<hud.Count;i++)if(hud[i].host==h){exists=true;break;}
                if(exists)continue;
                var socket=h.transform.Find("Parent/Tool Icon");
                var sr=socket?socket.GetComponent<SpriteRenderer>():null;
                if(!sr)continue;
                var ring=h.transform.Find("Parent/Canvas/Background Image");
                var imgs=ring?ring.GetComponentsInChildren<Image>(true):new Image[0];
                hud.Add(new BadgeSlot{host=h,icon=sr,rings=imgs,previous=new bool[imgs.Length]});
            }
            for(int i=hud.Count-1;i>=0;i--){
                if(hud[i].host&&hud[i].icon)continue;
                hud[i].Ring(false);RestoreSprite(hud[i].icon);hud.RemoveAt(i);
            }
        }
        readonly HashSet<SpriteRenderer> socketIcons=new HashSet<SpriteRenderer>();
        void ScanPanel(){
            renderers.Clear();masks.Clear();socketIcons.Clear();
            if(!tools)return;
            tools.GetComponentsInChildren<SpriteRenderer>(true,found);
            foreach(var r in found){
                if(!r)continue;
                var s=r.sprite;
                bool known=s&&(designs.ContainsKey(s)||originals.ContainsKey(s));
                string n=r.name;
                if(!known&&n!="Tool Icon"&&n!="Item Icon"&&n!="Crest Sprite"&&n!="Crest Silhouette"&&n!="Crest Glow"&&n!="Icon")continue;
                renderers.Add(r);
                if(n=="Item Icon"&&r.GetComponentInParent<InventoryToolCrestSlot>(true))socketIcons.Add(r);
            }
            tools.GetComponentsInChildren<SpriteMask>(true,foundMasks);
            foreach(var m in foundMasks)if(m&&m.GetComponentInParent<InventoryToolCrestSlot>(true))masks.Add(m);
        }
        void PaintTools(){
            for(int i=0;i<renderers.Count;i++){
                var sr=renderers[i];
                if(sr&&sr.gameObject.activeInHierarchy)Paint(sr,socketIcons.Contains(sr));
            }
            for(int i=0;i<masks.Count;i++){
                var m=masks[i];if(!m||!m.gameObject.activeInHierarchy)continue;
                var s=m.sprite;if(!s)continue;
                var dst=Draw(s,true);if(dst!=s)m.sprite=dst;
            }
        }
        readonly List<SpriteRenderer> acquired=new List<SpriteRenderer>();
        void FindPopups(){
            Camera.GetComponentsInChildren<ToolCrestUIMsg>(true,popups);
            for(int i=acquired.Count-1;i>=0;i--)if(!acquired[i])acquired.RemoveAt(i);
            foreach(var popup in popups){
                if(!popup)continue;
                popup.GetComponentsInChildren<SpriteRenderer>(true,found);
                foreach(var r in found){
                    if(!r||!r.sprite||!designs.ContainsKey(r.sprite))continue;
                    if(!acquired.Contains(r))acquired.Add(r);
                    Paint(r,false);
                }
            }
        }
        public void Sync(){
            float now=Time.unscaledTime;
            int current=UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
            if(now>=nextFind||scene!=current){
                scene=current;
                if(!sentinel)Catalog();
                if(!flier)CatalogFlier();
                if(!sentinel){nextFind=now+.5f;return;}
                if(!tools||hud.Count==0||!hud[0].host)FindRoots();
                nextFind=now+(tools&&hud.Count>0?1f:.5f);
                FindPopups();
            }
            if(!sentinel)return;
            PaintHud();
            bool visible=tools&&tools.gameObject.activeInHierarchy;
            if(visible){
                if(!wasTools||now>=nextScan){ScanPanel();nextScan=now+.20f;}
                PaintTools();
            }
            wasTools=visible;
        }
        public void Close(){
            foreach(var b in hud){b.Ring(false);RestoreSprite(b.icon);}
            foreach(var r in acquired)RestoreSprite(r);
            foreach(var r in renderers)RestoreSprite(r);
            foreach(var m in masks)RestoreMask(m);
            // Include pooled and newly cloned slots, even if F8 was pressed before
            // the next inventory refresh. Leave icons already changed by the game alone.
            if(tools){
                tools.GetComponentsInChildren<SpriteRenderer>(true,found);
                foreach(var r in found)RestoreSprite(r);
                tools.GetComponentsInChildren<SpriteMask>(true,foundMasks);
                foreach(var m in foundMasks)RestoreMask(m);
            }
            foreach(var s in originals.Keys)if(s)Destroy(s);
            if(flierIcon)Destroy(flierIcon);
            flierIcon=null;flier=null;
            originals.Clear();designs.Clear();hud.Clear();
        }
    }
}
