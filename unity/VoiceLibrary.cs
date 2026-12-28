using System;
using System.IO;
using BepInEx.Configuration;
using Sakiko.Voices;
using UnityEngine;
using UnityEngine.Networking;

// Local files only. The bank lives outside both managed character folders.
// Load at most one cue per frame, then switch banks as a single operation.
public sealed partial class SakikoMotion {
    readonly Breath voicePace=new Breath(Environment.TickCount);
    ConfigEntry<bool> voicesEnabled,duetsEnabled;
    ConfigEntry<int> voiceLevel;
    // The original voice guard stays independent of all mixer levels and F8.
    readonly ConfigEntry<int>[] voiceMix=new ConfigEntry<int>[13];
    static readonly int[] mixDefaults={65,88,72,85,94,100,87,90,80,84,88,79,73};
    float MixGain(Part part){
        var level=voiceMix[Slots.Mix(part)];
        return level==null?1f:Mathf.Clamp01(level.Value*.01f);
    }
    int voiceCount,voiceErrors,voiceIndex,voiceBad;
    CueMask voiceMask,voiceBadMask,voiceFailedSlots;
    string voiceFolder;
    string[] voiceFiles;
    AudioClip[] voiceClips=new AudioClip[Slots.Id.Length],voiceNext;
    UnityWebRequest voiceRead;
    bool HasVoice(int i){return i>=0&&i<Slots.Id.Length&&voiceMask.Has(i);}
    bool VoiceOn {get{return voicesEnabled!=null&&voicesEnabled.Value&&voiceLevel!=null&&voiceLevel.Value>0;}}
    bool CanDuet {get{return VoiceOn&&MixGain(Part.Summon)>0&&duetsEnabled!=null&&duetsEnabled.Value&&duetHooksReady;}}
    float VoiceVolume {get{return voiceLevel==null?0:Mathf.Clamp01(voiceLevel.Value*.01f);}}
    void StartVoiceBank(){
        try{
            voicesEnabled=Config.Bind("Voices","Enabled",true,"Use local voices. Unavailable or disabled lines remain silent.");
            duetsEnabled=Config.Bind("Voices","Duets",true,"Let the active Cogfly exchange rare greetings with Sakiko.");
            voiceLevel=Config.Bind("Voices","Volume",65,new ConfigDescription(
                "Volume of local voices only. Zero mutes player speech.",new AcceptableValueRange<int>(0,100)));
            voiceMix[0]=voiceLevel;
            var keys=new[]{"Master","Combat","Movement","Damage","Healing","Dialogue","Silk","Harvest","Context","Tools","Death","Rest","Environment"};
            for(int i=1;i<keys.Length;i++)
                voiceMix[i]=Config.Bind("VoiceMix",keys[i],mixDefaults[i],new ConfigDescription(
                    "Local voice group level as a percentage of master. 0 mutes this group.",
                    new AcceptableValueRange<int>(0,100)));
            voiceFolder=Path.Combine(BepInEx.Paths.ConfigPath,"SakikoMotion","Voices");
            ReloadVoices();
        }catch(Exception e){Logger.LogWarning("Local voices unavailable. "+e.Message);}
    }
    static void ReleaseClips(AudioClip[] list){
        if(list==null)return;
        for(int i=0;i<list.Length;i++)if(list[i])Destroy(list[i]);
    }
    void EndVoiceBank(){
        DropVoiceHooks();
        StopVoices();
        if(voiceRead!=null){voiceRead.Dispose();voiceRead=null;}
        ReleaseClips(voiceNext);voiceNext=null;
        ReleaseClips(voiceClips);voiceMask=voiceCount=0;
        if(voiceSpeaker)Destroy(voiceSpeaker);
    }
    void ReloadVoices(){
        if(voiceNext!=null||string.IsNullOrEmpty(voiceFolder))return;
        try{
            Directory.CreateDirectory(voiceFolder);
            LoadStoryMap();
            var files=new string[Slots.Id.Length];
            CueMask duplicates=0;
            foreach(string file in Directory.EnumerateFiles(voiceFolder)){
                int slot=Slots.FileIndex(file);
                if(slot<0)continue;
                if(files[slot]!=null)duplicates|=CueMask.Bit(slot);
                files[slot]=file;
            }
            voiceBad=0;voiceBadMask=duplicates;
            for(int i=0;i<files.Length;i++)if(duplicates.Has(i)){
                files[i]=null;voiceBad++;
                Logger.LogWarning("Ambiguous local voice "+Slots.Id[i]+". Keep one file for this slot.");
            }
            voiceFiles=files;voiceIndex=0;voiceNext=new AudioClip[files.Length];
            if(voicePreview)StopVoices();
            AdvanceVoiceRead();
        }catch(Exception e){
            ReleaseClips(voiceNext);voiceNext=null;voiceFiles=null;voiceErrors=1;
            Logger.LogWarning("Could not read local voices. "+e.Message);
        }
    }
    static AudioClip ReadVoiceContent(UnityWebRequest request,int i){
        if(request.result!=UnityWebRequest.Result.Success)throw new InvalidDataException(request.error);
        var raw=DownloadHandlerAudioClip.GetContent(request);
        if(!raw)throw new InvalidDataException("no audio data");
        try{
            int channels=raw.channels,rate=raw.frequency;
            if(channels<1||channels>2||rate<8000||rate>96000||raw.samples<=0||raw.samples>rate*(Slots.Group(i)==Part.Story?15:8))
                throw new InvalidDataException("use a short mono/stereo clip");
            var pcm=new float[raw.samples*channels];
            if(!raw.GetData(pcm,0))throw new InvalidDataException("undecodable audio");
            var samples=VoiceSamples.Prepare(pcm,rate,channels,Slots.Group(i));
            var clip=AudioClip.Create("Sakiko | "+Slots.Id[i],samples.Length/channels,channels,rate,false);
            if(!clip)throw new InvalidDataException("AudioClip allocation");
            try{
                if(!clip.SetData(samples,0))throw new InvalidDataException("PCM data");
                return clip;
            }catch{Destroy(clip);throw;}
        }finally{Destroy(raw);}
    }
    void AdvanceVoiceRead(){
        if(voiceNext==null)return;
        if(voiceRead!=null){
            if(!voiceRead.isDone)return;
            try{voiceNext[voiceIndex]=ReadVoiceContent(voiceRead,voiceIndex);}
            catch(Exception e){VoiceReadFailure(e);}
            finally{voiceRead.Dispose();voiceRead=null;voiceIndex++;}
        }
        while(voiceIndex<voiceFiles.Length){
            string file=voiceFiles[voiceIndex];
            if(file==null){voiceIndex++;continue;}
            try{
                var info=new FileInfo(file);
                if((info.Attributes&FileAttributes.ReparsePoint)!=0||info.Length<32||info.Length>2097152)
                    throw new InvalidDataException("use a local audio file under 2 MiB");
                var uri=new Uri(info.FullName);
                if(!uri.IsFile||uri.IsUnc)throw new InvalidDataException("local drive required");
                string ext=info.Extension.ToLowerInvariant();
                AudioType type=ext==".ogg"?AudioType.OGGVORBIS:ext==".mp3"?AudioType.MPEG:AudioType.WAV;
                voiceRead=UnityWebRequestMultimedia.GetAudioClip(uri.AbsoluteUri,type);
                var decoder=(DownloadHandlerAudioClip)voiceRead.downloadHandler;
                decoder.streamAudio=false;decoder.compressed=false;
                voiceRead.timeout=5;
                voiceRead.SendWebRequest();
                return;
            }catch(Exception e){
                VoiceReadFailure(e);
                if(voiceRead!=null){voiceRead.Dispose();voiceRead=null;}
                voiceIndex++;
            }
        }
        StopVoices();voiceLast=lastLiveCue=-1;
        ReleaseClips(voiceClips);
        voiceClips=voiceNext;voiceNext=null;voiceFiles=null;voiceMask=voiceCount=0;voiceErrors=voiceBad;voiceFailedSlots=voiceBadMask;
        for(int i=0;i<voiceClips.Length;i++)if(voiceClips[i]){
            voiceCount++;voiceMask|=CueMask.Bit(i);
        }
        // The speech filter remains active even for an empty bank.
        SyncVoiceHooks();
        Logger.LogInfo("Voices / "+voiceCount+" of "+Slots.Id.Length+" local cues / "+voiceErrors+" rejected / missing lines stay silent");
    }
    void VoiceReadFailure(Exception e){
        voiceBadMask|=CueMask.Bit(voiceIndex);voiceBad++;Logger.LogWarning("Skipped local voice "+Slots.Id[voiceIndex]+". "+e.Message);
    }
}
