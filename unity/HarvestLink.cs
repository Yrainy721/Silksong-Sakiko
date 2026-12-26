using System;
using UnityEngine;
using Sakiko.Live;
using BepInEx.Bootstrap;

public sealed partial class SakikoMotion {
    // Resolve only on equip. Neither plugin carries an assembly reference to the other.
    Func<HeroController,float[],bool> scoreReader;
    readonly float[] scoreValues=new float[39+16*6],arcClaim=new float[0],shardClaim=new float[1];
    bool scoreV2,scoreV3,scoreV5;
    readonly float[] portraitClaim=new float[9];
    bool scoreChecked,scoreFault;
    int scoreFrame=-1;
    void ReadScore(ref Sakiko.Live.Input u){
        if(u.equipped!=Crest.Reaper){scoreChecked=false;scoreReader=null;return;}
        if(scoreFault)return;
        try{
            if(!scoreChecked){
                scoreChecked=true;
                BepInEx.PluginInfo info;
                if(Chainloader.PluginInfos.TryGetValue("local.silksong.reaperharvest",out info)&&info.Instance){
                    var signature=new Type[]{typeof(HeroController),typeof(float[])};
                    // V4 keeps the V3 buffer and opts in to the portrait meter on render.
                    var fn=info.Instance.GetType().GetMethod("SakikoScoreV5",signature);
                    scoreV5=fn!=null;
                    if(!scoreV5)fn=info.Instance.GetType().GetMethod("SakikoScoreV4",signature)
                        ??info.Instance.GetType().GetMethod("SakikoScoreV3",signature);
                    scoreV3=fn!=null;
                    if(!scoreV3)fn=info.Instance.GetType().GetMethod("SakikoScoreV2",signature);
                    scoreV2=fn!=null;
                    if(!scoreV2)fn=info.Instance.GetType().GetMethod("SakikoScoreV1",signature);
                    if(fn!=null){
                        scoreReader=(Func<HeroController,float[],bool>)Delegate.CreateDelegate(typeof(Func<HeroController,float[],bool>),info.Instance,fn);
                        Logger.LogInfo("Reaper Harvest | "+fn.Name+" linked");
                    }
                }
            }
            float[] x=scoreValues;
            if(scoreReader==null||!scoreReader(hero,x))return;
            scoreFrame=Time.frameCount;
            u.score=new HarvestCue{linked=true,available=x[0]>0,load=x[1],wind=x[2],full=x[3]>0,
                waiting=x[4]>=0,live=x[5]>=0,finish=x[5],strong=x[6]>0,hit=x[7],spot=new V(x[8]*x[11]*64,-64*x[9]),
                reach=M.Clamp(x[10],1,2),facing=x[11],fx=x[12]>0,guard=x[13],release=x[14],armored=x[15]>0,endurance=x[16]};
            if(scoreV2){
                u.score.hasGold=true;u.score.arc=x[19]>0;u.score.reserved=x[20]>0;
                u.score.bonus=(int)x[17];u.score.bonusId=(int)x[18];
                u.score.contact=(int)x[21];u.score.contactTime=x[22];
                u.score.contactPoint=new V(64*x[23],-64*x[24]);
                u.score.contactId=(int)x[25];u.score.contactFace=x[26];u.score.readyTime=x[27];
            }
            if(scoreV3){
                u.score.resonance=true;
                u.score.guard=x[28];u.score.side=new V(x[29],x[30]);u.score.weight=x[31];
                u.score.parry=x[32];u.score.pickup=x[33];u.score.golden=x[34]>0;
                u.score.pickupPoint=new V(64*x[37],-64*x[38]);
                // Read-only for this frame. Never cache individual samples in the rig.
                if(x[35]>0&&x[36]>0)u.score.orbs=x;
            }
            // Cover the short gap after releasing the button, before the
            // native charge clip appears. Never replace a hit reaction or skill.
            if(u.score.Attack&&u.score.finish<u.score.endurance+.014f&&HarvestCue.Supports(u.clip.kind)&&!u.air){
                Clip cut;
                if(bank.reaper.TryGetValue("Slash_Charged",out cut)){
                    u.clip=cut;u.frame=M.Clamp(u.score.release*cut.fps,0,cut.Count);
                    u.gear=strikes.Read(cut,u.frame,true);
                }
            }
        }catch(Exception e){scoreFault=true;scoreReader=null;Logger.LogWarning("Harvest link off: "+e.Message);}
    }
    void AcceptScore(){
        if(scoreReader==null||scoreFrame!=Time.frameCount||!shown||hidden!=native||!layer||!layer.enabled||
           artFault||actor==null||!actor.VisualInput.score.linked)return;
        bool claimed=scoreV2&&strokeArt!=null&&strokeArt.GoldArcFrame==Time.frameCount;
        bool shards=scoreV3&&strokeArt!=null&&strokeArt.ShardFrame==Time.frameCount;
        shardClaim[0]=claimed?1:0;
        try{
            if(scoreV5){
                portraitClaim[0]=shardClaim[0];portraitClaim[1]=shards?1:0;
                actor.WritePortrait(portraitClaim,Time.time-victoryAt);
                scoreReader(hero,portraitClaim);
            }else scoreReader(hero,shards?shardClaim:claimed?arcClaim:null);
        }catch(Exception e){scoreFault=true;scoreReader=null;Logger.LogWarning(e.Message);}
    }
}
