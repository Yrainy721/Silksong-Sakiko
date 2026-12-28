using System;
using Sakiko.Live;
using Sakiko.Voices;
using UnityEngine;
using Sample=Sakiko.Live.Input;

public sealed partial class SakikoMotion {
    int toolFamily=-1,restPhrase;
    bool toolReleased,phraseHeard;
    VoiceEdge seatEdge,liftEdge,waterEdge,rainEdge,windEdge,landEdge;
    bool QuietPart {get{return playingPart==Part.Idle||playingPart==Part.Bench||playingPart==Part.World;}}
    void ResetVoiceScenery(){
        seatEdge=liftEdge=waterEdge=rainEdge=windEdge=landEdge=new VoiceEdge();
        flyThrowAt=-100;toolFamily=-1;toolReleased=false;restPhrase=0;phraseHeard=false;
    }
    static int ToolFamily(Act a){
        switch(a){
            case Act.ThrowWall:case Act.ThrowHigh:case Act.Hurl:case Act.Rod:return 56;
            case Act.Cannon:return 57;
            case Act.Flint:return 58;
            case Act.Screw:case Act.Siphon:return 59;
            case Act.Web:return 60;
            case Act.Trap:return 61;
            case Act.Brew:case Act.Injector:return 62;
            case Act.Line:return 63;
            default:return -1;
        }
    }
    int ToolRelease(Sample u){
        int id=ToolFamily(actor.ToolType);
        if(id==63&&u.clip.name=="Linecaster Throw")id=56;
        if(id!=toolFamily){toolFamily=id;toolReleased=false;}
        if(id<0||toolReleased||actor.ToolBeat<0)return -1;
        // A soft release of breath follows the sip or injection.
        if(id==62&&actor.ToolBeat<.46f)return -1;
        // Nibbles and repeated drain frames are not fresh releases.
        if(id==63&&u.clip.name!="Linecaster Yank"&&!u.clip.name.Contains("Attack"))return -1;
        if(actor.ToolType==Act.Siphon&&u.clip.name!="Extractor Stab")return -1;
        toolReleased=true;
        return id==56&&CastingFly?-1:id;
    }
    static readonly float[] phraseOn={0,.31f,.23f,.115f,.22f,.73f,.29f};
    int RestBeat(float dt,bool seated){
        bool sit=seatEdge.Rise(seated,dt,2.06f);
        int gesture=actor.ActivePhrase;
        if(restPhrase!=gesture){restPhrase=gesture;phraseHeard=false;}
        if(sit)return 78;
        if(gesture<=0||gesture>=phraseOn.Length||phraseHeard||actor.PhraseProgress<phraseOn[gesture])return -1;
        phraseHeard=true;
        // Let the gramophone play through its natural tail, including when a
        // local recording is fitted. It is never restarted or ducked here.
        if(gesture==5&&(!showingRecord||trackStarted||actor.RecordTime<NoteOff+.5f))return -1;
        return 71+gesture;
    }
    int WorldBeat(Sample u,bool still){
        var w=u.ambient;
        string n=u.clip.name;
        // inUpdraft also holds during normal jumps. Require an actual lift.
        bool lift=liftEdge.Rise(n=="Updraft Rise"||n=="Updraft Rise Turn"||n=="Updraft Shoot",u.dt,.075f);
        bool wet=waterEdge.Rise(w.immersed||u.clip.kind==Act.Water,u.dt,.29f);
        bool impact=landEdge.Rise(n=="HardLand",u.dt,0);
        bool rain=rainEdge.Rise(still&&w.rain,u.dt,2.35f);
        bool wind=windEdge.Rise(still&&(w.windy||Math.Abs(w.flow)>.05f||n=="Idle Windy"),u.dt,1.86f);
        return lift?83:wet?84:impact?87:rain?85:wind?86:-1;
    }
    void TryRestVoice(int id,double now){
        if(id<0||VoiceBusy||answerSlot>=0||pendingFly||listeningToSong)return;
        if((id==78||id==73)&&voicePace.CompanionRest(now)){
            bool bench=id==78;
            int call=bench?81:82,answer=bench?22:21;
            var partner=NearbyPartner(bench);
            if(partner&&HasVoice(call)&&HasVoice(answer)){
                if(voicePace.Rest(call,voiceMask,now)==call)BeginPair(call,false,partner);
                return;
            }
        }
        if(MixGain(Slots.Group(id))<=0)return;
        int pick=voicePace.Rest(id,voiceMask,now);
        if(pick>=0)SpeakLocal(pick,false);
    }
    void TickTravelVoice(Sample u){
        var c=hero.cState;
        bool seated=u.clip.kind==Act.Seat&&u.clip.name=="Sit Idle"&&!actor.Recital;
        bool still=u.canIdle&&c.onGround&&!u.air&&Math.Abs(u.vx)<.16f&&Math.Abs(u.vy)<.35f;
        int tool=ToolRelease(u),idle=RestBeat(u.dt,seated),world=WorldBeat(u,still);
        if(RehearsingVoice||!VoiceOn){
            if(!voicePreview&&QuietPart)StopUtterance();
            return;
        }
        double now=Time.unscaledTimeAsDouble;
        bool conflict=c.attacking||c.nailCharging||c.isUsingSilkSkill||c.isBinding||c.recoiling||c.recoilFrozen||
            u.attention.hurt||u.attention.contact||u.attention.threat||u.score.Attack||u.score.wind>0||
            u.clip.kind==Act.Stagger||u.clip.kind==Act.Attack||u.clip.kind==Act.Talk||u.clip.kind==Act.Music||
            u.clip.kind==Act.Listen||c.needolinPlayingMemory||trackStarted||listeningToSong;
        bool inTool=toolFamily>=0||c.isToolThrowing||CastingFly;
        if(conflict||inTool)voicePace.BreakQuiet(now);
        if(Welcoming&&(c.attacking||c.isUsingSilkSkill||c.nailCharging||c.isBinding||c.recoiling||
            u.clip.kind==Act.Attack||u.score.Attack||u.score.wind>0||inTool||u.circlet>0))StopUtterance();
        if(QuietPart&&(conflict||inTool||playingPart==Part.Bench&&!seated||playingPart==Part.Idle&&
            (!still||actor.ActivePhrase!=voiceNow-71)||playingPart==Part.World&&(seated||showingRecord||
            u.clip.kind==Act.Chart||u.clip.kind==Act.Door)))StopUtterance();
        if(tool>=0&&MixGain(Part.Tool)>0&&!VoiceBusy&&answerSlot<0&&!c.recoiling&&!c.recoilFrozen&&
            !u.attention.hurt&&!c.needolinPlayingMemory&&!showingRecord&&!listeningToSong&&!c.isUsingSilkSkill){
            int picked=voicePace.Tool(tool,voiceMask,now);
            if(picked>=0)SpeakLocal(picked,false);
        }
        if(panel||conflict||inTool||u.circlet>0||welcomeSave!=null||!u.attention.live||u.rehearsal!=0)return;
        if(idle>=0&&(seated||still))TryRestVoice(idle,now);
        else if(world>=0&&!seated&&!showingRecord&&(!hero.controlReqlinquished||world==83||world==87)&&actor.ActivePhrase==0)
            TryRestVoice(world,now);
    }
}
