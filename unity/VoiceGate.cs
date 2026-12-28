using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using Sakiko.Voices;

// Independent from voice settings, the costume toggle, player visibility and
// file loading. Any identified Hornet line defaults to a rest, never to the
// original voice. No game assets are modified, unloaded or written to disk.
public sealed partial class SakikoMotion {
    Harmony voiceGate;
    bool gateReady;
    readonly Dictionary<AudioClip,bool> knownTakes=new Dictionary<AudioClip,bool>();
    readonly Dictionary<int,AudioClip> quietTakes=new Dictionary<int,AudioClip>();
    readonly List<AudioSource> sceneSound=new List<AudioSource>(64);

    bool NativeTake(AudioClip clip){
        if(!clip)return false;
        bool known;
        if(knownTakes.TryGetValue(clip,out known))return known;
        if(knownTakes.Count>1400)knownTakes.Clear();
        known=HornetBank.Contains(clip.name);
        knownTakes[clip]=known;
        return known;
    }
    AudioClip Rest(AudioClip original){
        // Audio pools, animation waits and loops still see the same duration.
        // These silent mono stand-ins belong only to this plugin.
        int frames=Math.Max(1,Mathf.RoundToInt(original.length*8000));
        int rare=RareSlot(original.name);
        int key=rare<0?frames:-(frames*2+rare-89);
        AudioClip empty;
        if(quietTakes.TryGetValue(key,out empty)&&empty)return empty;
        empty=AudioClip.Create("Sakiko | Rest "+frames,frames,1,8000,false);
        if(empty){
            empty.hideFlags=HideFlags.HideAndDontSave;
            quietTakes[key]=empty;if(rare>=0)rareSources[empty]=original.name;
        }
        return empty;
    }
    static void GateAssign(ref AudioClip __0){
        var m=Instance;
        if(!m||!__0)return;
        try{if(m.NativeTake(__0))__0=m.Rest(__0);}
        catch(Exception e){if(__0&&HornetBank.Contains(__0.name))__0=null;m.WarnVoiceOnce(e);}
    }
    static void GateResource(ref AudioResource __0){
        var clip=__0 as AudioClip;
        if(!clip)return;
        GateAssign(ref clip);
        __0=clip;
    }
    static void GateTimeline(ref AudioClip __1){GateAssign(ref __1);}
    static void GateOneShot(ref AudioClip __1,ref float __2){
        var m=Instance;
        if(!m||!__1)return;
        try{
            if(!m.NativeTake(__1))return;
            if(__2>0)m.RareVoice(__1.name);
            __2=0f;
            // Keep the pool's playback duration, but never send the original
            // samples down the mixer even if another mod raises the gain.
            var silent=m.Rest(__1);
            if(silent)__1=silent;
        }catch(Exception e){if(__1&&HornetBank.Contains(__1.name))__2=0;m.WarnVoiceOnce(e);}
    }
    static void GatePublicShot(ref AudioClip __0,ref float __1){GateOneShot(ref __0,ref __1);}
    static bool GatePlay(AudioSource __0){return GateScheduled(__0);}
    static bool GateScheduled(AudioSource __instance){
        var m=Instance;
        if(!m||!__instance)return true;
        try{
            var clip=__instance.clip;
            string cue;
            if(clip&&m.rareSources.TryGetValue(clip,out cue)){m.RareVoice(cue);return true;}
            if(!m.NativeTake(clip))return true;
            m.RareVoice(clip.name);
            __instance.clip=m.Rest(clip);
            return false==m.NativeTake(__instance.clip);
        }catch(Exception e){m.WarnVoiceOnce(e);return false;}
    }
    bool Protect(string fn,Type[] args,string handler,Type owner=null){
        try{
            var method=AccessTools.DeclaredMethod(owner??typeof(AudioSource),fn,args);
            if(method==null||method.GetMethodBody()==null)return false;
            var pre=new HarmonyMethod(typeof(SakikoMotion),handler){priority=Priority.Last};
            voiceGate.Patch(method,prefix:pre);
            return true;
        }catch(Exception e){Logger.LogWarning("Voice guard / "+fn+" / "+e.Message);return false;}
    }
    void StartVoiceGate(){
        if(voiceGate!=null)return;
        voiceGate=new Harmony("local.sakiko.motion.hornetvoices");
        // The two PlayOneShot overloads converge on the managed helper. The
        // public entry point is also guarded if a different mod inlined it.
        bool shot=Protect("PlayOneShotHelper",new[]{typeof(AudioSource),typeof(AudioClip),typeof(float)},"GateOneShot");
        shot|=Protect("PlayOneShot",new[]{typeof(AudioClip),typeof(float)},"GatePublicShot");
        bool assigned=Protect("set_clip",new[]{typeof(AudioClip)},"GateAssign");
        bool resource=Protect("set_resource",new[]{typeof(AudioResource)},"GateResource");
        // Timeline audio bypasses AudioSource.Play. Keep the graph and its
        // timing intact and replace only speech carried by a discrete clip.
        bool timeline=Protect("CreateHandle",new[]{typeof(PlayableGraph),typeof(AudioClip),typeof(bool)},
            "GateTimeline",typeof(AudioClipPlayable));
        if(!timeline)timeline=Protect("Create",new[]{typeof(PlayableGraph),typeof(AudioClip),typeof(bool)},
            "GateTimeline",typeof(AudioClipPlayable));
        timeline&=Protect("SetClip",new[]{typeof(AudioClip)},"GateAssign",typeof(AudioClipPlayable));
        bool play=Protect("PlayHelper",new[]{typeof(AudioSource),typeof(ulong)},"GatePlay");
        bool timed=Protect("Play",new[]{typeof(double)},"GateScheduled");
        if(!play){
            play=Protect("Play",Type.EmptyTypes,"GateScheduled");
            play&=Protect("Play",new[]{typeof(ulong)},"GateScheduled");
        }
        if(!timed){
            timed=Protect("PlayScheduled",new[]{typeof(double)},"GateScheduled");
            timed&=Protect("PlayDelayed",new[]{typeof(float)},"GateScheduled");
        }
        gateReady=(assigned||resource)&&shot&&play&&timed&&timeline;
        SceneManager.sceneLoaded+=GuardRoom;
        if(gateReady)Logger.LogInfo("Hornet voice guard / one-shots, stored clips, delayed playback, timeline and scene sources");
        else Logger.LogWarning("Incomplete voice guard. Check individual hooks.");
        for(int i=0;i<SceneManager.sceneCount;i++)GuardRoom(SceneManager.GetSceneAt(i),LoadSceneMode.Additive);
    }
    void GuardRoom(Scene scene,LoadSceneMode mode){
        knownTakes.Clear();
        if(!scene.IsValid()||!scene.isLoaded)return;
        try{
            // Include inactive emitters placed by a scene and started by the
            // engine itself. Never mute a shared source or an entire mixer bus.
            foreach(var root in scene.GetRootGameObjects()){
                if(!root)continue;
                root.GetComponentsInChildren<AudioSource>(true,sceneSound);
                foreach(var src in sceneSound){
                    if(!src||!NativeTake(src.clip))continue;
                    bool playing=src.isPlaying;
                    if(playing)src.Stop();
                    src.clip=Rest(src.clip);if(playing&&src.isActiveAndEnabled&&src.clip)src.Play();
                }
            }
        }catch(Exception e){WarnVoiceOnce(e);}
        finally{sceneSound.Clear();}
    }
    void DropVoiceGate(){
        SceneManager.sceneLoaded-=GuardRoom;
        RemoveVoiceHook(ref voiceGate);gateReady=false;knownTakes.Clear();
        foreach(var rest in quietTakes.Values)if(rest)Destroy(rest);
        quietTakes.Clear();rareSources.Clear();
    }
}
