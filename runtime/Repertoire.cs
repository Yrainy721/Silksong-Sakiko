using System;
namespace Sakiko.Live {
    // A score only references read-only rig clips. It never asks an animator
    // to play, swaps equipment, resolves a hit, or borrows a gameplay clock.
    internal enum LifeCue {
        None,Quiet,Watch,Behind,Edge,Wind,Rain,Run,Shore,Relief,
        Battle,Tired,Last,Hit,Drop,WindLift,Rest,Talk,Alarm
    }
    internal sealed class Selection {
        internal readonly string cn,en,path;
        internal readonly int gesture;
        internal readonly LifeCue life;
        internal Selection(string zh,string english,string clips,LifeCue cue=LifeCue.None){
            cn=zh;en=english;path=clips;life=cue;
        }
        internal Selection(string zh,string english,int idle):this(zh,english,"Idle"){gesture=idle;}
    }
    internal sealed class CuePage {
        internal readonly string cn,en;
        internal readonly Selection[] list;
        internal readonly Crest crest;
        internal CuePage(string zh,string english,params Selection[] items){
            cn=zh;en=english;list=items;
        }
        internal CuePage(Crest family,string zh,string english,string down,string dash,string charged,string special,string altName,string altEnglish)
          :this(zh,english,
            new Selection("普攻一","Slash","Slash"),
            new Selection("普攻二","Return","SlashAlt"),
            new Selection("连续两刀","Combo","Slash|SlashAlt"),
            new Selection("上劈","Rising","UpSlash"),
            new Selection("下劈","Down",down),
            new Selection("跑攻","Dash cut",dash),
            new Selection("空中普攻","Air slash","^Slash"),
            new Selection("蓄力出刀","Charged",charged),
            new Selection(altName,altEnglish,special)){crest=family;}
    }
    internal static class Repertoire {
        // ^ = airborne, *N = N passes, honoring the original loop entry.
        // For the ambient idle the preview clock is 30 Hz (the source rig).
        // Each combat motion keeps its own, sometimes fractional, native fps.
        internal static readonly CuePage[][] sections={
            new[]{
                new CuePage("待机与开场","Idle & encounter",
                    new Selection("端详白剑","Inspect sword",1),
                    new Selection("抬头望天","Look up",2),
                    new Selection("挥剑指挥","Conduct",3),
                    new Selection("提裙行礼","Curtsey",4),
                    new Selection("留声机","Gramophone",5),
                    new Selection("困倦打盹","Doze",6),
                    new Selection("战吼硬直","Roar","Roar Lock*3|Roar To LookUp"),
                    new Selection("举剑示威","Salute","Taunt|Taunt Idle*4|Taunt End to Idle"),
                    new Selection("迎战架势","Challenge","TurnToChallengeStrong|Challenge Strong*3|ChallengeStrongToIdle"))
            },
            new[]{
                new CuePage("神态与环境","Breath & surroundings",
                    new Selection("呼吸与眨眼","Quiet breath","Idle*8",LifeCue.Quiet),
                    new Selection("目光追随","Follow gaze","Idle*8",LifeCue.Watch),
                    new Selection("身后动静","Behind her","Idle*6",LifeCue.Behind),
                    new Selection("崖边探看","Ledge","Idle*8",LifeCue.Edge),
                    new Selection("迎风眯眼","Headwind","Idle Windy*9",LifeCue.Wind),
                    new Selection("听雨抬眸","Rain","Idle*8",LifeCue.Rain),
                    new Selection("跑停换气","Catch breath","Sprint*3|Run To Idle|Idle*4",LifeCue.Run),
                    new Selection("出水甩水","Dry off","Surface Idle*2|Land|Idle*4",LifeCue.Shore),
                    new Selection("回血舒气","Relief","BindCharge Ground|BindBurst Ground|Idle*4",LifeCue.Relief)),
                new CuePage("战后与休息","Recovery & rest",
                    new Selection("战后振剑","After battle","Idle*7",LifeCue.Battle),
                    new Selection("低血量喘息","Fatigue","Idle*7",LifeCue.Tired),
                    new Selection("一血强撑","Last mask","Idle*8",LifeCue.Last),
                    new Selection("受击闭眼","Flinch","Recoil|Idle*3",LifeCue.Hit),
                    new Selection("高坠落地","Landing","^Fall*2|HardLand|Idle*2",LifeCue.Drop),
                    new Selection("上升气流","Updraft","Updraft Antic|^Updraft Rise*2|^Updraft End",LifeCue.WindLift),
                    new Selection("长椅小憩","On the bench","Sit|Sit Idle*2",LifeCue.Rest),
                    new Selection("残血对话","Weak talk","Idle*2|Talking Standard*3|Idle*2",LifeCue.Talk),
                    new Selection("察觉敌意","On guard","Idle*7",LifeCue.Alarm))
            },
            new[]{
                new CuePage("投掷与药剂","Throws & flasks",
                    new Selection("迅捷投掷","Quick throw","ToolThrow Q"),
                    new Selection("重投","Heavy throw","ToolThrow M"),
                    new Selection("副手快投","Off hand","ToolThrowAlt Q"),
                    new Selection("向上投掷","Throw up","ToolThrow Up"),
                    new Selection("贴墙投掷","Wall throw","ToolThrow Wall"),
                    new Selection("雷针投掷","Lightning rod","Lightning Rod Throw"),
                    new Selection("雷针快投","Quick rod","Lightning Rod Throw Q"),
                    new Selection("饮用药剂","Drink","Charge Up"),
                    new Selection("空中饮用","Air drink","^Charge Up Air")),
                new CuePage("螺旋、机关与针剂","Drill, traps & needles",
                    new Selection("螺旋下钻","Screw dive","^Screw Attack Start|^Screw Attack Loop*4|Screw Attack End"),
                    new Selection("放置陷阱","Set snare","Snare Set Start|Snare Set Land|Snare Set End"),
                    new Selection("空降布陷","Drop snare","^Snare Set Air Start|^Snare Set Fall*3|Snare Set Land*2|Snare Set End"),
                    new Selection("布网","Web shot","WebShot Antic|WebShot Fire"),
                    new Selection("贴墙布网","Wall web","WebShot Antic W|WebShot Fire"),
                    new Selection("注射器","Syringe","Syringe Antic|Syringe Hit|Syringe End"),
                    new Selection("毒针注射","Venom","Poison Syringe Antic|Poison Syringe Hit|Poison Syringe End"),
                    new Selection("蓄力抽取","Extractor","Extractor Charge|Extractor Charged*2|Extractor StabAntic|Extractor Stab|Extractor Extracting*3|Extractor Finish"),
                    new Selection("快速抽取","Quick drain","Extractor Charge Quick|Extractor StabAntic|Extractor Stab|Extractor Extracting*2|Extractor Finish")),
                new CuePage("火器、燧石与收势","Cannon, flint & cancels",
                    new Selection("念珠炮","Cannon","Rosary Cannon Charge|Rosary Cannon Shoot"),
                    new Selection("快速开炮","Quick shot","Rosary Cannon Charge Quick|Rosary Cannon Shoot"),
                    new Selection("转身开炮","Turn shot","Rosary Cannon Charge|Rosary Cannon Turn|Rosary Cannon Shoot"),
                    new Selection("空中开炮","Air cannon","^Rosary Cannon Air Charge|^Rosary Cannon Air Shoot|Rosary Cannon Land"),
                    new Selection("空中转射","Air pivot","^Rosary Cannon Air Charge Quick|^Rosary Cannon Turn Air|^Rosary Cannon Air Shoot|Rosary Cannon Land"),
                    new Selection("燧石板","Flint strike","Flint Strike Ground Pt1|Flint Strike Ground Pt2"),
                    new Selection("空中擦火","Air flint","^Flint Strike Air Pt1|^Flint Strike Air Pt2"),
                    new Selection("抽取取消","Stow pump","Extractor Charge|Extractor Cancel"),
                    new Selection("空中取消","Air cancel","^Extractor Air*2|^Extractor Air Cancel")),
                new CuePage("线轮与空中投掷","Linecaster & air",
                    new Selection("抛线","Cast","Linecaster Charge|Linecaster Charged|Linecaster Throw"),
                    new Selection("落地快抛","Quick long","^Linecaster Charge Air|Linecaster Land|Linecaster Charge Q|Linecaster Charge Long Q|Linecaster Charged Long|Linecaster Throw"),
                    new Selection("蓄力远投","Long cast","Linecaster Charge|Linecaster Charge Long|Linecaster Charged Long|Linecaster Throw"),
                    new Selection("咬钩收线","Reel in","Linecaster Fish|Linecaster Nibble|Linecaster Tension*2|Linecaster Reel|Linecaster Catch Small"),
                    new Selection("水面拉线","Water pull","Linecaster Fish W|Linecaster Nibble W|Linecaster Tension W*2|Linecaster Yank"),
                    new Selection("线轮攻击","Line attack","Linecaster Attack|Linecaster Yank"),
                    new Selection("空中收线","Air stow","^Linecaster Charge Air|^Linecaster Air Cancel"),
                    new Selection("空中快投","Air flick","^ToolThrow Q"),
                    new Selection("空中重投","Air throw","^ToolThrow M"))
            },
            new[]{
                new CuePage(Crest.Wanderer,"漫游者","Wanderer","^DownSlash","Dash Attack Antic|Wanderer Dash Attack|Dash Attack Recover","Slash_Charged","^DownSlashAlt","下劈二","Down II"),
                new CuePage(Crest.Hunter,"猎手","Hunter","^DownSpike Antic|^DownSpike|^Downspike Recovery","Dash Attack Antic|Dash Attack|Dash Attack Recover","Slash_Charged","Wall Slash","贴墙挥砍","Wall slash"),
                new CuePage(Crest.Reaper,"收割者","Reaper","^DownSpike Antic|^DownSpike|^Downspike Recovery","Dash Attack Antic|Dash Attack|Dash Attack Recover","Slash_Charged","Dash Upper Antic|Dash Upper|Dash Upper Recovery","跑攻上挑","Dash upper"),
                new CuePage(Crest.Beast,"野兽","Beast","^SpinBall Antic|^SpinBall|^SpinBall Rebound","Dash Attack Antic|^Dash Attack Leap|^Dash Attack Slash","Slash_Charged","^SpinBall Grind*2|^SpinBall Rebound","空中撕咬","Grind"),
                new CuePage(Crest.Shaman,"萨满","Shaman","^DownSlash|^Downspike Recovery","Dash Attack Antic|^Dash Attack Leap|^Dash Attack Slash","Slash_Charged","Wall Slash","贴墙挥砍","Wall slash"),
                new CuePage(Crest.Witch,"女巫","Witch","^DownSpike Antic|^DownSpike|^DownSpike Recovery","Dash Attack Antic 1|Dash Attack 1|Dash Attack Antic 2|Dash Attack 2|Dash Attack Recover","Slash_Charged","Revenge Slash","复仇一击","Revenge"),
                new CuePage(Crest.Architect,"建筑师","Architect","^DownSpike Antic|^DownSpike|^DownSpike Recovery","Dash Attack Antic|Dash Attack","Slash_Charged","^DownSpike Charge|^DownSpike Charged|^Drill Grind Charged","蓄力钻击","Power drill"),
                new CuePage(Crest.Seafarer,"Seafarer","Seafarer","^Downstab Antic|^Downstab","Dash Attack Antic|^Dash Attack Leap|^Dash Attack Slash","Needle Art Antic|Needle Art Attack","Slash Hook|Slash Tear Antic|Slash Tear","钩取撕裂","Hook & tear")
            },
            new[]{
                new CuePage("丝技能与格挡","Silk skills",
                    new Selection("灵丝风暴","Thread storm","AirSphere Antic|AirSphere Attack|AirSphere End"),
                    new Selection("丝之矛","Silkspear","NeedleThrow AnticG|NeedleThrow Throwing|NeedleThrow Catch"),
                    new Selection("十字绣","Cross stitch","Parry Stance Ground|Parry Ready|Parry Clash|Parry Dash|Parry Recover Ground"),
                    new Selection("丝刃冲刺","Sharpdart","Silk Charge Antic|Silk Charge|Silk Charge Recover"),
                    new Selection("符文之怒","Rune rage","Silk Bomb Antic|Silk Bomb Loop*3|Silk Bomb Recover"),
                    new Selection("苍白之爪","Pale claws","Silk Boss Needle Cast"),
                    new Selection("带电冲刺","Charged dart","Silk Charge Antic Zap|Silk Charge Zap|Silk Charge Recover Zap"),
                    new Selection("空中格挡","Air parry","^Parry Stance|^Parry Clash|^Parry Dash|^Parry Recover"),
                    new Selection("连放风暴","Storm chain","AirSphere Antic|AirSphere Attack|AirSphere RepeatAntic|AirSphere Attack|AirSphere End"))
            },
            new[]{
                new CuePage("旅行与交互","Travel & gestures",
                    new Selection("二段跳","Double jump","^Double Jump|^Fall|Land"),
                    new Selection("滑翔","Glide","^Umbrella Inflate Antic|^Umbrella Inflate|^Umbrella Float*2|^Umbrella Deflate"),
                    new Selection("飞针","Harpoon","^Harpoon Antic|^Harpoon Throw|^Harpoon Dash*6|^Harpoon Catch"),
                    new Selection("挂环","Ring","Ring Grab Hornet|Ring Eject"),
                    new Selection("扶墙","Wall cling","Wall Cling|Wall Slide"),
                    new Selection("看地图","Map","Map Open|Map Idle*2|Map Away"),
                    new Selection("站姿演奏","Play","Needolin Start|Needolin Play*2|Needolin End"),
                    new Selection("坐姿演奏","Play seated","Sit|NeedolinSit Start|NeedolinSit Play*2|NeedolinSit End"),
                    new Selection("淌水","Wade","Surface In|Surface InToIdle|Surface Idle|Surface IdleToSwim|Swim Dash")),
                new CuePage("受击与复原","Injury & recovery",
                    new Selection("格挡收招","Parry exit","Parry Stance Ground|Parry Recover Ground"),
                    new Selection("受伤硬直","Stagger","Recoil|Idle Hurt"),
                    new Selection("眩晕","Stun","Stun|Weakened Stun|Weakened Stun End"),
                    new Selection("撞墙","Bonk","Sprint Bonk|Sprint Recoil"),
                    new Selection("落刺复活","Spike return","Spike Death Antic|Spike Death|Hazard Respawn"),
                    new Selection("溺酸复活","Acid return","Acid Death|Hazard Respawn"),
                    new Selection("倒地起身","Wake","Wake Up Ground|GetUpToIdle"),
                    new Selection("虚弱行走","Weak walk","Weak Walk|Weak Walk To Idle"),
                    new Selection("空中回血","Air bind","^BindCharge Air|^BindBurst Air|Land"))
            }
        };
    }
}
