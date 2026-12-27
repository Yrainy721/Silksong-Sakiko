using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Sakiko.Live;
using PlayState=GlobalEnums.GameState;
using Sample=Sakiko.Live.Input;
using PointerCursor=UnityEngine.Cursor;

public sealed partial class SakikoMotion {
    // Animation controls are session-local. Voice preferences persist in BepInEx. No time scale, input map, animator,
    // FSM event, equipped crest or player-data field is written by this view.
    static readonly string[] tabCN={"待机","生命感","工具","纹章","丝技","场景"};
    static readonly string[] tabEN={"Idle","Life","Tools","Crests","Silk","Scene"};
    static readonly string[] rates={"0.1×","0.25×","0.5×","1×"};
    static readonly float[] multipliers={.10f,.25f,.5f,1f};
    static readonly string[] hotDigits={"0","1","2","3","4","5","6","7","8","9"};
    readonly int[] pageInTab=new int[6];
    bool panel,hadCursor,canSample,missingClip,cn,parked,loopCue,mirrorCue,precise,dragging,skipAdvance;
    CursorLockMode oldLock;
    int cue,hover=-1,seenHero=-1,panelRoom,tab,rate=3;
    float previousFacing=1;
    GUIStyle cueStyle;
    Font cueFont;
    Bank previewRig;
    Stage previewStage;
    RehearsalTrack rehearsal;
    bool pictureReady;
    const int CloseBox=10,TabBase=11,BackPage=17,NextPage=18,Timeline=19,
        PreviousCell=20,PlayToggle=21,NextCell=22,ReplayBox=23,RepeatBox=24,
        SpeedBase=25,PrecisionBox=29,MirrorBox=30;
    CuePage CurrentPage {get{return Repertoire.sections[tab][pageInTab[tab]];}}
    void StopCue(){
        if(pictureReady){
            if(layer)layer.transform.localPosition=Vector3.zero;
            revision=-1;
        }
        pictureReady=false;cue=0;rehearsal=null;
        parked=dragging=missingClip=skipAdvance=false;
    }
    void HidePanel(){
        if(!panel)return;
        if(voicePreview)StopUtterance();
        panel=false;StopCue();canSample=false;hover=-1;
        PointerCursor.lockState=oldLock;PointerCursor.visible=hadCursor;
    }
    float PanelScale {get{return Mathf.Min(Screen.width/650f,Screen.height/655f,Mathf.Clamp(
        Mathf.Min(Screen.height/940f,Screen.width/1450f),.83f,2.18f));}}
    Rect PanelRect(float x,float y,float w,float h){
        float k=PanelScale;
        return new Rect(Screen.width+(x-414)*k,Screen.height*.5f+(y-269)*k,w*k,h*k);
    }
    Rect CueRect(int i){
        if(i==0)return PanelRect(283,10,56,31);
        if(i<10){int j=i-1;return PanelRect(16+(j%3)*122,146+j/3*46,114,39);}
        if(i==CloseBox)return PanelRect(344,10,31,31);
        if(i==VoiceTab)return PanelRect(328,55,46,34);
        if(i<BackPage)return PanelRect(16+(i-TabBase)*52,55,46,34);
        if(i==BackPage||i==NextPage)return PanelRect(i==BackPage?16:334,99,40,35);
        if(i==Timeline)return PanelRect(17,339,356,29);
        if(i<=NextCell)return PanelRect(16+(i-PreviousCell)*122,374,114,38);
        if(i==ReplayBox||i==RepeatBox)return PanelRect(i==ReplayBox?16:107,461,85,34);
        if(i<PrecisionBox)return PanelRect(16+(i-SpeedBase)*91,419,85,34);
        return PanelRect(i==PrecisionBox?198:289,461,85,34);
    }
    bool Available(int i){
        if(i==VoiceTab)return true;
        if(voicePage)return VoiceButton(i);
        if(i==0||i==CloseBox||i>=TabBase&&i<BackPage)return true;
        if(i<=9)return canSample&&i<=CurrentPage.list.Length;
        if(i==BackPage||i==NextPage)return Repertoire.sections[tab].Length>1;
        return rehearsal!=null||i>=RepeatBox;
    }
    void SelectCue(int pick,float facing){
        StopCue();
        if(pick<=0||pick>CurrentPage.list.Length||!canSample)return;
        try{
            if(previewRig==null)previewRig=bank.ForScene();
            if(previewStage==null)previewStage=new Stage();
            var track=new RehearsalTrack(previewRig,CurrentPage,pick-1,mirrorCue?-facing:facing);
            if(track.item.gesture==5&&record==null){missingClip=true;return;}
            rehearsal=track;cue=pick;skipAdvance=true;
        }catch(Exception e){PreviewError(e);}
    }
    void PreviewError(Exception e){
        StopCue();missingClip=true;
        Logger.LogWarning("Skipped one rehearsal. "+e.Message);
    }
    void ActivateControl(int pick){
        if(pick<0||!Available(pick))return;
        if(pick==CloseBox){HidePanel();return;}
        if(pick==VoiceTab){StopCue();voicePage=true;return;}
        if(voicePage){
            if(pick>=TabBase&&pick<BackPage){
                if(voicePreview)StopUtterance();
                voicePage=false;StopCue();tab=pick-TabBase;return;
            }
            ActivateVoiceButton(pick);return;
        }
        if(pick<=9){SelectCue(pick,previousFacing);return;}
        if(pick<BackPage){if(pick-TabBase!=tab){StopCue();tab=pick-TabBase;}return;}
        if(pick<=NextPage){
            StopCue();
            int pages=Repertoire.sections[tab].Length;
            pageInTab[tab]=(pageInTab[tab]+pages+(pick==NextPage?1:-1))%pages;
            return;
        }
        if(pick==RepeatBox){loopCue=!loopCue;return;}
        if(pick==PrecisionBox){precise=!precise;return;}
        if(pick==MirrorBox){
            mirrorCue=!mirrorCue;
            if(rehearsal!=null){
                double time=rehearsal.position;bool hold=parked;
                SelectCue(cue,previousFacing);
                if(rehearsal!=null){rehearsal.Seek(time);parked=hold;}
            }
            return;
        }
        if(pick>=SpeedBase){rate=pick-SpeedBase;return;}
        if(rehearsal==null)return;
        skipAdvance=true;
        if(pick==Timeline){dragging=parked=true;return;}
        if(pick==PlayToggle){
            if(rehearsal.AtEnd)rehearsal.Jump(0,0);
            parked=!parked;
        }else if(pick==ReplayBox){
            rehearsal.Jump(0,0);parked=false;
        }else if(pick==PreviousCell||pick==NextCell){
            rehearsal.StepBy(pick==PreviousCell?-1:1,precise);parked=true;
        }
    }
    void ReadPanel(){
        var keys=Keyboard.current;
        var gm=GameManager.UnsafeInstance;
        bool valid=Ready&&Application.isFocused&&gm&&gm.GameState==PlayState.PLAYING&&
            Time.timeScale>0&&hero&&hero.cState!=null&&!hero.cState.dead&&!hero.cState.hazardDeath;
        if(!valid){HidePanel();return;}
        int room=UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
        if(panel&&room!=panelRoom){HidePanel();return;}
        if(keys!=null&&keys.f10Key.wasPressedThisFrame){
            if(panel){HidePanel();return;}
            hadCursor=PointerCursor.visible;oldLock=PointerCursor.lockState;
            panelRoom=room;panel=true;seenHero=-1;canSample=false;
        }
        if(!panel)return;
        if(seenHero<Time.frameCount-1){canSample=false;StopCue();}
        PointerCursor.lockState=CursorLockMode.None;PointerCursor.visible=true;
        hover=-1;
        var mouse=Mouse.current;
        Vector2 p=Vector2.zero;
        if(mouse!=null){
            p=mouse.position.ReadValue();p.y=Screen.height-p.y;
            for(int i=0;i<=VoiceTab;i++)if(CueRect(i).Contains(p)){hover=i;break;}
        }
        int pick=mouse!=null&&mouse.leftButton.wasPressedThisFrame?hover:-1;
        if(keys!=null){
            for(int i=0;i<9;i++)if(keys[(Key)((int)Key.Digit1+i)].wasPressedThisFrame)pick=i+1;
            if(keys.digit0Key.wasPressedThisFrame)pick=0;
            if(keys.leftBracketKey.wasPressedThisFrame)pick=voicePage?BackPage:PreviousCell;
            if(keys.rightBracketKey.wasPressedThisFrame)pick=voicePage?NextPage:NextCell;
        }
        ActivateControl(pick);
        if(dragging&&rehearsal!=null){
            if(mouse==null||!mouse.leftButton.isPressed&&pick!=Timeline)dragging=false;
            else{
                Rect r=CueRect(Timeline);
                rehearsal.Seek(rehearsal.duration*Mathf.Clamp01((p.x-r.x)/r.width));
                parked=skipAdvance=true;
            }
        }
    }
    void SamplePanel(ref Sample real){
        seenHero=Time.frameCount;
        canSample=real.canIdle&&real.attention.live&&real.clip.kind==Act.Rest&&
            (real.clip.name=="Idle"||real.clip.name=="Idle Windy")&&!real.air&&
            Mathf.Abs(real.vx)<=.16f&&Mathf.Abs(real.vy)<=.35f&&!real.attention.hurt&&
            !real.score.Attack&&real.score.load<=0&&hero.cState.onGround;
        if(!canSample||previousFacing!=real.face)StopCue();
        previousFacing=real.face;
        if(!canSample)return;
        real.rehearsal=-1; // Suppress spontaneous idle behind the rehearsal.
        if(rehearsal==null)return;
        if(!parked&&!skipAdvance){
            rehearsal.Advance(Mathf.Min(.1f,Time.unscaledDeltaTime)*multipliers[rate],loopCue);
            if(rehearsal.AtEnd)parked=true;
        }
        skipAdvance=false;
    }
    bool PaintRehearsal(Vector3 size,Color32 color,out bool isRecord){
        isRecord=false;
        if(rehearsal==null)return false;
        try{
            bool changed=rehearsal.Render();
            var pose=rehearsal.model;
            isRecord=pose.RecordTime>=0&&record!=null;
            if(mirrorCue)size.x=-size.x;
            if(changed||!pictureReady||scale!=size||!Same(tint,color)){
                if(isRecord)previewStage.Listen(record,pose,mesh,size,color);
                else{
                    previewStage.FlintFlash=rehearsal.FlintPass;
                    previewStage.Stream(pose,mesh,size,color,false);
                }
                scale=size;tint=color;
                layer.transform.localPosition=new Vector3(0,rehearsal.Raise*size.y,0);
                pictureReady=true;revision=-1;
            }
            return true;
        }catch(Exception e){
            isRecord=false;revision=-1;PreviewError(e);return false;
        }
    }
    static readonly Color cueGold=new Color(1,.845f,.615f),cueIce=new Color(.79f,.84f,1),
        cueDim=new Color(.545f,.565f,.693f),cueBar=new Color(.242f,.244f,.343f),
        cueBtn=new Color(.133f,.141f,.234f),cueOn=new Color(.303f,.247f,.398f);
    void PanelBox(Rect r,Color color){
        GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);
    }
    void PanelText(Rect r,string label,int size,Color color,TextAnchor anchor=TextAnchor.MiddleCenter){
        GUI.color=color;cueStyle.fontSize=Mathf.RoundToInt(size*PanelScale);
        cueStyle.alignment=anchor;GUI.Label(r,label,cueStyle);
    }
    void PanelButton(int id,string label,bool selected,int size){
        Rect r=CueRect(id);bool enable=Available(id);
        Color fill=selected?cueOn:cueBtn;
        if(enable&&hover==id)fill=selected?new Color(.38f,.32f,.50f):new Color(.24f,.26f,.4f);
        PanelBox(r,fill);
        if(selected)PanelBox(new Rect(r.x,r.yMax-2*PanelScale,r.width,2*PanelScale),cueGold);
        PanelText(r,label,size,!enable?cueDim:selected?cueGold:cueIce);
    }
    void DrawPanel(){
        if(!panel||Event.current.type!=EventType.Repaint)return;
        int depth=GUI.depth;Color old=GUI.color,ink=GUI.contentColor;
        try{
            if(cueStyle==null){
                cueStyle=new GUIStyle(GUI.skin.label);
                cueStyle.normal.textColor=Color.white;cueStyle.padding=new RectOffset();
                cueStyle.wordWrap=false;cueStyle.clipping=TextClipping.Clip;
                cueFont=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","Noto Sans CJK SC"},18);
                cn=cueFont&&cueFont.HasCharacter('剑');
                if(cn)cueStyle.font=cueFont;
            }
            GUI.depth=-310;GUI.contentColor=Color.white;
            PanelBox(PanelRect(0,0,390,538),new Color(.042f,.048f,.095f,.964f));
            PanelBox(PanelRect(0,0,390,2),cueGold);
            PanelText(PanelRect(16,10,245,32),voicePage?(cn?"F10    祥子  ·  语音试听":"F10    SAKIKO   /   VOICES"):(cn?"F10    祥子  ·  动作排练":"F10    SAKIKO   /   REHEARSAL"),17,cueGold,TextAnchor.MiddleLeft);
            PanelButton(0,cn?"0 停止":"0 Stop",false,13);
            PanelButton(CloseBox,"×",false,21);
            for(int i=0;i<tabCN.Length;i++)PanelButton(TabBase+i,cn?tabCN[i]:tabEN[i],!voicePage&&i==tab,cn?14:12);
            PanelButton(VoiceTab,cn?"语音":"Voice",voicePage,cn?14:12);
            if(voicePage){DrawVoicePage();return;}
            CuePage page=CurrentPage;
            int n=Repertoire.sections[tab].Length;
            PanelButton(BackPage,"<",false,17);PanelButton(NextPage,">",false,17);
            string heading=(cn?page.cn:page.en)+(n>1?"     "+(pageInTab[tab]+1)+" / "+n:"");
            PanelText(PanelRect(57,99,276,35),heading,cn?15:14,cueIce);
            for(int i=0;i<page.list.Length;i++){
                Rect r=CueRect(i+1);bool current=cue==i+1;
                Selection entry=page.list[i];
                PanelButton(i+1,"",current,14);
                PanelText(new Rect(r.x,r.y,21*PanelScale,r.height),hotDigits[i+1],12,current?cueGold:cueDim);
                string label=cn?entry.cn:entry.en;
                PanelText(new Rect(r.x+19*PanelScale,r.y,r.width-21*PanelScale,r.height),label,
                    cn?15:label.Length>10?12:13,!canSample?cueDim:current?cueGold:Color.white);
            }
            PanelBox(PanelRect(16,291,358,1),cueBar);
            var a=rehearsal;
            if(a!=null){
                string name=a.item.gesture>0?(a.item.gesture==5?"Special":a.item.en):a.Current.clip.name;
                PanelText(PanelRect(16,297,253,21),name,14,cueGold,TextAnchor.MiddleLeft);
                PanelText(PanelRect(266,297,108,21),a.Rate.ToString("0.##")+" FPS",13,cueIce,TextAnchor.MiddleRight);
                string count=(a.index+1)+" / "+a.Count+(cn?" 帧":" F");
                if(precise)count+="    ·    "+(a.sub+1)+"/"+a.Current.steps;
                PanelText(PanelRect(16,319,198,21),count,13,cueIce,TextAnchor.MiddleLeft);
                PanelText(PanelRect(212,319,162,21),a.position.ToString("0.00")+" / "+a.duration.ToString("0.00")+" s",13,cueIce,TextAnchor.MiddleRight);
            }else{
                string status=missingClip?(cn?"当前片段不可用":"Clip unavailable"):!canSample?
                    (cn?"请在平地站稳":"Stand still on level ground"):
                    (cn?"点击动作或按 1 – 9  ·  只预演，不消耗":"Click a tile or press 1–9   /   Visual preview");
                PanelText(PanelRect(16,299,358,39),status,14,canSample?cueIce:cueGold);
            }
            PanelBox(PanelRect(17,351,356,4),cueBar);
            if(a!=null){
                float x=356*a.Progress;
                PanelBox(PanelRect(17,351,x,4),cueGold);
                PanelBox(PanelRect(14+x,346,6,14),dragging||hover==Timeline?Color.white:cueGold);
            }
            PanelButton(PreviousCell,cn?"[  上一帧":"[  Prev",false,15);
            PanelButton(PlayToggle,parked?(cn?"播放":"Play"):(cn?"暂停":"Pause"),parked,15);
            PanelButton(NextCell,cn?"下一帧  ]":"Next  ]",false,15);
            for(int i=0;i<rates.Length;i++)PanelButton(SpeedBase+i,rates[i],rate==i,15);
            PanelButton(ReplayBox,cn?"从头重播":"Replay",false,14);
            PanelButton(RepeatBox,loopCue?(cn?"循环":"Loop"):(cn?"单次":"Once"),loopCue,14);
            PanelButton(PrecisionBox,precise?(cn?"细分帧":"Subframe"):(cn?"原帧":"Frames"),precise,14);
            PanelButton(MirrorBox,cn?"镜像":"Mirror",mirrorCue,14);
            PanelText(PanelRect(8,500,374,32),cn?"拖动进度条定位  ·  游戏继续运行，移动即中断":"Scrub to seek   /   World stays live, move to cancel",13,cueDim);
        }catch(Exception ex){
            HidePanel();Logger.LogWarning("Rehearsal panel closed. "+ex.Message);
        }finally{GUI.depth=depth;GUI.color=old;GUI.contentColor=ink;}
    }
}
