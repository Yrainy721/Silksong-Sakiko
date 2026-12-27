using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using FileModeUI=UnityEngine.UI.SaveSlotButton.SaveFileStates;
using StageUI=UnityEngine.UI.SaveSlotButton.SlotState;

// The native SaveSlotButtons and their child actions keep all pointer, submit,
// cancel and confirmation handlers. This code has no read or write path to disk.
public sealed partial class SakikoMotion {
    sealed class ScoreMenu {
        static readonly FieldInfo StatsField=typeof(SaveSlotButton).GetField("saveStats",
            BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);
        readonly UIManager ui;
        readonly InterfaceArt art;
        readonly RectTransform screen,canvas;
        readonly SaveSlotButton[] slots;
        readonly List<RectTransform> created=new List<RectTransform>();
        readonly List<Layout> originals=new List<Layout>();
        readonly List<Conceal> curtains=new List<Conceal>();
        readonly List<Links> links=new List<Links>();
        readonly List<Row> rows=new List<Row>();
        HorizontalLayoutGroup horizontal;
        bool layoutEnabled,installed;
        RectTransform background,matte,controls;
        Text detail;
        Selectable back;
        Links backNav;
        int last;
        float fit;
        Rect bounds;
        Font localFont;
        static readonly Color Cream=new Color(1,.937f,.79f);
        static readonly Color Quiet=new Color(.85f,.823f,.918f);
        static readonly Color Gold=new Color(.996f,.86f,.635f);
        static readonly Color Lavender=new Color(.755f,.72f,.827f);
        public ScoreMenu(UIManager current,InterfaceArt album){
            ui=current;art=album;
            slots=new[]{ui.slotOne,ui.slotTwo,ui.slotThree,ui.slotFour};
            screen=ui.saveProfileScreen.transform as RectTransform;
            var parent=screen?screen.GetComponentInParent<Canvas>():null;
            canvas=parent?parent.rootCanvas.transform as RectTransform:null;
        }
        public bool BelongsTo(UIManager controller){
            return ui==controller&&screen&&controller.saveProfileScreen&&screen==controller.saveProfileScreen.transform&&slots[0]==controller.slotOne;
        }
        public static bool ListVisible(UIManager controller){
            var group=controller.saveProfileScreen;
            return group&&group.gameObject.activeInHierarchy&&
                (controller.menuState==GlobalEnums.MainMenuState.SAVE_PROFILES||UIManager.IsSaveProfileMenu||UIManager.IsSelectingProfile);
        }
        static SaveStats Stats(SaveSlotButton b){
            return b.saveFileState==FileModeUI.LoadedStats?StatsField.GetValue(b) as SaveStats:null;
        }
        static bool Unsupported(SaveSlotButton b){
            if(!b||!b.gameObject.activeInHierarchy||!b.locationText||!b.playTimeText||
               !b.newGameText||!b.clearSaveButton||!b.backButton)return true;
            switch(b.State){
                case StageUI.ClearPrompt:case StageUI.ClearConfirm:case StageUI.RestoreSave:
                case StageUI.Defeated:case StageUI.Corrupted:case StageUI.Incompatible:return true;
            }
            if(b.IsBlackThreaded||b.saveFileState==FileModeUI.Corrupted||b.saveFileState==FileModeUI.Incompatible)return true;
            if((b.clearSavePrompt&&b.clearSavePrompt.alpha>.001f&&b.clearSavePrompt.gameObject.activeInHierarchy)||
               (b.clearSaveConfirmPrompt&&b.clearSaveConfirmPrompt.alpha>.001f&&b.clearSaveConfirmPrompt.gameObject.activeInHierarchy))return true;
            var data=Stats(b);
            return data!=null&&(data.PermadeathMode==GlobalEnums.PermadeathModes.Dead||
                (data.IsBlackThreadInfected&&!data.HasClearedBlackThreads));
        }
        sealed class Layout {
            public readonly RectTransform node;
            readonly Vector2 min,max,pivot,size;
            readonly Vector3 pos,scale;
            public Layout(RectTransform t){
                node=t;min=t.anchorMin;max=t.anchorMax;pivot=t.pivot;
                pos=t.anchoredPosition3D;size=t.sizeDelta;scale=t.localScale;
            }
            public void Restore(){
                if(!node)return;
                node.anchorMin=min;node.anchorMax=max;node.pivot=pivot;
                node.sizeDelta=size;node.anchoredPosition3D=pos;node.localScale=scale;
            }
        }
        // Keep native animation, data labels and button behaviours alive. Hide only
        // the old card's visual branches, never the save root or either child action.
        sealed class Conceal {
            readonly Transform node;
            Vector3 scale;
            static readonly Vector3 folded=new Vector3(.000001f,.000001f,1f);
            public Conceal(Transform t){node=t;scale=t.localScale;}
            public void Sync(){
                if(node&&node.localScale!=folded){scale=node.localScale;node.localScale=folded;}
            }
            public void Restore(){if(node&&node.localScale==folded)node.localScale=scale;}
        }
        sealed class Links {
            readonly Selectable owner;
            Navigation before,after;
            bool written;
            public Links(Selectable target){owner=target;}
            public void Bind(Selectable up,Selectable down,Selectable left,Selectable right){
                if(!owner)return;
                Navigation current=owner.navigation;
                if(!written||!current.Equals(after))before=current;
                after=new Navigation{mode=Navigation.Mode.Explicit,selectOnUp=up,selectOnDown=down,selectOnLeft=left,selectOnRight=right};
                if(!current.Equals(after))owner.navigation=after;
                written=true;
            }
            public void Restore(){
                if(written&&owner&&owner.navigation.Equals(after))owner.navigation=before;
                written=false;
            }
        }
        Links Wire(Selectable target){var nav=new Links(target);links.Add(nav);return nav;}
        RectTransform Keep(Transform target){
            var t=target as RectTransform;
            if(!t)throw new InvalidOperationException("Profile layout changed");
            originals.Add(new Layout(t));return t;
        }
        static void SetLocal(RectTransform t,float x,float y,float w,float h,float scale){
            var center=new Vector2(.5f,.5f);
            if(t.anchorMin!=center)t.anchorMin=center;
            if(t.anchorMax!=center)t.anchorMax=center;
            if(t.pivot!=center)t.pivot=center;
            Vector2 size=new Vector2(w,h);
            Vector3 pos=new Vector3(x,y,0),s=new Vector3(scale,scale,1);
            if(t.sizeDelta!=size)t.sizeDelta=size;
            if(t.localScale!=s)t.localScale=s;
            if(t.anchoredPosition3D!=pos)t.anchoredPosition3D=pos;
        }
        // Coordinates in the approved 1920 x 1080 composition. Convert through the
        // real canvas: SaveProfileScreen itself has a non-unit scale and offset.
        void Place(RectTransform t,float x,float y,float w,float h,float factor){
            var p=(RectTransform)t.parent;
            Vector2 c=bounds.center;
            Vector3 target=canvas.TransformPoint(new Vector3(c.x+(x-960f)*fit,c.y+(540f-y)*fit,0));
            Vector3 v=p.InverseTransformPoint(target);
            Vector2 mid=p.rect.center;
            float k=p.InverseTransformVector(canvas.TransformVector(new Vector3(fit,0,0))).magnitude;
            SetLocal(t,v.x-mid.x,v.y-mid.y,w,h,k*factor);
        }
        RectTransform Make(Transform parent,string title,bool root){
            var go=new GameObject("Sakiko | "+title,typeof(RectTransform));
            go.layer=parent.gameObject.layer;go.hideFlags=HideFlags.HideAndDontSave;
            var t=(RectTransform)go.transform;
            if(root)created.Add(t);
            t.SetParent(parent,false);return t;
        }
        RawImage Picture(Transform parent,string title,Texture texture,float x,float y,float w,float h){
            var rt=Make(parent,title,false);
            SetLocal(rt,x,y,w,h,1);
            var img=rt.gameObject.AddComponent<RawImage>();
            img.raycastTarget=false;img.texture=texture;return img;
        }
        Text Label(Transform parent,string title,float x,float y,float w,float h,int size,TextAnchor align,Font font){
            var t=Make(parent,title,false);SetLocal(t,x,y,w,h,1);
            var label=t.gameObject.AddComponent<Text>();
            label.raycastTarget=false;
            label.font=font?font:(localFont?localFont:slots[0].locationText.font);
            label.fontSize=size;label.color=Quiet;label.alignment=align;
            label.supportRichText=false;label.lineSpacing=1;
            label.horizontalOverflow=HorizontalWrapMode.Wrap;label.verticalOverflow=VerticalWrapMode.Truncate;
            label.resizeTextForBestFit=true;label.resizeTextMinSize=15;label.resizeTextMaxSize=size;
            return label;
        }
        sealed class Row {
            public SaveSlotButton native;
            public RectTransform rect,restoreRect,clearRect;
            public Selectable restore,clear;
            public CanvasGroup canRestore;
            public Links nav,undoNav,eraseNav;
            public RawImage plain,selected,crest,clock;
            public RawImage aboveGap,belowGap;
            public Text zone,time,badge,emptyText,loadingText;
            public float light;
            public bool filled;
            public string details="";
            public SaveStats data;
            public string oldZone,oldId;
            public FileModeUI file;
            public bool refreshed,hadGeo,hadShards;
            public bool Has(Transform target){return target&&(target==rect||target.IsChildOf(rect));}
            public static bool Usable(Selectable action,CanvasGroup group){
                return action&&action.isActiveAndEnabled&&action.IsInteractable()&&group&&group.alpha>.3f&&group.interactable;
            }
            public void Route(Selectable above,Selectable below){
                bool undo=filled&&Usable(restore,canRestore);
                bool erase=filled&&Usable(clear,native.clearSaveButton);
                nav.Bind(above,below,null,undo?restore:erase?clear:null);
                if(undo)undoNav.Bind(native,below,native,erase?clear:native);
                else undoNav.Restore();
                if(erase)eraseNav.Bind(native,below,undo?restore:native,native);
                else eraseNav.Restore();
            }
            public void Frame(ScoreMenu book,int index){
                book.Place(rect,1391,333+166*index,798,142,1);
                // Original buttons contain their own controller cursors and mouse
                // handlers. Keep both completely inside the highlighted row.
                if(restoreRect)SetLocal(restoreRect,284,0,125.5f,166,filled?.36f:.000001f);
                if(clearRect)SetLocal(clearRect,345,0,144.66f,166,filled?.36f:.000001f);
            }
            static string Duration(float value){
                if(float.IsNaN(value)||float.IsInfinity(value)||value<0)return "";
                long total=(long)Math.Floor(value);
                return (total/3600).ToString("00")+":"+((total/60)%60).ToString("00")+":"+(total%60).ToString("00");
            }
            static string Clean(string s){
                if(string.IsNullOrEmpty(s))return "";
                return s.Replace("<br>"," ").Replace("<br/>"," ").Replace("\r"," ").Replace("\n"," ").Trim();
            }
            static string Value(Text text,string fallback){
                if(!text||string.IsNullOrEmpty(text.text))return fallback;
                return Clean(text.text);
            }
            public void Read(InterfaceArt art){
                var current=Stats(native);var state=native.saveFileState;
                var value=native.locationText.text;
                var id=current==null?null:current.CrestId;
                bool geo=native.rosaryGroup&&native.rosaryGroup.activeSelf;
                bool shards=native.shardGroup&&native.shardGroup.activeSelf;
                if(refreshed&&ReferenceEquals(data,current)&&file==state&&oldZone==value&&oldId==id&&geo==hadGeo&&shards==hadShards)return;
                hadGeo=geo;hadShards=shards;
                data=current;file=state;oldZone=value;oldId=id;refreshed=true;
                filled=data!=null&&!data.IsBlank;
                string key=filled?InterfaceArt.CrestKey(id):null;
                string location=filled?Clean(value):"";
                if(!filled){
                    location=(state==FileModeUI.Empty||(data!=null&&data.IsBlank))?Value(emptyText,"开始新游戏"):Value(loadingText,"读取中…");
                }else if(location.Length==0){
                    location=Value(loadingText,"读取中…");
                    refreshed=false;
                }
                zone.text=location;
                SetLocal(zone.rectTransform,filled?-104:-10,filled?22:0,filled?326:508,filled?55:66,1);
                zone.resizeTextMaxSize=filled?36:30;
                time.enabled=clock.enabled=filled;
                time.text=filled?Duration(data.PlayTime):"";
                crest.enabled=badge.enabled=key!=null;
                crest.texture=key!=null?art.Image(key):null;
                badge.text=InterfaceArt.CrestTitle(key);
                details="";
                if(filled){
                    if(data.PermadeathMode==GlobalEnums.PermadeathModes.On)details="钢铁之魂    ·    ";
                    details+="生命 "+data.MaxHealth;
                    if(!data.IsSpoolBroken)details+="    ·    丝量 "+data.MaxSilk;
                    if(geo)details+="    ·    念珠 "+data.Geo;
                    if(shards)details+="    ·    碎片 "+data.Shards;
                    if(data.UnlockedCompletionRate)details+="    ·    "+data.GetCompletionPercentage();
                }
            }
            public void Light(bool chosen){
                float next=Mathf.MoveTowards(light,chosen?1f:0f,Mathf.Max(.001f,Time.unscaledDeltaTime)*9f);
                light=next;
                // A blank raycast hit causes SaveSlotButton.ValidateDeselect to
                // queue the old slot for reselection, even after the next row
                // has already received focus. Only bridge gaps of the active row.
                if(aboveGap)aboveGap.raycastTarget=chosen;
                if(belowGap)belowGap.raycastTarget=chosen;
                var baseColor=Color.white;baseColor.a=filled?1f:.7f;plain.color=baseColor;
                var c=Color.white;c.a=light;selected.color=c;
                zone.color=Color.Lerp(filled?Quiet:new Color(.65f,.61f,.71f),Cream,light);
                badge.color=Color.Lerp(Lavender,Gold,light);
                time.color=clock.color=Color.Lerp(Lavender,new Color(.88f,.85f,.94f),light);
                crest.color=Color.Lerp(new Color(.81f,.80f,.88f),Color.white,light);
            }
            public string Note(Transform focus){
                if(focus&&clearRect&&(focus==clearRect||focus.IsChildOf(clearRect)))return "删除存档";
                if(focus&&restoreRect&&(focus==restoreRect||focus.IsChildOf(restoreRect)))return "恢复存档";
                return details;
            }
        }
        // 166 units between centres, 142 units of actual button. A gutter is
        // part of the previous hover target only; it can never submit a slot.
        RawImage HoverGap(RectTransform panel,float y){
            var strip=Picture(panel,"Hover only",Texture2D.whiteTexture,0,y,798,24);
            strip.color=new Color(.13f,.11f,.19f,.004f);
            strip.gameObject.AddComponent<SakikoProfileGap>();
            return strip;
        }
        Row Bind(SaveSlotButton b,int index){
            var r=new Row();r.native=b;r.rect=Keep(b.transform);
            r.nav=Wire(b);r.restore=b.GetComponentInChildren<RestoreSaveButton>(true);
            r.clear=b.clearSaveButton.GetComponent<Selectable>();
            if(r.restore){
                r.restoreRect=Keep(r.restore.transform);
                r.canRestore=r.restore.GetComponent<CanvasGroup>();
            }
            if(r.clear)r.clearRect=Keep(r.clear.transform);
            if(!r.clear||r.clearRect.parent!=r.rect||(r.restoreRect&&r.restoreRect.parent!=r.rect))
                throw new InvalidOperationException("Unsupported save actions");
            r.undoNav=Wire(r.restore);r.eraseNav=Wire(r.clear);
            for(int k=0;k<r.rect.childCount;k++){
                var t=r.rect.GetChild(k);
                if(t!=r.clearRect&&t!=r.restoreRect)curtains.Add(new Conceal(t));
            }
            r.emptyText=b.newGameText.GetComponentInChildren<Text>(true);
            r.loadingText=b.loadingText?b.loadingText.GetComponentInChildren<Text>(true):null;
            var panel=Make(r.rect,"Profile "+index,true);
            SetLocal(panel,0,0,798,142,1);panel.SetAsFirstSibling();
            r.plain=Picture(panel,"Card",art.Image("row"+index),0,0,864,176);
            r.selected=Picture(panel,"Focus",art.Image("row"+index+"-on"),0,0,864,176);
            // Dispatch pointer events to the existing button, not a duplicate. The
            // transparent glow extends outside the row but never participates in input.
            if(index>1)r.aboveGap=HoverGap(panel,83);
            if(index<slots.Length)r.belowGap=HoverGap(panel,-83);
            var hit=Picture(panel,"Native hit area",Texture2D.whiteTexture,0,0,798,142);
            hit.color=new Color(.13f,.11f,.19f,.004f);hit.raycastTarget=true;
            hit.gameObject.AddComponent<SakikoProfileHover>().slot=b;
            r.zone=Label(panel,"Area",-104,22,326,55,36,TextAnchor.MiddleLeft,localFont);
            r.clock=Picture(panel,"Time",art.Image("clock"),-254,-29,22,22);
            r.time=Label(panel,"Played",-103,-29,254,39,23,TextAnchor.MiddleLeft,b.playTimeText.font);
            r.crest=Picture(panel,"Crest",null,111,0,82,82);
            r.badge=Label(panel,"Name",206,0,103,52,23,TextAnchor.MiddleLeft,localFont);
            return r;
        }
        bool CanShow(){
            if(!canvas||!screen||StatsField==null||canvas.rect.width<1||canvas.rect.height<1||
                !ui.saveProfileTitle||!ui.saveProfileControls||!ui.saveProfileTopFleur)return false;
            for(int i=0;i<slots.Length;i++){
                var s=slots[i];
                if(Unsupported(s)||s.SaveSlotIndex!=i+1||s.transform.parent!=slots[0].transform.parent)return false;
            }
            // Keep all restoration, corruption, clear and black-thread prompts on the
            // native layout, including the frame in which the next prompt takes focus.
            var ev=EventSystem.current;
            var selected=ev?ev.currentSelectedGameObject:null;
            if(selected&&selected.transform.IsChildOf(screen)){
                var t=selected.transform;
                if(t!=slots[0].backButton.transform&&t.GetComponent<Selectable>()&&
                   !t.GetComponent<SaveSlotButton>()&&!t.GetComponent<RestoreSaveButton>()){
                    bool clear=false;
                    for(int i=0;i<slots.Length;i++)if(t==slots[i].clearSaveButton.transform){clear=true;break;}
                    if(!clear)return false;
                }
            }
            return true;
        }
        void Open(){
            horizontal=slots[0].transform.parent.GetComponent<HorizontalLayoutGroup>();
            layoutEnabled=horizontal&&horizontal.enabled;
            if(horizontal)horizontal.enabled=false;
            localFont=Font.CreateDynamicFontFromOSFont(new[]{"Noto Serif SC","SimSun","Microsoft YaHei","SimHei","Arial"},38);
            if(localFont==null||!localFont.HasCharacter('祥')){
                if(localFont)Destroy(localFont);localFont=null;
            }
            // Cover letterbox margins without stretching the illustration on wider displays.
            matte=Make(screen,"Night",true);matte.SetAsFirstSibling();
            var under=matte.gameObject.AddComponent<RawImage>();
            under.raycastTarget=false;under.texture=Texture2D.whiteTexture;under.color=new Color(.022f,.019f,.055f,1);
            background=Make(screen,"Gramophone",true);background.SetSiblingIndex(1);
            var hall=background.gameObject.AddComponent<RawImage>();hall.raycastTarget=false;hall.texture=art.Image("hall");
            curtains.Add(new Conceal(ui.saveProfileTitle.transform));
            curtains.Add(new Conceal(ui.saveProfileTopFleur.transform));
            controls=Keep(ui.saveProfileControls.transform);
            back=slots[0].backButton;backNav=Wire(back);
            detail=Label(background,"Details",431,-411,799,53,22,TextAnchor.MiddleCenter,localFont);
            detail.color=new Color(.82f,.78f,.86f);
            for(int i=0;i<slots.Length;i++)rows.Add(Bind(slots[i],i+1));
            installed=true;
        }
        public void Sync(){
            if(!CanShow()){
                if(installed)Close();
                return;
            }
            if(!installed)Open();
            bounds=canvas.rect;
            fit=Mathf.Min(bounds.width/1920f,bounds.height/1080f);
            if(fit<=0)return;
            Place(matte,960,540,bounds.width/fit+8,bounds.height/fit+8,1);
            Place(background,960,540,1920,1080,1);
            Place(controls,1391,1028,740,96,.76f);
            for(int j=0;j<curtains.Count;j++)curtains[j].Sync();
            var system=EventSystem.current;
            var selection=system?system.currentSelectedGameObject:null;
            var current=selection?selection.transform:null;
            int picked=-1;
            for(int i=0;i<rows.Count;i++)if(rows[i].Has(current)){picked=i;last=i;break;}
            if(!current)picked=last;
            for(int i=0;i<rows.Count;i++){
                Row r=rows[i];
                r.Read(art);r.Frame(this,i);r.Light(i==picked);
                r.Route(i==0?null:slots[i-1],i+1<slots.Length?slots[i+1]:back);
            }
            backNav.Bind(slots[last],null,null,null);
            detail.text=picked>=0?rows[picked].Note(current):"";
        }
        public void Close(){
            for(int i=created.Count-1;i>=0;i--){
                var n=created[i];if(!n)continue;
                n.gameObject.SetActive(false);Destroy(n.gameObject);
            }
            foreach(var nav in links)nav.Restore();
            foreach(var c in curtains)c.Restore();
            foreach(var x in originals)x.Restore();
            if(horizontal&&layoutEnabled)horizontal.enabled=true;
            if(localFont)Destroy(localFont);
            localFont=null;horizontal=null;installed=false;
            rows.Clear();links.Clear();curtains.Clear();originals.Clear();created.Clear();
        }
    }
}

