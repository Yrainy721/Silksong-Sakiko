using System;
using Sakiko.Live;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed partial class SakikoMotion {
    // Only the currently displayed hero owns this observation. No searches of
    // scene roots, no extra hit listeners, no input or target-lock writes.
    const int EnemyMask=1<<(int)GlobalEnums.PhysLayers.ENEMIES;
    readonly Collider2D[] withinSight=new Collider2D[40];
    readonly RaycastHit2D[] occlusion=new RaycastHit2D[1];
    Collider2D watched;
    HealthManager watchingEnemy;
    int awarenessRoom=-1,lastHp=-1;
    bool combatBeat,attentionWarning;
    float nextScan,retainUntil,lastBeatTime=-10;
    float victoryAt=-10;
    readonly HealthManager[] justHit=new HealthManager[8];
    int pendingHits;
    void CheckDefeats(){
        // Some hit listeners run before the enemy's own damage callback.
        // Only consider a confirmed death by the next player sample.
        for(int i=0;i<pendingHits;i++){
            var h=justHit[i];justHit[i]=null;
            if(h&&(h.isDead||h.hp<=0))victoryAt=Time.time;
        }
        pendingHits=0;
    }
    void ForgetAttention(){
        Array.Clear(justHit,0,pendingHits);pendingHits=0;victoryAt=-10;
        awarenessRoom=lastHp=-1;combatBeat=false;lastBeatTime=-10;
        nextScan=retainUntil=0;watched=null;watchingEnemy=null;
    }
    internal static void ObserveHit(GameObject target){
        var mod=Instance;
        if(!mod||!mod.shown||mod.nativeView||!target)return;
        try{
            if(mod.awarenessRoom!=SceneManager.GetActiveScene().handle)return;
            // A kill can already have disabled its collider on this callback.
            HealthManager enemy;
            if(!HitTaker.TryGetHealthManager(target,out enemy)||!enemy)return;
            if((EnemyMask&(1<<target.layer))==0&&(EnemyMask&(1<<enemy.gameObject.layer))==0
                &&!enemy.isDead)return;
            if(enemy.IsPartOfSendToTarget&&enemy.SendDamageTo)enemy=enemy.SendDamageTo;
            if(mod.scoreV5&&mod.scoreReader!=null){
                if(enemy.isDead||enemy.hp<=0)mod.victoryAt=Time.time;
                else if(mod.pendingHits<mod.justHit.Length)mod.justHit[mod.pendingHits++]=enemy;
            }
            if(Time.time-mod.lastBeatTime<.105f)return;
            mod.combatBeat=true;mod.lastBeatTime=Time.time;
        }catch(Exception ex){mod.AttentionWarning(ex);}
    }
    void AttentionWarning(Exception e){
        if(attentionWarning)return;
        attentionWarning=true;
        Logger.LogWarning("Attention cue skipped. "+e.Message);
    }
    static bool Living(HealthManager enemy){
        return enemy&&enemy.isActiveAndEnabled&&!enemy.isDead&&enemy.hp>0;
    }
    void LookForEnemy(Vector2 eye,float now){
        nextScan=now+.16f;
        var foes=new ContactFilter2D();
        foes.SetLayerMask(EnemyMask);foes.useTriggers=true;
        var terrain=new ContactFilter2D();
        terrain.SetLayerMask(1<<(int)GlobalEnums.PhysLayers.TERRAIN);terrain.useTriggers=false;
        int count=Physics2D.OverlapCircle(eye,8.5f,foes,withinSight);
        float nearest=float.MaxValue;
        Collider2D choice=null;HealthManager winner=null;
        for(int i=0;i<count;i++){
            var c=withinSight[i];withinSight[i]=null;
            if(!c||!c.enabled)continue;
            HealthManager h;
            if(!HitTaker.TryGetHealthManager(c.gameObject,out h)||!h)continue;
            if(h.IsPartOfSendToTarget&&h.SendDamageTo)h=h.SendDamageTo;
            if(!Living(h))continue;
            Vector2 point=c.bounds.center;
            float distance=(c.ClosestPoint(eye)-eye).sqrMagnitude;
            // Give the existing target priority, including across a pair of
            // adjacent hurtboxes. An occluded or dead target never wins.
            float rank=distance+.035f*(point-eye).sqrMagnitude;
            if(h==watchingEnemy)rank=now<retainUntil?-2:rank*.54f;
            if(c==watched)rank-=.35f;
            if(rank>=nearest||Physics2D.Linecast(eye,point,terrain,occlusion)>0)continue;
            nearest=rank;choice=c;winner=h;
        }
        if(winner!=watchingEnemy)retainUntil=now+.85f;
        watchingEnemy=winner;watched=choice;
    }
    void ReadAttention(ref Sakiko.Live.Input u){
        try{
            int room=SceneManager.GetActiveScene().handle;
            if(awarenessRoom!=room){ForgetAttention();awarenessRoom=room;}
            var state=hero.cState;
            var pd=hero.playerData;
            if(pd==null||state.dead||state.hazardDeath||state.hazardRespawning||
                state.transitioning||state.isCaptured){ForgetAttention();return;}
            int hp=pd.health+Math.Max(0,pd.healthBlue);
            CheckDefeats();
            if(u.equipped!=Crest.Reaper)victoryAt=-10;
            var cue=new AttentionCue{
                live=true, room=room, hp=hp, maximum=pd.CurrentMaxHealth, contact=combatBeat,
                hurt=lastHp>hp&&hp>0&&(state.recoiling||state.recoilFrozen||u.clip.kind==Act.Stagger)
            };
            lastHp=hp;combatBeat=false;
            u.attention=cue;
            if(!u.canIdle||u.air||Mathf.Abs(u.vx)>.16f||
               (u.clip.name!="Idle"&&u.clip.name!="Idle Windy")){
                watched=null;watchingEnemy=null;nextScan=0;return;
            }
            Vector2 eye=(Vector2)hero.transform.position+new Vector2(.1f*u.face,.66f);
            if(Time.time>=nextScan)LookForEnemy(eye,Time.time);
            if(!watched||!watched.enabled||!Living(watchingEnemy))return;
            Vector2 offset=(Vector2)watched.bounds.center-eye;
            cue.threat=true;
            cue.aim=new V(offset.x*u.face,-offset.y);
            u.attention=cue;
        }catch(Exception e){AttentionWarning(e);}
    }
}
