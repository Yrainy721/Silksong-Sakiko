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
    Part playingPart=Part.Other;
    float voiceLastAt=-10,voiceGain;
    bool voicePreview;
    // An open panel used as a monitor must not turn off live combat.
    // Auditions and the rehearsal pose still own the speaker exclusively.
    bool RehearsingVoice {get{return voicePreview||pictureReady||panel&&!voicePage&&canSample;}}
    bool Welcoming {get{return voiceNow==Slots.Greeting&&!voicePreview;}}
    int lastLiveCue=-1;
    float lastLiveTime;
    float bindAt=-10,bindCompleteAt=-10,bindGain,bindPitch;
    AudioMixerGroup bindBus;
    int voiceHp=-1;
    bool bindFromLow,voiceWasBinding;
    static int VoiceHealth(PlayerData pd){return Math.Max(0,pd.health)+Math.Max(0,pd.healthBlue);}
    static bool NeedsBreath(PlayerData pd,int hp){
        int full=pd.CurrentMaxHealth;
        return hp>0&&hp<full&&(hp<=2||hp*5<full*2);
    }
    void ObserveVoiceHealth(){
        // The damage voice is emitted after health is spent, whereas the
        // bind callback may arrive on either side of the actual heal.
        var pd=hero.playerData;
        int hp=VoiceHealth(pd);
        bool binding=hero.cState.isBinding;
        if(binding&&!voiceWasBinding)bindFromLow=NeedsBreath(pd,hp);
        if(!binding&&!voiceWasBinding&&bindAt<0&&bindCompleteAt<0)bindFromLow=false;
        ResolveInjury(pd,hp);
        voiceWasBinding=binding;voiceHp=hp;
    }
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
        ReleaseLine();
        voiceNow=-1;playingPart=Part.Other;voicePreview=false;answerSlot=-1;answerAt=0;
        cutFadeAt=-1;
        speakingFly=null;pairFirst=-1;
    }
    void StopVoices(){
        StopUtterance();ClearBindVoice();ForgetListening();ForgetGestures();speechEdges.Reset();voicePace.EndCharge();
        voiceHp=-1;voiceWasBinding=false;
        ClearInjury();WatchInjuries(null);ResetVoiceScenery();
    }
    void ApplyVoiceVolume(){
        if(voiceNow<0||!voiceSpeaker)return;
        float scale=VoiceVolume*MixGain(playingPart);
        if(scale<=0){StopUtterance();return;}
        voiceSpeaker.volume=Mathf.Clamp01(voiceGain*scale);
    }
    bool Speak(int index,AudioMixerGroup bus,float gain,float pitch,bool preview,Part route=Part.Other,AudioClip chapter=null){
        if((!chapter&&(!HasVoice(index)||!voiceClips[index]))||gain<=0||VoiceVolume<=0)return false;
        Part group=chapter?Part.Story:Slots.Group(index);
        if(route==Part.Other)route=group;
        if(MixGain(route)<=0)return false;
        if(!voiceSpeaker){
            voiceSpeaker=gameObject.AddComponent<AudioSource>();
            voiceSpeaker.playOnAwake=false;voiceSpeaker.loop=false;voiceSpeaker.spatialBlend=0;
            voiceSpeaker.dopplerLevel=0;
        }
        voiceSpeaker.Stop();
        if(!chapter&&liveStory)ReleaseLine();
        voiceSpeaker.outputAudioMixerGroup=bus;
        voiceSpeaker.clip=chapter?chapter:voiceClips[index];
        voiceSpeaker.pitch=index==7||route>=Part.Summon?1f:Mathf.Clamp(pitch,.982f,1.018f);
        playingPart=route;cutFadeAt=-1;
        voiceGain=Mathf.Clamp01(gain)*Slots.Gain[(int)group]*Slots.Trim(index);
        voiceNow=voiceLast=index;voiceLastAt=Time.unscaledTime;voicePreview=preview;
        ApplyVoiceVolume();
        voiceSpeaker.Play();
        if(!preview){lastLiveCue=index;lastLiveTime=voiceLastAt;}
        return true;
    }
    bool SpeakLocal(int index,bool preview){
        var sourcePrefab=GlobalSettings.Audio.DefaultAudioSourcePrefab;
        if(!sourcePrefab||sourcePrefab.mute)return false;
        return Speak(index,sourcePrefab.outputAudioMixerGroup,sourcePrefab.volume,1,preview);
    }
    bool OnNativeVoice(Part part,AudioSource src,float gain,Stress stress){
        var s=hero.cState;
        if(s.needolinPlayingMemory){StopUtterance();return true;}
        if(RehearsingVoice||showingRecord||terminalVoice)return true;
        if(part==Part.Move&&(welcomeSave!=null||Welcoming))return true;
        if(Welcoming&&part!=Part.Hurt)StopUtterance();
        if(part==Part.Hurt){
            PendingInjury(src,gain,stress);
            return true;
        }
        bool effort=part==Part.Light||part==Part.Move||part==Part.Heavy;
        if(effort&&(s.isToolThrowing||CastingFly||ToolFamily(actor.ToolType)>=0))return true;
        if(QuietPart)StopUtterance();
        if(s.isUsingSilkSkill||
           (hero.controlReqlinquished&&(part==Part.Move||part==Part.Light)))return true;
        var input=actor.VisualInput;
        var score=input.score;
        if(score.linked&&(score.Attack||score.full||score.wind>0||score.armored||score.bonus>0)&&
            (part==Part.Light||part==Part.Heavy||part==Part.Move))return true;
        if(input.clip!=null&&(input.clip.kind==Act.Talk||input.clip.kind==Act.Music||
            input.clip.kind==Act.Seat||input.clip.kind==Act.Listen))return false;
        if(MixGain(part)<=0)return true;
        if(part==Part.Bind){
            // Some FSMs play the table before BindCompleted, others after it.
            // The table's draw and real completion must belong to the same bind.
            bindAt=Time.unscaledTime;bindGain=src.volume*gain;bindPitch=src.pitch;
            bindBus=src.outputAudioMixerGroup;
            bindFromLow|=NeedsBreath(hero.playerData,voiceHp);
            if(bindAt-bindCompleteAt<=.65f)ReleaseBindVoice();
            return true;
        }
        if(part==Part.Move){
            if(s.nailCharging||s.attacking||s.isBinding||s.isToolThrowing||s.recoiling||s.recoilFrozen)return true;
            // HeroDash asks for its grunt before setting airDashing. Do not
            // synthesize a second sound on top of the double-jump effect.
            if(!s.onGround||s.airDashing||s.doubleJumping)stress=Stress.Air;
        }
        if(part!=Part.Move)CancelConversation();
        // Native sword tables sometimes attenuate a random effort twice.
        // Keep the source bus (including game mute) and the F10 mix, with a
        // narrow floor only for an audible blade event, never for footsteps.
        float liveGain=src.volume*gain;
        if((part==Part.Light||part==Part.Heavy)&&liveGain>0){
            var baseline=GlobalSettings.Audio.DefaultAudioSourcePrefab;
            if(baseline&&!baseline.mute&&baseline.volume>0)
                liveGain=Mathf.Max(liveGain,.85f*baseline.volume);
        }
        return PlayActionVoice(part,src.outputAudioMixerGroup,liveGain,src.pitch,stress);
    }
    bool PlayActionVoice(Part part,AudioMixerGroup bus,float gain,float pitch,Stress stress){
        if(MixGain(part)<=0)return true;
        if(VoiceBusy){
            var prior=playingPart;
            if(part==Part.Move||part==Part.Light||part==Part.Heavy||part==Part.Bind&&prior==Part.Hurt)return true;
        }
        int take=voicePace.Take(part,voiceMask,Time.unscaledTimeAsDouble,stress);
        if(take==Breath.Absent)return false;
        if(take==Breath.Quiet)return true;
        StopUtterance();
        if(part==Part.Hurt&&stress!=Stress.Major&&stress!=Stress.LowMajor)gain*=.86f;
        if(part==Part.Bind&&stress!=Stress.Recovery)gain*=.87f;
        if(part==Part.Move&&stress!=Stress.Air)gain*=.88f;
        if(stress==Stress.Rage)gain*=.85f;
        if(voicePace.Flurry)gain*=part==Part.Light?.78f:.84f;
        return Speak(take,bus,gain,pitch,false);
    }
    void ClearBindVoice(){bindAt=bindCompleteAt=-10;bindBus=null;bindFromLow=false;}
    void CompleteBindVoice(){
        bindFromLow|=NeedsBreath(hero.playerData,voiceHp);
        bindCompleteAt=Time.unscaledTime;
        if(bindCompleteAt-bindAt<=3.5f)ReleaseBindVoice();
    }
    void ReleaseBindVoice(){
        CancelConversation();
        PlayActionVoice(Part.Bind,bindBus,bindGain,bindPitch,bindFromLow?Stress.Recovery:Stress.Normal);
        ClearBindVoice();
    }
    void TickVoices(){
        try{
            if(voiceNext!=null)AdvanceVoiceRead();
            var gm=GameManager.UnsafeInstance;
            ObserveWelcome(gm);
            if(voiceMask==0)return;
            if(!gm||gm.GameState==PlayState.MAIN_MENU||gm.GameState==PlayState.INACTIVE){
                if(voiceSave!=null||pendingStory!=null||liveStory){voiceSave=null;voiceRoom=-1;StopVoices();tableNames.Clear();}
                return;
            }
            if(KeepFinalVoice()||UpdateLine()||KeepStoryVoice())return;
            if(!HasVoiceContext()){
                if(voiceOwner||voiceHp>=0||voiceNow>=0||answerSlot>=0||pendingFly||listeningToSong||bindAt>=0||bindCompleteAt>=0)StopVoices();
                return;
            }
            if(!ReferenceEquals(voiceSave,hero.playerData)){
                voiceSave=hero.playerData;voicePace.Reset();voiceRoom=-1;lastLiveCue=-1;
            }
            int room=SceneManager.GetActiveScene().handle;
            if(room!=voiceRoom){
                StopVoices();tableNames.Clear();voiceRoom=room;voiceLast=-1;
            }
            if(!VoiceOn&&!voicePreview){
                if(voiceHp>=0||voiceNow>=0||answerSlot>=0||pendingFly||listeningToSong)StopVoices();
                return;
            }
            WatchInjuries(VoiceOn?hero:null);
            ObserveVoiceHealth();
            if(voiceNow>=0&&MixGain(playingPart)<=0)StopUtterance();
            if(!CanDuet&&!voicePreview&&(pendingFly||speakingFly||answerSlot>=0||listeningToSong)){
                CancelConversation();ForgetListening();
            }
            var input=actor.VisualInput;
            if(input.clip==null)return;
            if((input.clip.kind==Act.Talk&&voiceNow!=34&&voiceNow!=35)||input.clip.kind==Act.Music||input.clip.kind==Act.Listen||
                hero.cState.needolinPlayingMemory||(showingRecord&&(voiceNow!=76||trackStarted))){
                if(voiceNow>=0||answerSlot>=0)StopUtterance();
                if(pendingPart!=Part.Encore)pendingFly=null;
            }
            if(voicePreview&&(!panel||!voicePage||!canSample))StopUtterance();
            if(bindAt>=0&&Time.unscaledTime-bindAt>3.5f||bindCompleteAt>=0&&Time.unscaledTime-bindCompleteAt>.65f)
                ClearBindVoice();
            WelcomeAtRest(input);
            TickTravelVoice(input);
            TickFeatured(input);
            TickVoiceGestures(input);
            if(duetHooksReady||voicePreview)TickDuet(input);
            if(voiceNow>=0&&answerSlot<0&&!VoiceBusy)StopUtterance();
        }catch(Exception e){
            StopVoices();WarnVoiceOnce(e);
        }
    }
}
