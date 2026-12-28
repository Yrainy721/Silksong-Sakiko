using Sakiko.Voices;
using UnityEngine;

public sealed partial class SakikoMotion {
    const int VoiceTab=31;
    bool voicePage;
    int voiceSheet;
    int mixPage;
    static readonly string[] mixCN={"总音量","战斗","跑跳","受击","回血","祥睦对答","丝技能","收割者增强","场景语音","战斗工具","死亡","待机长椅","环境"};
    static readonly string[] mixEN={"Master","Combat","Move","Hurt","Heal","Duets","Silk","Harvest","Context","Tools","Death","Rest","World"};
    string MixName {get{return cn?mixCN[mixPage]:mixEN[mixPage];}}
    int MixValue {get{return voiceMix[mixPage]==null?0:Mathf.Clamp(voiceMix[mixPage].Value,0,100);}}
    static readonly int[][] voiceSheets={
        new[]{0,1,2,3,4,5,6,7},new[]{8,9,10,11,12,13,18,19},new[]{14,15,16,17,20,21,22,23},
        new[]{24,25,26,27,28,29,30,31},new[]{32,33,34,35,36,37,38,39},
        new[]{40,41,42,43,44,45,46,47},new[]{48,49,50,51,52,53,54,55},
        new[]{56,57,58,59,60,61,62,63},new[]{64,65,66,67,68,69,70,71},
        new[]{72,73,74,75,76,77,78,79},new[]{80,81,82,83,84,85,86,87},new[]{89,90,91,92,93,94,95,96},new[]{97,98,99,100,101,102,103,104},new[]{105,106,107,108,109,110,111,88},new[]{112,113,114,115,116,117,118,119}};
    static readonly string[] voiceHeaders={"普攻  ·  重击","跑跳  ·  回血","受击  ·  祥睦对答","丝技能  ·  真蓄力","丰收  ·  场景语音","技能短句  ·  真蓄力","丰收  ·  战斗短音","战斗工具","受击  ·  死亡","待机  ·  长椅","祥睦  ·  环境","特殊事件与回应","酒馆对白 Ⅰ","酒馆对白 Ⅱ","交谈短句"};
    static readonly string[] voiceEnglish={"Strike  /  Heavy","Movement  /  Heal","Hurt  /  Duets","Silk  /  True charge","Harvest  /  Context","Silk II  /  Charge","Harvest  /  Accents","Tools","Hurt  /  Death","Idle  /  Bench","Duets  /  World","Events","Tavern I","Tavern II","Conversation"};
    static readonly string[] featuredCN={"灵丝风暴","丝之矛","十字绣反击","丝刃冲刺","符文之怒","苍白之爪",
        "三段蓄力","终结斩","丰收命中","霸体受击","问候","回应","挑战","呼唤","惊醒","虚弱",
        "风暴短句","丝矛短句","反击短句","冲刺短句","符文短句","苍白短句","蓄力吸气","终结短句",
        "丰收短喝","霸体闷哼","普攻换气","普攻发力","重击吐气","重击短喝","轻伤收气","重伤喘息",
        "投掷离手","念珠炮","燧石擦火","钻刺","蛛网","布设陷阱","饮用注射","收线",
        "轻伤吞气","重伤气颤","落险惊喘","短促急痛","濒危坚持","死亡错愕","死亡低语","死亡不甘",
        "端详白剑","抬头望天","挥剑指挥","提裙行礼","留声机余韵","困倦打盹","长椅歇息","长椅安心",
        "出手唤睦","同坐对答","望天对答","乘风上升","初入水中","听雨","迎风驻足","高坠落地","进档问候","丝心","最终战","锯齿环","睦·召唤","睦·长椅","睦·望天","轻应","低应","警告一","警告二","寄生一","寄生二","谢绝酒水","问候酒保","第三幕","念珠不足","地窖","蜜露","听取愿望","反问","愿望墙","交付","道谢","感谢","婉拒","询问","明白","沉吟","道别","回应","惊讶"};
    static readonly string[] featuredEN={"Storm","Silkspear","Cross Stitch","Sharpdart","Rune Rage","Pale Nails",
        "Charge III","Finisher","Harvest hit","Armour","Greet","Reply","Challenge","Call","Awaken","Weakness",
        "Storm II","Spear II","Counter II","Dart II","Rune II","Claws II","Inhale","Finale II",
        "Harvest II","Brace","Strike VI","Strike VII","Heavy IV","Heavy V","Light hit III","Hard hit III",
        "Throw","Cannon","Flint","Drill","Web","Snare","Recovery","Reel",
        "Light hit IV","Hard hit IV","Hazard","Sudden pain","Low health","Shock","Last words","Resolve",
        "Inspect","Look up","Conduct","Curtsey","Record","Doze","Respite","Safe haven",
        "Call Mutsu","Rest duet","Sky duet","Updraft","Water","Rain","Wind","Landing","Welcome","Heart","Finale","Circlet","Call","Rest","Sky","Yes","Reply","Warning-I","Warning-II","Curse-I","Curse-II","Decline","Greet","Act-III","Funds","Cellar","Nectar","Request","Doubt","Wall","Deliver","Thanks","Thanks","Decline","Ask","Understood","Think","Farewell","Reply","Surprise"};
    static readonly string[] groupCN={"普攻","重击","跑跳","受击","回血"};
    static readonly string[] groupEN={"Strike","Heavy","Move","Hurt","Heal"};
    static readonly string[] duetCN={"祥子呼唤","小睦回应","小睦呼唤","祥子回应"};
    static readonly string[] duetEN={"Saki calls","Mutsu replies","Mutsu calls","Saki replies"};
    bool VoiceButton(int i){
        if(i==0||i==CloseBox||i>=TabBase&&i<=NextPage||i==VoiceTab)return true;
        if(i==NextCell||i==ReplayBox)return voiceNext==null&&voiceFolder!=null;
        if(i==9)return voiceMix[voiceMix.Length-1]!=null;
        if(i==RepeatBox||i==PrecisionBox)return voiceMix[mixPage]!=null&&(i==RepeatBox?MixValue>0:MixValue<100);
        if(i==MirrorBox)return voicesEnabled!=null;
        if(i==SpeedBase)return duetsEnabled!=null;
        if(i==SpeedBase+1||i==SpeedBase+2||i==SpeedBase+3)return voiceMix[mixPage]!=null;
        if(voiceNext!=null||!canSample||VoiceVolume<=0)return false;
        if(i>0&&i<=8){
            int slot=voiceSheets[voiceSheet][i-1];
            return HasVoice(slot)&&MixGain(Slots.Group(slot))>0;
        }
        if(i==PreviousCell&&voiceSheet==4)return HasVoice(Slots.Greeting)&&MixGain(Part.Welcome)>0;
        if(i==PreviousCell)return (HasVoice(80)||HasVoice(20))&&MixGain(Part.Summon)>0;
        if(i==PlayToggle)return HasVoice(22)&&MixGain(Part.Encore)>0;
        return false;
    }
    void ActivateVoiceButton(int i){
        if(i==0){StopUtterance();return;}
        if(i==9){mixPage=(mixPage+1)%voiceMix.Length;return;}
        if(i==BackPage||i==NextPage){
            if(voicePreview)StopUtterance();
            voiceSheet=(voiceSheet+(i==BackPage?voiceSheets.Length-1:1))%voiceSheets.Length;return;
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
            int target=i==RepeatBox?MixValue-10:i==PrecisionBox?MixValue+10:
                i==SpeedBase+1?40:i==SpeedBase+2?65:i==SpeedBase+3&&mixPage!=0?mixDefaults[mixPage]:85;
            voiceMix[mixPage].Value=Mathf.Clamp(target,0,100);
            if(VoiceVolume<=0)StopVoices();
            else ApplyVoiceVolume();
            return;
        }
        StopUtterance();
        if(i==PreviousCell&&voiceSheet==4)SpeakLocal(Slots.Greeting,true);
        else if(i==PreviousCell||i==PlayToggle)BeginPair(i==PreviousCell?(HasVoice(80)?80:20):22,true,null);
        else if(i>=1&&i<=8){
            int id=voiceSheets[voiceSheet][i-1];
            if(id==81||id==82)BeginPair(id,true,null);
            else SpeakLocal(id,true);
        }
    }
    string VoiceSlotText(int id){
        if(id>=24)return Slots.Id[id]+"  "+(cn?featuredCN[id-24]:featuredEN[id-24]);
        if(id>=20)return Slots.Id[id]+"  "+(cn?duetCN[id-20]:duetEN[id-20]);
        if(id==7)return cn?"H3  稀有台词":"H3  Rare line";
        if(id>=14&&id<=17)return Slots.Id[id]+(id<16?(cn?"  轻伤":"  Light hit"):(cn?"  重伤":"  Hard hit"));
        return Slots.Id[id]+"  "+(cn?groupCN[(int)Slots.Group(id)]:groupEN[(int)Slots.Group(id)]);
    }
    void DrawVoicePage(){
        PanelButton(BackPage,"<",false,17);PanelButton(NextPage,">",false,17);
        PanelText(PanelRect(57,99,276,35),(cn?voiceHeaders[voiceSheet]:voiceEnglish[voiceSheet])+
            "     "+(voiceSheet+1)+" / "+voiceSheets.Length,15,cueIce);
        for(int i=0;i<8;i++){
            int id=voiceSheets[voiceSheet][i];
            PanelButton(i+1,VoiceSlotText(id),voiceNow==id,cn?14:(id>=20?12:14));
            if(HasVoice(id)||voiceFailedSlots.Has(id)){
                var rect=CueRect(i+1);
                PanelBox(new Rect(rect.x,rect.y,2*PanelScale,rect.height),HasVoice(id)?cueGold:new Color(1,.43f,.36f));
            }
        }
        PanelButton(9,"9   "+MixName+"  >",true,13);
        PanelBox(PanelRect(16,291,358,1),cueBar);
        bool disabled=!storyReady||!gateReady||!voiceHooksReady||HasVoice(Slots.Greeting)&&welcomeHooks==null||NeedDuetHooks&&(!duetHooksReady||releaseVoiceHooks==null);
        string status=voiceNext!=null?(cn?"正在读取本地语音…":"Reading local voices..."):
            disabled?(cn?"部分语音拦截或触发异常，请查看日志":"Check log for voice guard or trigger errors"):
            voiceErrors>0?(cn?"跳过 "+voiceErrors+" 项，请检查重名、格式和长度":voiceErrors+" skipped. Check duplicates, format or length"):
            voiceCount==0?(cn?"未找到本地素材，角色语音静音":"No local clips. Player speech muted"):
            !canSample?(cn?"请在平地站稳后试听":"Stand still to audition"):
            VoiceVolume<=0?(cn?"总音量为零，角色语音静音":"Master at zero. Player speech muted"):
            (cn?voiceCount+" / "+Slots.Id.Length+"    选择编号试听  ·  按 9 切换调音分组":voiceCount+" / "+Slots.Id.Length+"    Audition a cue  /  9 changes group");
        PanelText(PanelRect(14,296,362,25),status,13,voiceErrors>0||disabled?cueGold:cueIce);
        string last=lastLiveCue>=0&&!voicePreview?
            ((cn?"实战  ":"Live  ")+LiveLabel(lastLiveCue)+"  "+(int)(Time.unscaledTime-lastLiveTime)+(cn?" 秒前":"s ago")):
            voiceLast<0?(cn?"等待触发":"Waiting"):(Time.unscaledTime-voiceLastAt<1?(cn?"刚播放  ":"Now  "):(cn?"上次  ":"Last  "))+LiveLabel(voiceLast);
        PanelText(PanelRect(16,324,186,27),last,14,voiceNow>=0?cueGold:cueDim,TextAnchor.MiddleLeft);
        PanelText(PanelRect(202,324,172,27),MixName+"   "+MixValue+"%",
            14,cueIce,TextAnchor.MiddleRight);
        PanelBox(PanelRect(16,354,358,3),cueBar);
        PanelBox(PanelRect(16,354,358*MixValue*.01f,3),cueGold);
        if(voiceSheet==4)PanelButton(PreviousCell,VoiceSlotText(Slots.Greeting),voicePreview&&voiceNow==Slots.Greeting,cn?13:12);
        else PanelButton(PreviousCell,cn?"召唤对答":"Summon",voicePreview&&(voiceNow==80||voiceNow==20||voiceNow==21),14);
        PanelButton(PlayToggle,cn?"听琴对答":"After music",voicePreview&&voiceNow>=22&&voiceNow<=23,14);
        PanelButton(NextCell,cn?"重新读取":"Reload",false,14);
        bool duo=duetsEnabled!=null&&duetsEnabled.Value,enabledBank=voicesEnabled!=null&&voicesEnabled.Value;
        PanelButton(SpeedBase,cn?(duo?"联动 开":"联动 关"):(duo?"Duo ON":"Duo OFF"),duo,13);
        PanelButton(SpeedBase+1,cn?"轻声 40":"Soft 40",MixValue==40,13);
        PanelButton(SpeedBase+2,cn?"标准 65":"Base 65",MixValue==65,13);
        PanelButton(SpeedBase+3,mixPage==0?(cn?"清晰 85":"Clear 85"):(cn?"默认 ":"Reset ")+mixDefaults[mixPage],
            MixValue==(mixPage==0?85:mixDefaults[mixPage]),13);
        PanelButton(ReplayBox,cn?"打开目录":"Folder",false,14);
        PanelButton(RepeatBox,"− 10",false,15);PanelButton(PrecisionBox,"+ 10",false,15);
        PanelButton(MirrorBox,cn?(enabledBank?"语音 开":"语音 关"):(enabledBank?"ON":"OFF"),enabledBank,14);
        PanelText(PanelRect(8,500,374,32),mixPage==0?
            (cn?"9 切换分组  ·  总音量为零静音  ·  0 停止试听":"9  Group   /   Zero mutes speech   /   0  Stop"):
            (cn?"分组音量随总音量变化  ·  分组为零仅静音该组":"Relative to master   /   Zero mutes this group"),13,cueDim);
    }
}
