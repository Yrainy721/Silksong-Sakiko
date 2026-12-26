using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Sakiko.Live;
using PlayState=GlobalEnums.GameState;
using Sample=Sakiko.Live.Input;
using PointerCursor=UnityEngine.Cursor;

public sealed partial class SakikoMotion {
    // Session only. Sample the real render clips without playing an animator,
    // issuing an FSM event, consuming silk or changing the hero's controls.
    static readonly string[] cues={"停止","端详白剑","抬头望天","挥剑指挥","提裙行礼","留声机","困倦打盹","战吼硬直","举剑示威","迎战架势"};
    static readonly string[] latin={"Stop","Inspect sword","Look up","Conduct","Curtsey","Gramophone","Doze","Roar","Salute","Challenge"};
    static readonly string[][] sequences={
        new[]{"Roar Lock","Roar To LookUp"},
        new[]{"Taunt","Taunt Idle","Taunt End to Idle"},
        new[]{"TurnToChallengeStrong","Challenge Strong","ChallengeStrongToIdle"}
    };
    bool panel,hadCursor,pressedCue,canSample,missingClip,cn;
    CursorLockMode oldLock;
    int cue,hover=-1,seenHero=-1,panelRoom;
    float cueTime,progress;
    GUIStyle cueStyle;
    Font cueFont;
    void StopCue(){
        cue=0;pressedCue=false;progress=cueTime=0;missingClip=false;
    }
    void HidePanel(){
        if(!panel)return;
        panel=false;StopCue();canSample=false;hover=-1;
        PointerCursor.lockState=oldLock;PointerCursor.visible=hadCursor;
    }
    float PanelScale {get{return Mathf.Min(Screen.width/380f,Screen.height/488f,Mathf.Clamp(Screen.height/1020f,.79f,2.2f));}}
    Rect PanelRect(float x,float y,float w,float h){
        float k=PanelScale;
        return new Rect(Screen.width+(x-338)*k,Screen.height*.5f+(y-191)*k,w*k,h*k);
    }
    Rect CueRect(int index){
        if(index==10)return PanelRect(264,9,40,34);
        int i=index==0?9:index-1;
        return PanelRect(14+(i%2)*146,78+(i/2)*46+(i>=6?25:0),138,38);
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
        if(mouse!=null){
            Vector2 p=mouse.position.ReadValue();p.y=Screen.height-p.y;
            for(int i=0;i<=10;i++)if(CueRect(i).Contains(p)){hover=i;break;}
        }
        int pick=mouse!=null&&mouse.leftButton.wasPressedThisFrame?hover:-1;
        if(keys!=null){
            for(int i=0;i<9;i++)if(keys[(Key)((int)Key.Digit1+i)].wasPressedThisFrame)pick=i+1;
            if(keys.digit0Key.wasPressedThisFrame)pick=0;
        }
        if(pick==10){HidePanel();return;}
        if(pick>=0&&(pick==0||canSample)){
            StopCue();cue=pick;pressedCue=pick>0;
        }
    }
    void SamplePanel(ref Sample u){
        seenHero=Time.frameCount;
        canSample=u.canIdle&&u.attention.live&&u.clip.kind==Act.Rest&&
            (u.clip.name=="Idle"||u.clip.name=="Idle Windy")&&!u.air&&
            Mathf.Abs(u.vx)<=.16f&&Mathf.Abs(u.vy)<=.35f&&!u.attention.hurt&&
            !u.score.Attack&&u.score.load<=0&&hero.cState.onGround;
        if(!canSample){StopCue();return;}
        u.rehearsal=-1;
        if(cue==0)return;
        u.replayStart=pressedCue;
        pressedCue=false;
        if(cue<=6){
            u.rehearsal=cue;return;
        }
        string[] seq=sequences[cue-7];
        float local=cueTime;
        for(int j=0;j<seq.Length;j++){
            Clip c;
            if(!bank.knight.TryGetValue(seq[j],out c)){
                StopCue();missingClip=true;return;
            }
            float length=c.Count/c.fps;
            bool held=c.name=="Roar Lock"||c.name=="Taunt Idle"||c.name=="Challenge Strong";
            float span=held?Mathf.Max(1.58f,length):length;
            if(local>=span){local-=span;continue;}
            float cell=local*c.fps;
            if(cell>=c.Count&&c.repeat<c.Count)cell=c.repeat+(cell-c.repeat)%(c.Count-c.repeat);
            u.clip=c;u.frame=Mathf.Min(cell,c.Count-.001f);u.canIdle=false;
            progress=(j+local/span)/seq.Length;
            cueTime+=u.dt;
            return;
        }
        StopCue();
    }
    void PanelBox(Rect r,Color color){
        GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);
    }
    void PanelText(Rect r,string label,int size,Color color){
        GUI.color=color;cueStyle.fontSize=Mathf.RoundToInt(size*PanelScale);
        GUI.Label(r,label,cueStyle);
    }
    void DrawPanel(){
        if(!panel||Event.current.type!=EventType.Repaint)return;
        int depth=GUI.depth;Color old=GUI.color,ink=GUI.contentColor;
        try{
            if(cueStyle==null){
                cueStyle=new GUIStyle(GUI.skin.label);
                cueStyle.normal.textColor=Color.white;cueStyle.padding=new RectOffset();
                cueStyle.alignment=TextAnchor.MiddleCenter;cueStyle.wordWrap=false;
                cueFont=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","Noto Sans CJK SC"},18);
                cn=cueFont&&cueFont.HasCharacter('剑');
                if(cn)cueStyle.font=cueFont;
            }
            GUI.depth=-310;GUI.contentColor=Color.white;
            Color gold=new Color(1,.84f,.55f),blue=new Color(.73f,.81f,1),muted=new Color(.57f,.61f,.73f);
            PanelBox(PanelRect(0,0,312,382),new Color(.045f,.045f,.094f,.945f));
            PanelBox(PanelRect(0,0,312,2),gold);
            PanelText(PanelRect(10,9,245,34),cn?"F10    祥子  ·  动作排练":"F10   SAKIKO   /   REHEARSAL",17,gold);
            PanelText(CueRect(10),"×",23,hover==10?gold:blue);
            PanelText(PanelRect(8,44,296,28),cn?"待机动作    /    01 – 06":"IDLE   /   01 – 06",13,blue);
            PanelText(PanelRect(8,210,296,26),cn?"开场动作    /    07 – 09":"ENCOUNTER   /   07 – 09",13,blue);
            for(int i=0;i<10;i++){
                Rect r=CueRect(i);
                bool live=i!=0&&i==cue;
                bool enabled=i==0||canSample;
                PanelBox(r,live?new Color(.32f,.24f,.39f):hover==i&&enabled?new Color(.24f,.26f,.42f):new Color(.12f,.13f,.22f));
                PanelText(r,i+"   "+(cn?cues[i]:latin[i]),cn?16:14,live?gold:enabled?Color.white:muted);
                if(live)PanelBox(new Rect(r.x,r.yMax-2*PanelScale,r.width*progress,2*PanelScale),gold);
            }
            string status=missingClip?(cn?"未找到该片段":"Clip unavailable"):!canSample?
                (cn?"请在平地站稳":"Stand still on level ground"):
                (cn?"点击或按数字键  ·  再选可重播":"Click or press 0–9  /  Repeat to replay");
            PanelText(PanelRect(6,334,300,37),status,14,canSample?blue:gold);
        }catch(Exception ex){
            HidePanel();Logger.LogWarning("Rehearsal panel closed. "+ex.Message);
        }finally{GUI.depth=depth;GUI.color=old;GUI.contentColor=ink;}
    }
}
