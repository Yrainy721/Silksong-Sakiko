using Sakiko.Voices;
using UnityEngine;

public sealed partial class SakikoMotion {
    const int VoiceTab=31;
    bool voicePage;
    int voiceSheet;
    static readonly int[][] voiceSheets={
        new[]{0,1,2,3,4,5,6,7},new[]{8,9,10,11,12,13,18,19},new[]{14,15,16,17,20,21,22,23}};
    static readonly string[] voiceHeaders={"普攻  ·  重击","跑跳  ·  回血","受击  ·  祥睦对答"};
    static readonly string[] voiceEnglish={"Strike  /  Heavy","Movement  /  Heal","Hurt  /  Duets"};
    static readonly string[] groupCN={"普攻","重击","跑跳","受击","回血"};
    static readonly string[] groupEN={"Strike","Heavy","Move","Hurt","Heal"};
    static readonly string[] duetCN={"祥子呼唤","小睦回应","小睦呼唤","祥子回应"};
    static readonly string[] duetEN={"Saki calls","Mutsu replies","Mutsu calls","Saki replies"};
    bool VoiceButton(int i){
        if(i==0||i==CloseBox||i>=TabBase&&i<=NextPage||i==VoiceTab)return true;
        if(i==NextCell||i==ReplayBox)return voiceNext==null&&voiceFolder!=null;
        if(i==RepeatBox||i==PrecisionBox)return voiceLevel!=null&&(i==RepeatBox?voiceLevel.Value>0:voiceLevel.Value<100);
        if(i==MirrorBox)return voicesEnabled!=null;
        if(i==SpeedBase)return duetsEnabled!=null;
        if(i==SpeedBase+1||i==SpeedBase+2||i==SpeedBase+3)return voiceLevel!=null;
        if(voiceNext!=null||!canSample||VoiceVolume<=0)return false;
        if(i>0&&i<=8)return HasVoice(voiceSheets[voiceSheet][i-1]);
        if(i==PreviousCell)return HasVoice(20);
        if(i==PlayToggle)return HasVoice(22);
        return false;
    }
    void ActivateVoiceButton(int i){
        if(i==0){StopUtterance();return;}
        if(i==BackPage||i==NextPage){
            if(voicePreview)StopUtterance();
            voiceSheet=(voiceSheet+(i==BackPage?2:1))%3;return;
        }
        if(i==NextCell){ReloadVoices();return;}
        if(i==ReplayBox){
            try{
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(voiceFolder){UseShellExecute=true});
            }catch(System.Exception e){WarnVoiceOnce(e);}
            return;
        }
        if(i==MirrorBox){
            StopVoices();voicesEnabled.Value=!voicesEnabled.Value;return;
        }
        if(i==SpeedBase){
            StopVoices();duetsEnabled.Value=!duetsEnabled.Value;return;
        }
        if(i==RepeatBox||i==PrecisionBox||i>SpeedBase&&i<PrecisionBox){
            int target=i==RepeatBox?voiceLevel.Value-10:i==PrecisionBox?voiceLevel.Value+10:
                i==SpeedBase+1?40:i==SpeedBase+2?65:85;
            voiceLevel.Value=Mathf.Clamp(target,0,100);
            if(voiceLevel.Value==0)StopVoices();
            else if(voiceSpeaker)voiceSpeaker.volume=VoiceVolume*voiceGain;
            return;
        }
        StopUtterance();
        if(i==PreviousCell||i==PlayToggle)BeginPair(i==PreviousCell?20:22,true,null);
        else if(i>=1&&i<=8)SpeakLocal(voiceSheets[voiceSheet][i-1],true);
    }
    string VoiceSlotText(int id){
        if(id>=20)return Slots.Id[id]+"  "+(cn?duetCN[id-20]:duetEN[id-20]);
        return Slots.Id[id]+"  "+(cn?groupCN[(int)Slots.Group(id)]:groupEN[(int)Slots.Group(id)]);
    }
    void DrawVoicePage(){
        PanelButton(BackPage,"<",false,17);PanelButton(NextPage,">",false,17);
        PanelText(PanelRect(57,99,276,35),(cn?voiceHeaders[voiceSheet]:voiceEnglish[voiceSheet])+
            "     "+(voiceSheet+1)+" / 3",15,cueIce);
        for(int i=0;i<8;i++){
            int id=voiceSheets[voiceSheet][i];
            PanelButton(i+1,VoiceSlotText(id),voiceNow==id,cn?14:(id>=20?12:14));
            if(HasVoice(id)||(voiceFailedSlots&(1<<id))!=0){
                var rect=CueRect(i+1);
                PanelBox(new Rect(rect.x,rect.y,2*PanelScale,rect.height),HasVoice(id)?cueGold:new Color(1,.43f,.36f));
            }
        }
        PanelText(CueRect(9),voiceNext!=null?(cn?"正在读取":"Loading"):
            (voiceCount+" / 24"),16,voiceCount>0?cueGold:cueDim);
        PanelBox(PanelRect(16,291,358,1),cueBar);
        bool disabled=voiceMask!=0&&((voiceMask&0xfffff)!=0&&!voiceHooksReady||
            (HasVoice(20)||HasVoice(22))&&!duetHooksReady);
        string status=voiceNext!=null?(cn?"正在读取本地语音…":"Reading local voices..."):
            disabled?(cn?"部分触发不可用，保留原声":"Some triggers unavailable"):
            voiceErrors>0?(cn?"跳过 "+voiceErrors+" 项，请检查重名、格式和长度":voiceErrors+" skipped. Check duplicates, format or length"):
            voiceCount==0?(cn?"尚未放入素材，当前保留游戏原声":"No local clips. Native voices active"):
            !canSample?(cn?"请在平地站稳后试听":"Stand still to audition"):
            (cn?"点击亮起的编号试听，未配置的组沿用原声":"Select a lit cue. Empty groups use native audio");
        PanelText(PanelRect(14,296,362,25),status,13,voiceErrors>0||disabled?cueGold:cueIce);
        string last=voiceLast<0?(cn?"等待触发":"Waiting"):(Time.unscaledTime-voiceLastAt<1?(cn?"刚播放  ":"Now  "):(cn?"上次  ":"Last  "))+Slots.Id[voiceLast];
        PanelText(PanelRect(16,324,186,27),last,14,voiceNow>=0?cueGold:cueDim,TextAnchor.MiddleLeft);
        PanelText(PanelRect(202,324,172,27),(cn?"语音音量   ":"Voice gain   ")+Mathf.RoundToInt(VoiceVolume*100)+"%",
            14,cueIce,TextAnchor.MiddleRight);
        PanelBox(PanelRect(16,354,358,3),cueBar);
        PanelBox(PanelRect(16,354,358*VoiceVolume,3),cueGold);
        PanelButton(PreviousCell,cn?"召唤对答":"Summon",voicePreview&&voiceNow>=20&&voiceNow<=21,14);
        PanelButton(PlayToggle,cn?"听琴对答":"After music",voicePreview&&voiceNow>=22,14);
        PanelButton(NextCell,cn?"重新读取":"Reload",false,14);
        bool duo=duetsEnabled!=null&&duetsEnabled.Value,enabledBank=voicesEnabled!=null&&voicesEnabled.Value;
        PanelButton(SpeedBase,cn?(duo?"联动 开":"联动 关"):(duo?"Duo ON":"Duo OFF"),duo,13);
        PanelButton(SpeedBase+1,cn?"轻声 40":"Soft 40",voiceLevel!=null&&voiceLevel.Value==40,13);
        PanelButton(SpeedBase+2,cn?"标准 65":"Base 65",voiceLevel!=null&&voiceLevel.Value==65,13);
        PanelButton(SpeedBase+3,cn?"清晰 85":"Clear 85",voiceLevel!=null&&voiceLevel.Value==85,13);
        PanelButton(ReplayBox,cn?"打开目录":"Folder",false,14);
        PanelButton(RepeatBox,"− 10",false,15);PanelButton(PrecisionBox,"+ 10",false,15);
        PanelButton(MirrorBox,cn?(enabledBank?"语音 开":"语音 关"):(enabledBank?"ON":"OFF"),enabledBank,14);
        PanelText(PanelRect(8,500,374,32),cn?"放入 A1.wav 等文件后点重新读取  ·  0 停止试听":
            "Add local clips such as A1.wav, then reload",13,cueDim);
    }
}