// A gap must leave ISelectHandler on its parent, but consume its own mouse
// presses. It cannot pass a click, even if pressed outside and released here.
internal sealed class SakikoProfileGap : MonoBehaviour, IPointerDownHandler, IPointerClickHandler {
    public void OnPointerDown(PointerEventData e){e.Use();}
    public void OnPointerClick(PointerEventData e){e.Use();}
}

// Mouse movement over the card itself can recover from an earlier pending
// deselection. Never watch the parked cursor, synthesize submits or poll the
// controller. The two action buttons are siblings and keep their own handlers.
internal sealed class SakikoProfileHover : MonoBehaviour, IPointerMoveHandler {
    public SaveSlotButton slot;
    public void OnPointerMove(PointerEventData e){
        if(e.dragging||e.pointerPress||e.delta.sqrMagnitude<=0||e.pointerCurrentRaycast.gameObject!=gameObject)return;
        var system=EventSystem.current;
        if(!slot||!slot.isActiveAndEnabled||!slot.IsInteractable()||!system||system.alreadySelecting)return;
        if(system.currentSelectedGameObject==slot.gameObject)return;
        var input=system.currentInputModule as InControl.HollowKnightInputModule;
        if(input&&(!input.allowMouseInput||!input.focusOnMouseHover))return;
        var ui=UIManager.instance;
        if(!ui||ui.menuState!=GlobalEnums.MainMenuState.SAVE_PROFILES||!ui.saveProfileScreen||
            !ui.saveProfileScreen.interactable||!ui.saveProfileScreen.blocksRaycasts)return;
        var current=system.currentSelectedGameObject;
        if(current&&!current.GetComponent<SaveSlotButton>()&&!current.GetComponent<RestoreSaveButton>()&&
           !current.transform.GetComponentInParent<SaveSlotButton>())return;
        system.SetSelectedGameObject(slot.gameObject,e);
    }
}
