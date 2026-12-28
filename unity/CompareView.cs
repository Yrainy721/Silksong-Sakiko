using System;
using UnityEngine;
using UnityEngine.InputSystem;
using PlayState=GlobalEnums.GameState;

// F8 changes the complete presentation. F9 is independent of both
// renderers and belongs to a single live player data instance.
public sealed partial class SakikoMotion {
    bool nativeView,viewKeyHeld,silkKeyHeld;
    PlayerData practicePlayer;
    float viewUntil,silkUntil;
    string silkLabel="SILK OFF";
    GUIStyle viewStyle;
    string ViewLabel {get{return nativeView?"HORNET":"SAKIKO    v5.0.0";}}

    void ReadViewKey(){
        if(!active||failed||!sheet||bank==null)return;
        var keys=Keyboard.current;
        if(keys==null||!Application.isFocused){viewKeyHeld=silkKeyHeld=false;return;}
        bool swap=!viewKeyHeld&&keys.f8Key.wasPressedThisFrame;
        viewKeyHeld=keys.f8Key.isPressed;
        bool toggle=!silkKeyHeld&&keys.f9Key.wasPressedThisFrame;
        silkKeyHeld=keys.f9Key.isPressed;
        if(swap){
            nativeView=!nativeView;
            if(nativeView){ForgetWelcome();ReleaseAppearance();}else StartScenes();
            viewUntil=Time.unscaledTime+2.2f;
            Logger.LogInfo("F8 / "+ViewLabel);
        }
        if(toggle||practicePlayer!=null)PracticeSilk(toggle);
    }
    void PracticeStatus(PlayerData owner,string label){
        practicePlayer=owner;silkLabel=label;silkUntil=Time.unscaledTime+2.2f;
        Logger.LogInfo("F9 / "+label);
    }
    void PracticeSilk(bool toggle){
        try{
            if(toggle&&practicePlayer!=null){PracticeStatus(null,"SILK OFF");return;}
            GameManager gm=GameManager.UnsafeInstance;
            if(!gm||gm.GameState==PlayState.MAIN_MENU||gm.GameState==PlayState.INACTIVE){
                PracticeStatus(null,toggle?"LOAD A SAVE":"SILK OFF");return;
            }
            if(gm.GameState!=PlayState.PLAYING&&gm.GameState!=PlayState.PAUSED){
                if(toggle)PracticeStatus(null,"WAIT FOR PLAY");
                return;
            }
            var h=HeroController.UnsafeInstance;
            if(!h||h.playerData==null||!ReferenceEquals(h.playerData,gm.playerData)){
                if(toggle)PracticeStatus(null,"WAIT FOR PLAY");
                return;
            }
            PlayerData pd=h.playerData;
            if(toggle)PracticeStatus(pd,"INF SILK");
            if(!ReferenceEquals(pd,practicePlayer)){PracticeStatus(null,"SILK OFF");return;}
            // Keep the game's current maximum, story locks, input checks
            // and cooldowns. There is no save flag, hotkey file or patch.
            if(gm.GameState!=PlayState.PLAYING||Time.timeScale<=0||!h.isActiveAndEnabled||
               h.cState==null||h.cState.dead||h.cState.hazardDeath||h.cState.hazardRespawning||
               h.cState.isCaptured||pd.disableSilkAbilities||pd.UnlockSilkFinalCutscene)return;
            if(pd.silk>=pd.CurrentSilkMax)return;
            var cameras=GameCameras.SilentInstance;
            if(cameras&&cameras.silkSpool)h.RefillSilkToMaxSilent();
        }catch(Exception ex){
            PracticeStatus(null,"SILK OFF");
            Logger.LogWarning("Practice refill stopped. "+ex.Message);
        }
    }

    void Badge(string key,string label,float y,float k,float fade,Color accent,bool small){
        float h=(small?31:42)*k,w=(small?155:242)*k,x=Screen.width-w-34*k;
        float slot=(small?44:54)*k;
        GUI.color=new Color(.045f,.052f,.10f,(small?.69f:.88f)*fade);
        GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
        accent.a=fade;GUI.color=accent;
        GUI.DrawTexture(new Rect(x,y,3*k,h),Texture2D.whiteTexture);
        viewStyle.fontSize=Mathf.RoundToInt((small?14:17)*k);
        GUI.Label(new Rect(x+3*k,y,slot-3*k,h),key,viewStyle);
        GUI.DrawTexture(new Rect(x+slot,y+h*.25f,k,h*.5f),Texture2D.whiteTexture);
        GUI.color=new Color(1,1,1,fade);
        GUI.Label(new Rect(x+slot+k,y,w-slot-2*k,h),label,viewStyle);
    }
    void OnGUI(){
        DrawPanel();
        float now=Time.unscaledTime,view=viewUntil-now,silk=silkUntil-now;
        bool on=practicePlayer!=null;
        if((view<=0&&silk<=0&&!on)||failed||Event.current.type!=EventType.Repaint)return;
        if(viewStyle==null){
            viewStyle=new GUIStyle(GUI.skin.label);
            viewStyle.alignment=TextAnchor.MiddleCenter;viewStyle.fontStyle=FontStyle.Bold;
            viewStyle.normal.textColor=Color.white;
            viewStyle.padding=new RectOffset(0,0,0,0);
        }
        float k=Mathf.Clamp(Screen.height/1080f,.8f,2.15f);
        Color was=GUI.color,ink=GUI.contentColor;
        int depth=GUI.depth;
        try{
            GUI.depth=-100;GUI.contentColor=Color.white;
            if(view>0)Badge("F8",ViewLabel,(on||silk>0?87:36)*k,k,Mathf.Clamp01(view/.24f),
                         nativeView?new Color(1,.58f,.53f):new Color(.78f,.75f,1),false);
            if(on||silk>0)Badge("F9",silkLabel,36*k,k,on?1:Mathf.Clamp01(silk/.24f),
                         on?new Color(.47f,.90f,1):new Color(.98f,.81f,.61f),on&&silk<=0);
        }finally{GUI.depth=depth;GUI.color=was;GUI.contentColor=ink;}
    }
}
