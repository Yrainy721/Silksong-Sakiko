using System.Collections.Generic;
using UnityEngine;

// Enter Memory creates Fall Hero after the room has loaded, then switches
// to the ordinary weak-fall clips. Only observe this exact scene variable.
public sealed partial class SakikoMotion {
    readonly List<PlayMakerFSM> memoryBuffer=new List<PlayMakerFSM>(6);
    PlayMakerFSM memoryEntry;
    int memoryHandle;
    GameObject fallingGuest;
    void FindEntry(GameObject root,int handle){
        if(memoryEntry)return;
        root.GetComponentsInChildren<PlayMakerFSM>(true,memoryBuffer);
        foreach(var fsm in memoryBuffer){
            if(!fsm||fsm.name!="top1"||fsm.FsmName!="Enter Memory")continue;
            memoryEntry=fsm;memoryHandle=handle;fallingGuest=null;
            break;
        }
        memoryBuffer.Clear();
    }
    void ForgetEntry(){
        memoryEntry=null;fallingGuest=null;memoryHandle=0;memoryBuffer.Clear();
    }
    void WatchEntry(){
        if(!memoryEntry||!memoryEntry.isActiveAndEnabled)return;
        var vars=memoryEntry.FsmVariables;
        if(vars==null)return;
        var target=vars.FindFsmGameObject("Fall Hero");
        var obj=target==null?null:target.Value;
        if(!obj||obj==fallingGuest)return;
        AddPictures(obj,true);
        fallingGuest=obj;
    }
}
