using System;
using System.Text;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using Sakiko.Voices;

public sealed partial class SakikoMotion {
    const int StoryChannel=120;
    readonly Dictionary<string,string> storyMap=new Dictionary<string,string>(StringComparer.Ordinal);
    readonly List<StoryPage> storyPages=new List<StoryPage>();
    sealed class StoryPage {
        internal string text,id;
        internal bool hero;
        internal int first;
    }
    int pageCursor;
    DialogueBox planOwner;
    UnityWebRequest pendingStory;
    AudioClip liveStory;
    string lastStoryId;
    string StoryPath {get{return Path.Combine(voiceFolder,"Story");}}
    string LiveLabel(int i){return i==StoryChannel?lastStoryId:Slots.Id[i];}
    static string PlainLine(string text){
        var b=new StringBuilder();
        if(text!=null)foreach(char c in text)if(!char.IsWhiteSpace(c))b.Append(c);
        return b.ToString();
    }
    static string StoryHash(string text){
        using(var hash=SHA256.Create()){
            return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-","").ToLowerInvariant();
        }
    }
    void LoadStoryMap(){
        storyMap.Clear();
        try{
            string index=Path.Combine(StoryPath,"index.tsv");
            if(!File.Exists(index)||new FileInfo(index).Length>2000000)return;
            foreach(string row in File.ReadLines(index)){
                string[] a=row.Split('\t');
                if(a.Length!=2||a[0].Length<64||a[0].Length>72)continue;
                string id=a[1];
                if(!System.Text.RegularExpressions.Regex.IsMatch(id,@"^(JA[0-9]{4}|EX0[12])$"))continue;
                storyMap[a[0]]=id;
            }
            Logger.LogInfo("Story voice lookup ready: "+storyMap.Count+" entries");
        }catch(Exception e){storyMap.Clear();WarnVoiceOnce(e);}
    }
    static void BeginLines(DialogueBox __instance,object __0){
        var m=Instance;
        if(!m||!m.storyReady)return;
        try{
            m.ClearLines();m.replyCount=0;
            if(m.storyMap.Count==0)return;
            var key=new StringBuilder();var pages=m.storyPages;
            foreach(object line in (IEnumerable)__0){
                bool isHero=(bool)playerField.GetValue(line);
                string t=PlainLine((string)textField.GetValue(line));
                pages.Add(new StoryPage{text=t,hero=isHero});
                key.Append(isHero?'H':'N').Append(t).Append('\u001e');
            }
            string context=StoryHash(key.ToString());
            for(int i=0;i<pages.Count;){
                if(!pages[i].hero){i++;continue;}
                int start=i;var phrase=new StringBuilder();
                while(i<pages.Count&&pages[i].hero)phrase.Append(pages[i++].text);
                string id;
                if(!m.storyMap.TryGetValue(context+"-"+start,out id))
                    m.storyMap.TryGetValue(StoryHash(phrase.ToString()),out id);
                for(int a=start;a<i;a++){pages[a].id=id;pages[a].first=start;}
            }
            m.planOwner=__instance;
        }catch(Exception e){m.storyPages.Clear();m.WarnVoiceOnce(e);}
    }
    static void EndLines(){
        var m=Instance;if(!m)return;
        try{m.ClearLines();}catch(Exception e){m.WarnVoiceOnce(e);}
    }
    void ClearLines(){
        if(pendingStory!=null||liveStory||(speakingBox&&!voicePreview&&PageCue))StopUtterance();
        planOwner=speakingBox=null;storyPages.Clear();pageCursor=0;
    }
    void ReleaseLine(){
        if(pendingStory!=null){
            var req=pendingStory;pendingStory=null;
            try{if(!req.isDone)req.Abort();}finally{req.Dispose();}
        }
        if(liveStory){Destroy(liveStory);liveStory=null;}
    }
    bool ShowLine(DialogueBox box,string text,bool isHero){
        if(!ReferenceEquals(box,planOwner)||storyMap.Count==0)return false;
        string plain=PlainLine(text);
        int i=pageCursor;
        while(i<storyPages.Count&&(storyPages[i].text!=plain||storyPages[i].hero!=isHero))i++;
        if(i==storyPages.Count)return false;
        pageCursor=i+1;
        var page=storyPages[i];
        if(!isHero||page.id==null)return false;
        // A multi-page turn is a single performance. Internal page advances never restart it.
        if(page.first<i)return true;
        LeavePage(box);
        if(!StoryAllowed()||MixGain(Part.Story)<=0)return true;
        string file=Path.Combine(StoryPath,page.id+".wav");
        var info=new FileInfo(file);
        if(!info.Exists||info.Length>4194304||info.Length<44||(info.Attributes&FileAttributes.ReparsePoint)!=0)return false;
        var uri=new Uri(info.FullName);
        if(!uri.IsFile||uri.IsUnc)return false;
        StopUtterance();pendingFly=null;
        speakingBox=box;storyRoom=SceneManager.GetActiveScene().handle;lastStoryId=page.id;
        try{
            pendingStory=UnityWebRequestMultimedia.GetAudioClip(uri.AbsoluteUri,AudioType.WAV);
            pendingStory.timeout=5;pendingStory.SendWebRequest();
        }catch{ReleaseLine();throw;}
        return true;
    }
    bool UpdateLine(){
        if(pendingStory==null)return false;
        if(!speakingBox||!speakingBox.isActiveAndEnabled||!StoryAllowed()||storyRoom!=SceneManager.GetActiveScene().handle){
            ReleaseLine();return false;
        }
        if(!pendingStory.isDone)return true;
        using(var req=pendingStory){
            pendingStory=null;
            if(req.result!=UnityWebRequest.Result.Success){Logger.LogWarning("Story cue unavailable: "+lastStoryId);return false;}
            liveStory=DownloadHandlerAudioClip.GetContent(req);
            var source=GlobalSettings.Audio.DefaultAudioSourcePrefab;
            if(!liveStory||liveStory.length>45||!source||source.mute||
               !Speak(StoryChannel,source.outputAudioMixerGroup,source.volume,1,false,Part.Story,liveStory)){
                ReleaseLine();return false;
            }
            return true;
        }
    }
}
