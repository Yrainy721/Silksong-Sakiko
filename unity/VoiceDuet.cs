using System;
using Sakiko.Live;
using Sakiko.Voices;
using UnityEngine;
using FlyState=ClockworkHatchling.State;

public sealed partial class SakikoMotion {
    ClockworkHatchling pendingFly,speakingFly,songFly;
    Part pendingPart;
    float pendingAt,expireAt,heardSongAt,songLastSeen,answerAt,answerUntil;
    int answerSlot=-1;
    bool listeningToSong;

    void CancelConversation(){
        pendingFly=null;
        if(voiceNow>=20||answerSlot>=0||voicePreview)StopUtterance();
    }
    void ForgetListening(){
        pendingFly=songFly=null;listeningToSong=false;heardSongAt=-1;
    }
    static bool LiveBird(ClockworkHatchling fly){
        return fly&&fly.isActiveAndEnabled&&fly.gameObject.activeInHierarchy;
    }
    bool InReach(ClockworkHatchling fly){
        if(!LiveBird(fly)||!hero||noCompanions)return false;
        if((hero.transform.position-fly.transform.position).sqrMagnitude>144)return false;
        for(int j=0;j<companions.Count;j++)
            if(companions[j].owner==fly)return companions[j].IsDrawn;
        return false;
    }
    static void VoiceHatched(ClockworkHatchling __instance){
        var m=Instance;
        if(!m||!m.Ready||!m.CanDuet||!__instance)return;
        try{
            // PlaySpawnVoice is also used by waking Cogflies. The hatch sequence
            // calls while still in None, whereas a bench wake is BenchResting.
            if(__instance.CurrentState==FlyState.None&&m.HasVoiceContext()&&!m.listeningToSong)
                m.QueueDuet(__instance,Part.Summon);
        }catch(Exception e){m.WarnVoiceOnce(e);}
    }
    static void VoiceSongStart(ClockworkHatchling __instance){
        var m=Instance;
        if(!m||!m.Ready||!m.CanDuet||!__instance||m.listeningToSong)return;
        try{
            m.CancelConversation();
            m.listeningToSong=true;m.heardSongAt=-1;m.songFly=null;
        }catch(Exception e){m.WarnVoiceOnce(e);}
    }
    static void VoiceSongEnd(ClockworkHatchling __instance){
        var m=Instance;
        if(!m||!m.listeningToSong)return;
        try{
            var fly=m.songFly;
            bool enough=m.heardSongAt>=0&&m.songLastSeen-m.heardSongAt>=2f&&Time.unscaledTime-m.songLastSeen<.45f;
            m.ForgetListening();
            if(enough&&m.Ready&&m.CanDuet&&m.HasVoiceContext()&&m.InReach(fly))m.QueueDuet(fly,Part.Encore);
        }catch(Exception e){m.WarnVoiceOnce(e);}
    }
    void QueueDuet(ClockworkHatchling fly,Part part){
        if(pendingFly||speakingFly||panel||noCompanions||!voicePace.DuetAllowed(part,voiceMask,Time.unscaledTimeAsDouble))return;
        pendingPart=part;pendingFly=fly;
        pendingAt=Time.unscaledTime+(part==Part.Summon?.38f:.85f);
        expireAt=pendingAt+(part==Part.Summon?1.1f:1.45f);
    }
    bool BeginPair(int first,bool preview,ClockworkHatchling fly){
        if(!HasVoice(first))return false;
        StopUtterance();
        if(!SpeakLocal(first,preview))return false;
        speakingFly=fly;
        if(HasVoice(first+1)){
            answerSlot=first+1;
            answerAt=Time.unscaledTime+voiceClips[first].length+.23f;
            answerUntil=answerAt+.55f;
        }
        return true;
    }
    void ReplyWhenReady(){
        if(answerSlot<0)return;
        if(Time.unscaledTime>answerUntil){StopUtterance();return;}
        if(Time.unscaledTime<answerAt||VoiceBusy)return;
        int answer=answerSlot;answerSlot=-1;
        if(!SpeakLocal(answer,voicePreview))StopUtterance();
    }
    void TickDuet(Sakiko.Live.Input u){
        if(voicePreview){ReplyWhenReady();return;}
        if(!CanDuet)return;
        if(listeningToSong){
            if(!LiveBird(songFly)||songFly.CurrentState!=FlyState.Sing){
                for(int i=0;i<companions.Count;i++){
                    var f=companions[i].owner as ClockworkHatchling;
                    if(f&&f.CurrentState==FlyState.Sing&&InReach(f)){
                        if(songFly!=f||heardSongAt<0)heardSongAt=Time.unscaledTime;
                        songFly=f;break;
                    }
                }
            }
            if(companions.Count==0)ForgetListening();
            else if(LiveBird(songFly)&&songFly.CurrentState==FlyState.Sing&&InReach(songFly)){
                if(heardSongAt<0)heardSongAt=Time.unscaledTime;
                songLastSeen=Time.unscaledTime;
            }else if(Time.unscaledTime-songLastSeen>.45f)heardSongAt=-1;
            return;
        }
        if(!pendingFly&&voiceNow<20&&answerSlot<0)return;
        var c=hero.cState;
        bool danger=c.dead||c.recoiling||c.recoilFrozen||c.attacking||c.nailCharging||c.isUsingSilkSkill||
                    c.isBinding||u.attention.hurt||u.attention.threat||u.attention.contact||u.score.Attack||
                    u.clip.kind==Act.Talk||u.clip.kind==Act.Attack||u.clip.kind==Act.Stagger;
        if(danger||panel||showingRecord){CancelConversation();return;}
        bool idle=!hero.controlReqlinquished&&!c.isToolThrowing&&!c.casting&&c.onGround&&
            (u.clip.kind==Act.Rest||u.clip.kind==Act.Walk||u.clip.kind==Act.Brake);
        if(voiceNow>=20||answerSlot>=0){
            if(!idle||!InReach(speakingFly)||speakingFly.CurrentState!=FlyState.Follow){StopUtterance();return;}
            ReplyWhenReady();return;
        }
        if(Time.unscaledTime>expireAt){pendingFly=null;return;}
        if(!idle||Time.unscaledTime<pendingAt||VoiceBusy||!InReach(pendingFly)||pendingFly.CurrentState!=FlyState.Follow)return;
        var partner=pendingFly;pendingFly=null;
        if(voicePace.DuetAllowed(pendingPart,voiceMask,Time.unscaledTimeAsDouble)&&
            BeginPair(Slots.Begin[(int)pendingPart],false,partner))
            voicePace.StartedDuet(pendingPart,Time.unscaledTimeAsDouble);
    }
    // A single nearby head responds. The other Cogflies keep following, and
    // no input, physics, collision, attacks or actual flying state are changed.
    float SpeakingAccent(ClockworkHatchling fly){
        if(!fly||fly!=speakingFly||!VoiceBusy||voicePreview)return 0;
        float t=voiceSpeaker.time,tail=voiceSpeaker.clip.length-t;
        float mix=Mathf.Clamp01(Mathf.Min(t*7,tail*5));
        return mix*((voiceNow==21||voiceNow==22)?.86f+.14f*Mathf.Cos(t*12):.43f);
    }
}
