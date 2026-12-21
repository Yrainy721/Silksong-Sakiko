using System;
using System.Collections.Generic;
using UnityEngine;
using Sakiko.Live;

// Only observe the player's slash renderer. Equipment state alone is
// insufficient, since the game's own cooldown can cancel the spawn.
public sealed partial class SakikoMotion {
    readonly List<GameObject> jumpRings=new List<GameObject>(3);
    Transform circletOwner;
    GameObject ring;
    SpriteRenderer edge;
    Animator ringMotion;
    Sprite lastEdge;
    int lastTooth;
    bool circletError;
    const string EdgePath="Brolly_spike_position/brolly_slash_2D";
    const string EdgePrefix="T_brolly_spike000";

    void ForgetCirclet(){
        ring=null;edge=null;ringMotion=null;lastEdge=null;circletOwner=null;
        jumpRings.Clear();
    }
    bool CatchRing(GameObject candidate){
        if(!candidate||!candidate.activeInHierarchy)return false;
        var t=candidate.transform.Find(EdgePath);
        if(!t||!t.gameObject.activeInHierarchy)return false;
        var sr=t.GetComponent<SpriteRenderer>();
        if(!sr||!sr.enabled||sr.forceRenderingOff||!sr.sprite)return false;
        // A delayed double jump has the prefab's placeholder before the
        // Animator starts. Only an evaluated, visible slash is eligible.
        var animator=t.parent.GetComponent<Animator>();
        if(!animator||!animator.isActiveAndEnabled||!animator.isInitialized)return false;
        float time=animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        if(!(time>=.06f&&time<.59f))return false;
        ring=candidate;edge=sr;ringMotion=animator;lastEdge=null;return true;
    }
    bool FindGlideRing(PlayMakerFSM fsm){
        if(!fsm||fsm.FsmVariables==null)return false;
        var obj=fsm.FsmVariables.FindFsmGameObject("Spawned Brolly Spike");
        return obj!=null&&CatchRing(obj.Value);
    }
    bool LocateRing(Act a){
        if(a==Act.Glide&&(FindGlideRing(hero.fsm_brollyControl)||FindGlideRing(hero.umbrellaFSM)))return true;
        var dj=GlobalSettings.Gameplay.BrollySpikeObject_dj;
        if(dj){
            jumpRings.Clear();ObjectPool.GetSpawned(dj,jumpRings,false);
            for(int j=jumpRings.Count-1;j>=0;j--){
                var go=jumpRings[j];
                if(go&&go.transform.IsChildOf(circletOwner)&&CatchRing(go))return true;
            }
        }
        // The active player's child works for either form of the prefab
        // when a transition has already discarded the umbrella FSM variable.
        for(int j=circletOwner.childCount-1;j>=0;j--){
            var node=circletOwner.GetChild(j);
            if(node.childCount>0&&node.gameObject.activeInHierarchy&&node.Find("Brolly_spike_position")&&CatchRing(node.gameObject))return true;
        }
        return false;
    }
    // Tooth zero lives on the negative X side of the sprite. The glide
    // FSM and the jump prefab can apply different scales. Read both the
    // inherited transform and the sprite flip in the player's facing.
    bool RingStartsBehind(float face){
        return edge&&edge.transform.localToWorldMatrix.m00*face*(edge.flipX?-1:1)>0;
    }
    float ReadCirclet(Clip clip,float frame,float face,out bool fromBack){
        fromBack=false;
        if(circletError||!hero||!source)return 0;
        try{
            if(circletOwner!=source.transform){ForgetCirclet();circletOwner=source.transform;}
            Act a=clip.kind;
            if(a!=Act.Double&&a!=Act.Glide&&a!=Act.Air){ring=null;return 0;}
            if(a==Act.Double&&clip.name!="Double Jump")return 0;
            if(!ring||!ring.activeInHierarchy||!edge||!edge.gameObject.activeInHierarchy||
               !edge.enabled||edge.forceRenderingOff||!edge.sprite||!ringMotion||!ringMotion.isActiveAndEnabled){
                ring=null;
                // Don't scan during ordinary falls or while cruising.
                if(a==Act.Air||a==Act.Double&&frame/clip.fps>.36f||
                   a==Act.Glide&&clip.name!="Umbrella Inflate"&&clip.name!="Umbrella Inflate Antic")return 0;
                var tool=GlobalSettings.Gameplay.BrollySpikeTool;
                if(!tool||!tool.IsEquipped)return 0;
                if(!LocateRing(a))return 0;
            }
            Sprite visible=edge.sprite;
            if(visible!=lastEdge){
                lastEdge=visible;string n=visible.name;
                lastTooth=n.Length==EdgePrefix.Length+1&&n.StartsWith(EdgePrefix,StringComparison.Ordinal)?
                    n[EdgePrefix.Length]-'0':-1;
            }
            if(lastTooth<0||lastTooth>=8)return 0;
            // Unity plays this animation at 40 Hz. Each visible tooth is
            // one cell, starting at tick 1. Fraction follows hit stop.
            float tick=ringMotion.GetCurrentAnimatorStateInfo(0).normalizedTime*16;
            if(!(tick>=.95f&&tick<9.05f))return 0;
            fromBack=RingStartsBehind(face);
            return (lastTooth+Mathf.Clamp01(tick-lastTooth-1)+.5f)/8.5f;
        }catch(Exception e){
            circletError=true;ForgetCirclet();
            Logger.LogWarning("Circlet gesture unavailable. "+e.Message);
            return 0;
        }
    }
}
