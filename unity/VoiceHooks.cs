using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Sakiko.Voices;
using UnityEngine;

// Replace only the one-shot call inside these three managed table paths.
// Native selection, conditions, pitch, pooled actors, cooldowns and callbacks
// still run. The independent VoiceGate covers direct and scheduled paths.
public sealed partial class SakikoMotion {
    Harmony actionVoiceHooks,duetVoiceHooks,releaseVoiceHooks;
    bool NeedDuetHooks {get{return HasVoice(20)||HasVoice(22)||HasVoice(80)||HasVoice(81)||HasVoice(82);}}
    bool voiceHooksReady,duetHooksReady,voiceWarning;
    readonly Dictionary<RandomAudioClipTable,string> tableNames=new Dictionary<RandomAudioClipTable,string>();
    void DropVoiceHooks(){
        voiceHooksReady=duetHooksReady=false;
        RemoveVoiceHook(ref storyHooks);storyReady=false;ForgetWelcome();RemoveVoiceHook(ref welcomeHooks);
        RemoveVoiceHook(ref releaseVoiceHooks);
        RemoveVoiceHook(ref actionVoiceHooks);RemoveVoiceHook(ref duetVoiceHooks);
        tableNames.Clear();
    }
    void RemoveVoiceHook(ref Harmony patch){
        if(patch==null)return;
        try{patch.UnpatchSelf();patch=null;}
        catch(Exception e){Logger.LogWarning("Voice hooks inactive. "+e.Message);}
    }
    void SyncVoiceHooks(){
        EnsureWelcomeHook();EnsureStoryHooks();
        bool needDuet=NeedDuetHooks;
        if(!needDuet){duetHooksReady=false;RemoveVoiceHook(ref duetVoiceHooks);}
        if(!voiceHooksReady&&actionVoiceHooks==null){
            try{
                actionVoiceHooks=new Harmony("local.sakiko.motion.actionvoice");
                var weave=new HarmonyMethod(typeof(SakikoMotion),"VoiceWeave");
                foreach(int size in new[]{3,4}){
                    Type[] args=size==3?new[]{typeof(AudioSource),typeof(float),typeof(bool)}:
                        new[]{typeof(AudioSource),typeof(float),typeof(float),typeof(bool)};
                    actionVoiceHooks.Patch(AccessTools.DeclaredMethod(typeof(RandomAudioClipTable),
                        "PlayOneShotUnsafe",args),transpiler:weave);
                }
                actionVoiceHooks.Patch(AccessTools.DeclaredMethod(typeof(RandomAudioClipTableExtensions),
                    "SpawnAndPlayOneShot",new[]{typeof(RandomAudioClipTable),typeof(AudioSource),
                    typeof(Vector3),typeof(bool),typeof(float),typeof(Action)}),transpiler:weave);
                actionVoiceHooks.Patch(AccessTools.DeclaredMethod(typeof(HeroController),"BindCompleted"),
                    postfix:new HarmonyMethod(typeof(SakikoMotion),"VoiceBound"));
                actionVoiceHooks.Patch(AccessTools.DeclaredMethod(typeof(HeroController),"BindInterrupted"),
                    postfix:new HarmonyMethod(typeof(SakikoMotion),"VoiceUnbound"));
                voiceHooksReady=true;
            }catch(Exception e){
                RemoveVoiceHook(ref actionVoiceHooks);
                Logger.LogWarning("Action voice routing unavailable. Direct voice guard remains active. "+e);
            }
        }
        // Observe the confirmed tool transaction, before the prefab has to
        // hatch or acquire a target. No change to tool consumption or timing.
        if(!needDuet)RemoveVoiceHook(ref releaseVoiceHooks);
        else if(releaseVoiceHooks==null){
            try{
                releaseVoiceHooks=new Harmony("local.sakiko.motion.cogrelease");
                releaseVoiceHooks.Patch(AccessTools.DeclaredMethod(typeof(HeroController),"DidUseAttackTool"),
                    postfix:new HarmonyMethod(typeof(SakikoMotion),"VoiceToolReleased"));
            }catch(Exception e){
                RemoveVoiceHook(ref releaseVoiceHooks);
                Logger.LogWarning("Cogfly release cue unavailable. "+e.Message);
            }
        }
        if(needDuet&&!duetHooksReady&&duetVoiceHooks==null){
            try{
                duetVoiceHooks=new Harmony("local.sakiko.motion.duets");
                duetVoiceHooks.Patch(AccessTools.DeclaredMethod(typeof(ClockworkHatchling),"PlaySpawnVoice"),
                    postfix:new HarmonyMethod(typeof(SakikoMotion),"VoiceHatched"));
                duetVoiceHooks.Patch(AccessTools.DeclaredMethod(typeof(ClockworkHatchling),"OnStartedNeedolin"),
                    postfix:new HarmonyMethod(typeof(SakikoMotion),"VoiceSongStart"));
                duetVoiceHooks.Patch(AccessTools.DeclaredMethod(typeof(ClockworkHatchling),"OnStoppedNeedolin"),
                    postfix:new HarmonyMethod(typeof(SakikoMotion),"VoiceSongEnd"));
                duetHooksReady=true;
            }catch(Exception e){
                RemoveVoiceHook(ref duetVoiceHooks);
                Logger.LogWarning("Cogfly voices retained. "+e);
            }
        }
    }
    static IEnumerable<CodeInstruction> VoiceWeave(IEnumerable<CodeInstruction> instructions){
        var straight=AccessTools.Method(typeof(AudioSource),"PlayOneShot",new[]{typeof(AudioClip)});
        var scaled=AccessTools.Method(typeof(AudioSource),"PlayOneShot",new[]{typeof(AudioClip),typeof(float)});
        int count=0;
        foreach(var ins in instructions){
            bool gain=ins.Calls(scaled);
            if(!gain&&!ins.Calls(straight)){yield return ins;continue;}
            var load=new CodeInstruction(OpCodes.Ldarg_0);
            load.labels.AddRange(ins.labels);load.blocks.AddRange(ins.blocks);
            yield return load;
            yield return new CodeInstruction(OpCodes.Call,AccessTools.DeclaredMethod(typeof(SakikoMotion),
                gain?"VoiceScaled":"VoicePlain"));
            count++;
        }
        if(count!=1)throw new InvalidOperationException("Unexpected voice playback path");
    }
    static void VoicePlain(AudioSource src,AudioClip clip,RandomAudioClipTable table){
        if(VoiceHandled(src,clip,1,table))src.PlayOneShot(clip,0f);
        else src.PlayOneShot(clip);
    }
    static void VoiceScaled(AudioSource src,AudioClip clip,float gain,RandomAudioClipTable table){
        src.PlayOneShot(clip,VoiceHandled(src,clip,gain,table)?0f:gain);
    }
    // Keep the selected clip's original silent lifetime on the native pool so
    // the priority table and PlayMaker recycling callback see unchanged timing.
    static bool VoiceHandled(AudioSource src,AudioClip clip,float gain,RandomAudioClipTable table){
        var m=Instance;
        if(!m||!clip)return false;
        bool vocal=false;
        try{
            vocal=m.NativeTake(clip);
            if(vocal&&gain>0&&src&&!src.mute&&src.volume>0)m.RareVoice(clip.name);
            if(!table)return vocal;
            string name;
            if(!m.tableNames.TryGetValue(table,out name)){
                if(m.tableNames.Count>=512)m.tableNames.Clear();
                name=table.name;m.tableNames[table]=name;
            }
            if(!vocal&&!HornetBank.VocalTable(name))return false;
            vocal=true;
            // This return value only answers "mute the native take?". It is
            // never tied to successful playback or having a local bank.
            if(!m.voiceHooksReady||!m.Ready||!m.VoiceOn||!m.shown||!src||!src.isActiveAndEnabled||
               src.mute||gain<=0||src.volume<=0||!m.HasVoiceContext())return true;
            bool rage=name=="warrior_rage_attack",heavyWound=name=="hornet_wound_heavy";
            string id=clip.name;
            Part part=Slots.Match(name,id);
            if(part==Part.Other){
                m.ContextVoice(name,id,src,gain);
                return true;
            }
            if(part==Part.Light&&table!=m.hero.attackAudioTable||
               rage&&table!=m.hero.warriorRageAttackAudioTable||
               part==Part.Move&&table!=m.hero.gruntAudioTable||
               part==Part.Hurt&&table!=(heavyWound?m.hero.woundHeavyAudioTable:m.hero.woundAudioTable))return true;
            if((m.voiceMask&Slots.Block(part))==0)return true;
            m.OnNativeVoice(part,src,gain,heavyWound?Stress.Major:rage?Stress.Rage:
                part==Part.Heavy?Stress.Effort:Stress.Normal);
            return true;
        }catch(Exception e){m.WarnVoiceOnce(e);return vocal;}
    }
    static void VoiceBound(HeroController __instance){
        var m=Instance;
        if(!m||!m.voiceHooksReady||!m.Ready||m.hero!=__instance||!m.VoiceOn)return;
        try{if(m.HasVoiceContext())m.CompleteBindVoice();}
        catch(Exception e){m.WarnVoiceOnce(e);}
    }
    static void VoiceUnbound(HeroController __instance){
        var m=Instance;
        if(m&&m.hero==__instance)m.ClearBindVoice();
    }
    void WarnVoiceOnce(Exception e){
        if(voiceWarning)return;
        voiceWarning=true;Logger.LogWarning("Skipped optional local voice. "+e);
    }
}
