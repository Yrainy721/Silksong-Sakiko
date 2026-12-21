using UnityEngine;

// The parry, curse, crystal and death cut-outs can be spawned in the
// persistent pool after sceneLoaded. Look for the corresponding animator
// only on the relevant edges. Never search the scene every frame.
public sealed partial class SakikoMotion {
    bool wasParry,wasDeath,wasHidden;
    int nextParry,nextDeath,captureFrames;
    bool wasHeld,wasScripted;
    // A vomit/projectile receiver can be instantiated after the initial
    // room sweep, sometimes in a persistent pool. Retry at the event edge
    // only. Rendering still requires collection + frame + exact sprite.
    void FindReceivers(bool held,bool scripted,bool switched,bool lethal){
        if((held&&!wasHeld)||(scripted&&!wasScripted)||switched||lethal)captureFrames=4;
        wasHeld=held;wasScripted=scripted;
        if(captureFrames<=0)return;
        --captureFrames;
        if(captureFrames==1)return;
        foreach(var anim in UnityEngine.Object.FindObjectsByType<tk2dSpriteAnimator>(
                FindObjectsInactive.Exclude,FindObjectsSortMode.None)){
            if(!anim||!anim.Library||(!bank.captureLibraries.Contains(anim.Library.name)&&anim.name!="Hornet Grab Point"))continue;
            BindSceneBody(anim);
        }
    }
    void ResetSearch(){
        wasParry=wasDeath=wasHidden=false;
        nextParry=nextDeath=captureFrames=0;
        wasHeld=wasScripted=false;
    }
    static bool PoolAnimation(string controller,bool slash,bool death){
        if(slash&&(controller=="Hornet_parry_stab_cross_slash0003"||
                   controller=="Hornet_parry_stab_cross_slash_zap"))return true;
        if(controller=="Hornet_red_memory_fall0000")return true;
        if(!death)return false;
        switch(controller){
            case "Hero Death Memory":case "Hero Death Black on White":
            case "Frost_Death":case "Salt_Death":case "cursed_death0000":
            case "Memory Heart Death":return true;
        }
        return false;
    }
    void FindCombatActors(){
        if(!hero||hero.cState==null||!native){ResetSearch();return;}
        var state=hero.cState;
        bool hiddenBody=!native.enabled||!native.gameObject.activeInHierarchy;
        bool parry=state.parryAttack;
        bool death=state.dead||state.hazardDeath;
        bool switched=hiddenBody&&!wasHidden;
        FindReceivers(state.isCaptured,hero.controlReqlinquished,switched,death&&!wasDeath);
        if(parry&&!wasParry)nextParry=2;
        if(death&&!wasDeath)nextDeath=4;
        // Some FSM routes spawn a slash before the flag, some after. A
        // hidden main body can also be the start of a special death override.
        bool slash=nextParry>0||switched;
        bool dying=nextDeath==4||nextDeath==3||nextDeath==1||switched;
        if(nextParry>0)nextParry--;
        if(nextDeath>0)nextDeath--;
        wasParry=parry;wasDeath=death;wasHidden=hiddenBody;
        if(!slash&&!dying)return;
        foreach(var animator in UnityEngine.Object.FindObjectsByType<Animator>(
                FindObjectsInactive.Exclude,FindObjectsSortMode.None)){
            if(!animator)continue;
            var ctrl=animator.runtimeAnimatorController;
            if(!ctrl||!PoolAnimation(ctrl.name,slash,dying))continue;
            AddPictures(animator.gameObject,true);
        }
    }
}
