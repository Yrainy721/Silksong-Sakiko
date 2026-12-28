using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;
using Sakiko.Voices;

public sealed partial class SakikoMotion {
    Harmony storyHooks;
    bool storyReady;
    static FieldInfo lineField,playerField,textField;
    DialogueBox speakingBox;
    int storyRoom,replyTurn,replyCount;
    float heartAfter,finalAfter,replyAfter;
    readonly Dictionary<AudioClip,string> rareSources=new Dictionary<AudioClip,string>();
    // Two quest branches share O3. Duplicate case labels now fail at build time.
    static int TavernCue(string text){
        switch(text){
            case "我路过了一个位于古老钟脉里的小镇，就在这片灰沼旁边，那里的居民全被凶恶的丝线缠绕着。":return 97;
            case "酒保先生，我建议你提醒客人们，如果要走钟脉边的小道，务必离那地方远点。":return 98;
            case "我的甲壳里钻入了寄生物，它在蠕动，让我有些不舒服。":return 99;
            case "如果不是体质特殊，我可能早被啃噬干净了。":return 100;
            case "改日吧。我的身体生来特殊，不需要经常吃东西。":return 101;
            case "幸会，好心虫。你这温暖的炉火在潮湿的平原上非常受欢迎。":return 102;
            case "酒保先生，安全起见，我劝你最好留在酒馆。就连我这样坚硬的外壳，也不敢小觑新诅咒的威胁。":return 103;
            case "酒保先生，眼下我拿不出这么多念珠。":return 104;
            case "先生，你家地窖闹蚂蚁，派我下去之前，不会刚好忘记要提醒我一下吧？":return 105;
            case "酒保先生，有虫子委托我寻找储存多年的蜜露。你这儿有没有存货？":return 106;
            case "虽然我还有自己的事要做，但请说吧，先生。":return 107;
            case "你是想直接把它们杀光？看你这身结实外壳，办这事应该不费什么力气？":return 108;
            case "酒保先生，我看见钟心镇祈愿墙上有你的委托。需要什么帮助吗？":return 109;
            case "酒保先生，这些是你要的破毛皮。希望足够帮你制作稻草人。":return 110;
            case "多谢先生，这确实值得我付出。我的工具将更加锋利。":return 111;
            default:return -1;
        }
    }
    void EnsureStoryHooks(){
        if(storyHooks!=null)return;
        try{
            var t=typeof(DialogueBox);
            lineField=AccessTools.Field(t,"currentLine");
            playerField=AccessTools.Field(lineField.FieldType,"IsPlayer");
            textField=AccessTools.Field(lineField.FieldType,"Text");
            if(playerField==null||textField==null)return;
            storyHooks=new Harmony("local.sakiko.motion.dialogue");
            storyHooks.Patch(AccessTools.DeclaredMethod(t,"PrintText"),prefix:new HarmonyMethod(typeof(SakikoMotion),"ReadPage"));
            storyHooks.Patch(AccessTools.DeclaredMethod(t,"RunDialogue"),prefix:new HarmonyMethod(typeof(SakikoMotion),"BeginLines"));
            foreach(string name in new[]{"EndConversation","OnLeavingScene","HideInstant","OnDestroy"})
                storyHooks.Patch(AccessTools.DeclaredMethod(t,name),prefix:new HarmonyMethod(typeof(SakikoMotion),"EndLines"));
            storyReady=true;
        }catch(Exception e){RemoveVoiceHook(ref storyHooks);Logger.LogWarning("Dialogue hooks inactive: "+e.Message);}
    }
    static void LeavePage(DialogueBox __instance){
        var m=Instance;
        if(!m||!ReferenceEquals(m.speakingBox,__instance))return;
        m.speakingBox=null;
        if(!m.voicePreview && (m.PageCue||m.pendingStory!=null))m.StopUtterance();
    }
    bool PageCue {get{return voiceNow==34||voiceNow==35||voiceNow>=95;}}
    static void ReadPage(DialogueBox __instance,int __1){
        var m=Instance;
        if(!m||!m.storyReady||__1!=0)return;
        try{
            object line=lineField.GetValue(__instance);
            bool player=(bool)playerField.GetValue(line);
            string text=((string)textField.GetValue(line)??"").Trim();
            if(m.ShowLine(__instance,text,player))return;
            LeavePage(__instance);
            if(!player||!m.StoryAllowed())return;
            if(text.Length==0||text.Trim('…','.','。',' ').Length==0)return;
            int cue=TavernCue(text);
            bool exact=m.HasVoice(cue);

            if(!exact){
                if(Time.unscaledTime<m.replyAfter||m.replyCount>=2)return;
                cue=m.ShortReply(text);
                if(!m.HasVoice(cue))return;
            }
            if(m.StartStory(cue)){
                m.speakingBox=__instance;if(!exact)m.replyCount++;
                m.replyAfter=Time.unscaledTime+12;
            }
        }catch(Exception e){m.WarnVoiceOnce(e);}
    }
    int ShortReply(string text){
        // React only to the current player line, never infer an answer from an NPC prompt.
        if(text.StartsWith("谢谢")||text.StartsWith("多谢")||text.StartsWith("感谢")||text.StartsWith("ありがとう"))return 112;
        if(text.StartsWith("不，")||text.StartsWith("不。")||text.StartsWith("不了")||text.StartsWith("いいえ"))return 113;
        if(text.StartsWith("再见")||text.StartsWith("告辞")||text.StartsWith("回见")||text.StartsWith("さようなら"))return 117;
        if(text.StartsWith("路上小心")||text.StartsWith("保重"))return 35;
        if(text.StartsWith("幸会")||text.StartsWith("你好")||text.StartsWith("こんにちは"))return 34;
        if(text.StartsWith("明白")||text.StartsWith("我明白")||text.StartsWith("我知道了")||text.StartsWith("わかった"))return 115;
        if(text.StartsWith("什么？")||text.StartsWith("怎么？"))return 119;
        if(text.StartsWith("怎么了")||text.StartsWith("有什么事"))return 114;
        if(text.StartsWith("是的")||text.StartsWith("好，")||text.StartsWith("嗯，"))return 95;
        if(text.StartsWith("原来如此")||text.StartsWith("确实"))return 96;
        if(text.EndsWith("？")||text.EndsWith("?")||text.EndsWith("！"))return -1;
        return (replyTurn++%2==0)?116:118;
    }
    bool StoryAllowed(){
        return Ready&&VoiceOn&&hero&&hero.cState!=null&&!hero.cState.dead&&
            !hero.cState.isPaused&&!hero.cState.needolinPlayingMemory&&!terminalVoice&&!showingRecord&&
            !RehearsingVoice&&Application.isFocused&&!AudioListener.pause;
    }
    bool StartStory(int id){
        if(!HasVoice(id)||MixGain(Slots.Group(id))<=0)return false;
        StopUtterance();
        pendingFly=null;
        if(!SpeakLocal(id,false))return false;
        storyRoom=SceneManager.GetActiveScene().handle;
        return true;
    }
    bool KeepStoryVoice(){
        if(voicePreview||voiceNow<0||!(PageCue&&speakingBox||voiceNow==89||voiceNow==90))return false;
        if(!VoiceBusy||storyRoom!=SceneManager.GetActiveScene().handle||!VoiceOn||!hero||hero.cState==null||hero.cState.dead||
           (PageCue&&(!speakingBox.isActiveAndEnabled||hero.cState.attacking||hero.cState.recoiling))){
            StopUtterance();return false;
        }
        ApplyVoiceVolume();return true;
    }
    static int RareSlot(string s){
        if(s.StartsWith("Hornet_silk_heart_get_yell_",StringComparison.OrdinalIgnoreCase))return 89;
        if(s.StartsWith("Hornet_Final_Boss_yell_",StringComparison.OrdinalIgnoreCase))return 90;
        return -1;
    }
    void RareVoice(string name){
        try{
            int id=RareSlot(name);
            if(id<0||!StoryAllowed())return;
            float now=Time.unscaledTime;
            if(now<(id==89?heartAfter:finalAfter)||id==89&&voiceNow==90)return;
            if(StartStory(id)){
                if(id==89)heartAfter=now+15;else finalAfter=now+25;
            }
        }catch(Exception e){WarnVoiceOnce(e);}
    }
}
