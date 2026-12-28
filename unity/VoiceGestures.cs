using Sakiko.Live;
using Sakiko.Voices;
using UnityEngine;

// The game can skip its random vocal table altogether. Listen to the same
// action samples the live rig actually renders, not keys or attack targets.
public sealed partial class SakikoMotion {
    string lastBlade;
    float lastBladeFrame;
    bool hadTaunt,hadRing,hadRoar;
    void ForgetGestures(){
        hadTaunt=hadRing=hadRoar=false;lastBlade=null;lastBladeFrame=0;
    }
    void TickVoiceGestures(Sakiko.Live.Input u){
        var clip=u.clip;
        var c=hero.cState;
        string name=clip.name;
        bool blade=clip.kind==Act.Attack&&clip.route!=6;
        bool strike=blade&&(lastBlade!=name||u.frame+.5f<lastBladeFrame);
        lastBlade=blade?name:null;lastBladeFrame=u.frame;
        bool ring=u.circlet>0,arrived=ring&&!hadRing;
        hadRing=ring;
        bool taunt=name=="Taunt"||name=="Taunt Rings";
        bool salute=taunt&&!hadTaunt;
        hadTaunt=taunt||hadTaunt&&name=="Taunt Idle";
        bool roar=name=="Roar Lock"||name=="Surface Roar Lock",brace=roar&&!hadRoar;
        hadRoar=roar;
        if(!arrived&&!strike&&!salute&&!brace)return;
        if(!VoiceOn||RehearsingVoice||u.rehearsal!=0||showingRecord||terminalVoice||
           c.needolinPlayingMemory||c.isBinding||c.recoiling||c.recoilFrozen||
           c.isUsingSilkSkill||c.isToolThrowing||CastingFly||ToolFamily(actor.ToolType)>=0)return;
        double now=Time.unscaledTimeAsDouble;
        var score=u.score;
        if(score.linked&&(score.Attack||score.full||score.wind>0||score.armored||strike&&score.bonus>0&&!voicePace.GoldCooling(now)))return;
        if(brace){
            if(welcomeSave==null&&!Welcoming)FeaturedVoice(39,null,.76f);
            return;
        }
        if(hero.controlReqlinquished)return;
        if(salute){
            if(Welcoming)StopUtterance();
            FeaturedVoice(36,null,1);
            return;
        }
        if(!arrived&&!voicePace.Opening(now))return;
        if(QuietPart||Welcoming)StopUtterance();
        if(VoiceBusy||answerSlot>=0)return;
        var source=GlobalSettings.Audio.DefaultAudioSourcePrefab;
        if(!source||source.mute||source.volume<=0)return;
        if(arrived){
            // Only a confirmed, visibly rotating brolly slash qualifies.
            // A jump or umbrella animation alone cannot request a take.
            if(MixGain(Part.Tool)<=0)return;
            int accent=voicePace.Circlet(voiceMask,now);
            if(accent>=0&&Speak(accent,source.outputAudioMixerGroup,.94f*source.volume,1,false,Part.Tool))
                Logger.LogInfo("Voice / "+Slots.Id[accent]+" / circlet");
        }else if(strike){
            // A native take will already have spent the common budget.
            // If the clip ran first the native callback sees the busy speaker.
            PlayActionVoice(Part.Light,source.outputAudioMixerGroup,.94f*source.volume,1,Stress.Normal);
        }
    }
}
