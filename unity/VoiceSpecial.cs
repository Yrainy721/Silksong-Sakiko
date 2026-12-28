using Sakiko.Live;
using Sakiko.Voices;
using UnityEngine;

// Gameplay raises one candidate, never an audio queue. The rig and the harvest
// plugin remain the sole owners of animation, charge thresholds and damage.
public sealed partial class SakikoMotion {
    readonly VoiceEvents speechEdges=new VoiceEvents();

    double cutFadeAt=-1;
    bool ChargeAccent {get{return playingPart==Part.Harvest&&
        (voiceNow==30||voiceNow==33||voiceNow==46||voiceNow==49);}}

    void FeaturedVoice(int slot,AudioSource source,float gain,bool reserved=false,bool connected=false){
        Part route=Slots.Group(slot);
        if(route==Part.Other||!VoiceOn||MixGain(route)<=0||RehearsingVoice||terminalVoice||
           showingRecord||hero.cState.needolinPlayingMemory||gain<=0)return;
        if(QuietPart||Welcoming&&route!=Part.Context)StopUtterance();
        if(!source)source=GlobalSettings.Audio.DefaultAudioSourcePrefab;
        if(!source||source.mute||source.volume<=0||VoiceBusy||answerSlot>=0)return;
        int take=voicePace.Featured(slot,voiceMask,Time.unscaledTimeAsDouble,reserved,connected);
        if(take<0)return;
        pendingFly=null;
        if(route==Part.Silk&&Slots.Group(take)!=route)gain*=.82f;
        else if(take==28||take==31||take==32)gain*=.92f;
        else if(take==46||take==30)gain*=.8f;
        else if(take==49||take==33)gain*=.87f;
        else if(take==48)gain*=.85f;
        Speak(take,source.outputAudioMixerGroup,source.volume*gain,1,false,route);
    }
    void TickFeatured(Sakiko.Live.Input u){
        int silk=speechEdges.Silk(u.clip.name),harvest=-1;
        var q=u.score;
        double now=Time.unscaledTimeAsDouble;
        bool linked=q.linked&&scoreFrame==Time.frameCount;
        if(linked){
            bool struck=q.resonance&&q.guard>=0&&q.guard<.15f&&q.weight>0;
            int contact=q.hasGold&&!q.Attack&&q.contact>0?q.contactId:0;
            voicePace.TrackCharge(q.wind>0||q.armored||q.Attack||struck,now);
            harvest=speechEdges.Harvest(q.wind>0&&!q.Attack,q.live,q.finish,contact,q.contactTime,struck);
            if(q.live&&harvest==33)harvest=-1;
        }else{
            speechEdges.ForgetHarvest();
            voicePace.EndCharge();
        }
        bool blocked=RehearsingVoice||!VoiceOn||hero.cState.needolinPlayingMemory||
            showingRecord||u.clip.kind==Act.Talk||u.clip.kind==Act.Music||u.clip.kind==Act.Listen||
            hero.cState.isBinding||(hero.cState.recoiling&&!(linked&&q.armored));
        if(cutFadeAt>=0){
            // Fade only the current charge accent, for up to two ordinary
            // frames. No pending sentence survives a missed/cancelled cut.
            double elapsed=now-cutFadeAt;
            if(blocked||!linked||!q.live||q.finish>=.2f||silk>=0||elapsed>.12||!ChargeAccent){
                if(ChargeAccent)StopUtterance();
                cutFadeAt=-1;
            }else if(VoiceBusy&&elapsed<.032){
                ApplyVoiceVolume();
                if(ChargeAccent)voiceSpeaker.volume*=Mathf.Clamp01(.52f-(float)elapsed*16);
                return;
            }else{
                StopUtterance();harvest=31;
            }
        }
        if(blocked||silk<0&&harvest<0)return;
        int slot=silk>=0?silk:harvest;
        CancelConversation();
        if(slot==31&&ChargeAccent&&VoiceBusy&&MixGain(Part.Harvest)>0&&voicePace.CanFinish(voiceMask,now)){
            cutFadeAt=now;
            voiceSpeaker.volume*=.52f;
            return;
        }
        FeaturedVoice(slot,null,1f,q.reserved||q.available||q.wind>0,q.strong);
    }

    // Native table names disambiguate the many unrelated uses of the same
    // breath. Never route a skill through a second, independent table roll.
    void ContextVoice(string table,string id,AudioSource src,float gain){
        if(RehearsingVoice||showingRecord||hero.cState.needolinPlayingMemory)return;
        if(storyReady&&(table.StartsWith("Talk Hornet Voice",System.StringComparison.Ordinal)||table=="Retort Hornet Voice"))return;
        int slot=-1;
        switch(table){
            case "Talk Hornet Voice":
                slot=id=="talk1"||id=="talk2"||id=="talk5"||id=="talk7"?34:35;break;
            case "Talk Hornet Voice Loud":case "Talk Hornet Voice Serious":
            case "Talk Hornet Voice Stern Pirate Intro":case "Retort Hornet Voice":slot=35;break;
            case "Taunt Hornet Voice":case "Taunt Seriously Hornet Voice":case "Hornet Challenge Grandmother":
            case "hornet_taunt_beast":case "Hornet_poshanka":slot=36;break;
            case "hornet_abyss_cocoon_call":case "Hornet_Bell_Beast_Call":case "Hornet_Bell_Beast_Call_soft":case "Doctor Call Voice":slot=37;break;
            case "Small Wake Hornet Voice":case "Hornet_small_wake_sharp":case "WakeFromDream Hornet Voice":slot=38;break;
            case "Hornet_roar_lock_grunt":case "hornet_weak_exert_short":case "hornet_weak_exert_standard":slot=39;break;
            case "Caged Attack Hornet Voice":case "Hornet Snap Slabfly Attack":
                OnNativeVoice(Part.Light,src,gain,Stress.Normal);return;
            case "Hornet Slabfly Drop":case "Wallrun Grunt Hornet Voice":case "Hornet Voice Action Grunt":case "Hornet_race_antic":
                OnNativeVoice(Part.Move,src,gain*.81f,Stress.Normal);return;
            case "Quick Wound Hornet Voice":case "Frost Damage Hornet Voice":
                OnNativeVoice(Part.Hurt,src,gain,Stress.Acute);return;
            case "Hazard Damage Hornet Voice":
                OnNativeVoice(Part.Hurt,src,gain,Stress.Hazard);return;
            case "Hornet_attack_large":case "Power Up Hornet Voice":
                OnNativeVoice(Part.Heavy,src,gain,Stress.Effort);return;
            default:return;
        }
        if((welcomeSave!=null||Welcoming)&&(slot==38||slot==39))return;
        FeaturedVoice(slot,src,gain);
    }
}
