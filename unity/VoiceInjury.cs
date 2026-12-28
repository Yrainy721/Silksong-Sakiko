using System;
using Sakiko.Live;
using Sakiko.Voices;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

public sealed partial class SakikoMotion {
    HeroController voiceOwner;
    bool woundPending,terminalVoice;
    float woundGain,woundPitch,terminalUntil;
    AudioMixerGroup woundBus;
    Stress woundStress;
    void WatchInjuries(HeroController target){
        if(ReferenceEquals(voiceOwner,target))return;
        if(voiceOwner){
            voiceOwner.OnDeath-=OnVoiceDeath;
            voiceOwner.OnHazardDeath-=OnVoiceHazard;
        }
        voiceOwner=target;
        if(voiceOwner){
            voiceOwner.OnDeath+=OnVoiceDeath;
            voiceOwner.OnHazardDeath+=OnVoiceHazard;
        }
    }
    void ClearInjury(){
        woundPending=terminalVoice=false;woundBus=null;
    }
    void PendingInjury(AudioSource src,float gain,Stress stress){
        if(terminalVoice)return;
        // Resolve at the end of the damage frame, after health, armour and
        // the two death callbacks have settled. Never enqueue across frames.
        if(woundPending&&woundStress!=Stress.Normal&&stress==Stress.Normal)return;
        woundPending=true;woundStress=stress;
        woundGain=src.volume*gain;woundPitch=src.pitch;woundBus=src.outputAudioMixerGroup;
    }
    void ResolveInjury(PlayerData pd,int hp){
        int lost=voiceHp<0?0:voiceHp-hp;
        var u=actor.VisualInput;
        bool fallback=lost>0&&(u.attention.hurt||hero.cState.recoiling||hero.cState.recoilFrozen);
        bool pending=woundPending;
        var bus=woundBus;woundPending=false;woundBus=null;
        if(!pending&&!fallback||terminalVoice||hp<=0||RehearsingVoice||
            showingRecord||hero.cState.needolinPlayingMemory||u.clip==null)return;
        ClearBindVoice();CancelConversation();
        if(u.score.linked&&u.score.armored||u.clip.kind==Act.Talk||u.clip.kind==Act.Music||u.clip.kind==Act.Listen)return;
        // Some wounds cost only one mask even though the native draw is heavy.
        Stress stress=pending?woundStress:Stress.Normal;
        if(lost>0){
            if(NeedsBreath(pd,hp)&&!NeedsBreath(pd,voiceHp))stress=lost>=2?Stress.LowMajor:Stress.Low;
            else if(stress!=Stress.Hazard&&stress!=Stress.Acute)stress=lost>=2?Stress.Major:Stress.Normal;
        }
        var src=GlobalSettings.Audio.DefaultAudioSourcePrefab;
        if(!pending&&(!src||src.mute||src.volume<=0))return;
        PlayActionVoice(Part.Hurt,pending?bus:src.outputAudioMixerGroup,
            pending?woundGain:src.volume,pending?woundPitch:1,stress);
    }
    void OnVoiceDeath(){FinalVoice(true);}
    void OnVoiceHazard(){FinalVoice(false);}
    bool FinalContext(){
        var gm=GameManager.UnsafeInstance;
        return Ready&&VoiceOn&&hero&&hero==voiceOwner&&hero==HeroController.UnsafeInstance&&hero.cState!=null&&
            gm&&ReferenceEquals(voiceSave,gm.playerData)&&ReferenceEquals(voiceSave,hero.playerData)&&
            voiceRoom==SceneManager.GetActiveScene().handle&&!hero.cState.isPaused&&!hero.cState.transitioning&&
            Application.isFocused&&!AudioListener.pause&&!RehearsingVoice;
    }
    void FinalVoice(bool fatal){
        try{
            if(!FinalContext()||terminalVoice&&(!fatal||playingPart==Part.Fatal))return;
            if(!fatal&&VoiceHealth(voiceSave)<=0)return;
            // These callbacks precede cState.dead and hazardDeath. The live
            // hero mesh can vanish immediately. Keep only the one final take.
            StopUtterance();ClearBindVoice();ForgetListening();ClearInjury();
            voicePace.EndCharge();
            Part part=fatal?Part.Fatal:Part.Hurt;
            if(MixGain(part)<=0)return;
            double now=Time.unscaledTimeAsDouble;
            int id=fatal?voicePace.Death(voiceMask,now):voicePace.Take(Part.Hurt,voiceMask,now,Stress.Hazard);
            if(id<0||!SpeakLocal(id,false))return;
            terminalVoice=true;terminalUntil=Time.unscaledTime+voiceClips[id].length+.12f;
        }catch(Exception e){WarnVoiceOnce(e);}
    }
    bool KeepFinalVoice(){
        if(!terminalVoice)return false;
        if(FinalContext()&&VoiceBusy&&Time.unscaledTime<terminalUntil&&MixGain(playingPart)>0&&
           (playingPart==Part.Fatal||!hero.cState.hazardRespawning))return true;
        StopVoices();
        return false;
    }
}
