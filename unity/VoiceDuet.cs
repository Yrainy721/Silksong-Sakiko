using System;
using Sakiko.Live;
using Sakiko.Voices;
using UnityEngine;
using FlyState=ClockworkHatchling.State;

public sealed partial class SakikoMotion {
    ClockworkHatchling pendingFly,speakingFly,songFly;
    Part pendingPart;
    float pendingAt,expireAt,heardSongAt,songLastSeen,answerAt,answerUntil;
    int answerSlot=-1,pairFirst=-1;
    ToolItem voiceFlier;
    float flyThrowAt=-100;
    bool CastingFly {get{return Time.unscaledTime-flyThrowAt<.85f;}}
    bool listeningToSong;

    void CancelConversation(){
        pendingFly=null;
        if(Slots.Pair(voiceNow)||answerSlot>=0||voicePreview)StopUtterance();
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
    static void VoiceToolReleased(HeroController __instance,ToolItem ___willThrowTool){
        var m=Instance;
        if(!m||!m.Ready||!m.hero||m.hero!=__instance||!___willThrowTool)return;
        try{
            if(!m.voiceFlier)m.voiceFlier=ToolItemManager.GetToolByName("Cogwork Flier");
            if(!m.voiceFlier||___willThrowTool!=m.voiceFlier)return;
            m.flyThrowAt=Time.unscaledTime;
            m.CallAtRelease();
        }catch(Exception e){m.WarnVoiceOnce(e);}
    }
    void CallAtRelease(){
        if(!CanDuet||noCompanions||!HasVoiceContext()||RehearsingVoice||
            listeningToSong||showingRecord||hero.cState.needolinPlayingMemory)return;
        double now=Time.unscaledTimeAsDouble;
        if(voiceNow>=0&&(QuietPart||Welcoming))StopUtterance();
        if(!voicePace.DuetAllowed(Part.Summon,voiceMask,now)||VoiceBusy||answerSlot>=0)return;
        pendingFly=null;
        // No idle, hatch or follow wait for the first syllable. Only the
        // answer needs a visible bird, and a failed release is never queued.
        if(BeginPair(HasVoice(80)?80:20,false,null)){
            voicePace.StartedDuet(Part.Summon,now);
            answerUntil=Mathf.Max(answerUntil,Time.unscaledTime+1.65f);
        }
    }
    static void VoiceHatched(ClockworkHatchling __instance){
        var m=Instance;
        if(!m||!m.Ready||!m.CanDuet||!__instance||m.voicePreview||m.speakingFly||
            (m.pairFirst!=80&&m.pairFirst!=20)||(m.answerSlot!=21&&m.answerSlot!=92)||Time.unscaledTime>m.answerUntil)return;
        try{
            // Bench wake-up and a scene re-entry also run the hatch code.
            // Bind at most one fresh bird inside an actual release window.
            if(__instance.CurrentState==FlyState.None&&m.HasVoiceContext())m.speakingFly=__instance;
        }catch(Exception e){m.WarnVoiceOnce(e);}
    }
    ClockworkHatchling NearbyPartner(bool seated){
        if(noCompanions||!CanDuet||listeningToSong)return null;
        for(int j=0;j<companions.Count;j++){
            var bird=companions[j].owner as ClockworkHatchling;
            if(!InReach(bird))continue;
            if(seated?bird.CurrentState==FlyState.BenchResting:bird.CurrentState==FlyState.Follow)return bird;
        }
        return null;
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
        pendingAt=Time.unscaledTime+.85f;
        expireAt=pendingAt+1.45f;
    }
    bool BeginPair(int first,bool preview,ClockworkHatchling fly){
        if(!HasVoice(first))return false;
        StopUtterance();
        if(!SpeakLocal(first,preview))return false;
        speakingFly=fly;pairFirst=first;
        int next=first==81?22:first==80||first==82?21:first+1;
        int response=first==81?93:first==82?94:first==80||first==20?92:-1;
        if(response>=0&&HasVoice(response))next=response;
        if(HasVoice(next)){
            answerSlot=next;
            answerAt=Time.unscaledTime+voiceClips[first].length+(first==80?.14f:.23f);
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
        if(!pendingFly&&!Slots.Pair(voiceNow)&&answerSlot<0)return;
        var c=hero.cState;
        bool danger=c.dead||c.recoiling||c.recoilFrozen||c.attacking||c.nailCharging||c.isUsingSilkSkill||
                    c.isBinding||u.attention.hurt||u.attention.threat||u.attention.contact||u.score.Attack||
                    u.clip.kind==Act.Talk||u.clip.kind==Act.Attack||u.clip.kind==Act.Stagger;
        bool release=pairFirst==80||pairFirst==20;
        bool resting=pairFirst==81,sky=pairFirst==82;
        if(release){
            // The throw itself and the first jump are valid call states.
            // Never wait for a quiet patch to start Sakiko's half.
            if(RehearsingVoice||showingRecord||c.dead||c.recoiling||c.recoilFrozen||c.isBinding||
               c.isUsingSilkSkill||c.attacking&&!c.isToolThrowing||u.attention.hurt||u.clip.kind==Act.Talk){
                CancelConversation();return;
            }
            if(answerSlot>=0){
                if(Time.unscaledTime>answerUntil){StopUtterance();return;}
                if(!InReach(speakingFly)||speakingFly.CurrentState!=FlyState.Follow)return;
                if(u.attention.threat||u.attention.contact||u.score.Attack){answerSlot=-1;return;}
                ReplyWhenReady();
            }else if((voiceNow==21||voiceNow==92)&&!InReach(speakingFly))StopUtterance();
            return;
        }
        if(danger||panel||showingRecord){CancelConversation();return;}
        if(resting||sky){
            bool match=resting?u.clip.name=="Sit Idle":actor.ActivePhrase==2;
            if(!match||!InReach(speakingFly)||speakingFly.CurrentState!=(resting?FlyState.BenchResting:FlyState.Follow)){
                StopUtterance();return;
            }
            ReplyWhenReady();return;
        }
        bool idle=!hero.controlReqlinquished&&!c.isToolThrowing&&!c.casting&&c.onGround&&
            (u.clip.kind==Act.Rest||u.clip.kind==Act.Walk||u.clip.kind==Act.Brake);
        if(Slots.Pair(voiceNow)||answerSlot>=0){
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
        return mix*((voiceNow==21||voiceNow==22||voiceNow>=92&&voiceNow<=94)?.86f+.14f*Mathf.Cos(t*12):.43f);
    }
}
