using System;
using Sakiko.Live;
using Sakiko.Voices;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using PlayState=GlobalEnums.GameState;

public sealed partial class SakikoMotion {
    AudioSource voiceSpeaker;
    PlayerData voiceSave;
    int voiceRoom=-1,voiceNow=-1,voiceLast=-1;
    float voiceLastAt=-10,voiceGain;
    bool voicePreview;
    float bindAt=-10,bindCompleteAt=-10,bindGain,bindPitch;
    AudioMixerGroup bindBus;
    bool HasVoiceContext(){
        var gm=GameManager.UnsafeInstance;
        if(!Ready||!shown||!hero||hero!=HeroController.UnsafeInstance||hero.cState==null||!gm||
           gm.GameState!=PlayState.PLAYING||!Application.isFocused||AudioListener.pause)return false;
        var c=hero.cState;
        return !c.isPaused&&!c.dead&&!c.hazardDeath&&!c.hazardRespawning&&!c.transitioning&&
               !c.isCaptured&&!c.isInCutsceneMovement&&hero.playerData!=null&&
                ReferenceEquals(hero.playerData,gm.playerData);
    }
    bool VoiceBusy {get{return voiceSpeaker&&voiceSpeaker.isPlaying;}}
    void StopUtterance(){
        if(voiceSpeaker&&voiceNow>=0){voiceSpeaker.Stop();voiceSpeaker.clip=null;}
        voiceNow=-1;voicePreview=false;answerSlot=-1;answerAt=0;
        speakingFly=null;
    }
    void StopVoices(){
        StopUtterance();ClearBindVoice();ForgetListening();
    }
    bool Speak(int index,AudioMixerGroup bus,float gain,float pitch,bool preview){
        if(!HasVoice(index)||!voiceClips[index]||gain<=0||VoiceVolume<=0)return false;
        if(!voiceSpeaker){
            voiceSpeaker=gameObject.AddComponent<AudioSource>();
            voiceSpeaker.playOnAwake=false;voiceSpeaker.loop=false;voiceSpeaker.spatialBlend=0;
            voiceSpeaker.dopplerLevel=0;
        }
        voiceSpeaker.Stop();
        voiceSpeaker.outputAudioMixerGroup=bus;
        voiceSpeaker.clip=voiceClips[index];voiceSpeaker.pitch=Mathf.Clamp(pitch,.94f,1.06f);
        voiceGain=Mathf.Clamp01(gain)*Slots.Gain[(int)Slots.Group(index)];
        voiceSpeaker.volume=voiceGain*VoiceVolume;
        voiceSpeaker.Play();
        voiceNow=voiceLast=index;voiceLastAt=Time.unscaledTime;voicePreview=preview;
        return true;
    }
    bool SpeakLocal(int index,bool preview){
        var sourcePrefab=GlobalSettings.Audio.DefaultAudioSourcePrefab;
        if(!sourcePrefab||sourcePrefab.mute)return false;
        return Speak(index,sourcePrefab.outputAudioMixerGroup,sourcePrefab.volume,1,preview);
    }
    bool OnNativeVoice(Part part,AudioSource src,float gain){
        var s=hero.cState;
        if(s.needolinPlayingMemory||s.isUsingSilkSkill||s.isToolThrowing&&part==Part.Light||
           (hero.controlReqlinquished&&(part==Part.Move||part==Part.Light))){
            StopUtterance();return false;
        }
        var input=actor.VisualInput;
        if(input.clip!=null&&(input.clip.kind==Act.Talk||input.clip.kind==Act.Music||
            input.clip.kind==Act.Seat||input.clip.kind==Act.Listen))return false;
        if(part==Part.Hurt){
            ClearBindVoice();CancelConversation();
            if(input.score.linked&&input.score.armored)return true;
        }
        if(part==Part.Bind){
            // Some FSMs play the table before BindCompleted, others after it.
            // The table's draw and real completion must belong to the same bind.
            bindAt=Time.unscaledTime;bindGain=src.volume*gain;bindPitch=src.pitch;
            bindBus=src.outputAudioMixerGroup;
            if(bindAt-bindCompleteAt<=.65f)ReleaseBindVoice();
            return true;
        }
        if(part==Part.Move&&s.nailCharging)return true;
        if(part!=Part.Move)CancelConversation();
        return PlayActionVoice(part,src.outputAudioMixerGroup,src.volume*gain,src.pitch);
    }
    bool PlayActionVoice(Part part,AudioMixerGroup bus,float gain,float pitch){
        if(VoiceBusy){
            var prior=Slots.Group(voiceNow);
            if(part==Part.Move||part==Part.Light||part==Part.Heavy&&prior==Part.Hurt)return true;
        }
        int take=voicePace.Take(part,voiceMask,Time.unscaledTimeAsDouble);
        if(take==Breath.Absent)return false;
        if(take==Breath.Quiet)return true;
        StopUtterance();
        return Speak(take,bus,gain,pitch,false);
    }
    void ClearBindVoice(){bindAt=bindCompleteAt=-10;bindBus=null;}
    void CompleteBindVoice(){
        bindCompleteAt=Time.unscaledTime;
        if(bindCompleteAt-bindAt<=3.5f)ReleaseBindVoice();
    }
    void ReleaseBindVoice(){
        CancelConversation();
        PlayActionVoice(Part.Bind,bindBus,bindGain,bindPitch);
        ClearBindVoice();
    }
    void TickVoices(){
        try{
            if(voiceNext!=null)AdvanceVoiceRead();
            if(voiceMask==0)return;
            var gm=GameManager.UnsafeInstance;
            if(!gm||gm.GameState==PlayState.MAIN_MENU||gm.GameState==PlayState.INACTIVE){
                if(voiceSave!=null){voiceSave=null;voiceRoom=-1;StopVoices();tableNames.Clear();}
                return;
            }
            if(!HasVoiceContext()){
                if(voiceNow>=0||answerSlot>=0||pendingFly||listeningToSong||bindAt>=0||bindCompleteAt>=0)StopVoices();
                return;
            }
            if(!ReferenceEquals(voiceSave,hero.playerData)){
                voiceSave=hero.playerData;voicePace.Reset();voiceRoom=-1;
            }
            int room=SceneManager.GetActiveScene().handle;
            if(room!=voiceRoom){
                StopVoices();tableNames.Clear();voiceRoom=room;voiceLast=-1;
            }
            if(!VoiceOn&&!voicePreview){
                if(voiceNow>=0||answerSlot>=0||pendingFly||listeningToSong)StopVoices();
                return;
            }
            if(!CanDuet&&!voicePreview&&(pendingFly||speakingFly||answerSlot>=0||listeningToSong)){
                CancelConversation();ForgetListening();
            }
            var input=actor.VisualInput;
            if(input.clip==null)return;
            if(input.clip.kind==Act.Talk||input.clip.kind==Act.Music||input.clip.kind==Act.Listen||
                hero.cState.needolinPlayingMemory||showingRecord){
                if(voiceNow>=0||answerSlot>=0)StopUtterance();
                if(pendingPart!=Part.Encore)pendingFly=null;
            }
            if(voicePreview&&(!panel||!voicePage||!canSample))StopUtterance();
            if(bindAt>=0&&Time.unscaledTime-bindAt>3.5f||bindCompleteAt>=0&&Time.unscaledTime-bindCompleteAt>.65f)
                ClearBindVoice();
            if(duetHooksReady||voicePreview)TickDuet(input);
            if(voiceNow>=0&&answerSlot<0&&!VoiceBusy)StopUtterance();
        }catch(Exception e){
            StopVoices();WarnVoiceOnce(e);
        }
    }
}
