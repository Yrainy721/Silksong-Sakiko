using System;
using HarmonyLib;
using Sakiko.Live;
using Sakiko.Voices;
using UnityEngine;
using UnityEngine.SceneManagement;
using PlayState=GlobalEnums.GameState;

// ContinueGame is entered only after the save loader accepted the selected
// slot. A highlight, a failed load, a new game and an ordinary room change
// must not register an arrival. Keep the ticket across the loading screen.
public sealed partial class SakikoMotion {
    Harmony welcomeHooks;
    PlayerData welcomeSave;
    double welcomeStart;
    int welcomeRoom;
    void EnsureWelcomeHook(){
        if(welcomeHooks!=null)return;
        try{
            welcomeHooks=new Harmony("local.sakiko.motion.welcome");
            welcomeHooks.Patch(AccessTools.DeclaredMethod(typeof(GameManager),"ContinueGame",Type.EmptyTypes),
                prefix:new HarmonyMethod(typeof(SakikoMotion),"VoiceContinuing"));
        }catch(Exception e){
            RemoveVoiceHook(ref welcomeHooks);
            Logger.LogWarning("Continue greeting unavailable. "+e.Message);
        }
    }
    static void VoiceContinuing(GameManager __instance){
        var m=Instance;
        if(!m||!__instance||__instance!=GameManager.UnsafeInstance)return;
        try{
            m.ForgetWelcome();
            if(m.Ready&&m.VoiceOn&&m.MixGain(Part.Welcome)>0&&__instance.IsMenuScene())
                m.welcomeSave=__instance.playerData;
        }catch(Exception e){m.WarnVoiceOnce(e);}
    }
    void ForgetWelcome(){welcomeSave=null;welcomeStart=-1;welcomeRoom=-1;}
    void ObserveWelcome(GameManager gm){
        if(welcomeSave==null)return;
        if(!gm||!Ready||!VoiceOn||MixGain(Part.Welcome)<=0||
           !ReferenceEquals(gm.playerData,welcomeSave)||voiceNext==null&&!HasVoice(Slots.Greeting)){
            ForgetWelcome();return;
        }
        if(gm.GameState!=PlayState.PLAYING){
            if(welcomeStart>=0&&gm.GameState!=PlayState.PAUSED)ForgetWelcome();
            return;
        }
        double now=Time.unscaledTimeAsDouble;
        int room=SceneManager.GetActiveScene().handle;
        if(welcomeStart<0){
            if(gm.IsMenuScene())return;
            welcomeStart=now;welcomeRoom=room;
        }
        if(room!=welcomeRoom||now-welcomeStart>8||panel||pictureReady||voicePreview||
           hero&&hero.cState!=null&&(hero.cState.dead||hero.cState.hazardDeath||hero.cState.hazardRespawning))
            ForgetWelcome();
    }
    void WelcomeAtRest(Sakiko.Live.Input u){
        if(welcomeSave==null)return;
        var c=hero.cState;
        if(c.attacking||c.nailCharging||c.isUsingSilkSkill||c.isToolThrowing||c.isBinding||c.recoiling||
           c.recoilFrozen||c.needolinPlayingMemory||u.circlet>0||u.rehearsal!=0||u.score.Attack||
           u.clip.kind==Act.Attack||u.clip.kind==Act.Talk||u.clip.kind==Act.Music||u.clip.kind==Act.Listen||
           showingRecord||terminalVoice||CastingFly||VoiceBusy){
            ForgetWelcome();return;
        }
        double now=Time.unscaledTimeAsDouble;
        if(!hero.isHeroInPosition||welcomeStart<0||now-welcomeStart<.22||voiceNext!=null)return;
        ForgetWelcome();
        if(SpeakLocal(Slots.Greeting,false)){
            voicePace.Greeted(now);
            Logger.LogInfo("Voice / D7 / continued game");
        }
    }
}
