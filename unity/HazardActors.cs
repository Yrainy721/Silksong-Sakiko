using System.Collections.Generic;
using UnityEngine;
using Sakiko.Live;

// HeroController disables the normal MeshRenderer while the death prefab
// plays. Follow the game's own instance; never start an animation or spawn,
// reposition, deactivate, recycle or take ownership of any game object.
public sealed partial class SakikoMotion {
    readonly List<GameObject> spawnedBodies=new List<GameObject>(4);
    readonly List<tk2dSpriteAnimator> bodyParts=new List<tk2dSpriteAnimator>(8);
    tk2dSpriteAnimator sceneAnimator;
    tk2dSprite sceneSprite;
    MeshRenderer sceneMesh;
    bool watching,lethal,reportedBodyError;
    int searches;
    float nextSearch;
    bool BodyTrack(string name,int cell,int count,string sprite,out Clip clip,string collection=null){
        return (bank.knight.TryGetValue(name,out clip)&&clip.Match(cell,count,sprite))||
               (bank.cloakless.TryGetValue(name,out clip)&&clip.Match(cell,count,sprite))||
               (bank.tools.TryGetValue(name,out clip)&&clip.Match(cell,count,sprite))||
               (bank.hearts.TryGetValue(name,out clip)&&clip.Match(cell,count,sprite))||
               bank.SceneTrack(name,cell,count,sprite,collection,out clip);
    }
    void ReleaseBody(){
        sceneAnimator=null;sceneSprite=null;sceneMesh=null;
        spawnedBodies.Clear();bodyParts.Clear();
        watching=false;searches=0;nextSearch=0;
    }
    bool MatchBody(tk2dSpriteAnimator anim,tk2dSprite sprite,MeshRenderer target){
        if(!anim||!sprite||!target||!target.enabled||!sprite.gameObject.activeInHierarchy)return false;
        var c=anim.CurrentClip;var d=sprite.CurrentSprite;
        if(c==null||c.name==null||c.frames==null||c.frames.Length==0||d==null)return false;
        int i=anim.CurrentFrame;
        if(i==c.frames.Length&&c.wrapMode==tk2dSpriteAnimationClip.WrapMode.Once)i--;
        Clip found;
        return BodyTrack(c.name,i,c.frames.Length,d.name,out found)&&found.kind==Act.Collapse;
    }
    bool ProbePrefab(GameObject prefab){
        if(!prefab)return false;
        ObjectPool.GetSpawned(prefab,spawnedBodies,false);
        for(int j=spawnedBodies.Count-1;j>=0;j--){
            GameObject obj=spawnedBodies[j];
            if(!obj||!obj.activeInHierarchy)continue;
            if(lethal)AddPictures(obj,false);
            obj.GetComponentsInChildren<tk2dSpriteAnimator>(false,bodyParts);
            for(int i=0;i<bodyParts.Count;i++){
                tk2dSpriteAnimator a=bodyParts[i];
                if(!a)continue;
                var s=a.Sprite as tk2dSprite;
                if(!s)s=a.GetComponent<tk2dSprite>();
                if(!s||s==source)continue;
                MeshRenderer r=s.GetComponent<MeshRenderer>();
                if(!MatchBody(a,s,r))continue;
                sceneAnimator=a;sceneSprite=s;sceneMesh=r;
                return true;
            }
        }
        return false;
    }
    bool LocateBody(HeroController h,bool dead){
        // Only query the small set of relevant pools, and only on entry
        // or if a pooled object stops playing a matched body clip.
        if(dead&&(ProbePrefab(h.heroDeathPrefab)||ProbePrefab(h.heroDeathNonLethalPrefab)||
                  ProbePrefab(h.heroDeathMemoryPrefab)||ProbePrefab(h.heroDeathCursedPrefab)))return true;
        if(!dead||h.cState.hazardDeath){
            return ProbePrefab(h.spikeDeathPrefab)||ProbePrefab(h.acidDeathPrefab)||
                   ProbePrefab(h.coalSpikeDeathPrefab)||ProbePrefab(h.zapDeathPrefab)||
                   ProbePrefab(h.lavaDeathPrefab)||ProbePrefab(h.coalDeathPrefab)||
                   ProbePrefab(h.steamDeathPrefab)||ProbePrefab(h.sinkDeathPrefab);
        }
        return false;
    }
    bool PooledFrame(HeroController h,bool dead,float dt){
        if(!watching||lethal!=dead){
            ReleaseBody();watching=true;lethal=dead;
        }
        if(!MatchBody(sceneAnimator,sceneSprite,sceneMesh)){
            if(sceneAnimator||sceneMesh){
                sceneAnimator=null;sceneSprite=null;sceneMesh=null;
                searches=0;nextSearch=0;
            }
            float now=Time.unscaledTime;
            if(now<nextSearch||searches>=18)return false;
            searches++;
            nextSearch=now+(searches<5?0:.12f);
            if(!LocateBody(h,dead))return false;
        }
        // Use the spawned sprite's parent space. The original FSM already
        // rotated the spike body to the impact direction and mirrored acid.
        float face=sceneSprite.transform.localToWorldMatrix.m00*sceneSprite.scale.x>0?-1:1;
        return Follow(sceneSprite,sceneMesh,sceneAnimator,true,null,Vector2.zero,face,dt);
    }
}
