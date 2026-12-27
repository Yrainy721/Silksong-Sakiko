using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Sakiko.Voices;
using UnityEngine;

// Replace only the one-shot call inside these three managed table paths.
// Native selection, conditions, pitch, pooled actors, cooldowns and callbacks
// still run. No patch of AudioSource, individual clips, skills or music.
public sealed partial class SakikoMotion {
    Harmony actionVoiceHooks,duetVoiceHooks;
    bool voiceHooksReady,duetHooksReady,voiceWarning;
    Func<string,bool> stitchOverride;
    readonly Dictionary<RandomAudioClipTable,string> tableNames=new Dictionary<RandomAudioClipTable,string>();
    void DropVoiceHooks(){
        voiceHooksReady=duetHooksReady=false;
        RemoveVoiceHook(ref actionVoiceHooks);RemoveVoiceHook(ref duetVoiceHooks);
        tableNames.Clear();
    }
    void RemoveVoiceHook(ref Harmony patch){
        if(patch==null)return;
        try{patch.UnpatchSelf();patch=null;}
        catch(Exception e){Logger.LogWarning("Voice hooks inactive. "+e.Message);}
    }
    void SyncVoiceHooks(){
        bool needActions=(voiceMask&0xfffff)!=0;
        bool needDuet=HasVoice(20)||HasVoice(22);
        if(!needActions){voiceHooksReady=false;RemoveVoiceHook(ref actionVoiceHooks);}
        if(!needDuet){duetHooksReady=false;RemoveVoiceHook(ref duetVoiceHooks);}
        if(needActions&&!voiceHooksReady&&actionVoiceHooks==null){
            try{
                var handler=Type.GetType("Stitchwork.Handlers.AudioHandler, Stitchwork",false);
                if(handler!=null){
                    var test=handler.GetMethod("HasReplacementFor",BindingFlags.Public|BindingFlags.Static,
                        null,new[]{typeof(string)},null);
                    if(test!=null)stitchOverride=(Func<string,bool>)Delegate.CreateDelegate(typeof(Func<string,bool>),test);
                }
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
                Logger.LogWarning("Action voice routing unavailable. Native voices retained. "+e);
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
        if(!m||!m.voiceHooksReady||!m.Ready||!m.VoiceOn||!m.shown||!src||!clip||!table)return false;
        try{
            string name;
            if(!m.tableNames.TryGetValue(table,out name)){
                if(m.tableNames.Count>=512)m.tableNames.Clear();
                name=table.name;m.tableNames[table]=name;
            }
            if(name==null||!name.EndsWith("Hornet Voice",StringComparison.Ordinal))return false;
            string id=clip.name;
            Part part=Slots.Match(name,id);
            if(part==Part.Other){
                // A story, skill or non-target voice may take over immediately.
                m.StopUtterance();
                return false;
            }
            if(!m.HasVoiceContext()||!src.isActiveAndEnabled||src.mute||gain<=0||src.volume<=0)return false;
            if(part==Part.Light&&table!=m.hero.attackAudioTable||
               part==Part.Move&&table!=m.hero.gruntAudioTable||
               part==Part.Hurt&&table!=m.hero.woundAudioTable)return false;
            if((m.voiceMask&Slots.Block(part))==0||m.stitchOverride!=null&&m.stitchOverride(id)){
                m.StopUtterance();return false;
            }
            return m.OnNativeVoice(part,src,gain);
        }catch(Exception e){m.WarnVoiceOnce(e);return false;}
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
